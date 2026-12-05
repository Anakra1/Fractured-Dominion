using System.Numerics;
using System.Text.Json;
using FracturedDominion.Core;
using Xunit;

public class InternalDockingTests
{
    private static Content Content
    {
        get
        {
            var content=FracturedDominion.Core.Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
            return content with {StationDocking=new(){RestoreExclusionRadius=100,Ports=[
                new("east",new(3500,0,0),new(3200,0,0),new(2900,0,0),300,200),
                new("west",new(-3500,0,0),new(-3200,0,0),new(-2900,0,0),300,200)]}};
        }
    }
    [Fact] public void DockingTraversesEntranceBeforeFinishingInside()
    {
        var sim=new Simulation(Content,new CharacterState());TestFlight.Undock(sim);
        Assert.True(sim.Execute(new(CommandKind.Dock,"station")));Assert.Equal("east",sim.DockingBayId);
        var entered=false;
        for(int i=0;i<2000&&!sim.State.Docked;i++)
        {
            sim.Tick(.1);if(sim.State.X<3200){entered=true;if(sim.State.X>2901)Assert.False(sim.State.Docked);}
        }
        Assert.True(entered);Assert.True(sim.State.Docked);Assert.Equal(new Vector3(2900,0,0),sim.State.Position);
    }
    [Fact] public void NearestBayAndStopCancellationAreRespected()
    {
        var sim=new Simulation(Content,new CharacterState {Docked=false,Position=new(-3500,0,0)});
        sim.Execute(new(CommandKind.Dock,"station"));Assert.Equal("west",sim.DockingBayId);
        for(int i=0;i<40;i++)sim.Tick(.1);sim.Execute(new(CommandKind.Stop));
        for(int i=0;i<300;i++)sim.Tick(.1);Assert.False(sim.State.Docked);Assert.Equal("Stopped",sim.Mode);
    }
    [Fact] public void RestoringFlightInsideBayDoesNotExpelPilotToStationSurface()
    {
        var sim=new Simulation(Content,new CharacterState {Docked=false,Position=new(3050,0,0),Credits=2178,Ore=4});
        var restored=new Simulation(Content,JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(sim.State))!);
        Assert.Equal(sim.State.Position,restored.State.Position);Assert.Equal(2178,restored.State.Credits);Assert.Equal(4,restored.State.Ore);
        restored.Execute(new(CommandKind.Dock,"station"));Assert.Equal(new Vector3(2900,0,0),restored.Destination);
    }
    [Fact] public void SavedDockedBerthAndOwnedItemsSurviveReload()
    {
        var sim=new Simulation(Content,new CharacterState {Docked=true,Position=new(-2900,0,0)});var item=sim.Ship.Hangar.First().Id;
        var restored=new Simulation(Content,JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(sim.State))!);
        Assert.Equal(new Vector3(-2900,0,0),restored.State.Position);Assert.Contains(restored.Ship.Hangar,x=>x.Id==item);
        TestFlight.Undock(restored);Assert.Equal(new Vector3(-3500,0,0),restored.State.Position);
    }
    [Fact] public void InvalidAndReversedDockingCorridorsAreRejected()
    {
        var settings=Content.StationDocking!;settings.Validate();var port=settings.Ports[0];
        Assert.Throws<InvalidDataException>(()=>(settings with {Ports=[]}).Validate());
        Assert.Throws<InvalidDataException>(()=>(settings with {Ports=[port,port]}).Validate());
        Assert.Throws<InvalidDataException>(()=>(port with {Berth=new(float.NaN,0,0)}).Validate());
        Assert.Throws<InvalidDataException>(()=>(port with {Berth=new(4000,0,0)}).Validate());
        Assert.Throws<InvalidDataException>(()=>(port with {ClearHeight=-1}).Validate());
    }
    [Fact] public void ExpansionRelocatesOlderCentralPilotOnceWithoutLosingProperty()
    {
        var content=Content with {StationDocking=Content.StationDocking! with {RestoreExclusionRadius=2700}};
        var sim=new Simulation(content,new CharacterState {Docked=false,Position=new(2300,0,0),Credits=4321,Ore=3});
        Assert.Equal(new Vector3(3500,0,0),sim.State.Position);Assert.Equal(3,sim.State.StationLayoutVersion);
        var owned=sim.Ship.Hangar.Select(x=>x.Id).ToArray();sim.State.Position=new(2500,500,700);
        var restored=new Simulation(content,JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(sim.State))!);
        Assert.Equal(sim.State.Position,restored.State.Position);Assert.Equal(4321,restored.State.Credits);Assert.Equal(3,restored.State.Ore);Assert.Equal(owned,restored.Ship.Hangar.Select(x=>x.Id));
    }
}
