using System.Numerics;
using System.Text.Json.Serialization;

namespace FracturedDominion.Core;
public sealed record DockPoint(float X,float Y,float Z)
{ [JsonIgnore] public Vector3 Position=>new(X,Y,Z); }
public sealed record InternalDockPort(string Id,DockPoint Approach,DockPoint Threshold,DockPoint Berth,float ClearWidth,float ClearHeight)
{
    public void Validate()
    {
        if(string.IsNullOrWhiteSpace(Id)||Approach==null||Threshold==null||Berth==null||!new[]{Approach.X,Approach.Y,Approach.Z,Threshold.X,Threshold.Y,Threshold.Z,Berth.X,Berth.Y,Berth.Z,ClearWidth,ClearHeight}.All(float.IsFinite)||ClearWidth<=0||ClearHeight<=0||Vector3.Distance(Approach.Position,Threshold.Position)<1||Vector3.Distance(Threshold.Position,Berth.Position)<1||Berth.Position.Length()>=Threshold.Position.Length()||Threshold.Position.Length()>=Approach.Position.Length())throw new InvalidDataException("Invalid internal docking corridor.");
    }
}
public sealed record StationDockingSettings
{
    public InternalDockPort[] Ports {get;init;}=[];
    public float RestoreExclusionRadius {get;init;}=2200;
    public int LayoutVersion {get;init;}=3;
    public float HarbourSpeed {get;init;}=24;
    public float DepartureClearanceSeconds {get;init;}=1.5f;
    public void Validate()
    {
        if(Ports==null||Ports.Length==0||Ports.Any(x=>x==null)||Ports.Select(x=>x.Id).Distinct().Count()!=Ports.Length||!float.IsFinite(RestoreExclusionRadius)||RestoreExclusionRadius<0||LayoutVersion<1)throw new InvalidDataException("Invalid station docking settings.");
        foreach(var port in Ports)port.Validate();
        if(!float.IsFinite(HarbourSpeed)||HarbourSpeed<=0||!float.IsFinite(DepartureClearanceSeconds)||DepartureClearanceSeconds<0)throw new InvalidDataException("Invalid harbour controls.");
    }
}
public enum StationFlightPhase { FreeFlight,Docked,DepartureClearance,Departing,Approaching,Docking }
public sealed partial class Simulation
{
    private readonly Queue<Vector3> dockingWaypoints=new();
    public string? DockingBayId {get;private set;}
    private StationFlightPhase stationPhase;
    private double clearanceRemaining;
    private float dockingRouteLength;
    private float? replicaRouteProgress,replicaRouteRemaining;
    public StationFlightPhase StationPhase=>State.Docked?StationFlightPhase.Docked:stationPhase;
    public bool StationControlled=>!State.Docked&&stationPhase is StationFlightPhase.DepartureClearance or StationFlightPhase.Departing or StationFlightPhase.Approaching or StationFlightPhase.Docking;
    public float StationRouteProgress=>replicaRouteProgress??(!StationControlled?State.Docked?1:0:stationPhase==StationFlightPhase.DepartureClearance?0:Math.Clamp(1-StationRouteRemaining/Math.Max(.001f,dockingRouteLength),0,1));
    public float StationRouteRemaining=>replicaRouteRemaining??(StationControlled?Vector3.Distance(State.Position,Destination)+RouteTailLength():0);
    private float RouteTailLength(){var length=0f;var previous=Destination;foreach(var p in dockingWaypoints){length+=Vector3.Distance(previous,p);previous=p;}return length;}
    private static Vector3 Outward(InternalDockPort port)=>Vector3.Normalize(port.Approach.Position-port.Berth.Position);
    private bool InsideHangar(Vector3 position,InternalDockPort port)
    {
        var axis=Outward(port);var relative=position-Find("station").Position-port.Berth.Position;var along=Vector3.Dot(relative,axis);
        var lateral=relative-axis*along;
        return along>=-Math.Min(port.ClearHeight*2,port.Berth.Position.Length()*.35f)&&along<=Vector3.Distance(port.Threshold.Position,port.Berth.Position)+20&&Math.Abs(lateral.Y)<port.ClearHeight*.5f&&new Vector2(lateral.X,lateral.Z).Length()<port.ClearWidth*.5f;
    }
    public bool InsideStationHangar=>Content.StationDocking?.Ports.Any(p=>InsideHangar(State.Position,p))==true;
    private bool InHarbour
    {
        get
        {
            if(Content.StationDocking==null)return false;
            return Content.StationDocking.Ports.Any(p=>{
                var axis=Outward(p);var relative=State.Position-Find("station").Position-p.Berth.Position;var along=Vector3.Dot(relative,axis);var lateral=relative-axis*along;
                return along>=-Math.Min(p.ClearHeight*2,p.Berth.Position.Length()*.35f)&&along<=Vector3.Distance(p.Approach.Position,p.Berth.Position)+600&&Math.Abs(lateral.Y)<p.ClearHeight*.5f&&new Vector2(lateral.X,lateral.Z).Length()<p.ClearWidth*.5f;
            });
        }
    }
    public float LocalFlightSpeedLimit=>InHarbour?Math.Min(FlightSpeed,Content.StationDocking!.HarbourSpeed):FlightSpeed;
    private void BeginDeparture()
    {
        var port=NearestDock(State.Position);DockingBayId=port.Id;StopModules();ClearTargetLock();ResetMotion();UseTacticalControl();
        State.Docked=false;stationPhase=StationFlightPhase.DepartureClearance;clearanceRemaining=Content.StationDocking!.DepartureClearanceSeconds;
        dockingWaypoints.Clear();var centre=Find("station").Position;
        dockingWaypoints.Enqueue(centre+port.Threshold.Position);dockingWaypoints.Enqueue(centre+port.Approach.Position);
        Destination=dockingWaypoints.Dequeue();dockingRouteLength=StationRouteRemaining;
        Mode="Departure clearance";Status=$"Departure clearance requested: {port.Id}. Hangar systems activating.";State.Revision++;
    }
    private bool TickDepartureClearance(double seconds)
    {
        if(stationPhase!=StationFlightPhase.DepartureClearance)return false;
        Velocity=Vector3.Zero;AppliedAcceleration=Vector3.Zero;ManualInput=default;ThrustFraction=0;
        var axis=Outward(Content.StationDocking!.Ports.First(p=>p.Id==DockingBayId));Face(axis,(float)seconds);
        State.OrientationX=Orientation.X;State.OrientationY=Orientation.Y;State.OrientationZ=Orientation.Z;State.OrientationW=Orientation.W;State.Revision++;
        clearanceRemaining-=seconds;
        if(clearanceRemaining<=0&&Vector3.Dot(Forward,axis)>.995f){stationPhase=StationFlightPhase.Departing;Mode="Depart";Status=$"Departure cleared: {DockingBayId}. Engines online; follow the exit corridor.";}
        return true;
    }
    private void CancelStationRoute(){dockingWaypoints.Clear();stationPhase=StationFlightPhase.FreeFlight;}
    private InternalDockPort NearestDock(Vector3 position)
    {
        var ports=Content.StationDocking!.Ports;var relative=position-Find("station").Position;
        return relative.LengthSquared()<1?ports[0]:ports.MinBy(x=>Vector3.DistanceSquared(relative,x.Berth.Position))!;
    }
    private Vector3 DockedPosition(Vector3 previous)=>Find("station").Position+(Content.StationDocking==null?Vector3.Zero:NearestDock(previous).Berth.Position);
    private Vector3 UndockPosition()=>Find("station").Position+(Content.StationDocking==null?new Vector3(Find("station").Radius+6,0,0):NearestDock(State.Position).Approach.Position);
    private void BeginInternalDock()
    {
        var port=NearestDock(State.Position);DockingBayId=port.Id;StopModules();dockingWaypoints.Clear();
        var centre=Find("station").Position;var relative=State.Position-centre;var axis=Vector3.Normalize(port.Approach.Position-port.Berth.Position);
        var along=Vector3.Dot(relative-port.Berth.Position,axis);var lateral=(relative-port.Berth.Position-axis*along).Length();
        var inside=along>=-2&&along<=Vector3.Distance(port.Berth.Position,port.Threshold.Position)&&lateral<Math.Min(port.ClearWidth,port.ClearHeight)*.45f;
        if(!inside){dockingWaypoints.Enqueue(centre+port.Approach.Position);dockingWaypoints.Enqueue(centre+port.Threshold.Position);}
        dockingWaypoints.Enqueue(centre+port.Berth.Position);Destination=dockingWaypoints.Dequeue();
        stationPhase=inside?StationFlightPhase.Docking:StationFlightPhase.Approaching;dockingRouteLength=StationRouteRemaining;
        Status=$"Docking clearance: {port.Id}. Follow approach, entrance and internal berth.";
    }
    private bool AdvanceInternalDock()
    {
        if(Content.StationDocking==null||dockingWaypoints.Count==0)return false;
        Destination=dockingWaypoints.Dequeue();
        if(stationPhase==StationFlightPhase.Departing){Status=$"Departure: {DockingBayId} · clearing hangar entrance";return true;}
        stationPhase=dockingWaypoints.Count==0?StationFlightPhase.Docking:StationFlightPhase.Approaching;
        Status=$"Docking: {DockingBayId} · {(dockingWaypoints.Count==0?"entering internal berth":"aligned with hangar entrance")}";return true;
    }
}
