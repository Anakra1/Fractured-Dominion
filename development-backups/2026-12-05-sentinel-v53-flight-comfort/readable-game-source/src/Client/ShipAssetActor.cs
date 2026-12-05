using Godot;

public partial class ShipAssetActor : Node3D
{
    private readonly Dictionary<int,Node3D> levels = new();
    private readonly List<MeshInstance3D> meshes = new();
    private readonly List<MeshInstance3D> proxies = new();
    private readonly List<Node3D> yawPivots = new(), pitchPivots = new(), engines = new();
    private readonly List<ShaderMaterial> paintMaterials = new();
    private readonly List<StandardMaterial3D> emissive = new();
    private readonly Dictionary<StandardMaterial3D,float> emissionStrength = new();
    private readonly Dictionary<StandardMaterial3D,Color> tintedPaint = new();
    private readonly List<MeshInstance3D> exhausts = new();
    private readonly Dictionary<Node3D,Quaternion> rigRestRotations = new();
    private readonly Dictionary<MeshInstance3D,Material?> overrides = new();
    private static readonly Dictionary<string,StandardMaterial3D> SharedMaterials = new();
    public ShipAssetInfo Info { get; private set; } = null!;
    public Aabb Bounds { get; private set; }
    public int MeshCount => meshes.Count;
    public int HardpointCount { get; private set; }
    public int EngineCount => engines.Count;
    public int TurretCount => yawPivots.Count / Math.Max(1,levels.Count);
    public int LevelCount => levels.Count;
    public double ImportMilliseconds { get; private set; }
    public int Level { get; private set; }
    public bool PreviewWeapons { get; set; }
    private Node3D model = null!;
    private double animationClock;
    private bool enginesEnabled;
    private Vector3? weaponAim;
    public void AimWeaponsAt(Vector3? worldPosition)=>weaponAim=worldPosition;
    private readonly Shader wireShader = new() { Code = "shader_type spatial; render_mode wireframe, unshaded, cull_disabled; void fragment(){ ALBEDO=vec3(0.30,0.72,0.74); }" };
    private readonly Shader paintShader = new() { Code = @"
shader_type spatial;
uniform sampler2D base_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_map : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D orm_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D paint_mask : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec4 paint_colour : source_color = vec4(0.2,0.24,0.18,1.0);
uniform vec3 source_colour = vec3(0.2,0.24,0.18);
uniform bool custom_paint = false;
void fragment(){
 vec3 original=texture(base_map,UV).rgb;
 float luminance=dot(original,vec3(0.2126,0.7152,0.0722));
 float source_lum=max(0.008,dot(source_colour,vec3(0.2126,0.7152,0.0722)));
 vec3 repainted=paint_colour.rgb*clamp(luminance/source_lum,0.3,1.8);
 ALBEDO=custom_paint ? mix(original,repainted,texture(paint_mask,UV).r) : original;
 vec3 orm=texture(orm_map,UV).rgb; METALLIC=orm.b; ROUGHNESS=orm.g;
 NORMAL_MAP=texture(normal_map,UV).rgb; NORMAL_MAP_DEPTH=0.45;
}" };

    public void LoadAsset(ShipAssetInfo info, string[] palette)
    {
        RenderingServer.SetDebugGenerateWireframes(true);
        Info=info; var started=Time.GetTicksUsec();
        model=ResourceLoader.Load<PackedScene>(info.Resource).Instantiate<Node3D>(); AddChild(model);
        var all=Descendants(model).OfType<Node3D>().ToArray();
        foreach(var node in all)
        {
            var name=node.Name.ToString();
            if(name.StartsWith("LOD") && int.TryParse(name.AsSpan(3),out var level)) levels[level]=node;
            if(node is not MeshInstance3D && name.StartsWith("TurretYaw_")){yawPivots.Add(node);rigRestRotations[node]=node.Quaternion;}
            if(node is not MeshInstance3D && name.StartsWith("TurretPitch_")){pitchPivots.Add(node);rigRestRotations[node]=node.Quaternion;}
            if(name.StartsWith("HARDPOINT_")) HardpointCount++;
            if(name.StartsWith("ENGINE_")) engines.Add(node);
            if(node is not MeshInstance3D mesh || mesh.Mesh==null) continue;
            if(name.StartsWith("COLLISION_"))
            {
                proxies.Add(mesh); mesh.Visible=false;
                mesh.MaterialOverride=new ShaderMaterial { Shader=wireShader };
                var body=new StaticBody3D { CollisionLayer=0,CollisionMask=0 }; mesh.AddChild(body);
                body.AddChild(new CollisionShape3D { Shape=mesh.Mesh.CreateConvexShape() });
                continue;
            }
            meshes.Add(mesh); overrides[mesh]=mesh.MaterialOverride;
            for(int surface=0;surface<mesh.Mesh.GetSurfaceCount();surface++)
            {
                if(mesh.GetActiveMaterial(surface) is not StandardMaterial3D source) continue;
                var key=source.ResourceName;
                if(!SharedMaterials.TryGetValue(key,out var shared)) SharedMaterials[key]=shared=(StandardMaterial3D)source.Duplicate();
                var local=(StandardMaterial3D)shared.Duplicate(); mesh.SetSurfaceOverrideMaterial(surface,local);
                if(key.Contains("EMISSIVE") || key.Equals("engine",StringComparison.OrdinalIgnoreCase))
                {emissive.Add(local);emissionStrength[local]=key.Equals("engine",StringComparison.OrdinalIgnoreCase)?local.EmissionEnergyMultiplier:1.7f;}
                if(key=="Sentinel_olive")tintedPaint[local]=local.AlbedoColor;
                if(!key.Contains("PAINT")) continue;
                var painted=new ShaderMaterial { Shader=paintShader };
                painted.SetShaderParameter("base_map",local.AlbedoTexture); painted.SetShaderParameter("normal_map",local.NormalTexture); painted.SetShaderParameter("orm_map",local.RoughnessTexture);
                painted.SetShaderParameter("paint_mask",ResourceLoader.Load<Texture2D>(info.PaintMask));
                painted.SetShaderParameter("source_colour",new Color(palette[1]).SrgbToLinear());
                mesh.SetSurfaceOverrideMaterial(surface,painted); paintMaterials.Add(painted);
            }
        }
        if(levels.Count<3 || !levels.ContainsKey(0) || proxies.Count==0 || HardpointCount==0 || engines.Count==0) throw new InvalidDataException("Imported asset interfaces incomplete: "+info.Id);
        foreach(var engine in engines)
        {
            var exhaust=new MeshInstance3D { Name="EnginePreviewExhaust",Position=new Vector3(0,0,4),RotationDegrees=new Vector3(90,0,0),Mesh=new CylinderMesh { TopRadius=0,BottomRadius=1.7f,Height=8,RadialSegments=24 },CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,MaterialOverride=new StandardMaterial3D { ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,Transparency=BaseMaterial3D.TransparencyEnum.Alpha,AlbedoColor=new Color(.22f,.48f,.62f,.2f),CullMode=BaseMaterial3D.CullModeEnum.Disabled } };
            engine.AddChild(exhaust);exhausts.Add(exhaust);
        }
        Bounds=CalculateBounds(levels[0]); SetLevel(0); SetEngines(false);
        ImportMilliseconds=(Time.GetTicksUsec()-started)/1000.0;
    }
    public static IEnumerable<Node> Descendants(Node parent)
    { foreach(var node in parent.GetChildren()){ yield return node; foreach(var child in Descendants(node)) yield return child; } }
    private Aabb CalculateBounds(Node root)
    {
        var first=true; var result=new Aabb(); var inverse=GlobalTransform.AffineInverse();
        foreach(var mesh in Descendants(root).OfType<MeshInstance3D>())
        {
            if(exhausts.Contains(mesh))continue; // Engine effects do not define the source hull dimensions.
            if(mesh.Mesh==null) continue; var transform=inverse*mesh.GlobalTransform; var bounds=mesh.GetAabb();
            for(int i=0;i<8;i++){ var point=transform*bounds.GetEndpoint(i); if(first){result=new Aabb(point,Vector3.Zero);first=false;}else result=result.Expand(point); }
        }
        return result;
    }
    public void SetLevel(int level)
    { Level=Math.Clamp(level,0,levels.Keys.Max());foreach(var pair in levels) pair.Value.Visible=pair.Key==Level; }
    public void SetWireframe(bool enabled)
    { foreach(var mesh in meshes) mesh.MaterialOverride=enabled?new ShaderMaterial { Shader=wireShader }:overrides[mesh]; }
    public void SetCollisions(bool enabled) { foreach(var proxy in proxies) proxy.Visible=enabled; }
    public void SetPaint(Color? colour)
    { foreach(var material in paintMaterials){ material.SetShaderParameter("custom_paint",colour.HasValue);if(colour.HasValue)material.SetShaderParameter("paint_colour",colour.Value); }
      foreach(var pair in tintedPaint)pair.Key.AlbedoColor=colour??pair.Value; }
    public void SetEngines(bool enabled)
    {
        enginesEnabled=enabled;
        foreach(var exhaust in exhausts)exhaust.Visible=enabled;
        foreach(var material in emissive){material.EmissionEnabled=enabled;material.EmissionEnergyMultiplier=enabled?emissionStrength[material]:0;}
    }
    public void SetWeaponHardware(bool enabled)
    { foreach(var pivot in yawPivots)foreach(var mesh in Descendants(pivot).OfType<MeshInstance3D>())mesh.Visible=enabled; }
    public Vector3 SocketWorld(string name)
    {return Descendants(model).OfType<Node3D>().FirstOrDefault(x=>x.Name.ToString()==name)?.GlobalPosition??GlobalPosition;}
    public override void _Process(double delta)
    {
        animationClock+=delta;
        if(weaponAim is Vector3 target)
        {
            foreach(var pivot in yawPivots)
            {
                var relative=pivot.GetParent<Node3D>().ToLocal(target)-pivot.Position;relative=rigRestRotations[pivot].Inverse()*relative;
                var yaw=Mathf.Atan2(-relative.X,-relative.Z);var desired=rigRestRotations[pivot]*new Quaternion(Vector3.Up,yaw);
                pivot.Quaternion=pivot.Quaternion.Slerp(desired,Math.Min(1,(float)delta*6));
            }
            foreach(var pivot in pitchPivots)
            {
                var relative=pivot.GetParent<Node3D>().ToLocal(target)-pivot.Position;relative=rigRestRotations[pivot].Inverse()*relative;
                var pitch=Mathf.Atan2(relative.Y,Mathf.Sqrt(relative.X*relative.X+relative.Z*relative.Z));var desired=rigRestRotations[pivot]*new Quaternion(Vector3.Right,pitch);
                pivot.Quaternion=pivot.Quaternion.Slerp(desired,Math.Min(1,(float)delta*6));
            }
        }
        else if(PreviewWeapons)
        {
            foreach(var pivot in yawPivots) pivot.Quaternion=rigRestRotations[pivot]*new Quaternion(Vector3.Up,Mathf.Sin((float)animationClock*.45f)*.65f);
            foreach(var pivot in pitchPivots) pivot.Quaternion=rigRestRotations[pivot]*new Quaternion(Vector3.Right,Mathf.Sin((float)animationClock*.7f)*.16f);
        }
        else foreach(var pivot in yawPivots.Concat(pitchPivots))pivot.Quaternion=pivot.Quaternion.Slerp(rigRestRotations[pivot],Math.Min(1,(float)delta*4));
        if(enginesEnabled) foreach(var material in emissive) material.EmissionEnergyMultiplier=emissionStrength[material]*(.96f+.04f*Mathf.Sin((float)animationClock*4));
    }
}
