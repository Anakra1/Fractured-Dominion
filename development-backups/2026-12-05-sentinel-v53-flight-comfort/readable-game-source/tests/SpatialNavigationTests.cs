using System.Numerics;
using System.Text.Json;
using FracturedDominion.Core;
using Xunit;

public class SpatialNavigationTests
{
    private static Content Data=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static void Advance(Simulation sim,double seconds){for(var t=0.0;t<seconds;t+=1.0/60)sim.Tick(1.0/60);}
    [Fact] public void ImportedMetresAndWorldReadoutsUseTheSameConversion()
    {
        Assert.InRange(WorldUnits.Metres(80*WorldUnits.UnitsPerMetre),79.999,80.001);
        Assert.Equal("80 m",WorldUnits.Distance(12));Assert.Equal("253.3 m/s",WorldUnits.Speed(38));
        Assert.Equal("5.0 km",WorldUnits.Distance(750));Assert.Equal("0 m",WorldUnits.Distance(0));
    }
    [Fact] public void DockedStationDistanceRefersToTheActualBerth()
    {
        var sim=new Simulation(Data,new CharacterState());
        Assert.Equal(0,sim.DistanceTo("station").Units);Assert.StartsWith("Berth",sim.DistanceTo("station").Reference);
        Assert.True(sim.State.Position.Length()>200000); // Centre distance is deliberately not the berth distance.
    }
    [Fact] public void AsteroidDistanceIsSurfaceBasedAndClampedInsideTheRock()
    {
        var sim=new Simulation(Data,new CharacterState());var rock=sim.Asteroids[0];
        sim.State.Position=rock.Position+Vector3.UnitX*(rock.Radius+10);
        Assert.InRange(sim.DistanceTo(rock.Id).Units,9.99f,10.01f);Assert.Equal("Surface",sim.DistanceTo(rock.Id).Reference);
        sim.State.Position=rock.Position;Assert.Equal(0,sim.DistanceTo(rock.Id).Units);
    }
    [Fact] public void DepartureRequiresClearanceTraversesTheDoorAndThenReleasesManualFlight()
    {
        var sim=new Simulation(Data,new CharacterState());var berth=sim.State.Position;var port=Data.StationDocking!.Ports[0];
        Assert.True(sim.Execute(new(CommandKind.Undock)));Assert.Equal(berth,sim.State.Position);
        Assert.Equal(StationFlightPhase.DepartureClearance,sim.StationPhase);Assert.True(sim.StationControlled);
        Assert.False(sim.SetManualInput(new(new(0,0,-1),Vector3.Zero)));Assert.False(sim.SetControlMode(FlightControlMode.Manual));
        var cap=sim.Ship.Capacitor;Assert.False(sim.Execute(new(CommandKind.Jump,"belt")));Assert.Equal(cap,sim.Ship.Capacitor);
        Advance(sim,1);Assert.Equal(berth,sim.State.Position);
        var axis=Vector3.Normalize(port.Approach.Position-port.Berth.Position);var passedDoor=false;
        for(int i=0;i<9000&&sim.StationControlled;i++)
        {
            sim.Tick(1.0/60);passedDoor|=Vector3.Dot(sim.State.Position-port.Threshold.Position,axis)>0;
            Assert.True(sim.CurrentSpeed<=Data.StationDocking.HarbourSpeed+.001f);
        }
        Assert.True(passedDoor);Assert.False(sim.StationControlled);Assert.False(sim.InsideStationHangar);
        Assert.Equal(port.Approach.Position,sim.State.Position);Assert.Equal(FlightControlMode.Manual,sim.ControlMode);
        Assert.True(sim.Execute(new(CommandKind.Jump,"belt")));
    }
    [Fact] public void CancellingDepartureCannotEnableJumpInsideTheHangar()
    {
        var sim=new Simulation(Data,new CharacterState());sim.Execute(new(CommandKind.Undock));
        Assert.True(sim.Execute(new(CommandKind.Stop)));Assert.False(sim.StationControlled);
        Assert.True(sim.InsideStationHangar);Assert.False(sim.Execute(new(CommandKind.Warp,"belt")));
        Assert.Contains("hangar",sim.Status,StringComparison.OrdinalIgnoreCase);Assert.True(sim.Execute(new(CommandKind.Undock)));
    }
    [Fact] public void ReloadInsideHangarRetainsPropertyAndCannotBypassJumpInterlock()
    {
        var sim=new Simulation(Data,new CharacterState {Credits=9123,Ore=7});var item=sim.Ship.Hangar[0].Id;
        sim.Execute(new(CommandKind.Undock));Advance(sim,4);
        var position=sim.State.Position;var state=JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(sim.State))!;
        var restored=new Simulation(Data,state);Assert.Equal(position,restored.State.Position);
        Assert.Equal(9123,restored.State.Credits);Assert.Equal(7,restored.State.Ore);Assert.Equal(item,restored.Ship.Hangar[0].Id);
        Assert.False(restored.Execute(new(CommandKind.Jump,"belt")));
    }
    [Fact] public void StationJumpArrivesOutsideTheDoorThenDockingTraversesAnInternalRoute()
    {
        var sim=new Simulation(Data,new CharacterState());TestFlight.Undock(sim);
        sim.Execute(new(CommandKind.Jump,"belt"));Advance(sim,12);Assert.True(sim.Execute(new(CommandKind.Jump,"station")));Advance(sim,8);
        Assert.False(sim.InsideStationHangar);Assert.False(sim.State.Docked);Assert.InRange(sim.DistanceTo("station").Units,599,601);
        Assert.True(sim.Execute(new(CommandKind.Dock,"station")));Assert.Equal(StationFlightPhase.Approaching,sim.StationPhase);
        Assert.False(sim.SetManualInput(new(new(1,0,0),Vector3.Zero)));
        Advance(sim,110);Assert.True(sim.State.Docked);Assert.Equal(StationFlightPhase.Docked,sim.StationPhase);Assert.Equal(0,sim.DistanceTo("station").Units);
    }
    [Fact] public void HarbourSpeedLimitSurvivesBoostAndAssistOff()
    {
        var c=Data;var port=c.StationDocking!.Ports[0];var state=new CharacterState {Docked=false,StationLayoutVersion=c.StationDocking.LayoutVersion,Position=port.Berth.Position};
        var sim=new Simulation(c,state);sim.SetControlMode(FlightControlMode.Manual);sim.SetFlightAssist(false);
        sim.Execute(new(CommandKind.ToggleModule,"propulsion"));sim.SetManualInput(new(new(0,0,-1),Vector3.Zero));Advance(sim,3);
        Assert.True(sim.CurrentSpeed<=c.StationDocking.HarbourSpeed+.001f);
    }
    [Fact] public void PresentationReplicaReceivesStationControlAndProgressFromAuthority()
    {
        var host=new Simulation(Data,new CharacterState());host.Execute(new(CommandKind.Undock));Advance(host,5);
        var replica=new Simulation(Data,new CharacterState(),presentationReplica:true);replica.ApplyReplica(host.CaptureReplica("pilot"));
        Assert.Equal(host.StationPhase,replica.StationPhase);Assert.Equal(host.StationRouteProgress,replica.StationRouteProgress);
        Assert.Equal(host.StationRouteRemaining,replica.StationRouteRemaining);Assert.True(replica.StationControlled);
    }
}
