using Godot;
using FracturedDominion.Core;

public partial class SpaceEnvironmentVisuals : Node3D
{
    public Dictionary<string,Node3D> AsteroidVisuals {get;}=new();
    private Content content=null!;
    private Node3D field=null!;
    private DirectionalLight3D sun=null!,bounce=null!;
    private OmniLight3D fill=null!;
    private ShaderMaterial sky=null!,atmosphere=null!;
    private Vector3 lastLightPosition=new(1000000,0,0);
    private double time;
    private StandardMaterial3D Metal(string colour,float roughness=.62f)=>new(){AlbedoColor=new Color(colour),Metallic=.82f,Roughness=roughness};
    private MeshInstance3D Part(Node3D parent,Mesh shape,Vector3 position,Material material,Vector3? rotation=null)
    {var node=new MeshInstance3D {Mesh=shape,Position=position,MaterialOverride=material};parent.AddChild(node);if(rotation.HasValue)node.RotationDegrees=rotation.Value;return node;}
    private void Box(Node3D parent,Vector3 position,Vector3 size,Material material)=>Part(parent,new BoxMesh {Size=size},position,material);
    private Material Glow(string colour)=>new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=new Color(colour),EmissionEnabled=true,Emission=new Color(colour),EmissionEnergyMultiplier=2};
    public void Initialise(Content source)
    {
        content=source;
        sky=new ShaderMaterial {Shader=GD.Load<Shader>("res://shaders/deep_space.gdshader")};
        var environment=new Godot.Environment {BackgroundMode=Godot.Environment.BGMode.Sky,Sky=new Sky {SkyMaterial=sky},AmbientLightSource=Godot.Environment.AmbientSource.Sky,AmbientLightColor=new Color("71808f"),AmbientLightSkyContribution=.35f,AmbientLightEnergy=.55f,ReflectedLightSource=Godot.Environment.ReflectionSource.Sky,TonemapMode=Godot.Environment.ToneMapper.Filmic};
        if(RenderingServer.GetCurrentRenderingMethod().ToString()=="forward_plus")
        {
            environment.GlowEnabled=true;environment.GlowIntensity=.45f;environment.GlowBloom=.08f;
            environment.SsaoEnabled=true;environment.SsaoRadius=2;environment.SsaoIntensity=.8f;
            environment.SsrEnabled=true;environment.SsrMaxSteps=32;
        }
        AddChild(new WorldEnvironment {Environment=environment});
        sun=new DirectionalLight3D {LightColor=new Color("fff0d1"),LightEnergy=2.1f,ShadowEnabled=true,DirectionalShadowMaxDistance=10000,ShadowBias=.025f};AddChild(sun);
        bounce=new DirectionalLight3D {LightColor=new Color("7396b3"),LightEnergy=.32f,ShadowEnabled=false};AddChild(bounce);
        fill=new OmniLight3D {LightColor=new Color("bac5cf"),LightEnergy=7,OmniRange=100,OmniAttenuation=.5f,ShadowEnabled=false};AddChild(fill);
        SetProfile(EnvironmentProfiles.Load().Default);BuildStation();BuildPlanet();BuildBelt();
    }
    public StationAssetActor Station {get;private set;}=null!;
    public StationActivityVisuals StationActivity {get;private set;}=null!;
    public string ProfileId {get;private set;}="";
    public void SetNeutralLighting(bool neutral)
    {
        sun.LightColor=neutral?Colors.White:new Color("fff0d1");sun.LightEnergy=neutral?1.4f:2.1f;
        bounce.LightColor=neutral?new Color("c1c7cf"):new Color("7396b3");bounce.LightEnergy=neutral?.55f:.32f;
    }
    public void SetProfile(string id)
    {
        if(ProfileId==id)return;
        var profile=EnvironmentProfiles.Load().Profiles.First(x=>x.Id==id);ProfileId=id;
        var texture=GD.Load<Texture2D>("res://assets/environment/pack_01/"+profile.Texture)??throw new InvalidDataException("Missing imported environment artwork: "+profile.Texture);
        sky.SetShaderParameter("nebula_art",texture);
        sky.SetShaderParameter("art_exposure",profile.Exposure);fill.LightColor=new Color(profile.Fill);
    }
    private void BuildStation()
    {
        Station=new StationAssetActor {Position=V(content.Locations.First(x=>x.Id=="station").Position)};AddChild(Station);Station.Initialise();
        StationActivity=new StationActivityVisuals {Position=Station.Position};AddChild(StationActivity);StationActivity.Initialise(content);
    }
    private void BuildPlanet()
    {
        var body=content.Locations.First(x=>x.Id=="planet");var root=new Node3D {Position=V(body.Position)};AddChild(root);
        Part(root,new SphereMesh {Radius=body.Radius,Height=body.Radius*2,RadialSegments=128,Rings=64},Vector3.Zero,new ShaderMaterial {Shader=GD.Load<Shader>("res://shaders/planet_surface.gdshader")});
        atmosphere=new ShaderMaterial {Shader=GD.Load<Shader>("res://shaders/planet_atmosphere.gdshader")};
        Part(root,new SphereMesh {Radius=body.Radius*1.018f,Height=body.Radius*2.036f,RadialSegments=128,Rings=64},Vector3.Zero,atmosphere);
    }
    private ArrayMesh RockMesh(int index)
    {
        var source=new SphereMesh {Radius=1,Height=2,RadialSegments=18,Rings=12};var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
        var noise=new FastNoiseLite {Seed=812+index*37,Frequency=1.8f};
        foreach(var vertex in source.GetFaces())
        {
            var shape=1+noise.GetNoise3D(vertex.X,vertex.Y,vertex.Z)*.35f+noise.GetNoise3D(vertex.X*3,vertex.Y*3,vertex.Z*3)*.1f;
            tool.AddVertex(vertex*shape*new Vector3(1,.72f+index%3*.15f,1.2f));
        }
        tool.GenerateNormals();tool.Index();return tool.Commit();
    }
    private void BuildBelt()
    {
        field=new Node3D {Name="CinderReachField",Visible=false};AddChild(field);
        var meshes=Enumerable.Range(0,12).Select(RockMesh).ToArray();var materials=new Dictionary<string,Material>();
        foreach(var ore in AsteroidField.Ores){var material=new ShaderMaterial {Shader=GD.Load<Shader>("res://shaders/asteroid_surface.gdshader")};material.SetShaderParameter("ore_colour",new Color(ore.Colour));materials[ore.Id]=material;}
        var i=0;
        foreach(var node in AsteroidField.Create(content))
        {
            var root=new Node3D {Position=V(node.Position),Rotation=new Vector3(i*.71f,i*1.13f,i*.37f)};field.AddChild(root);
            var mesh=Part(root,meshes[i%meshes.Length],Vector3.Zero,materials[node.OreId]);mesh.Scale=Vector3.One*node.Radius;AsteroidVisuals[node.Id]=root;i++;
        }
        var random=new RandomNumberGenerator {Seed=4812};var debris=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=meshes[0],InstanceCount=1400};
        var centre=V(content.Locations.First(x=>x.Id=="belt").Position);
        for(i=0;i<debris.InstanceCount;i++)
        {
            var angle=random.Randf()*Mathf.Tau;var radius=random.RandfRange(100,1450);var p=centre+new Vector3(Mathf.Cos(angle)*radius,random.RandfRange(-200,200),Mathf.Sin(angle)*radius);
            debris.SetInstanceTransform(i,new Transform3D(Basis.FromEuler(new Vector3(angle,angle*2,angle*.5f)).Scaled(Vector3.One*random.RandfRange(1,4)),p));
        }
        field.AddChild(new MultiMeshInstance3D {Multimesh=debris,MaterialOverride=Metal("4b5053",.95f),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
    public void UpdateViewer(Vector3 position,Camera3D camera,double delta)
    {
        time+=delta;Station.UpdateViewer(position);StationActivity.Visible=content.StationDocking?.Ports.Any(p=>position.DistanceTo(V(p.Approach.Position))<20000)==true;
        if(StationActivity.Visible)StationActivity.UpdateActivity(delta);
        field.Visible=position.DistanceTo(V(content.Locations.First(x=>x.Id=="belt").Position))<5500;
        fill.Position=position+camera.GlobalBasis.Z*18+camera.GlobalBasis.X*10+camera.GlobalBasis.Y*12;
        if(position.DistanceSquaredTo(lastLightPosition)<1000000)return;lastLightPosition=position;
        var direction=(V(content.Locations.First(x=>x.Id=="star").Position)-position).Normalized();sky.SetShaderParameter("sun_direction",direction);atmosphere.SetShaderParameter("sun_direction",direction);
        sun.LookAt(sun.Position-direction,Vector3.Up);
        var reflected=(V(content.Locations.First(x=>x.Id=="planet").Position)-position).Normalized();bounce.LookAt(bounce.Position-reflected,Vector3.Up);
    }
    private static Vector3 V(System.Numerics.Vector3 value)=>new(value.X,value.Y,value.Z);
}
