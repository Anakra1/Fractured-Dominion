using System.Numerics;
using FracturedDominion.Core;
using Xunit;

public class CombatFeedbackTests
{
    private static Simulation New()=>new(Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json"))),new CharacterState());
    [Fact] public void DamageReportUsesActualLayersAndRetainsSource()
    {
        var sim=New();var source=new Vector3(12,3,-9);sim.ApplyDamage(450,source:source);
        Assert.Equal(1,sim.DamagePulse);Assert.Equal(source,sim.LastDamage.Source);
        Assert.Equal(200,sim.LastDamage.Shield);Assert.Equal(220,sim.LastDamage.Armour);Assert.Equal(30,sim.LastDamage.Hull);Assert.Equal(450,sim.LastDamage.Total);
    }
    [Fact] public void NonLethalReportDoesNotClaimUnappliedDamageOrRepeatZeroHits()
    {
        var sim=New();sim.ApplyDamage(10000,true);Assert.Equal(639,sim.LastDamage.Total);Assert.Equal(219,sim.LastDamage.Hull);
        sim.ApplyDamage(10000,true);sim.ApplyDamage(0);Assert.Equal(1,sim.DamagePulse);Assert.Null(sim.LastDamage.Source);
    }
    [Fact] public void InvalidSourceIsRejectedBeforeChangingCondition()
    {
        var sim=New();Assert.Throws<ArgumentOutOfRangeException>(()=>sim.ApplyDamage(20,source:new Vector3(float.NaN,0,0)));
        Assert.Equal(200,sim.Ship.Shield);Assert.Equal(0,sim.DamagePulse);
    }
    [Fact] public void ReloadDoesNotReplayOldDamageEvents()
    {
        var sim=New();sim.ApplyDamage(30);var restored=new Simulation(sim.Content,sim.State);
        Assert.Equal(0,restored.DamagePulse);Assert.Equal(0,restored.LastDamage.Total);Assert.Equal(170,restored.Ship.Shield);
    }
}
