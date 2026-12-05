using System.Numerics;
using FracturedDominion.Core;
using Xunit;

public class StationScaleTests
{
    private static Content Content=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    [Fact] public void EnlargedStationRestoresEmbeddedPilotOutsideWithoutLosingOwnership()
    {
        var state=new CharacterState {Docked=false,Position=new Vector3(186,0,0),Ore=7,Credits=2000};
        var sim=new Simulation(Content with {StationDocking=null},state);var id=sim.State.Id;var item=sim.Ship.Hangar.First().Id;
        Assert.InRange(Vector3.Distance(sim.State.Position,sim.Find("station").Position),sim.Find("station").Radius+5,sim.Find("station").Radius+7);
        Assert.Equal(7,state.Ore);Assert.Equal(2000,state.Credits);Assert.False(state.Docked);Assert.True(state.Revision>0);
        var restored=new Simulation(Content,state);Assert.Equal(id,restored.State.Id);Assert.Equal(item,restored.Ship.Hangar.First().Id);
    }
    [Fact] public void LargeStationLocksFromItsBoundaryWhileDroneRangeRemainsCentreBased()
    {
        var sim=new Simulation(Content,new CharacterState());TestFlight.Undock(sim);
        Assert.True(sim.Execute(new(CommandKind.LockTarget,"station")));sim.Execute(new(CommandKind.UnlockTarget));
        Assert.True(sim.Execute(new(CommandKind.LockTarget,"drone")));sim.Execute(new(CommandKind.UnlockTarget));
        sim.State.Position=sim.Find("station").Position+Vector3.UnitX*(sim.Find("station").Radius+Content.Targeting.Range+1);
        Assert.False(sim.Execute(new(CommandKind.LockTarget,"station")));
        sim.State.Position=sim.Find("drone").Position+Vector3.UnitX*(Content.Targeting.Range+1);
        Assert.False(sim.Execute(new(CommandKind.LockTarget,"drone")));
    }
}
