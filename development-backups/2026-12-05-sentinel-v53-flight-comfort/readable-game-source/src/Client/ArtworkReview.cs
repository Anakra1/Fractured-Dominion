using Godot;
using FracturedDominion.Core;

public partial class ArtworkReview : Node3D
{
    private SpaceEnvironmentVisuals environment=null!;
    private Camera3D camera=null!;
    private Label info=null!;
    private float yaw=-2.5f,pitch=.28f,distance=420000;
    private bool dragging,automatic,neutral,approach,bayLights=true;
    private int profile,lod,inspectionZone;
    private double elapsed;
    private int captureIndex;
    private bool smoke,capture,capturing,skyOnly;
    private readonly string[] views={"perspective","front","side","top","bay-approach","bay-interior","lower-hub","control-tower","capital-dock"};
    private Vector3 dockBerth,dockThreshold,dockAxis;
    public override void _Ready()
    {
        var args=OS.GetCmdlineUserArgs();smoke=args.Contains("--artwork-smoke");capture=args.Contains("--artwork-capture");skyOnly=args.Contains("--sky-diagnostic");
        environment=new SpaceEnvironmentVisuals();AddChild(environment);environment.Initialise(Content.Load(Godot.FileAccess.GetFileAsString("res://data/system.json")));
        var port=Content.Load(Godot.FileAccess.GetFileAsString("res://data/system.json")).StationDocking!.Ports[0];
        dockBerth=new Vector3(port.Berth.X,port.Berth.Y,port.Berth.Z);dockThreshold=new Vector3(port.Threshold.X,port.Threshold.Y,port.Threshold.Z);dockAxis=(dockThreshold-dockBerth).Normalized();
        camera=new Camera3D {Current=true,Near=.3f,Far=4000000,Fov=55};AddChild(camera);
        var canvas=new CanvasLayer();AddChild(canvas);var panel=new PanelContainer {Position=new Vector2(22,22)};canvas.AddChild(panel);
        var column=new VBoxContainer();panel.AddChild(column);
        var title=new Label {Text="ASTER ANCHORAGE / 3D ART REVIEW"};title.AddThemeFontSizeOverride("font_size",23);column.AddChild(title);
        info=new Label();column.AddChild(info);
        column.AddChild(new Label {Text="RMB drag: orbit · Wheel: zoom · R: whole station · D: bay\nH: lower habitats / market / storage · U: control tower\n1–6: system sky · L: neutral / sun lighting · V: LOD\nB: bay worklights · O: auto orbit · Esc: game menu\nStation revision — awaiting your art review."});
        // True relative dimensions; these are static scale references, not extra players.
        AddReference("TCD_Sentinel",dockBerth+new Vector3(0,0,40),.15f);
        AddReference("TCD_Dreadguard",dockBerth+new Vector3(0,0,-220),.15f);
        if(skyOnly)
        {
            foreach(var node in GetChildren().OfType<Node3D>())if(node!=camera)node.Visible=false;
            var lighting=environment.GetChildren().OfType<WorldEnvironment>().Single().Environment;
            lighting.SsrEnabled=false;lighting.SsaoEnabled=false;lighting.GlowEnabled=false;
        }
        if(smoke)Validate();
    }
    private void AddReference(string id,Vector3 position,float scale)
    {
        var spec=ShipAssetCatalog.Load().Ships.First(x=>x.Id==id);
        var actor=new ShipAssetActor();AddChild(actor);actor.LoadAsset(spec,ShipAssetCatalog.Load().Palettes[spec.Faction]);actor.Position=position;actor.Scale=Vector3.One*scale;actor.SetLevel(0);
        var label=new Label3D {Text=id=="TCD_Sentinel"?"FRIGATE / 80 m":"BATTLESHIP / 1,000 m",Position=position+Vector3.Up*(id=="TCD_Sentinel"?8:35),PixelSize=.15f,FontSize=32,Billboard=BaseMaterial3D.BillboardModeEnum.Enabled};AddChild(label);
    }
    private void Validate()
    {
        try
        {
            var model=environment.Station.Model;var bounds=new Aabb();var first=true;
            foreach(var mesh in model.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
            {
                if(!mesh.IsVisibleInTree())continue;
                var box=mesh.GlobalTransform*mesh.GetAabb();bounds=first?box:bounds.Merge(box);first=false;
            }
            if(first||Math.Max(bounds.Size.X,bounds.Size.Z)<300000||Math.Max(bounds.Size.X,bounds.Size.Z)>500000)throw new InvalidOperationException("Station scale/import bounds incorrect: "+bounds);
            foreach(var profile in EnvironmentProfiles.Load().Profiles)environment.SetProfile(profile.Id);
            foreach(var level in Enumerable.Range(0,3))
            {
                environment.Station.SetLod(level);if(environment.Station.Lod!=level)throw new InvalidOperationException("Station LOD failed.");
                var section=model.FindChild("LOD"+level,true,false) as Node3D??throw new InvalidOperationException("Missing LOD");
                var size=environment.Station.BoundsOf(section).Size;
                if(Math.Max(size.X,size.Z)<300000||Math.Max(size.X,size.Z)>500000)throw new InvalidOperationException($"Station LOD{level} scale incorrect: {size}");
                GD.Print($"STATION IMPORT SCALE PASS: LOD{level} {size}");
            }
            if(model.FindChildren("INTERNAL_DOCK_*","Node3D",true,false).Count<18)throw new InvalidOperationException("Missing internal station docking sockets.");
            if(environment.Station.WorklightCount<4||environment.Station.BeaconCount<16)throw new InvalidOperationException("Missing station worklights/beacons");
            if(ShipAssetActor.Descendants(model).OfType<MeshInstance3D>().Any(x=>x.Name.ToString().StartsWith("COLLISION")&&x.IsVisibleInTree()))throw new InvalidDataException("Authoring proxy appeared in station render");
            var ports=Content.Load(Godot.FileAccess.GetFileAsString("res://data/system.json")).StationDocking!.Ports;
            for(int i=0;i<ports.Length;i++)
            {
                var socket=model.FindChild($"INTERNAL_DOCK_{i:00}_BERTH",true,false) as Node3D??throw new InvalidDataException("Missing berth socket");
                var expected=new Vector3(ports[i].Berth.X,ports[i].Berth.Y,ports[i].Berth.Z);
                if(socket.GlobalPosition.DistanceTo(expected)>.1f)throw new InvalidDataException("Docking route/model transform mismatch: "+ports[i].Id);
            }
            GD.Print($"ARTWORK SMOKE PASS: 200x assembled station / control tower / lower districts / three LODs / internal docking sockets / worklights {environment.Station.WorklightCount} / flashing beacons {environment.Station.BeaconCount} / bounds {bounds.Size} scene units");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError("ARTWORK SMOKE FAILED: "+ex);GetTree().Quit(1);}
    }
    public override void _Process(double delta)
    {
        if(smoke)return;elapsed+=delta;
        if(capture)
        {
            if(captureIndex>=views.Length){GetTree().Quit();return;}
            yaw=captureIndex==1?0:captureIndex==2?Mathf.Pi*.5f:-2.5f;pitch=captureIndex==3?1.5f:.28f;distance=420000;
        }
        if(automatic)yaw+=(float)delta*.07f;
        var focus=approach?dockBerth:inspectionZone==1?new Vector3(0,-50000,0):inspectionZone==2?new Vector3(0,60000,0):Vector3.Zero;
        camera.Position=focus+new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*distance;camera.LookAt(focus);
        if(capture&&captureIndex>=4)
        {
            if(captureIndex==4){camera.Position=dockThreshold+dockAxis*6000+Vector3.Up*1500;focus=dockBerth;}
            if(captureIndex==5){camera.Position=dockThreshold-dockAxis*50;focus=dockBerth;}
            if(captureIndex==6){camera.Position=new Vector3(120000,-90000,150000);focus=new Vector3(0,-50000,0);}
            if(captureIndex==7){camera.Position=new Vector3(90000,100000,120000);focus=new Vector3(0,60000,0);}
            if(captureIndex==8){camera.Position=dockThreshold+dockAxis*1000+Vector3.Up*150;focus=dockBerth;}
            camera.LookAt(focus);
        }
        environment.UpdateViewer(camera.Position,camera,delta);environment.Station.SetLod(lod);
        if(skyOnly){environment.Station.Visible=false;environment.StationActivity.Visible=false;}
        info.Text=$"2,120 km outer ring · upper control tower · lower habitats / market / storage\nInternal bays: 500 / 340 km wide × 198 km high · 80 m Sentinel / 1,000 m battleship references\n{EnvironmentProfiles.Load().Profiles[profile].Name} · LOD {lod} · {Engine.GetFramesPerSecond()} FPS";
        if(capture&&elapsed>2&&!capturing)Capture();
    }
    private async void Capture()
    {
        capturing=true;await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var folder=ProjectSettings.GlobalizePath("res://../../builds/artwork-pack-01");System.IO.Directory.CreateDirectory(folder);
        GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(folder,views[captureIndex]+".png"));
        GD.Print($"ARTWORK FRAME {views[captureIndex]}: {GetViewport().GetTexture().GetWidth()}x{GetViewport().GetTexture().GetHeight()} / FPS {Engine.GetFramesPerSecond()} / draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} / primitives {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)}");
        if(skyOnly){GetTree().Quit();return;}
        captureIndex++;elapsed=0;capturing=false;
    }
    public override void _UnhandledInput(InputEvent input)
    {
        if(input is InputEventMouseButton mouse){if(mouse.ButtonIndex==MouseButton.Right)dragging=mouse.Pressed;if(mouse.Pressed&&mouse.ButtonIndex==MouseButton.WheelUp)distance=Math.Max(10,distance*.88f);if(mouse.Pressed&&mouse.ButtonIndex==MouseButton.WheelDown)distance=Math.Min(1000000,distance*1.12f);}
        if(input is InputEventMouseMotion motion&&dragging){yaw-=motion.Relative.X*.005f;pitch=Math.Clamp(pitch+motion.Relative.Y*.005f,-1.5f,1.5f);}
        if(input is not InputEventKey key||!key.Pressed||key.Echo)return;
        if(key.Keycode>=Key.Key1&&key.Keycode<=Key.Key6){profile=(int)(key.Keycode-Key.Key1);environment.SetProfile(EnvironmentProfiles.Load().Profiles[profile].Id);}
        if(key.Keycode==Key.O)automatic=!automatic;
        if(key.Keycode==Key.D){approach=!approach;distance=approach?6000:420000;yaw=1.4f;pitch=.1f;}
        if(key.Keycode==Key.R){approach=false;inspectionZone=0;distance=420000;yaw=-2.5f;pitch=.28f;}
        if(key.Keycode==Key.H){approach=false;inspectionZone=1;distance=220000;yaw=.8f;pitch=-.3f;}
        if(key.Keycode==Key.U){approach=false;inspectionZone=2;distance=120000;yaw=.65f;pitch=.22f;}
        if(key.Keycode==Key.B){bayLights=!bayLights;environment.Station.SetWorklights(bayLights);}
        if(key.Keycode==Key.L){neutral=!neutral;environment.SetNeutralLighting(neutral);}
        if(key.Keycode==Key.V)lod=(lod+1)%3;
        if(key.Keycode==Key.Escape)GetTree().ChangeSceneToFile("res://Main.tscn");
    }
}
