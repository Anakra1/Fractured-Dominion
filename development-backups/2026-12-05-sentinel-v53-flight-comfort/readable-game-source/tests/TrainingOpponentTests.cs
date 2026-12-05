using System.Numerics;
using FracturedDominion.Core;
using Xunit;

public class TrainingOpponentTests
{
    private static Content Content => Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static Simulation Flying() { var sim=new Simulation(Content,new CharacterState());TestFlight.Undock(sim);return sim; }
    private static void Advance(Simulation sim,double time) { while(time>1e-8){var dt=Math.Min(.05,time);sim.Tick(dt);time-=dt;} }
    private static void Attack(Simulation sim)
    {
        Assert.True(sim.Execute(new(CommandKind.LockTarget,"drone")));Advance(sim,1.2);
        Assert.True(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone")));Advance(sim,1);
        Assert.True(sim.Execute(new(CommandKind.ToggleModule,"high2")));
    }
    [Fact] public void PatrolMovesInThreeDimensionsWithoutMutatingContentOrFiringFirst()
    {
        var sim=Flying();var home=Content.Locations.First(x=>x.Id=="drone").Position;Advance(sim,4);
        Assert.NotEqual(home,sim.Find("drone").Position);Assert.NotEqual(0,sim.Find("drone").Y);
        Assert.Equal(home,sim.Content.Locations.First(x=>x.Id=="drone").Position);Assert.Equal(0,sim.TrainingWeaponPulse);Assert.Equal(200,sim.Ship.Shield);
        Advance(sim,100);Assert.InRange(Vector3.Distance(home,sim.TrainingTargetPosition),0,40);
    }
    [Fact] public void AttackingProvokesRangeLimitedDamageAndShotEvents()
    {
        var sim=Flying();Attack(sim);Advance(sim,4);Assert.True(sim.TrainingWeaponPulse>=2);Assert.True(sim.Ship.Shield<200);
        Assert.Equal(sim.State.Position,sim.TrainingShotEnd);Assert.True(sim.TrainingShotStart.Length()>0);
        sim.State.Position=new Vector3(10000,0,0);var pulses=sim.TrainingWeaponPulse;Advance(sim,10);Assert.Equal(pulses,sim.TrainingWeaponPulse);
    }
    [Fact] public void JumpAndDockSuspendReturnFire()
    {
        var sim=Flying();Attack(sim);Assert.True(sim.Execute(new(CommandKind.Jump,"belt")));var count=sim.TrainingWeaponPulse;Advance(sim,6);Assert.Equal(count,sim.TrainingWeaponPulse);
        sim=Flying();Attack(sim);sim.State.Docked=true;Advance(sim,5);Assert.Equal(0,sim.TrainingWeaponPulse);
    }
    [Fact] public void ResetClearsAggressionLockAndRestoresPatrol()
    {
        var sim=Flying();Attack(sim);Advance(sim,3);Assert.True(sim.Execute(new(CommandKind.ResetTrainingTarget)));
        Assert.Equal(350,sim.TrainingTargetHealth);Assert.Null(sim.LockedTargetId);var count=sim.TrainingWeaponPulse;Advance(sim,8);Assert.Equal(count,sim.TrainingWeaponPulse);
    }
    [Fact] public void TrainingStopsAtOneHullAndCanRestartWithoutStrandingPilot()
    {
        var sim=Flying();Attack(sim);sim.ApplyDamage(630,true);Advance(sim,4);
        Assert.Equal(1,sim.Ship.Hull);var count=sim.TrainingWeaponPulse;Advance(sim,10);Assert.Equal(count,sim.TrainingWeaponPulse);
        Assert.Null(sim.LockedTargetId);Assert.True(sim.Execute(new(CommandKind.Jump,"belt")));
    }
    [Fact] public void DisabledTargetCannotReturnFireAndReloadStartsPeaceful()
    {
        var sim=Flying();Attack(sim);var restored=new Simulation(Content,sim.State);Advance(restored,5);Assert.Equal(0,restored.TrainingWeaponPulse);
        Assert.True(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"drone")));Advance(sim,15);Assert.Equal(0,sim.TrainingTargetHealth);
        var count=sim.TrainingWeaponPulse;Advance(sim,8);Assert.Equal(count,sim.TrainingWeaponPulse);
    }
}
