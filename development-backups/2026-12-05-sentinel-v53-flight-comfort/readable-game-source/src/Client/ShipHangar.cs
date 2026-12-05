using Godot;
using System.Text.Json;

public partial class ShipHangar : Node3D
{
    private ShipAssetCatalog catalog=null!;
    private ShipAssetActor? actor;
    private Camera3D camera=null!;
    private WorldEnvironment world=null!;
    private DirectionalLight3D key=null!,fill=null!,rim=null!;
    private OptionButton shipMenu=null!, factionMenu=null!, lodMenu=null!;
    private Label title=null!,stats=null!,notice=null!;
    private CheckBox engines=null!,weapons=null!,wire=null!,collision=null!,comparison=null!;
    private ColorPickerButton paint=null!;
    private Node3D comparisonRoot=null!;
    private List<ShipAssetInfo> visibleShips=new();
    private float yaw=.65f,pitch=.48f,zoom=1.65f;
    private bool automaticLod,preview,benchmark,testing,controlsPreview;
    private Color? customPaint;
    private int frames,benchmarkIndex=-1;
    private readonly List<double> frameTimes=new();
    private readonly List<object> measurements=new();
    private ShipAssetInfo[] benchmarkShips=Array.Empty<ShipAssetInfo>();

    public override void _Ready()
    {
        RenderingServer.SetDebugGenerateWireframes(true);
        catalog=ShipAssetCatalog.Load(); if(catalog.Ships.Length==0)throw new InvalidDataException("No exported ships.");
        preview=OS.GetCmdlineUserArgs().Contains("--hangar-preview");benchmark=OS.GetCmdlineUserArgs().Contains("--asset-benchmark");testing=OS.GetCmdlineUserArgs().Contains("--asset-smoke");controlsPreview=OS.GetCmdlineUserArgs().Contains("--hangar-controls-preview");
        camera=new Camera3D { Current=true,Fov=48,Near=.1f,Far=20000 };AddChild(camera);
        world=new WorldEnvironment { Environment=new Godot.Environment { BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new Color("101820"),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new Color("a4b5c0"),AmbientLightEnergy=.7f,TonemapMode=Godot.Environment.ToneMapper.Filmic } };AddChild(world);
        key=new DirectionalLight3D { RotationDegrees=new Vector3(-40,-35,0),LightEnergy=1.9f,LightColor=new Color("e1e9ee") };AddChild(key);
        fill=new DirectionalLight3D { RotationDegrees=new Vector3(-12,130,0),LightEnergy=.6f,LightColor=new Color("c6ad91") };AddChild(fill);
        rim=new DirectionalLight3D { RotationDegrees=new Vector3(20,10,0),LightEnergy=.8f,LightColor=new Color("6e9fb2") };AddChild(rim);
        BuildUI(); BuildComparison(); Populate();
        if(benchmark){DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);Engine.MaxFps=0;benchmarkShips=catalog.Ships.Where(x=>x.Priority).ToArray();NextBenchmark();}
        if(testing)RunSmoke();
    }
    private VBoxContainer Panel(Control root,Vector2 position,float width)
    {
        var panel=new PanelContainer { Position=position,CustomMinimumSize=new Vector2(width,0) };root.AddChild(panel);
        panel.AddThemeStyleboxOverride("panel",new StyleBoxFlat { BgColor=new Color(.035f,.065f,.085f,.94f),BorderColor=new Color("384c58"),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,ContentMarginLeft=16,ContentMarginRight=16,ContentMarginTop=14,ContentMarginBottom=14 });
        var box=new VBoxContainer();box.AddThemeConstantOverride("separation",10);panel.AddChild(box);return box;
    }
    private static Label Text(VBoxContainer box,string text,int size=16)
    {var label=new Label { Text=text };label.AddThemeFontSizeOverride("font_size",size);box.AddChild(label);return label;}
    private CheckBox Check(VBoxContainer box,string text,Action<bool> changed)
    {var check=new CheckBox { Text=text };box.AddChild(check);check.Toggled+=value=>changed(value);return check;}
    private void BuildUI()
    {
        var canvas=new CanvasLayer();AddChild(canvas);var root=new Control { MouseFilter=Control.MouseFilterEnum.Ignore };canvas.AddChild(root);root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var left=Panel(root,new Vector2(22,22),300);Text(left,"FRACTURED DOMINION",19);Text(left,"SHIP INSPECTION HANGAR",16);
        Text(left,"Faction");factionMenu=new OptionButton();left.AddChild(factionMenu);factionMenu.AddItem("All factions");foreach(var name in catalog.Palettes.Keys)factionMenu.AddItem(name);factionMenu.ItemSelected+=_=>Populate();
        Text(left,"Ship");shipMenu=new OptionButton();left.AddChild(shipMenu);shipMenu.ItemSelected+=i=>LoadShip(visibleShips[(int)i]);
        Text(left,"Lighting");var lighting=new OptionButton();left.AddChild(lighting);foreach(var name in new[]{"Neutral studio","Warm shipyard","Cold orbital light","Inspection bright"})lighting.AddItem(name);lighting.ItemSelected+=i=>SetLighting((int)i);
        Text(left,"Level of detail");lodMenu=new OptionButton();left.AddChild(lodMenu);lodMenu.ItemSelected+=i=>{automaticLod=i==(actor?.LevelCount??3);if(!automaticLod)actor?.SetLevel((int)i);};
        engines=Check(left,"Engine illumination",value=>actor?.SetEngines(value));
        weapons=Check(left,"Independent turret motion",value=>{if(actor!=null)actor.PreviewWeapons=value;});
        wire=Check(left,"Wireframe inspection",value=>actor?.SetWireframe(value));
        collision=Check(left,"Collision proxies",value=>actor?.SetCollisions(value));
        comparison=Check(left,"80 m frigate / 1.8 m human",value=>comparisonRoot.Visible=value);
        Text(left,"Faction paint preview");paint=new ColorPickerButton { Color=new Color("4b5140"),CustomMinimumSize=new Vector2(0,32) };left.AddChild(paint);paint.ColorChanged+=colour=>{customPaint=colour;actor?.SetPaint(colour);};
        var liveries=new OptionButton();left.AddChild(liveries);liveries.AddItem("Original livery");foreach(var faction in catalog.Palettes.Keys)liveries.AddItem(faction+" paint");liveries.ItemSelected+=i=>{customPaint=i==0?null:new Color(catalog.Palettes[catalog.Palettes.Keys.ElementAt((int)i-1)][1]);if(customPaint.HasValue)paint.Color=customPaint.Value;actor?.SetPaint(customPaint);};
        var reset=new Button { Text="RESET CAMERA" };left.AddChild(reset);reset.Pressed+=()=>{yaw=.65f;pitch=.48f;zoom=1.65f;};
        var exit=new Button { Text="RETURN TO GAME MENU" };left.AddChild(exit);exit.Pressed+=()=>GetTree().ChangeSceneToFile("res://Main.tscn");
        var right=Panel(root,new Vector2(1100,22),315);title=Text(right,"",22);stats=Text(right,"",15);notice=Text(right,"",14);notice.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        Text(right,"Right drag: orbit\nWheel: zoom\n1 / 2 / 3: LOD levels\nEsc: game menu",14);
        var bottom=Panel(root,new Vector2(345,822),730);Text(bottom,"Metre-scale source assets · Approval status shown in ship notes",15);
    }
    private void Populate()
    {
        if(shipMenu==null)return;var faction=factionMenu.Selected==0?null:catalog.Palettes.Keys.ElementAt(factionMenu.Selected-1);
        visibleShips=catalog.Ships.Where(x=>faction==null||x.Faction==faction).ToList();shipMenu.Clear();foreach(var ship in visibleShips)shipMenu.AddItem(ship.Name+" · "+ship.Role);
        if(visibleShips.Count>0){shipMenu.Select(0);LoadShip(visibleShips[0]);}
    }
    private void LoadShip(ShipAssetInfo info)
    {
        if(actor!=null){RemoveChild(actor);actor.QueueFree();}
        actor=new ShipAssetActor();AddChild(actor);actor.LoadAsset(info,catalog.Palettes[info.Faction]);
        lodMenu.Clear();for(int i=0;i<actor.LevelCount;i++)lodMenu.AddItem("LOD"+i);lodMenu.AddItem("Automatic by distance");lodMenu.Select(automaticLod?actor.LevelCount:0);
        actor.SetLevel(0);actor.SetWireframe(wire.ButtonPressed);actor.SetCollisions(collision.ButtonPressed);actor.SetEngines(engines.ButtonPressed);actor.PreviewWeapons=weapons.ButtonPressed;
        paint.Color=customPaint??new Color(catalog.Palettes[info.Faction][1]);actor.SetPaint(customPaint); title.Text=info.Faction+"\n"+info.Name.ToUpper();
        notice.Text=info.Status=="approved_first_ship"?$"Sentinel {info.VisualRevision}. Selected for gameplay; further adaptation and optimisation planned.":info.Status=="art_revision"?"Sentinel silhouette revision. Awaiting visual review; not final approved artwork.":"First-pass procedural draft. Requires substantial artistic refinement; not final artwork.";
        comparisonRoot?.Set("position",new Vector3(-info.Length*.55f,0,0));UpdateStats();frames=0;frameTimes.Clear();
    }
    private void BuildComparison()
    {
        comparisonRoot=new Node3D { Visible=false };AddChild(comparisonRoot);
        var wireMaterial=new ShaderMaterial { Shader=new Shader { Code="shader_type spatial; render_mode wireframe,unshaded,cull_disabled; void fragment(){ALBEDO=vec3(0.28,0.42,0.44);}" } };
        comparisonRoot.AddChild(new MeshInstance3D { Mesh=new BoxMesh { Size=new Vector3(24,14,80) },MaterialOverride=wireMaterial });
        comparisonRoot.AddChild(new MeshInstance3D { Position=new Vector3(-15,0,35),Mesh=new CapsuleMesh { Radius=.25f,Height=1.8f },MaterialOverride=new StandardMaterial3D { AlbedoColor=new Color("bb9c68") } });
        comparisonRoot.AddChild(new Label3D { Text="80 m reference\n1.8 m human at corner",Position=new Vector3(0,10,0),FontSize=36,PixelSize=.03f,Billboard=BaseMaterial3D.BillboardModeEnum.Enabled });
    }
    private void SetLighting(int value)
    {key.LightColor=new Color(value==1?"e3ba8e":value==2?"99b9dc":"e1e9ee");key.LightEnergy=value==3?3:1.9f;fill.LightEnergy=value==2?.2f:.6f;world.Environment.AmbientLightEnergy=value==3?1:.7f;}
    private void UpdateStats()
    {
        if(actor==null)return;var info=actor.Info;var bounds=actor.Bounds.Size;
        stats.Text=$"{info.Role}\n\nLENGTH  {bounds.Z:0.0} m\nWIDTH  {bounds.X:0.0} m\nHEIGHT  {bounds.Y:0.0} m\n\nLOD0  {info.Triangles["LOD0"]:N0} tris\nLOD1  {info.Triangles["LOD1"]:N0} tris\nLOD2  {info.Triangles["LOD2"]:N0} tris\nActive: LOD{actor.Level}\n\nMeshes (all LODs): {actor.MeshCount}\nTurret rigs: {actor.TurretCount}\nHardpoints: {actor.HardpointCount}\nEngine sockets: {actor.EngineCount}\nLoad: {actor.ImportMilliseconds:0.0} ms\n\nNo gameplay balance is stored\nin these visual model assets.";
    }
    public override void _Process(double delta)
    {
        if(actor==null)return;frames++;var length=actor.Info.Length;
        camera.Position=new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*length*zoom;camera.LookAt(Vector3.Zero);
        if(automaticLod)actor.SetLevel(zoom>8?actor.LevelCount-1:zoom>5?2:zoom>2.5?1:0);UpdateStats();
        if(preview&&frames==80)Capture();
        if(controlsPreview)
        {
            if(frames==40){engines.ButtonPressed=true;weapons.ButtonPressed=true;paint.Color=new Color("681f26");customPaint=paint.Color;actor.SetPaint(customPaint);}
            if(frames==80)Capture("hangar-paint-preview.png",false);
            if(frames==100)wire.ButtonPressed=true;
            if(frames==140)Capture("hangar-wire-preview.png",false);
            if(frames==160){wire.ButtonPressed=false;collision.ButtonPressed=true;comparison.ButtonPressed=true;SetLighting(2);}
            if(frames==200)Capture("hangar-collision-preview.png",true);
        }
        if(benchmark)
        {
            yaw+=(float)delta*.15f;if(frames>40)frameTimes.Add(delta*1000);
            if(frames>=160)
            {
                var sorted=frameTimes.Order().ToArray();measurements.Add(new{id=actor.Info.Id,load_ms=actor.ImportMilliseconds,lod=actor.Level,mean_frame_ms=sorted.Average(),p95_frame_ms=sorted[(int)(sorted.Length*.95)],draw_calls=Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),rendered_primitives=Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame),video_memory_bytes=Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed)});
                NextBenchmark();
            }
        }
    }
    private void NextBenchmark()
    {
        benchmarkIndex++;if(benchmarkIndex>=benchmarkShips.Length){var folder=ProjectSettings.GlobalizePath("res://../../builds/asset_pipeline");Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"godot_gpu_benchmark.json"),JsonSerializer.Serialize(new{renderer=RenderingServer.GetCurrentRenderingMethod(),adapter=RenderingServer.GetVideoAdapterName(),vsync="disabled",warmup_frames=40,sample_frames=120,results=measurements},new JsonSerializerOptions{WriteIndented=true}));GD.Print("ASSET BENCHMARK PASS: "+measurements.Count+" ships");GetTree().Quit();return;}LoadShip(benchmarkShips[benchmarkIndex]);actor!.PreviewWeapons=true;actor.SetEngines(true);
    }
    private async void Capture(string filename="hangar-preview.png",bool quit=true)
    {await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);RenderingServer.ForceDraw(false);var path=ProjectSettings.GlobalizePath("res://../../builds/"+filename);GetViewport().GetTexture().GetImage().SavePng(path);GD.Print("HANGAR PREVIEW PASS: "+filename);if(quit)GetTree().Quit();}
    private void RunSmoke()
    {
        var results=new List<object>();
        try
        {
            foreach(var info in catalog.Ships)
            {
                LoadShip(info);if(Math.Abs(actor!.Bounds.Size.Z-info.Length)>.1f)throw new InvalidDataException($"Imported scale mismatch {info.Id}: {actor.Bounds.Size.Z} vs {info.Length}");
                foreach(var level in Enumerable.Range(0,actor.LevelCount))actor.SetLevel(level);
                if(info.Id=="TCD_Sentinel" && (actor.LevelCount!=4 || actor.TurretCount!=info.ExpectedTurretCount || actor.SocketWorld("MUZZLE_00")==actor.GlobalPosition))throw new InvalidDataException("Approved Sentinel rig/socket integration failed");
                actor.SetWireframe(true);actor.SetWireframe(false);actor.SetCollisions(true);actor.SetCollisions(false);actor.SetPaint(new Color("424839"));actor.SetPaint(null);actor.SetEngines(true);actor.PreviewWeapons=true;
                results.Add(new{id=info.Id,scale_m=actor.Bounds.Size.Z,hardpoints=actor.HardpointCount,turrets=actor.TurretCount,engines=actor.EngineCount,load_ms=actor.ImportMilliseconds});
            }
            var folder=ProjectSettings.GlobalizePath("res://../../builds/asset_pipeline");Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"godot_import_validation.json"),JsonSerializer.Serialize(results,new JsonSerializerOptions{WriteIndented=true}));
            GD.Print("ASSET SMOKE PASS: "+results.Count+" imports / metre scale / LODs / collision shapes / material controls / turret rigs");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
    public override void _Input(InputEvent input)
    {if(input is InputEventMouseMotion motion&&Input.IsMouseButtonPressed(MouseButton.Right)){yaw-=motion.Relative.X*.006f;pitch=Mathf.Clamp(pitch+motion.Relative.Y*.006f,-1.35f,1.35f);}if(input is InputEventMouseButton mouse&&mouse.Pressed){if(mouse.ButtonIndex==MouseButton.WheelUp)zoom=Mathf.Clamp(zoom*.88f,.35f,12);if(mouse.ButtonIndex==MouseButton.WheelDown)zoom=Mathf.Clamp(zoom/.88f,.35f,12);}}
    public override void _UnhandledInput(InputEvent input)
    {if(input is not InputEventKey keyEvent||!keyEvent.Pressed)return;switch(keyEvent.Keycode){case Key.Escape:GetTree().ChangeSceneToFile("res://Main.tscn");break;case Key.Key1:actor?.SetLevel(0);break;case Key.Key2:actor?.SetLevel(1);break;case Key.Key3:actor?.SetLevel(2);break;}}
}
