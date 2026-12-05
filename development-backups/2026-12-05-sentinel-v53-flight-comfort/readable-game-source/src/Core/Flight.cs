using System.Numerics;

namespace FracturedDominion.Core;

public enum FlightControlMode { Tactical, Manual }
public readonly record struct FlightInput(Vector3 Thrust, Vector3 Rotation, bool Brake = false);
public sealed record FlightSettings
{
    public float Acceleration { get; init; } = 14;
    public float LateralAcceleration { get; init; } = 9;
    public float ReverseAcceleration { get; init; } = 8;
    public float BrakingAcceleration { get; init; } = 22;
    public float AngularAcceleration { get; init; } = 3;
    public float AngularSpeed { get; init; } = 1.15f;
    public float CoastDrag { get; init; } = .18f;
    public float ArrivalTolerance { get; init; } = .12f;
    public void Validate()
    {
        if (!new[] { Acceleration, LateralAcceleration, ReverseAcceleration, BrakingAcceleration, AngularAcceleration, AngularSpeed, ArrivalTolerance }.All(x => float.IsFinite(x) && x > 0)
            || !float.IsFinite(CoastDrag) || CoastDrag < 0) throw new InvalidDataException("Invalid flight configuration.");
    }
}

public sealed partial class Simulation
{
    public FlightControlMode ControlMode { get; private set; }
    public Vector3 Velocity { get; private set; }
    public Vector3 AngularVelocity { get; private set; }
    public Vector3 AppliedAcceleration { get; private set; }
    public Quaternion Orientation { get; private set; } = Quaternion.Identity;
    public bool FlightAssist { get; private set; } = true;
    public float CurrentSpeed => Velocity.Length();
    public float LinearStoppingDistance=>CurrentSpeed*CurrentSpeed/(2*SkilledFlight.BrakingAcceleration);
    public FlightInput ManualInput { get; private set; }
    public float ThrustFraction { get; private set; }
    public Vector3 Forward => Vector3.Transform(-Vector3.UnitZ, Orientation);
    public float ModuleCycleProgress(string slot) => activeModules.Contains(slot) && Installed(slot) is { CycleSeconds: > 0 } module && moduleClocks.TryGetValue(slot, out var elapsed) ? (float)Math.Clamp(elapsed / module.CycleSeconds, 0, 1) : 0;

    private void InitialiseFlight()
    {
        Orientation = new Quaternion(State.OrientationX, State.OrientationY, State.OrientationZ, State.OrientationW);
        if (!new[] { Orientation.X, Orientation.Y, Orientation.Z, Orientation.W }.All(float.IsFinite) || Orientation.LengthSquared() < .01f || Orientation.LengthSquared() > 4)
            throw new InvalidDataException("Invalid saved ship orientation.");
        Orientation = Quaternion.Normalize(Orientation);
    }
    public bool SetControlMode(FlightControlMode mode)
    {
        if (!Enum.IsDefined(mode) || IsJumping || StationControlled || Ship.Hull <= 0) return ShipReject("Flight mode cannot change during station control, jump or while disabled.");
        if (ControlMode == mode) return true;
        ControlMode = mode; ManualInput = default;
        Mode = mode == FlightControlMode.Manual ? "Manual" : Velocity.LengthSquared() > .0004f || AngularVelocity.LengthSquared()>.0001f ? "Coasting" : "Stopped";
        Status = mode == FlightControlMode.Manual ? "Manual flight engaged. Use your flight profile for steering, thrust and braking." : "Tactical control. Select an object and issue an order. Momentum retained.";
        return true;
    }
    public bool SetManualInput(FlightInput input)
    {
        if (!Finite(input.Thrust) || !Finite(input.Rotation)) return ShipReject("Invalid flight input.");
        if (ControlMode != FlightControlMode.Manual || StationControlled || State.Docked || IsJumping || Ship.Hull <= 0) { ManualInput = default; return false; }
        ManualInput = input with { Thrust = Limit(input.Thrust, 1), Rotation = Limit(input.Rotation, 1) };
        return true;
    }
    public void SetFlightAssist(bool enabled) => FlightAssist = enabled;
    private void UseTacticalControl() { ControlMode = FlightControlMode.Tactical; ManualInput = default; }
    private void ResetMotion() { Velocity = Vector3.Zero; AngularVelocity = Vector3.Zero; AppliedAcceleration=Vector3.Zero;ManualInput = default; ThrustFraction=0; }
    private static Vector3 Limit(Vector3 vector, float length) => vector.LengthSquared() > length * length ? Vector3.Normalize(vector) * length : vector;
    private static Vector3 Towards(Vector3 value, Vector3 target, float maximumDelta)
    { var delta = target - value; return delta.LengthSquared() <= maximumDelta * maximumDelta ? target : value + Vector3.Normalize(delta) * maximumDelta; }

