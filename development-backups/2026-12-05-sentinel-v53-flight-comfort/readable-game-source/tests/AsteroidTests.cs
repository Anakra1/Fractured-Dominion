using System.Numerics;
using System.Text.Json;
using FracturedDominion.Core;
using Xunit;

public class AsteroidTests
{
    private static Content Content=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static void Advance(Simulation sim,double seconds){while(seconds>1e-7){var step=Math.Min(.1,seconds);sim.Tick(step);seconds-=step;}}
    [Fact] public void BeltHasStableUniqueThreeDimensionalOreNodesAndSafeInteriorArrival()
    {
        var a=new Simulation(Content,new CharacterState());var b=new Simulation(Content,new CharacterState());Assert.Equal(a.Asteroids,b.Asteroids);Assert.Equal(240,a.Asteroids.Count);Assert.Equal(240,a.Asteroids.Select(x=>x.Id).Distinct().Count());
        Assert.Equal(3,a.Asteroids.Select(x=>x.OreId).Distinct().Count());Assert.True(a.Asteroids.Max(x=>x.Position.Y)-a.Asteroids.Min(x=>x.Position.Y)>200);
        TestFlight.Undock(a);a.Execute(new(CommandKind.Jump,"belt"));Advance(a,7);
        Assert.InRange(Vector3.Distance(a.State.Position,a.Find("belt").Position),0,30);Assert.All(a.Asteroids,rock=>Assert.True(Vector3.Distance(a.State.Position,rock.Position)>rock.Radius+6));
    }
    [Fact] public void EachSelectedOreMinesItsOwnCargoAndDepletesItsOwnRock()
    {
        foreach(var type in AsteroidField.Ores)
        {
            var sim=new Simulation(Content,new CharacterState());TestFlight.Undock(sim);var node=sim.Asteroids.First(x=>x.OreId==type.Id);sim.State.Position=node.Position+Vector3.UnitX*(node.Radius+12);
            Assert.True(sim.Execute(new(CommandKind.Mine,node.Id)));Advance(sim,2);Assert.True(sim.CargoAmount(type.Id)>0);Assert.Equal(sim.CargoUsed,sim.CargoAmount(type.Id));Assert.True(sim.Remaining(node)<node.Reserve);Assert.Equal(node.Id,sim.MiningTargetId);
        }
    }
    [Fact] public void MixedCargoUsesOneCapacityAndSurvivesReloadAndSale()
    {
        var sim=new Simulation(Content,new CharacterState());sim.State.Ore=10;sim.State.CargoOres["copper"]=10;sim.State.CargoOres["tin"]=10;
        Assert.Equal(30,sim.CargoUsed);Assert.False(sim.TradeAtStation("copper",1,true));
        var restored=new Simulation(Content,JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(sim.State))!);Assert.Equal(30,restored.CargoUsed);
        Assert.True(restored.Execute(new(CommandKind.Sell)));Assert.Equal(1780,restored.State.Credits);Assert.Equal(0,restored.CargoUsed);
    }
    [Fact] public void ExhaustionRangeAndInvalidInventoryCannotCreateOre()
    {
        var sim=new Simulation(Content,new CharacterState());TestFlight.Undock(sim);var node=sim.Asteroids[1];Assert.False(sim.Execute(new(CommandKind.Mine,node.Id)));
        sim.State.Position=node.Position;sim.State.AsteroidRemaining[node.Id]=0;Assert.False(sim.Execute(new(CommandKind.Mine,node.Id)));Assert.Equal(0,sim.CargoUsed);
        Assert.Throws<InvalidDataException>(()=>new Simulation(Content,new CharacterState {CargoOres=new(){["unknown"]=1}}));
        Assert.Throws<InvalidDataException>(()=>new Simulation(Content,new CharacterState {CargoOres=new(){["tin"]=31}}));
    }
}
