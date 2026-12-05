using System.Numerics;
using System.Text.Json;
using FracturedDominion.Core;
using Xunit;

public class TargetingTests
{
    private static Content Content=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static Simulation Flying(){var sim=new Simulation(Content,new CharacterState());TestFlight.Undock(sim);return sim;}
    private static void Advance(Simulation sim,double seconds,double step=.1){while(seconds>1e-8){var dt=Math.Min(step,seconds);sim.Tick(dt);seconds-=dt;}}
    private static void Lock(Simulation sim,string id="drone"){Assert.True(sim.Execute(new(CommandKind.LockTarget,id)));Advance(sim,Content.Targeting.LockSeconds);Assert.Equal(id,sim.LockedTargetId);}
    [Fact] public void AcquiresOverTimeAndFiringRequiresCompletedLock()
    {
        var sim=Flying();sim.Execute(new(CommandKind.LockTarget,"drone"));Advance(sim,Content.Targeting.LockSeconds*.5);
        Assert.Null(sim.LockedTargetId);Assert.Equal("drone",sim.LockingTargetId);Assert.InRange(sim.LockProgress,.499,.501);
        Assert.False(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone")));Advance(sim,Content.Targeting.LockSeconds*.5);
        Assert.Equal("drone",sim.LockedTargetId);Assert.Null(sim.LockingTargetId);Assert.Equal(1,sim.LockProgress);
        Assert.True(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone")));Advance(sim,1);Assert.Equal(324,sim.TrainingTargetHealth);
    }
    [Fact] public void SelectedTargetAloneDoesNotAuthoriseAWeapon()
    {
        var sim=Flying();var cap=sim.Ship.Capacitor;Assert.False(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone")));
        Assert.False(sim.IsModuleActive("high2"));Assert.Equal(cap,sim.Ship.Capacitor);Assert.Contains("lock",sim.Status,StringComparison.OrdinalIgnoreCase);
    }
    [Fact] public void InvalidTargetsDockingAndSensorRangeAreValidated()
    {
        var docked=new Simulation(Content,new CharacterState());Assert.False(docked.Execute(new(CommandKind.LockTarget,"drone")));
        var sim=Flying();Assert.False(sim.Execute(new(CommandKind.LockTarget,"unknown")));Assert.False(sim.Execute(new(CommandKind.LockTarget,"ship")));
        sim.State.Position=sim.Find("drone").Position+Vector3.UnitX*(Content.Targeting.Range+1);Assert.False(sim.Execute(new(CommandKind.LockTarget,"drone")));Assert.Null(sim.LockingTargetId);
    }
    [Fact] public void UnlockCancelsAcquisitionAndStopsActiveWeapons()
    {
        var sim=Flying();sim.Execute(new(CommandKind.LockTarget,"drone"));Advance(sim,.3);sim.Execute(new(CommandKind.UnlockTarget));Advance(sim,2);Assert.Null(sim.LockedTargetId);Assert.Null(sim.LockingTargetId);
        Lock(sim);sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone"));Advance(sim,.8);sim.Execute(new(CommandKind.UnlockTarget));Advance(sim,2);
        Assert.False(sim.IsModuleActive("high2"));Assert.Equal(350,sim.TrainingTargetHealth);
    }
    [Fact] public void InvalidReplacementPreservesLockAndValidReplacementStopsOldWeapons()
    {
        var sim=Flying();Lock(sim);sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone"));Assert.False(sim.Execute(new(CommandKind.LockTarget,"invalid")));Assert.Equal("drone",sim.LockedTargetId);
        Assert.True(sim.Execute(new(CommandKind.LockTarget,"station")));Assert.Null(sim.LockedTargetId);Assert.Equal("station",sim.LockingTargetId);Assert.False(sim.IsModuleActive("high2"));
        Advance(sim,2);Assert.Equal("station",sim.LockedTargetId);Assert.False(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone")));Assert.False(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"station")));
    }
    [Fact] public void SensorLossStopsWeaponBeforeItsNextCycle()
    {
        var sim=Flying();Lock(sim);sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone"));Advance(sim,.9);
        sim.State.Position=sim.Find("drone").Position+Vector3.UnitX*(Content.Targeting.Range+1);Advance(sim,.2);
        Assert.Null(sim.LockedTargetId);Assert.False(sim.IsModuleActive("high2"));Assert.Equal(350,sim.TrainingTargetHealth);Assert.Equal(0,sim.WeaponPulse);
    }
    [Fact] public void DisabledTargetReleasesLockAndResetDoesNotAutomaticallyRelock()
    {
        var sim=Flying();Lock(sim);sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone"));Advance(sim,15);
        Assert.Equal(0,sim.TrainingTargetHealth);Assert.Null(sim.LockedTargetId);Assert.False(sim.IsModuleActive("high2"));Assert.False(sim.Execute(new(CommandKind.LockTarget,"drone")));
        Assert.True(sim.Execute(new(CommandKind.ResetTrainingTarget)));Assert.Equal(350,sim.TrainingTargetHealth);Assert.Null(sim.LockedTargetId);Lock(sim);
    }
    [Fact] public void DockingAndJumpingClearSensorLocks()
    {
        var sim=Flying();Lock(sim);sim.Execute(new(CommandKind.Dock,"station"));Advance(sim,90);Assert.True(sim.State.Docked);Assert.Null(sim.LockedTargetId);
        TestFlight.Undock(sim);Lock(sim);Assert.True(sim.Execute(new(CommandKind.Jump,"belt")));Assert.Null(sim.LockedTargetId);Assert.False(sim.Execute(new(CommandKind.LockTarget,"drone")));
    }
    [Fact] public void ReloadDoesNotRestoreTargetLocksOrActiveWeapons()
    {
        var sim=Flying();Lock(sim);sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone"));
        var restored=new Simulation(Content,JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(sim.State))!);
        Assert.Null(restored.LockedTargetId);Assert.Null(restored.LockingTargetId);Assert.False(restored.IsModuleActive("high2"));Assert.Equal(sim.State.Position,restored.State.Position);
    }
    [Fact] public void DifferentTickSizesAcquireTheSameTarget()
    {
        var a=Flying();var b=Flying();a.Execute(new(CommandKind.LockTarget,"drone"));b.Execute(new(CommandKind.LockTarget,"drone"));
        Advance(a,Content.Targeting.LockSeconds,.1);Advance(b,Content.Targeting.LockSeconds,1.0/120);Assert.Equal("drone",a.LockedTargetId);Assert.Equal(a.LockedTargetId,b.LockedTargetId);
    }
}
