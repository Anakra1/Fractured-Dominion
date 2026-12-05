using FracturedDominion.Core;
using System.Numerics;

internal static class GameTelemetry
{
    public static object Read(Simulation sim,string selected)
    {
        object? Target(string? id)
        {
            if(id==null||!sim.KnownTarget(id))return null;
            var body=sim.Find(id);
            return new {id,name=body.Name,position=new[]{body.Position.X,body.Position.Y,body.Position.Z},reference_position=new[]{sim.ReferencePointFor(id).X,sim.ReferencePointFor(id).Y,sim.ReferencePointFor(id).Z},distance=sim.DistanceTo(id).Units,distance_metres=sim.DistanceTo(id).Metres,distance_reference=sim.DistanceTo(id).Reference};
        }
        return new {
            units=new {world_units_per_metre=WorldUnits.UnitsPerMetre,time="seconds"},
            station_phase=sim.StationPhase.ToString(),station_route_progress=sim.StationRouteProgress,station_route_remaining_metres=WorldUnits.Metres(sim.StationRouteRemaining),docking_bay=sim.DockingBayId,inside_hangar=sim.InsideStationHangar,
            jump_phase=sim.DrivePhase.ToString(),jump_progress=sim.JumpProgress,
            speed_metres_per_second=WorldUnits.Metres(sim.CurrentSpeed),mode=sim.ControlMode.ToString(),speed=sim.CurrentSpeed,docked=sim.State.Docked,
            position=new[]{sim.State.Position.X,sim.State.Position.Y,sim.State.Position.Z},
            orientation=new[]{sim.Orientation.X,sim.Orientation.Y,sim.Orientation.Z,sim.Orientation.W},
            shield=sim.Ship.Shield,armour=sim.Ship.Armour,hull=sim.Ship.Hull,capacitor=sim.Ship.Capacitor,
            selected=Target(selected),locked=Target(sim.LockedTargetId),locking=sim.LockingTargetId,lock_progress=sim.LockProgress,
            inventory=new {credits=sim.State.Credits,ferros=sim.State.Ore,ores=sim.State.CargoOres,cargo_used=sim.CargoUsed,
                fitted=sim.Ship.Fitted,hangar=sim.Ship.Hangar},
            player_shots=sim.WeaponPulse,pirate_alive=sim.Pirate?.Alive};
    }
}
public partial class Main
{
    public object CommandCentreTelemetry=>simulation==null?new {mode="menu"}:GameTelemetry.Read(simulation,selected);
    public void CommandCentreSave()=>Save();
}
public partial class OnlineGame
{
    public object CommandCentreTelemetry=>replica==null?new {mode="login"}:GameTelemetry.Read(replica,selected);
}