    private void TickMovement(double seconds)
    {
        if (State.Docked || Ship.Hull <= 0) { ResetMotion(); return; }
        if(target!=null&&!KnownTarget(target)){target=null;Mode="Braking";Status="Navigation target unavailable. Braking.";}
        var remaining = seconds;
        // Bound integration independently of render frequency; the future host calls this same authority.
        while (remaining > 1e-9)
        {
            var dt = (float)Math.Min(remaining, 1.0 / 120); remaining -= dt;
            var before = State.Position; var previousOrientation = Orientation;
            if (ControlMode == FlightControlMode.Manual) TickManual(dt);
            else TickTactical(dt);
            if (before != State.Position || previousOrientation != Orientation)
            {
                State.OrientationX = Orientation.X; State.OrientationY = Orientation.Y; State.OrientationZ = Orientation.Z; State.OrientationW = Orientation.W;
                State.Revision++;
            }
            if (State.Docked) break;
        }
    }
    private void TickManual(float dt)
    {
        var flight = SkilledFlight;
        if (ManualInput.Brake) IntegrateAcceleration(-Velocity/dt,dt,true);
        else
        {
            var thrust = ManualInput.Thrust;
            var acceleration = new Vector3(thrust.X * flight.LateralAcceleration, thrust.Y * flight.LateralAcceleration, thrust.Z * (thrust.Z < 0 ? flight.Acceleration : flight.ReverseAcceleration));
            var boost = FlightSpeed / Math.Max(.001f, Stats.Speed);
            var requested=Vector3.Transform(acceleration,Orientation)*boost;
            if(FlightAssist&&thrust.LengthSquared()<.0001f)requested=Velocity*((MathF.Exp(-flight.CoastDrag*dt)-1)/dt);
            IntegrateAcceleration(requested,dt,Vector3.Dot(requested,Velocity)<0);
        }
        var desiredAngular = ManualInput.Rotation * flight.AngularSpeed;
        if (!FlightAssist && !ManualInput.Brake && desiredAngular.LengthSquared() < .00001f) desiredAngular = AngularVelocity;
        Rotate(ManualInput.Brake ? Vector3.Zero : desiredAngular, dt);
        Mode = "Manual";
    }
    private void TickTactical(float dt)
    {
        var flight = SkilledFlight;
        if (Mode == "Disabled") return;
        if(target==PirateController.Id&&!TargetAvailable(target)){target=null;Mode="Braking";Status="Pirate destroyed or unavailable. Braking.";}
        if (Mode == "Approach" && target != null && (target is "drone" or "pirate" || sharedTarget?.Invoke(target)!=null)) Destination = NavigationPoint(Find(target));
        if (Mode == "Stopped") { if(CurrentSpeed<.01f&&AngularVelocity.LengthSquared()<.0001f){ThrustFraction=0;AppliedAcceleration=Vector3.Zero;return;}Mode="Braking"; }
        Vector3 desired;
        if(Mode=="Approach"&&target==PirateController.Id)
        {
            var relative=Find(target).Position-State.Position;var distance=relative.Length();
            var direction=distance>.001f?relative/distance:Forward;
            // Pursuit should establish a firing position, not ram the contact or
            // stop following as soon as one moving destination is reached.
            var closing=Math.Clamp((distance-PreferredCombatRange)*.65f,-FlightSpeed*.65f,FlightSpeed);
            desired=Limit((Pirate?.Velocity??Vector3.Zero)+direction*closing,FlightSpeed);
        }
        else if (Mode == "Orbit" && target != null)
        {
            var relative = State.Position - Find(target).Position;
            var flat = new Vector3(relative.X, 0, relative.Z);
            var radial = flat.LengthSquared() > .00001f ? Vector3.Normalize(flat) : Vector3.UnitX;
            var radius = target==PirateController.Id?PreferredCombatRange:StandOff(Find(target));
            var tangent = new Vector3(-radial.Z, 0, radial.X);
            var orbitalSpeed = Math.Min(FlightSpeed, MathF.Sqrt(flight.Acceleration * radius) * .6f);
            desired = Limit(tangent * orbitalSpeed - radial * ((flat.Length() - radius) * 2) - Vector3.UnitY * relative.Y * 2+(target==PirateController.Id?Pirate?.Velocity??Vector3.Zero:Vector3.Zero), FlightSpeed);
        }
        else if (Mode is "Braking" or "Mining") desired = Vector3.Zero;
        else if (Mode == "Coasting") desired = FlightAssist ? Velocity * MathF.Exp(-flight.CoastDrag * dt) : Velocity;
        else
        {
            var delta = Destination - State.Position; var distance = delta.Length();
            if (distance <= flight.ArrivalTolerance && CurrentSpeed <= .8f && AngularVelocity.LengthSquared()<=.0025f)
            {
                State.Position = Destination; ResetMotion();
                if(Mode is "Dock" or "Depart"&&AdvanceInternalDock())return;
                if(Mode=="Depart")
                {
                    CancelStationRoute();ControlMode=FlightControlMode.Manual;Mode="Manual";Status="Hangar exit clear. Manual flight released; jump drive available.";return;
                }
                if (Mode == "Dock") { StopModules(); State.Docked = true; State.Position = Content.StationDocking==null?Find("station").Position:Destination; Status = "Docked inside the hangar. Fit modules, repair or sell cargo."; }
                else Status = "Destination reached.";
                Mode = "Stopped"; return;
            }
            var desiredSpeed = Math.Min(LocalFlightSpeedLimit, MathF.Sqrt(2 * flight.BrakingAcceleration * distance) * .8f);
            desired = distance > .00001f ? delta / distance * desiredSpeed : Vector3.Zero;
        }
        var braking = Vector3.Dot(Velocity, desired - Velocity) < 0;
        IntegrateAcceleration((desired-Velocity)/dt,dt,braking);
        if(target==PirateController.Id&&Mode is "Approach" or "Orbit"&&(Find(target).Position-State.Position).LengthSquared()>.01f)Face(Vector3.Normalize(Find(target).Position-State.Position),dt);
        else if (Velocity.LengthSquared() > .04f) Face(Vector3.Normalize(Velocity), dt); else Rotate(Vector3.Zero, dt);
        if (Mode == "Braking" && CurrentSpeed < .01f && AngularVelocity.LengthSquared()<.0001f) { ResetMotion(); Mode = "Stopped"; Status = "Engines stopped."; }
    }
    public float PreferredCombatRange=>Math.Max(25,Equipment.Slots.Select(x=>Installed(x.Id)).OfType<ModuleDefinition>().Where(x=>x.Kind==ModuleKind.Weapon&&x.Range>0).Select(x=>x.Range*.72f).DefaultIfEmpty(100).Min());
    // Both steering sources use these same ship-frame thrust limits and integration.
    private void IntegrateAcceleration(Vector3 requested,float dt,bool braking)
    {
        var flight=SkilledFlight;var oldVelocity=Velocity;Vector3 acceleration;
        if(braking)acceleration=Limit(requested,flight.BrakingAcceleration);
        else
        {
            var local=Vector3.Transform(requested,Quaternion.Inverse(Orientation));var boost=FlightSpeed/Math.Max(.001f,Stats.Speed);
            var limits=new Vector3(flight.LateralAcceleration,flight.LateralAcceleration,local.Z<0?flight.Acceleration:flight.ReverseAcceleration)*boost;
            var normalised=new Vector3(local.X/limits.X,local.Y/limits.Y,local.Z/limits.Z);normalised=Limit(normalised,1);
            acceleration=Vector3.Transform(normalised*limits,Orientation);
        }
        AppliedAcceleration=acceleration;Velocity+=acceleration*dt;
        var limit=LocalFlightSpeedLimit;
        var speedLimit=oldVelocity.Length()>limit?InHarbour||FlightAssist?Math.Max(limit,oldVelocity.Length()-flight.BrakingAcceleration*dt):oldVelocity.Length():limit;
        Velocity=Limit(Velocity,speedLimit);if(Velocity.LengthSquared()<1e-12f)Velocity=Vector3.Zero;
        ThrustFraction=Math.Clamp(acceleration.Length()/flight.Acceleration,0,1);
        State.Position+=(oldVelocity+Velocity)*(.5f*dt);
    }
    private void Face(Vector3 direction, float dt)
    {
        var up = Math.Abs(Vector3.Dot(direction, Vector3.UnitY)) < .98f ? Vector3.UnitY : Vector3.UnitZ;
        var desired = Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(Vector3.Zero, direction, up));
        var error = Quaternion.Normalize(Quaternion.Inverse(Orientation) * desired);
        if (error.W < 0) error = new(-error.X, -error.Y, -error.Z, -error.W);
        var angle = 2 * MathF.Acos(Math.Clamp(error.W, -1, 1));
        var axis = new Vector3(error.X, error.Y, error.Z);
        var speed = Math.Min(SkilledFlight.AngularSpeed, MathF.Sqrt(2 * SkilledFlight.AngularAcceleration * angle));
        Rotate(axis.LengthSquared() > .000001f ? Vector3.Normalize(axis) * speed : Vector3.Zero, dt);
    }
    private void Rotate(Vector3 desired, float dt)
    {
        AngularVelocity = Towards(AngularVelocity, desired, SkilledFlight.AngularAcceleration * dt);
        var magnitude = AngularVelocity.Length();
        if (magnitude > .00001f) Orientation = Quaternion.Normalize(Orientation * Quaternion.CreateFromAxisAngle(AngularVelocity / magnitude, magnitude * dt));
    }
}
