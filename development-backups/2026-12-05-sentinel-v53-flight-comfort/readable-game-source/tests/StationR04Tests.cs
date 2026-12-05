using System.Numerics;
using FracturedDominion.Core;
using Xunit;

public class StationR04Tests
{
    private static Content Data=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    [Fact] public void HugeStationArrivalUsesBayLaneAndCompletesInternalDockAtNormalShipSpeed()
    {
        var c=Data;Assert.Equal(4,c.StationDocking!.LayoutVersion);Assert.Equal(2,c.StationDocking.Ports.Length);
        Assert.Equal(75000,c.StationDocking.Ports[0].ClearWidth);
        var s=new Simulation(c,new CharacterState());Assert.True(TestFlight.Undock(s));
        Assert.InRange(s.State.Position.Length(),220000,240000);
        Assert.True(s.Execute(new(CommandKind.Jump,"belt")));for(int i=0;i<120;i++)s.Tick(.1);
        Assert.True(s.Execute(new(CommandKind.Jump,"station")));for(int i=0;i<120;i++)s.Tick(.1);
        Assert.Contains(c.StationDocking.Ports,p=>Math.Abs(Vector3.Distance(p.Approach.Position,s.State.Position)-600)<.1f);
        Assert.True(s.Execute(new(CommandKind.Dock,"station")));
        for(int i=0;i<1000&&!s.State.Docked;i++)s.Tick(.1);
        Assert.True(s.State.Docked);Assert.Contains(c.StationDocking.Ports,p=>p.Berth.Position==s.State.Position);
        Assert.Equal(1000,s.State.Credits);
    }
    [Fact] public void OldLayoutPilotIsMovedOnceAndRetainsProperty()
    {
        var s=new Simulation(Data,new CharacterState {Docked=false,StationLayoutVersion=3,Position=new(5000,10,20),Credits=8123,Ore=6});
        Assert.Equal(4,s.State.StationLayoutVersion);Assert.InRange(s.State.Position.Length(),220000,240000);
        var ids=s.Ship.Hangar.Select(x=>x.Id).ToArray();s.State.Position+=new Vector3(20,30,40);
        var restored=new Simulation(Data,s.State);Assert.Equal(s.State.Position,restored.State.Position);
        Assert.Equal(8123,restored.State.Credits);Assert.Equal(6,restored.State.Ore);Assert.Equal(ids,restored.Ship.Hangar.Select(x=>x.Id));
    }
    [Fact] public void OtherSystemLocationsAndPirateSpawnStayClearOfEnlargedStation()
    {
        var c=Data;var station=c.Locations.Single(x=>x.Id=="station");
        foreach(var location in c.Locations.Where(x=>x.Id is "planet" or "star" or "belt" or "pirate"))
            Assert.True(Vector3.Distance(location.Position,station.Position)>station.Radius+location.Radius+1000,location.Id);
        var pirate=new Simulation(c,new CharacterState());var home=pirate.Pirate!.Position;
        pirate.Tick(.1);Assert.InRange(Vector3.Distance(home,pirate.Pirate.Position),0,1);
    }
}
