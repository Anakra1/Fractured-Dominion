using System.Numerics;
using System.Text.Json;
using FracturedDominion.Core;
using Xunit;

public class FlightTests
{
    private static Content Content => Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static Simulation Flying(){var sim=new Simulation(Content,new CharacterState());TestFlight.Undock(sim);
        // Handling tests run in clear space, with a canonical starting attitude.
        sim.State.Position=new Vector3(0,10000,0);sim.State.OrientationX=sim.State.OrientationY=sim.State.OrientationZ=0;sim.State.OrientationW=1;
        sim=new Simulation(Content,sim.State);sim.SetControlMode(FlightControlMode.Manual);return sim;}
    private static void Advance(Simulation sim,double duration,double step=.02){while(duration>1e-8){var dt=Math.Min(step,duration);sim.Tick(dt);duration-=dt;}}
    [Fact] public void ForwardThrustAcceleratesAndBrakesOverDistance()
    {
        var sim=Flying();var start=sim.State.Position;sim.SetManualInput(new(new(0,0,-1),Vector3.Zero));Advance(sim,1);
        Assert.InRange(sim.CurrentSpeed,13.9,14.1);Assert.InRange(start.Z-sim.State.Z,6.9,7.1);
        sim.SetManualInput(new(Vector3.Zero,Vector3.Zero,true));var before=sim.State.Position;Advance(sim,.1);
        Assert.InRange(sim.CurrentSpeed,11.7,11.9);Assert.True(Vector3.Distance(before,sim.State.Position)>1);
        Advance(sim,1);Assert.Equal(Vector3.Zero,sim.Velocity);
    }
    [Fact] public void LinearStoppingReadoutMatchesActualBrakeTravel()
    {
        var sim=Flying();sim.SetFlightAssist(false);sim.SetManualInput(new(new(0,0,-1),Vector3.Zero));Advance(sim,4);
        var expected=sim.LinearStoppingDistance;var start=sim.State.Position;
        sim.SetManualInput(new(Vector3.Zero,Vector3.Zero,true));Advance(sim,4);
        Assert.Equal(0,sim.CurrentSpeed);Assert.InRange(Math.Abs(Vector3.Distance(start,sim.State.Position)-expected),0,.02f);
        Assert.Equal(0,sim.LinearStoppingDistance);
    }
    [Fact] public void AssistOffRetainsInertiaAndSwitchingModesRetainsMomentum()
    {
        var sim=Flying();sim.SetFlightAssist(false);sim.SetManualInput(new(new(1,0,0),Vector3.Zero));Advance(sim,1);
        sim.SetManualInput(default);var velocity=sim.Velocity;Advance(sim,1);Assert.Equal(velocity,sim.Velocity);
        var position=sim.State.Position;sim.SetControlMode(FlightControlMode.Tactical);Assert.Equal(velocity,sim.Velocity);Assert.Equal(position,sim.State.Position);
        Advance(sim,1);Assert.Equal(velocity,sim.Velocity);sim.Execute(new(CommandKind.Stop));Advance(sim,2);Assert.Equal("Stopped",sim.Mode);Assert.Equal(0,sim.CurrentSpeed);
    }
    [Fact] public void SixAxisThrustUsesRotatedShipFrameAndSpeedIsBounded()
    {
        var sim=Flying();sim.SetManualInput(new(Vector3.Zero,new(0,1,0)));Advance(sim,1);Assert.True(Vector3.Dot(sim.Forward,-Vector3.UnitZ)<.9f);
        sim.SetManualInput(new(new(0,0,-1),Vector3.Zero));Advance(sim,8);Assert.InRange(sim.CurrentSpeed,37.9,38.001);Assert.True(Math.Abs(sim.Velocity.X)>10);
        sim.SetManualInput(new(new(0,1,0),Vector3.Zero));Advance(sim,.5);Assert.True(sim.Velocity.Y>0);
        Assert.InRange(sim.Orientation.LengthSquared(),.99999,1.00001);
    }
    [Fact] public void RejectsNonfiniteInputAndCannotSteerWhileDockedOrJumping()
    {
        var sim=Flying();Assert.False(sim.SetManualInput(new(new(float.NaN,0,0),Vector3.Zero)));Assert.Equal(default,sim.ManualInput);
        Assert.True(sim.Execute(new(CommandKind.Jump,"belt")));Assert.False(sim.SetControlMode(FlightControlMode.Manual));Assert.False(sim.SetManualInput(new(Vector3.One,Vector3.One)));
        var docked=new Simulation(Content,new CharacterState());docked.SetControlMode(FlightControlMode.Manual);Assert.False(docked.SetManualInput(new(Vector3.One,Vector3.Zero)));
    }
    [Fact] public void TacticalMoveAcceleratesAndArrivesWithoutOvershoot()
    {
        var sim=Flying();var end=sim.State.Position+new Vector3(0,10,-80);sim.Execute(new(CommandKind.Move,Destination:end));Advance(sim,.5);
        Assert.True(sim.CurrentSpeed<sim.FlightSpeed);Advance(sim,12);Assert.Equal("Stopped",sim.Mode);Assert.Equal(end,sim.State.Position);Assert.Equal(Vector3.Zero,sim.Velocity);
    }
    [Fact] public void IntegrationRemainsEquivalentAcrossTickPartitions()
    {
        var a=Flying();var b=Flying();var input=new FlightInput(new(.3f,.2f,-1),new(.1f,.25f,.1f));a.SetManualInput(input);b.SetManualInput(input);
        Advance(a,3,.1);Advance(b,3,1.0/120);Assert.InRange(Vector3.Distance(a.State.Position,b.State.Position),0,.005);Assert.InRange(Vector3.Distance(a.Velocity,b.Velocity),0,.005);
    }
    [Fact] public void OrientationSavesAndOlderSavesUseIdentityWithoutResumingThrust()
    {
        var sim=Flying();sim.SetManualInput(new(new(0,0,-1),new(.2f,.5f,.3f)));Advance(sim,1);
        var restored=new Simulation(Content,JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(sim.State))!);
        Assert.InRange(Math.Abs(Quaternion.Dot(sim.Orientation,restored.Orientation)),.99999,1.00001);Assert.Equal(sim.State.Position,restored.State.Position);Assert.Equal(Vector3.Zero,restored.Velocity);
        Assert.Equal(Quaternion.Identity,new Simulation(Content,new CharacterState()).Orientation);
        Assert.Throws<InvalidDataException>(()=>new Simulation(Content,new CharacterState {OrientationW=float.NaN}));
    }
    [Fact] public void FittedPropulsionAndCapacitorControlBoost()
    {
        var sim=Flying();sim.Execute(new(CommandKind.ToggleModule,"propulsion"));sim.SetManualInput(new(new(0,0,-1),Vector3.Zero));Advance(sim,6);Assert.True(sim.CurrentSpeed>sim.Stats.Speed);
        sim.Ship.Capacitor=0;Advance(sim,3);Assert.False(sim.IsModuleActive("propulsion"));Assert.True(sim.CurrentSpeed<=sim.FlightSpeed+.01f);
    }
    [Fact] public void ModuleCycleReadoutTracksActualCycleAndClearsWhenDeactivated()
    {
        var sim=Flying();sim.State.Position=sim.Find("drone").Position+Vector3.UnitX*100;sim.Execute(new(CommandKind.LockTarget,"drone"));Advance(sim,Content.Targeting.LockSeconds);Assert.True(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone")));var cycle=sim.Installed("high2")!.CycleSeconds;
        Advance(sim,cycle*.5);Assert.InRange(sim.ModuleCycleProgress("high2"),.499,.501);Advance(sim,cycle*.5);Assert.InRange(sim.ModuleCycleProgress("high2"),0,.001);
        sim.Execute(new(CommandKind.ToggleModule,"high2"));Assert.Equal(0,sim.ModuleCycleProgress("high2"));
    }
    [Fact] public void LosingBoostDoesNotInstantlyDiscardMomentum()
    {
        var sim=Flying();sim.Execute(new(CommandKind.ToggleModule,"propulsion"));sim.SetManualInput(new(new(0,0,-1),Vector3.Zero));Advance(sim,5);
        var speed=sim.CurrentSpeed;Assert.True(speed>50);sim.Execute(new(CommandKind.ToggleModule,"propulsion"));sim.SetManualInput(default);Advance(sim,.1);
        Assert.True(sim.CurrentSpeed>sim.FlightSpeed);Assert.InRange(speed-sim.CurrentSpeed,0,3);Advance(sim,3);Assert.True(sim.CurrentSpeed<=sim.FlightSpeed+.01f);
    }
    [Fact] public void ManualAndTacticalSteeringUseTheSameInitialLateralThrustLimit()
    {
        var manual=Flying();var tactical=Flying();manual.SetManualInput(new(Vector3.UnitX,Vector3.Zero));
        tactical.Execute(new(CommandKind.Move,Destination:tactical.State.Position+Vector3.UnitX*100));manual.Tick(1.0/120);tactical.Tick(1.0/120);
        Assert.InRange(Vector3.Distance(manual.Velocity,tactical.Velocity),0,.00001);Assert.InRange(tactical.Velocity.X,.0749,.0751);
    }
    [Fact] public void RotationContinuesAndDeceleratesWhenSwitchingToTacticalControl()
    {
        var sim=Flying();sim.SetManualInput(new(Vector3.Zero,Vector3.UnitZ));Advance(sim,.5);var angular=sim.AngularVelocity.Length();var orientation=sim.Orientation;
        sim.SetControlMode(FlightControlMode.Tactical);Assert.Equal(angular,sim.AngularVelocity.Length());Advance(sim,.1);
        Assert.NotEqual(orientation,sim.Orientation);Assert.InRange(sim.AngularVelocity.Length(),.1,angular-.01);
        sim.Execute(new(CommandKind.Stop));Advance(sim,1);Assert.Equal("Stopped",sim.Mode);Assert.Equal(Vector3.Zero,sim.AngularVelocity);
    }
}
