using Godot;
using FracturedDominion.Core;

// Local presentation traffic only: no inventories, combat actors or server ownership.
// Instanced existing project models establish scale without hundreds of scene trees.
public partial class StationActivityVisuals : Node3D
{
    private sealed record Fleet(MultiMesh Mesh,int Count,int Offset,float Length);
    private readonly List<Fleet> fleets=new();
    private readonly List<(MeshInstance3D Mesh,int Phase)> beacons=new();
    private MultiMesh engines=null!;
    private InternalDockPort[] ports=[];
    private double clock;
    public int TrafficCount=>fleets.Sum(x=>x.Count);
    public void Initialise(Content content)
    {
        ports=content.StationDocking?.Ports??[];
        var catalog=ShipAssetCatalog.Load();
        foreach(var entry in new[]{("TCD_Sentinel",240,0),("TCD_Atlas",48,240),("TCD_Dreadguard",12,288)})
        {
            var spec=catalog.Ships.First(x=>x.Id==entry.Item1);var actor=new ShipAssetActor();AddChild(actor);actor.LoadAsset(spec,catalog.Palettes[spec.Faction]);actor.SetLevel(actor.LevelCount-1);
            var parts=new Dictionary<Material,SurfaceTool>();
            foreach(var mesh in actor.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Where(x=>x.IsVisibleInTree()&&x.Mesh!=null))
            {
                var transform=actor.GlobalTransform.AffineInverse()*mesh.GlobalTransform;
                for(var surface=0;surface<mesh.Mesh.GetSurfaceCount();surface++)
                {
                    var material=mesh.GetActiveMaterial(surface);if(material==null)continue;
                    if(!parts.TryGetValue(material,out var tool)){tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);parts.Add(material,tool);}
                    tool.AppendFrom(mesh.Mesh,surface,transform);
                }
            }
            var combined=new ArrayMesh();foreach(var pair in parts){pair.Value.SetMaterial(pair.Key);pair.Value.Commit(combined);}
            GD.Print($"STATION TRAFFIC {spec.Id}: mesh bounds {combined.GetAabb().Size} metres / {entry.Item2} visual instances");
            RemoveChild(actor);actor.QueueFree();
            var instances=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=combined,InstanceCount=entry.Item2};
            AddChild(new MultiMeshInstance3D {Multimesh=instances,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});fleets.Add(new(instances,entry.Item2,entry.Item3,spec.Length));
        }
        var engineMaterial=new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=new Color("8ad6ff"),EmissionEnabled=true,Emission=new Color("69c6ff"),EmissionEnergyMultiplier=3};
        engines=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=new SphereMesh {Radius=.4f,Height=.8f,RadialSegments=6,Rings=3},InstanceCount=TrafficCount};
        AddChild(new MultiMeshInstance3D {Multimesh=engines,MaterialOverride=engineMaterial,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        // R03 bay and yard lighting is supplied by actual model sockets.
        UpdateActivity(0);
    }
    public void UpdateActivity(double delta)
    {
        clock+=delta;var engineIndex=0;
        foreach(var fleet in fleets)
        for(var i=0;i<fleet.Count;i++)
        {
            var index=i+fleet.Offset;Vector3 position,direction;
            if(ports.Length==0)continue;
            var port=ports[index%ports.Length];
            var entrance=new Vector3(port.Threshold.X,port.Threshold.Y,port.Threshold.Z);
            var approach=new Vector3(port.Approach.X,port.Approach.Y,port.Approach.Z);
            var axis=(approach-entrance).Normalized();var side=axis.Cross(Vector3.Up).Normalized();
            var phase=(float)((clock/140+index*.61803398875)%1);var incoming=phase<.5f;var t=incoming?phase*2:2-phase*2;
            var lane=(index/ports.Length-75)*90;
            position=entrance+axis*Mathf.Lerp(700,-1300,t)+side*lane+Vector3.Up*((index%5-2)*130);
            direction=axis*(incoming?-1:1);
            var basis=Basis.LookingAt(direction.Normalized(),Vector3.Up);fleet.Mesh.SetInstanceTransform(i,new Transform3D(basis.Scaled(Vector3.One*WorldUnits.UnitsPerMetre),position));
            engines.SetInstanceTransform(engineIndex++,new Transform3D(Basis.Identity.Scaled(Vector3.One*(fleet.Offset<288?1:3)),position+basis.Z*(fleet.Length*.075f)));
        }
        foreach(var beacon in beacons)beacon.Mesh.Visible=(clock+beacon.Phase*.3)%1.6<.18;
    }
}
