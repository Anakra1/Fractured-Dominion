using Godot;
using FracturedDominion.Core;

// Graphics only. Docking, ownership and production stay with the simulation.
public partial class StationAssetActor : Node3D
{
    public const string ResourcePath="res://assets/stations/TCD/AsterAnchorage_R04/TCD_AsterAnchorage_R04.glb";
    private readonly List<Node3D> lods=new();
    private readonly List<OmniLight3D> worklights=new();
    private readonly List<(MeshInstance3D Mesh,float Phase)> beacons=new();
    private double clock;private ulong lightRefresh;private bool worklightsEnabled=true,navigationEnabled=true;
    public const float DiameterMetres=2120000;
    public int WorklightCount=>worklights.Count;
    public int BeaconCount=>beacons.Count;
    public int Lod {get;private set;}
    public Node3D Model {get;private set;}=null!;
    public void Initialise()
    {
        Model=GD.Load<PackedScene>(ResourcePath).Instantiate<Node3D>();AddChild(Model);Model.Scale=Vector3.One*WorldUnits.UnitsPerMetre;
        foreach(var i in Enumerable.Range(0,3))lods.Add(Model.FindChild("LOD"+i,true,false) as Node3D??throw new InvalidDataException("Missing station LOD "+i));
        // Blender disambiguates existing authoring names (COLLISIONS.001, etc.).
        // Hide the whole proxy family, not just one exact root name.
        foreach(var node in ShipAssetActor.Descendants(Model).OfType<Node3D>())
            if(node.Name.ToString().StartsWith("COLLISION",StringComparison.OrdinalIgnoreCase))node.Visible=false;
        foreach(var socket in ShipAssetActor.Descendants(lods[0]).OfType<Node3D>())
        {
            var name=socket.Name.ToString();
            if(name.StartsWith("LIGHT_BAY_")||name.StartsWith("LIGHT_YARD_"))
            {
                var light=new OmniLight3D {Name="Worklight_"+worklights.Count,LightColor=new Color("ffbf7d"),LightEnergy=20000,OmniRange=18000,OmniAttenuation=1.0f,ShadowEnabled=false,Visible=false};
                AddChild(light);light.GlobalPosition=socket.GlobalPosition;worklights.Add(light);
            }
            if(name.StartsWith("NAV_BEACON_"))
            {
                var marker=new MeshInstance3D {Mesh=new SphereMesh {Radius=.9f,Height=1.8f,RadialSegments=8,Rings=4},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,MaterialOverride=new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=new Color("ff693e"),EmissionEnabled=true,Emission=new Color("ff693e"),EmissionEnergyMultiplier=5}};
                AddChild(marker);marker.GlobalPosition=socket.GlobalPosition;beacons.Add((marker,beacons.Count*.17f));
            }
        }
        SetLod(0);
    }
    public Aabb BoundsOf(Node3D section)
    {
        var bounds=new Aabb();var first=true;var inverse=GlobalTransform.AffineInverse();
        foreach(var mesh in section.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
        {
            if(mesh.Mesh==null)continue;var box=(inverse*mesh.GlobalTransform)*mesh.GetAabb();
            bounds=first?box:bounds.Merge(box);first=false;
        }
        return bounds;
    }
    public void SetLod(int level){Lod=Math.Clamp(level,0,2);for(var i=0;i<lods.Count;i++)lods[i].Visible=i==Lod;}
    public void SetWorklights(bool enabled){worklightsEnabled=enabled;lightRefresh=0;foreach(var light in worklights)light.Visible=false;}
    public void SetNavigation(bool enabled)=>navigationEnabled=enabled;
    public void UpdateViewer(Vector3 position)
    {
        var distance=position.DistanceTo(GlobalPosition);SetLod(distance<350000?0:distance<650000?1:2);
        if(Time.GetTicksMsec()<lightRefresh)return;lightRefresh=Time.GetTicksMsec()+200;
        var nearest=worklights.Where(x=>worklightsEnabled&&x.GlobalPosition.DistanceSquaredTo(position)<30000f*30000f).OrderBy(x=>x.GlobalPosition.DistanceSquaredTo(position)).Take(8).ToHashSet();
        foreach(var light in worklights)light.Visible=nearest.Contains(light);
    }
    public override void _Process(double delta)
    {clock+=delta;foreach(var beacon in beacons)beacon.Mesh.Visible=navigationEnabled&&(clock+beacon.Phase)%2.4<.22;}
}
