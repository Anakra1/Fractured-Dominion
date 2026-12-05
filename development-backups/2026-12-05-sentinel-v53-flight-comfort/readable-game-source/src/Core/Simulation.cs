using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FracturedDominion.Core;

public record Location(string Id, string Name, string Kind, float X, float Y, float Z, float Radius)
{
    public Vector3 Position => new(X, Y, Z);
}
public record JumpDriveSettings(float ChargeSeconds, float TransitSeconds, float ArrivalSeconds, float CooldownSeconds, float MinDistance, float MaxDistance, float LocalNavigationRange);
public record Content(int SchemaVersion, Location[] Locations, float Speed, int CargoCapacity, int OrePrice, float MiningRange, JumpDriveSettings JumpDrive, EquipmentCatalog Equipment)
{
    public FlightSettings Flight { get; init; } = new();
    public TargetingSettings Targeting {get;init;}=new();
    public TrainingOpponentSettings TrainingOpponent { get; init; } = new();
    public PirateSettings Pirate {get;init;}=new();
    public MarketOffer[] Market { get; init; } = [];
    public StationDockingSettings? StationDocking {get;init;}
    public static Content Load(string json)
    {
        var options = new JsonSerializerOptions(); options.Converters.Add(new JsonStringEnumConverter());
        var content = JsonSerializer.Deserialize<Content>(json, options) ?? throw new InvalidDataException("Missing content");
        if (content.SchemaVersion != 3 || content.Speed <= 0 || content.CargoCapacity <= 0 || content.OrePrice <= 0 || content.Locations.Select(x => x.Id).Distinct().Count() != content.Locations.Length)
            throw new InvalidDataException("Invalid content schema or balance");
        var jump = content.JumpDrive;
        if (jump == null || !new[] { jump.ChargeSeconds, jump.TransitSeconds, jump.ArrivalSeconds, jump.CooldownSeconds, jump.MinDistance, jump.MaxDistance, jump.LocalNavigationRange }.All(float.IsFinite)
            || jump.ChargeSeconds <= 0 || jump.TransitSeconds <= 0 || jump.ArrivalSeconds <= 0 || jump.CooldownSeconds < 0 || jump.LocalNavigationRange <= 0 || jump.MinDistance < jump.LocalNavigationRange || jump.MaxDistance <= jump.MinDistance)
            throw new InvalidDataException("Invalid jump-drive settings");
        foreach (var id in new[] { "station", "belt", "star", "planet", "drone" })
            if (!content.Locations.Any(x => x.Id == id)) throw new InvalidDataException($"Missing {id}");
        if (content.Equipment == null) throw new InvalidDataException("Missing ship equipment definitions.");
        content.Equipment.Validate();
        if(content.Flight==null)throw new InvalidDataException("Missing flight settings.");
        content.Flight.Validate();if(content.Targeting==null)throw new InvalidDataException("Missing targeting settings.");content.Targeting.Validate();
        if(content.TrainingOpponent==null)throw new InvalidDataException("Missing training opponent settings.");content.TrainingOpponent.Validate();
        if(content.Pirate==null)throw new InvalidDataException("Missing pirate settings.");content.Pirate.Validate();
        if(content.Pirate.Enabled&&!content.Locations.Any(x=>x.Id==PirateController.Id))throw new InvalidDataException("Missing pirate spawn location.");
        if(content.Market==null||content.Market.Any(x=>x==null)||content.Market.Select(x=>x.Id).Distinct().Count()!=content.Market.Length||content.Market.Any(x=>x.BuyPrice<=0||x.SellPrice<=0||x.SellPrice>x.BuyPrice||!Simulation.IsOre(x.Id)&&!content.Equipment.Modules.Any(m=>m.Id==x.Id)||x.Id=="ferrite"&&x.SellPrice!=content.OrePrice))throw new InvalidDataException("Invalid station market offers.");
        content.StationDocking?.Validate();return content;
    }
}
public sealed class CharacterState
{
    public int SchemaVersion { get; set; } = 1;
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Pilot";
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }
    public bool Docked { get; set; } = true;
    public int StationLayoutVersion {get;set;}
    public int Ore { get; set; }
    public Dictionary<string,int> CargoOres {get;set;}=new();
    public Dictionary<string,int> AsteroidRemaining {get;set;}=new();
    public int BeltOre { get; set; } = 500;
    public long Credits { get; set; } = 1000;
    public long Revision { get; set; }
    public float JumpCooldownRemaining { get; set; }
    public ShipState? Ship { get; set; }
    public SkillBook? Training {get;set;}
    public Dictionary<string,double> MiningYieldRemainders {get;set;}=new();
    public float OrientationX { get; set; }
    public float OrientationY { get; set; }
    public float OrientationZ { get; set; }
    public float OrientationW { get; set; } = 1;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    [JsonIgnore]
    public Vector3 Position { get => new(X, Y, Z); set { X = value.X; Y = value.Y; Z = value.Z; } }
}
public enum CommandKind { Move, Approach, Orbit, Stop, Warp, Dock, Undock, Mine, Sell, Jump, ToggleModule, RepairShip, TrainingHit, ResetTrainingTarget, LockTarget, UnlockTarget, RecoverShip }
public enum JumpPhase { Idle, Charging, Transit, Arrival }
public record Command(CommandKind Kind, string? Target = null, Vector3? Destination = null, string? ActionTarget = null);
public sealed partial class Simulation
{
    public CharacterState State { get; private set; }
    public Content Content { get; }
    public string Status { get; private set; } = "Docked at Aster Anchorage. Undock to begin.";
    public string Mode { get; private set; } = "Stopped";
    public Vector3 Destination { get; private set; }
    public JumpPhase DrivePhase { get; private set; }
    public bool IsJumping => DrivePhase != JumpPhase.Idle;
    public float JumpProgress => DrivePhase == JumpPhase.Idle ? 0 : (float)(jumpElapsed / PhaseDuration);
    public float JumpSecondsRemaining => DrivePhase == JumpPhase.Idle ? 0 : (float)Math.Max(0, PhaseDuration - jumpElapsed);
    private double jumpElapsed;
    private double PhaseDuration => DrivePhase switch { JumpPhase.Charging => Content.JumpDrive.ChargeSeconds, JumpPhase.Transit => Content.JumpDrive.TransitSeconds, JumpPhase.Arrival => Content.JumpDrive.ArrivalSeconds, _ => 0 };
    private string? target;
    public Simulation(Content content, CharacterState state,TimeProvider? trainingClock=null,bool presentationReplica=false)
    {
        Content = content; State = state;
        skillClock=trainingClock??TimeProvider.System;skillReplica=presentationReplica;Training.Validate();SettleSkills();
        if(state.MiningYieldRemainders==null||state.MiningYieldRemainders.Any(x=>!double.IsFinite(x.Value)||x.Value<0||x.Value>=1))throw new InvalidDataException("Invalid mining yield remainder.");
        Asteroids=AsteroidField.Create(content);
        if(state.CargoOres==null||state.AsteroidRemaining==null||state.CargoOres.Any(x=>x.Value<0||x.Key=="ferrite"||!IsOre(x.Key))||state.CargoOres.Values.Sum(x=>(long)x)+state.Ore>CargoCapacity||state.AsteroidRemaining.Any(x=>x.Value<0||!Asteroids.Any(a=>a.Id==x.Key&&x.Value<=a.Reserve)))throw new InvalidDataException("Invalid saved resource inventory.");
        if (state.SchemaVersion != 1 || state.StationLayoutVersion<0 || state.Ore < 0 || state.Ore > CargoCapacity || state.Credits < 0 || state.BeltOre < 0 || !Finite(state.Position) || !float.IsFinite(state.JumpCooldownRemaining) || state.JumpCooldownRemaining < 0) throw new InvalidDataException("Invalid save state");
        InitialiseShip();InitialiseFlight();ResetTrainingOpponent();
        if (state.Docked) state.Position = DockedPosition(state.Position);
        else if((Content.StationDocking==null||state.StationLayoutVersion<Content.StationDocking.LayoutVersion)&&Vector3.Distance(state.Position,Find("station").Position)<(Content.StationDocking?.RestoreExclusionRadius??Find("station").Radius+4))
        {
            var direction=state.Position-Find("station").Position;if(direction.LengthSquared()<.01f)direction=Vector3.UnitX;
            state.Position=Content.StationDocking==null?Find("station").Position+Vector3.Normalize(direction)*(Find("station").Radius+6):UndockPosition();state.Revision++;Status="Flight restored at Aster Anchorage's clear departure lane.";
        }
        else Status = "Flight restored. Engines stopped.";
        if(Content.StationDocking is {} docking&&state.StationLayoutVersion<docking.LayoutVersion){state.StationLayoutVersion=docking.LayoutVersion;state.Revision++;}
        InitialisePirate();
    }
    public Location Find(string id)
    {
        if(id==PirateController.Id&&Pirate is { } npc)return new(id,npc.Name,"Hostile pirate",npc.Position.X,npc.Position.Y,npc.Position.Z,7);
        if(id==PirateController.Id&&sharedTarget?.Invoke(id) is {} movingPirate)return movingPirate;
        var rock=Asteroids.FirstOrDefault(x=>x.Id==id);
        var location = Content.Locations.FirstOrDefault(x => x.Id == id) ?? (rock==null?null:new Location(rock.Id,AsteroidField.Ores.First(x=>x.Id==rock.OreId).Name+" / "+rock.Id,"Asteroid",rock.Position.X,rock.Position.Y,rock.Position.Z,rock.Radius)) ?? sharedTarget?.Invoke(id) ?? throw new ArgumentException("Unknown space object.");
        return id == "drone" ? location with { X = TrainingTargetPosition.X, Y = TrainingTargetPosition.Y, Z = TrainingTargetPosition.Z } : location;
    }
    static bool Finite(Vector3 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z);
    public bool Execute(Command command)
    {
        if(command.Kind==CommandKind.RecoverShip)return EmergencyRecovery();
        var location = command.Target!=null&&KnownTarget(command.Target)?Find(command.Target):null;
        bool Reject(string message) { Status = message; return false; }
        if (!Enum.IsDefined(command.Kind)) return Reject("Unknown command.");
        if(command.Kind==CommandKind.UnlockTarget){ClearTargetLock("Target unlocked. Weapons stopped.");return true;}
        if (command.Kind == CommandKind.RepairShip) return RepairShip();
        if (Ship.Hull <= 0) return Reject("Hull disabled. Station repairs are required.");
        if (IsJumping)
        {
            if (command.Kind == CommandKind.Stop && DrivePhase == JumpPhase.Charging)
            { DrivePhase = JumpPhase.Idle; Mode = "Stopped"; jumpElapsed = 0; Status = "Jump charge cancelled. Engines stopped."; return true; }
            return Reject(DrivePhase == JumpPhase.Charging ? "Jump drive charging. Stop cancels the charge." : "Jump committed. Navigation unlocks on arrival.");
        }
        if(StationControlled)
        {
            if(command.Kind!=CommandKind.Stop)return Reject($"Station control: {StationPhase}. Wait for clearance, or Stop to cancel the corridor route.");
            CancelStationRoute();ResetMotion();Mode="Stopped";Status="Station route cancelled. Engines stopped; request docking or departure clearance to resume.";return true;
        }
        if (command.Kind == CommandKind.ToggleModule) return ToggleModule(command.Target ?? "", command.ActionTarget);
        if(command.Kind==CommandKind.LockTarget)return BeginTargetLock(command.Target);
        if (command.Kind == CommandKind.Undock)
        {
            if (!State.Docked&&!InsideStationHangar) return Reject("Already in space.");
            if(Content.StationDocking!=null){BeginDeparture();return true;}
            State.Docked = false; State.Position = UndockPosition(); Mode = "Stopped"; Status = "Undocked. Select Cinder Reach and engage the jump drive [J]."; State.Revision++; return true;
        }
        if (command.Kind == CommandKind.Sell)
        {
            return SellCargo();
        }
        if (State.Docked) return Reject("Undock before issuing flight commands.");
        if (command.Kind == CommandKind.TrainingHit) { ApplyDamage(80, true); Status = "Defence test: 80 damage applied through shield, armour and hull. Test is non-lethal."; return true; }
        if (command.Kind == CommandKind.ResetTrainingTarget) { if (Vector3.Distance(State.Position, Find("drone").Position) > 700) return Reject("Return to the station's training target to reset it."); ResetTrainingOpponent(); Status = "Training opponent reset. Patrolling; return fire begins when attacked."; return true; }
        if (command.Kind == CommandKind.Stop) { StopModules(); UseTacticalControl(); Mode = CurrentSpeed>.01f||AngularVelocity.LengthSquared()>.0001f?"Braking":"Stopped"; Status = "Braking. Active modules stopped."; return true; }
        if (command.Kind == CommandKind.Move)
        {
            if (command.Destination is not Vector3 point || !Finite(point) || point.Length() > Content.JumpDrive.MaxDistance * 4) return Reject("Invalid navigation coordinate.");
            if (Vector3.Distance(State.Position, point) > Content.JumpDrive.LocalNavigationRange) return Reject("Beyond local flight range. Select a destination and use the jump drive [J].");
            UseTacticalControl();Destination = point; Mode = "Move"; Status = "Moving to coordinates."; return true;
        }
        if (location is null) return Reject("Select a navigation target.");
        if (command.Kind == CommandKind.Mine)
        {
            if(location.Id!="belt"&&!Asteroids.Any(x=>x.Id==location.Id))return Reject("Select a belt asteroid to mine.");
            if(CargoUsed>=CargoCapacity)return Reject("Cargo hold is full.");
            return BeginMining(location.Id);
        }
        var distance = Vector3.Distance(State.Position, location.Position);
        if (command.Kind is CommandKind.Jump or CommandKind.Warp)
        {
            if(InsideStationHangar)return Reject("Jump drive inhibited inside the hangar. Request departure clearance and clear the entrance first.");
            if(location.Id==PirateController.Id)return Reject("Approach a pirate locally; a moving hostile is not a jump destination.");
            if (State.JumpCooldownRemaining > 0) return Reject("Jump drive recharging. Wait for READY.");
            if (distance - location.Radius <= Content.JumpDrive.MinDistance) return Reject("Target is nearby. Use approach, orbit or dock.");
            if (distance > Content.JumpDrive.MaxDistance*SkillFactor("jump_range")) return Reject("Destination exceeds jump-drive range.");
            if (Ship.Capacitor < Equipment.Hull.JumpEnergyCost*SkillFactor("warp_energy_requirements")) return Reject("Insufficient capacitor for jump drive. Wait for recharge.");
            ClearTargetLock();StopModules(); UseTacticalControl();ResetMotion();Ship.Capacitor -= Equipment.Hull.JumpEnergyCost*SkillFactor("warp_energy_requirements"); State.Revision++;
            target = location.Id; Destination = NavigationPoint(location); DrivePhase = JumpPhase.Charging; jumpElapsed = 0;
            if(location.Id=="station"&&Content.StationDocking!=null)Destination+=Outward(NearestDock(State.Position))*600;
            Mode = "Jump charging"; Status = $"Charging jump drive: {location.Name}. Stop [S] cancels before departure."; return true;
        }
        if (command.Kind == CommandKind.Dock && location.Id != "station") return Reject("Docking requires a station target.");
        if (distance - location.Radius > Content.JumpDrive.LocalNavigationRange) return Reject("Target is too far for local navigation. Use the jump drive [J] first.");
        CancelStationRoute();UseTacticalControl();target = location.Id;
        foreach (var slot in activeModules.Where(x => Installed(x)?.Kind == ModuleKind.Mining).ToArray()) Deactivate(slot);
        Destination = NavigationPoint(location, command.Kind == CommandKind.Dock);
        Mode = command.Kind.ToString(); Status = $"{Mode}: {location.Name}";
        if(command.Kind==CommandKind.Dock&&Content.StationDocking!=null)BeginInternalDock();
        return true;
    }
    private static float StandOff(Location location) => location.Radius + Math.Clamp(location.Radius * .5f, 14, 500);
    private Vector3 NavigationPoint(Location location, bool docking = false)
    {
        if(location.Id=="station"&&Content.StationDocking is {LayoutVersion:>=4})
            return location.Position+NearestDock(State.Position).Approach.Position;
        if(location.Id=="belt")
        {
            var angle=((uint)State.Id.GetHashCode()%360)*MathF.PI/180;
            return location.Position+new Vector3(MathF.Cos(angle)*18,8,MathF.Sin(angle)*18);
        }
        var direction = State.Position - location.Position;
        if (direction.LengthSquared() < .01f) direction = Vector3.UnitX;
        return location.Position + Vector3.Normalize(direction) * (docking ? location.Radius+2 : StandOff(location));
    }
    private void AdvanceCooldown(double seconds)
    {
        if (State.JumpCooldownRemaining <= 0 || seconds <= 0) return;
        State.JumpCooldownRemaining = Math.Max(0, State.JumpCooldownRemaining - (float)seconds); State.Revision++;
    }
    private void TickJump(double seconds)
    {
        var remaining = seconds;
        while (IsJumping && remaining > 0)
        {
            var step = Math.Min(remaining, PhaseDuration - jumpElapsed);
            AdvanceCooldown(step); jumpElapsed += step; remaining -= step;
            if (jumpElapsed + 1e-7 < PhaseDuration) break;
            jumpElapsed = 0;
            switch (DrivePhase)
            {
                case JumpPhase.Charging:
                    DrivePhase = JumpPhase.Transit; Mode = "Jump transit";
                    State.JumpCooldownRemaining = Content.JumpDrive.TransitSeconds + Content.JumpDrive.ArrivalSeconds + Content.JumpDrive.CooldownSeconds;
                    State.Revision++; Status = $"Jump tunnel established: {Find(target!).Name}."; break;
                case JumpPhase.Transit:
                    State.Position = Destination; State.Revision++; DrivePhase = JumpPhase.Arrival; Mode = "Jump arrival";
                    Status = $"Exiting jump at {Find(target!).Name}."; break;
                case JumpPhase.Arrival:
                    DrivePhase = JumpPhase.Idle; Mode = "Stopped"; Status = $"Jump complete: {Find(target!).Name}. Local navigation available."; break;
            }
        }
        AdvanceCooldown(remaining);
    }
    public void Tick(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0 || seconds > 1) throw new ArgumentOutOfRangeException(nameof(seconds));
        SettleSkills();
        TickTargeting(seconds);TickShipSystems(seconds);
        if (IsJumping) { TickPirate(seconds);TickJump(seconds); return; }
        AdvanceCooldown(seconds);
        if(TickDepartureClearance(seconds))return;
        TickMovement(seconds);TickTrainingOpponent(seconds);TickPirate(seconds);TickTargeting(0);
    }
}

// Deterministic calculations shared by future authoritative services and tests.
public static class Rules
{
    public static double SkillPoints(DateTimeOffset start, DateTimeOffset now, double points, double rate, double cap)
    {
        if (rate <= 0 || points < 0 || cap < points) throw new ArgumentOutOfRangeException();
        return Math.Min(cap, points + Math.Max(0, (now - start).TotalSeconds) * rate);
    }
    public static decimal Damage(decimal raw, decimal resistance)
    {
        if (raw < 0 || resistance < 0 || resistance > 1) throw new ArgumentOutOfRangeException();
        return raw * (1 - resistance);
    }
    public static int Manufacture(int materials, int required, int runs)
    {
        if (materials < 0 || required <= 0 || runs <= 0) throw new ArgumentOutOfRangeException();
        var cost = checked(required * runs);
        if (materials < cost) throw new InvalidOperationException("Insufficient materials");
        return materials - cost;
    }
}
