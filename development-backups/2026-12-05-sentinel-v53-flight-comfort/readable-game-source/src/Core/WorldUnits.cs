using System.Globalization;
using System.Numerics;

namespace FracturedDominion.Core;

// Preserve legacy save coordinates and the common ship/station presentation scale.
// A metre of imported geometry occupies 0.15 world units. Time is always seconds.
public static class WorldUnits
{
    public const float UnitsPerMetre=.15f;
    public static double Metres(double units)=>units/UnitsPerMetre;
    public static string Distance(double units)
    {
        var metres=Math.Max(0,Metres(units));
        return metres<1000?metres.ToString("0",CultureInfo.InvariantCulture)+" m":(metres/1000).ToString("#,0.0",CultureInfo.InvariantCulture)+" km";
    }
    public static string Speed(double unitsPerSecond)
    {
        var speed=Math.Abs(Metres(unitsPerSecond));
        return speed<1000?speed.ToString("0.0",CultureInfo.InvariantCulture)+" m/s":(speed/1000).ToString("0.00",CultureInfo.InvariantCulture)+" km/s";
    }
}

public readonly record struct TargetDistance(float Units,string Reference)
{
    public double Metres=>WorldUnits.Metres(Units);
    public string Text=>WorldUnits.Distance(Units);
}

public sealed partial class Simulation
{
    public Vector3 ReferencePointFor(string id)
    {
        if(id!="station"||Content.StationDocking==null)return Find(id).Position;
        var port=StationControlled?Content.StationDocking.Ports.First(p=>p.Id==DockingBayId):NearestDock(State.Position);
        return Find("station").Position+(State.Docked||InsideHangar(State.Position,port)?port.Berth.Position:port.Approach.Position);
    }
    public TargetDistance DistanceTo(string id)
    {
        if(id=="station"&&Content.StationDocking!=null)
        {
            var port=StationControlled?Content.StationDocking.Ports.First(p=>p.Id==DockingBayId):NearestDock(State.Position);var berth=State.Docked||InsideHangar(State.Position,port);
            return new(Vector3.Distance(State.Position,ReferencePointFor(id)),(berth?"Berth ":"Approach ")+port.Id);
        }
        var body=Find(id);var distance=Vector3.Distance(State.Position,body.Position);
        var surface=Asteroids.Any(x=>x.Id==id)||id is "planet" or "star";
        return new(Math.Max(0,distance-(surface?body.Radius:0)),surface?"Surface":"Centre");
    }
}
