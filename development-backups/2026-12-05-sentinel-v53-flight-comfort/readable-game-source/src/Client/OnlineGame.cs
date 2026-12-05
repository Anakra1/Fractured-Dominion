using Godot;
using FracturedDominion.Core;
using FracturedDominion.Networking;
using NVector=System.Numerics.Vector3;

public partial class OnlineGame : Node3D
{
    private sealed class PilotVisual
    {
        public Node3D Root=null!;
        public ShipAssetActor Asset=null!;
        public Label3D Name=null!;
        public MeshInstance3D Beam=null!;
        public ShipReplica Replica=null!;
        public long Pulse;
        public double ShotTime;
    }
    private readonly FlightControls bindings=new();
    private readonly Dictionary<string,PilotVisual> pilots=new();
    private readonly Dictionary<string,Button> rows=new();
    private Content content=null!;
    private ShipAssetCatalog catalog=null!;
    private GameTransport? connection;
    private GameSnapshot? snapshot;
    private Simulation? replica;
    private Camera3D camera=null!;
    private SpaceEnvironmentVisuals spaceEnvironment=null!;
    private PirateVisual pirateVisual=null!;
    private CompactFlightUi? compactHud;
    private Control screen=null!;
    private VBoxContainer overview=null!;
    private PanelContainer actionsPanel=null!;
    private Label information=null!,notice=null!,targetName=null!,targetHealth=null!,targetState=null!;
    private ShipHud? hud;
    private CombatFeedback? feedback;
    private ShipEquipmentVisuals? equipment;
    private TargetSelectionOverlay? overlay;
    private InventoryWindow? inventory;
    private CharacterSkillsWindow? characterSkills;
    private FlightControlsScreen? controls;
    private Button recover=null!;
    private string selected="station",error="";
    private bool busy,leaving,automatic,reconnecting;
    private double networkClock,age;
    private Vector2 steering;
    private readonly FlightComfort comfort=new();
    private FlightMotionOverlay? motionOverlay;
    private float zoom=29,yaw=.6f,pitch=.4f;
    private int cameraMode,previousExternalCamera;
    private float firstPersonFov=60;
    private readonly FlightCamera flightCamera=new();
    private FlightInput automaticInput;
    private bool movementSeen;
    private string role="",run="";
    private Uri host=null!;
    private static Vector3 V(NVector value)=>new(value.X,value.Y,value.Z);
    private string Arg(string name,string fallback="")
    {var args=OS.GetCmdlineUserArgs();var index=Array.IndexOf(args,name);return index>=0&&index+1<args.Length?args[index+1]:fallback;}
    public override void _Ready()
    {
        host=new Uri("http://127.0.0.1:"+Arg("--game-port","5188")+"/");role=Arg("--online-test-role");run=Arg("--online-test-run");automatic=role.Length>0&&run.Length>0;
        content=Content.Load(Godot.FileAccess.GetFileAsString("res://data/system.json"));catalog=ShipAssetCatalog.Load();
        camera=new Camera3D {Current=true,Near=.5f,Far=4000000,Fov=58,Position=new Vector3(420,150,320)};AddChild(camera);camera.LookAt(Vector3.Zero);
        spaceEnvironment=new SpaceEnvironmentVisuals();AddChild(spaceEnvironment);spaceEnvironment.Initialise(content);spaceEnvironment.UpdateViewer(new Vector3(200,0,0),camera,0);
        pirateVisual=new PirateVisual();AddChild(pirateVisual);pirateVisual.Initialise();
        var canvas=new CanvasLayer();AddChild(canvas);screen=new Control {MouseFilter=Control.MouseFilterEnum.Ignore};canvas.AddChild(screen);screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var theme=new Theme {DefaultFontSize=16};var box=new StyleBoxFlat {BgColor=new Color("0d1b2ad9"),BorderColor=new Color("29485c"),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,ContentMarginLeft=14,ContentMarginRight=14,ContentMarginTop=10,ContentMarginBottom=10};
        theme.SetStylebox("panel","PanelContainer",box);theme.SetStylebox("normal","Button",box);var hover=(StyleBoxFlat)box.Duplicate();hover.BgColor=new Color("243c4b");theme.SetStylebox("hover","Button",hover);theme.SetColor("font_color","Label",new Color("c7deea"));screen.Theme=theme;
        ShowLogin();if(automatic)BeginAutomaticLogin();
    }
    private MeshInstance3D Mesh(Node3D parent,Mesh mesh,Vector3 position,string colour)
    {var node=new MeshInstance3D {Mesh=mesh,Position=position,MaterialOverride=new StandardMaterial3D {AlbedoColor=new Color(colour),Metallic=.6f,Roughness=.5f},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};parent.AddChild(node);return node;}
    private VBoxContainer Panel(float x,float y,float width)
    {var panel=new PanelContainer {Position=new Vector2(x,y),CustomMinimumSize=new Vector2(width,0)};screen.AddChild(panel);var column=new VBoxContainer();column.AddThemeConstantOverride("separation",10);panel.AddChild(column);return column;}
    private static Label Text(VBoxContainer parent,string text,int size=16)
    {var label=new Label {Text=text};label.AddThemeFontSizeOverride("font_size",size);parent.AddChild(label);return label;}
    private static Button Button(VBoxContainer parent,string text,Action action)
    {var button=new Button {Text=text,FocusMode=Control.FocusModeEnum.None};button.AddThemeFontSizeOverride("font_size",13);foreach(var state in new[]{"normal","hover","pressed"})button.AddThemeStyleboxOverride(state,new StyleBoxFlat {BgColor=new Color(state=="normal"?"101e29":"243c4b"),BorderColor=new Color("29485c"),BorderWidthBottom=1,ContentMarginTop=6,ContentMarginBottom=6,ContentMarginLeft=8,ContentMarginRight=8});parent.AddChild(button);button.Pressed+=action;return button;}
    private void ClearScreen(){foreach(var child in screen.GetChildren()){screen.RemoveChild(child);child.QueueFree();}}
    private void ShowLogin()
    {
        ClearScreen();var box=Panel(350,130,740);Text(box,"FRACTURED DOMINION / ONLINE TEST",28);Text(box,"Local gameplay host · Vesper / Aster Frontier",18);
        Text(box,"Use a different test account in each game window.\nThe host saves your pilot, position, equipment and damage.",16);
        var name=new LineEdit {PlaceholderText="Account name (3–24 letters/numbers)",MaxLength=24,Text=Arg("--login-name")};box.AddChild(name);
        var password=new LineEdit {PlaceholderText="Test password (at least 8 characters)",Secret=true,MaxLength=128};box.AddChild(password);
        notice=Text(box,"Start the gameplay host, then create an account or log in.",14);notice.AutowrapMode=TextServer.AutowrapMode.WordSmart;notice.CustomMinimumSize=new Vector2(650,55);
        Button(box,"LOG IN",()=>{var value=password.Text;password.Clear();Connect(name.Text,value,false,box);});
        Button(box,"CREATE TEST ACCOUNT & LOG IN",()=>{var value=password.Text;password.Clear();Connect(name.Text,value,true,box);});
        Button(box,"OFFLINE GAME",()=>GetTree().ChangeSceneToFile("res://Main.tscn"));
        Text(box,"Combat test: shared flight, target locking, weapons and damage.\nDocking and free test recovery are available; full station trading\nand the training opponent remain in offline play.",14);
    }
    private async void Connect(string name,string password,bool register,VBoxContainer? form)
    {
        if(PlaytestPaths.Isolated){notice.Text="Isolated playtests do not connect to your existing multiplayer accounts. Use OFFLINE GAME.";return;}
        if(busy)return;busy=true;if(form!=null)foreach(var button in form.GetChildren().OfType<Button>())button.Disabled=true;
        notice.Text="Connecting to gameplay host…";
        try
        {
            connection=await GameTransport.LoginAsync(host,new(name,password),register);var world=await connection.SnapshotAsync();Apply(world);BuildHud();busy=false;
            DisplayServer.WindowSetTitle("Fractured Dominion / Online / "+connection.Session.Name);
            if(automatic)RunOnlineTest();
        }
        catch(Exception ex)
        {
            error=ex is System.Net.Http.HttpRequestException or TaskCanceledException?"Gameplay host unavailable. Start Two-Players.cmd or Start-GameHost.cmd, then try again.":ex.Message;notice.Text=error;busy=false;
            connection?.Dispose();connection=null;if(form!=null&&GodotObject.IsInstanceValid(form))foreach(var button in form.GetChildren().OfType<Button>())button.Disabled=false;
            if(automatic){GD.PushError("ONLINE TEST FAILED: "+ex.Message);GetTree().Quit(1);}
        }
    }
    private async void BeginAutomaticLogin()
    {
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath($"res://../../builds/multiplayer-login-{role}.png"));
        Connect("test_"+role+"_"+run,"local-test-password",true,null);
    }
    private PilotVisual CreatePilot(ShipReplica state)
    {
        var root=new Node3D {Position=V(state.State.Position)};AddChild(root);var actor=new ShipAssetActor();root.AddChild(actor);var info=catalog.Ships.First(x=>x.Id=="TCD_Sentinel");actor.LoadAsset(info,catalog.Palettes[info.Faction]);actor.Scale=Vector3.One*WorldUnits.UnitsPerMetre;actor.SetWeaponHardware(true);actor.SetLevel(0);
        var name=new Label3D {Position=new Vector3(0,10,0),Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,FontSize=36,PixelSize=.015f,Modulate=new Color("9bd1dc")};root.AddChild(name);
        var beam=Mesh(this,new CylinderMesh {TopRadius=.14f,BottomRadius=.14f,Height=1},Vector3.Zero,"e99d70");beam.MaterialOverride=new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=new Color("ed9c70")};beam.Visible=false;
        return new() {Root=root,Asset=actor,Name=name,Beam=beam,Replica=state,Pulse=state.WeaponPulse};
    }
    private void Apply(GameSnapshot world)
    {
        if(snapshot!=null&&world.Tick<snapshot.Tick)return;
        foreach(var state in world.Ships)
        {
            if(!pilots.TryGetValue(state.Id,out var view)){view=CreatePilot(state);pilots.Add(state.Id,view);}
            else
            {
                if(state.Id!=world.SelfId&&NVector.Distance(state.State.Position,view.Replica.State.Position)>.02f)movementSeen=true;
                if(state.WeaponPulse>view.Pulse){view.ShotTime=.18;view.Pulse=state.WeaponPulse;}
                if(state.WeaponPulse<view.Pulse)view.Pulse=state.WeaponPulse;
                view.Replica=state;
            }
            view.Name.Text=state.State.Name+(state.State.Ship!.Hull<=0?" · DISABLED":state.State.Docked?" · DOCKED":"");
        }
        foreach(var id in pilots.Keys.Where(id=>!world.Ships.Any(x=>x.Id==id)).ToArray())
        {pilots[id].Root.QueueFree();pilots[id].Beam.QueueFree();pilots.Remove(id);if(rows.Remove(id,out var row)){overview.RemoveChild(row);row.QueueFree();}if(selected==id)selected="station";}
        snapshot=world;var self=world.Ships.Single(x=>x.Id==world.SelfId);
        replica??=new Simulation(content,self.State,presentationReplica:true);replica.ApplyReplica(self);replica.ApplyPirateReplica(world.Pirates?.FirstOrDefault());age=0;error="";
    }
    private void BuildHud()
    {
        ClearScreen();rows.Clear();var self=pilots[snapshot!.SelfId];var header=Panel(22,18,430);Text(header,"FRACTURED DOMINION / ONLINE",22);Text(header,"VESPER · ASTER FRONTIER · COMBAT TEST",13);
        var info=Panel(22,105,430);information=Text(info,"",16);notice=Text(info,"",13);notice.AutowrapMode=TextServer.AutowrapMode.WordSmart;notice.CustomMinimumSize=new Vector2(400,52);
        Button(info,"UNDOCK",()=>Command(new(CommandKind.Undock)));Button(info,"DOCK AT ASTER ANCHORAGE",()=>Command(new(CommandKind.Dock,"station")));
        recover=Button(info,"TEST RECOVERY / REPAIR",()=>Send(new(0,GameAction.Recover)));recover.TooltipText="Free test recovery when disabled or docked. Returns your pilot to the berth.";
        Button(info,"INVENTORY / LOADOUT",ToggleInventory);Button(info,"LOG OUT",()=>Logout());
        Button(info,"CHARACTER SKILLS [K]",ToggleCharacterSkills);
        Button(info,"TRANSFER EQUIPMENT",OpenTransfer);
        Text(info,$"{bindings.Name("mode")} manual / tactical · {bindings.Name("camera")} camera\n{bindings.Name("lock")} lock · 2 pulse laser · Space brake\nRMB steer (orbit view: rotate camera) · wheel zoom · F10 controls",13);
        overview=Panel(1090,18,325);Text(overview,"SYSTEM OVERVIEW / PILOTS",19);
        foreach(var location in content.Locations.Where(x=>x.Id!="drone"))rows[location.Id]=Button(overview,location.Name,()=>selected=location.Id);
        var actions=Panel(1090,510,325);Button(actions,"LOCK SELECTION",Lock);Button(actions,"RELEASE LOCK",()=>Command(new(CommandKind.UnlockTarget)));Button(actions,"APPROACH",()=>Command(new(CommandKind.Approach,selected)));Button(actions,"ORBIT",()=>Command(new(CommandKind.Orbit,selected)));Button(actions,"FOCUS SELECTION",FocusSelection);Button(actions,"JUMP TO DESTINATION",()=>Command(new(CommandKind.Jump,selected)));Button(actions,"STOP",()=>Command(new(CommandKind.Stop)));
        var card=Panel(530,18,380);targetName=Text(card,"NO TARGET LOCK",21);targetState=Text(card,"Select another pilot in the overview, then lock.",12);targetHealth=Text(card,"",13);
        actionsPanel=actions.GetParent<PanelContainer>();
        Button(card,"LOCK / UNLOCK SELECTED TARGET",Lock);
        overlay=new TargetSelectionOverlay();screen.AddChild(overlay);screen.MoveChild(overlay,0);overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        motionOverlay=new FlightMotionOverlay();screen.AddChild(motionOverlay);
        hud=new ShipHud();screen.AddChild(hud);hud.Initialise(replica!,ToggleModule,ToggleInventory,kind=>Command(new(kind)),false);hud.ModeRequested+=ToggleMode;hud.ControlsRequested+=OpenControls;hud.FirstPersonRequested+=ToggleFirstPerson;hud.ModuleKeyName=i=>bindings.Name("module"+i);
        equipment=new ShipEquipmentVisuals();AddChild(equipment);equipment.Initialise(self.Root,self.Asset);
        feedback=new CombatFeedback();AddChild(feedback);feedback.Initialise(replica!,screen,camera,self.Root,PlaytestPaths.File(automatic?".cache/online-audio-test.json":"settings/combat-audio.json"),new Vector2(22,575),new Vector2(22,220));
        compactHud=new CompactFlightUi();compactHud.Initialise(screen,hud,card.GetParent<PanelContainer>());screen.AddChild(compactHud);
    }
    private async void Send(GameRequest request)
    {
        if(connection==null||leaving)return;
        try{var result=await connection.SendAsync(request);if(!result.Accepted&&IsInsideTree())error=result.Status;}
        catch(Exception ex){if(IsInsideTree())error=ex.Message;}
    }
    private void Command(Command command)=>Send(new(0,GameAction.Command,command));
    private void ToggleModule(string slot)=>Command(new(CommandKind.ToggleModule,slot,ActionTarget:replica?.LockedTargetId));
    private void ToggleMode(){if(replica==null||replica.StationControlled||replica.IsJumping)return;ReleasePointer();if(cameraMode!=2){cameraMode=replica.ControlMode==FlightControlMode.Manual?1:0;zoom=cameraMode==1?70:27;}Send(new(0,GameAction.Mode,Mode:replica.ControlMode==FlightControlMode.Manual?FlightControlMode.Tactical:FlightControlMode.Manual));}
    private void Lock()=>Command(new(replica?.LockedTargetId==selected||replica?.LockingTargetId==selected?CommandKind.UnlockTarget:CommandKind.LockTarget,selected));
    private void ToggleFirstPerson(){ReleasePointer();if(cameraMode==2)cameraMode=previousExternalCamera;else{previousExternalCamera=cameraMode;cameraMode=2;}flightCamera.Reset();}
    private void FocusSelection(){var target=LocationFor(selected);if(target==null||replica==null)return;var direction=V(target.Position-replica.State.Position);if(direction.LengthSquared()<1)return;cameraMode=1;yaw=Mathf.Atan2(-direction.X,-direction.Z)+.5f;pitch=.4f;ReleasePointer();}
    private void ToggleInventory()
    {
        ReleasePointer();if(inventory!=null){screen.RemoveChild(inventory);inventory.QueueFree();inventory=null;return;}
        if(replica==null)return;inventory=new InventoryWindow();screen.AddChild(inventory);inventory.Initialise(replica,bindings.Name("inventory"));inventory.CloseRequested+=ToggleInventory;
    }
    private void ToggleCharacterSkills()
    {
        if(characterSkills!=null){screen.RemoveChild(characterSkills);characterSkills.QueueFree();characterSkills=null;return;}
        if(replica==null)return;ReleasePointer();characterSkills=new CharacterSkillsWindow();screen.AddChild(characterSkills);
        characterSkills.Initialise(()=>replica,request=>Send(new(0,GameAction.SkillTraining,Skill:request)));characterSkills.CloseRequested+=ToggleCharacterSkills;
    }
    private void OpenControls()
    {
        if(controls!=null)return;ReleasePointer();controls=new FlightControlsScreen();screen.AddChild(controls);controls.Initialise(bindings,comfort);controls.CloseRequested+=()=>{screen.RemoveChild(controls);controls.QueueFree();controls=null;};
    }
    private void ReleasePointer(){Input.MouseMode=Input.MouseModeEnum.Visible;steering=Vector2.Zero;}
    private FlightInput ReadInput(double elapsed)
    {
        if(automatic)return automaticInput;
        if(replica==null||!(CommandCentreGameBridge.RemoteControl||DisplayServer.WindowIsFocused())||inventory!=null||characterSkills!=null||controls!=null||transferPanel!=null){bindings.ReleaseAccessibleKeys();ReleasePointer();return default;}
        float Axis(string positive,string negative)=>(bindings.Held(positive)?1:0)-(bindings.Held(negative)?1:0);
        var mouse=FlightComfort.MouseRotation(steering,elapsed,comfort.Options);
        var rotation=new NVector(Axis("pitch_up","pitch_down")+mouse.X,Axis("yaw_left","yaw_right")+mouse.Y,Axis("roll_left","roll_right"));steering=Vector2.Zero;
        return FlightCamera.ViewInput(new(new NVector(Axis("right","left"),Axis("up","down"),Axis("reverse","forward")),rotation,bindings.Held("brake")),camera.Basis,new Quaternion(replica.State.OrientationX,replica.State.OrientationY,replica.State.OrientationZ,replica.State.OrientationW),cameraMode==2);
    }
    private async void Pump(FlightInput input,bool boost)
    {
        if(connection==null||busy||leaving)return;busy=true;
        try
        {
            if(replica?.ControlMode==FlightControlMode.Manual&&!replica.State.Docked)await connection.SendAsync(new(0,GameAction.Flight,Input:input,Boost:boost));
            var world=await connection.SnapshotAsync();if(!leaving&&IsInsideTree())Apply(world);
        }
        catch(Exception ex){if(IsInsideTree())error="Connection waiting for host: "+ex.Message;}
        finally{busy=false;}
    }
    public override void _Process(double delta)
    {
        if(connection==null)spaceEnvironment?.UpdateViewer(camera.Position,camera,delta);
        if(connection==null||snapshot==null||replica==null||hud==null||leaving)return;
        age+=delta;networkClock+=delta;if(networkClock>=.05&&!busy&&!reconnecting){var sampleSeconds=networkClock;networkClock=0;Pump(ReadInput(sampleSeconds),!automatic&&(CommandCentreGameBridge.RemoteControl||DisplayServer.WindowIsFocused())&&inventory==null&&characterSkills==null&&controls==null&&transferPanel==null&&bindings.Held("boost"));}
        var own=pilots[snapshot.SelfId];var alpha=1-Mathf.Exp(-(float)delta*12);
        foreach(var pair in pilots)
        {
            var view=pair.Value;var data=view.Replica;var goal=V(data.State.Position);
            view.Root.Position=view.Root.Position.DistanceSquaredTo(goal)>100000?goal:view.Root.Position.Lerp(goal,alpha);
            var orientation=new Quaternion(data.State.OrientationX,data.State.OrientationY,data.State.OrientationZ,data.State.OrientationW);view.Root.Quaternion=view.Root.Quaternion.Slerp(orientation,alpha);
            view.Asset.Visible=!data.State.Docked&&data.JumpPhase!=JumpPhase.Transit&&!(pair.Key==snapshot.SelfId&&cameraMode==2);view.Name.Visible=pair.Key!=snapshot.SelfId;
            view.Asset.SetEngines(!data.State.Docked&&data.Velocity.Length()>.2f);
            view.Asset.AimWeaponsAt(data.Locked!=null&&LocationFor(data.Locked) is {} aim?V(aim.Position):null);
            view.ShotTime=Math.Max(0,view.ShotTime-delta);view.Beam.Visible=pair.Key!=snapshot.SelfId&&view.ShotTime>0;
            if(view.Beam.Visible)
            {
                var start=view.Asset.SocketWorld("MUZZLE_00");var end=V(data.Impact);var direction=end-start;
                if(direction.LengthSquared()>.01f)view.Beam.Transform=new Transform3D(new Basis(new Quaternion(Vector3.Up,direction.Normalized()))*new Basis(Vector3.Right,Vector3.Up*direction.Length(),Vector3.Back),(start+end)/2);
            }
            if(!rows.ContainsKey(pair.Key))rows[pair.Key]=Button(overview,"",()=>selected=pair.Key);
            rows[pair.Key].Text=$"{data.State.Name}{(pair.Key==snapshot.SelfId?" (YOU)":"")} · {WorldUnits.Distance(NVector.Distance(replica.State.Position,data.State.Position))}\n{(data.State.Docked?"DOCKED":data.State.Ship!.Hull<=0?"DISABLED":"IN SPACE")}";
        }
        var focus=own.Root.Position;
        var mounted=cameraMode==2;
        camera.Fov=mounted?firstPersonFov:58;hud.SetFirstPerson(mounted,bindings.Name("first_person"));
        flightCamera.Update(camera,own.Root.Transform,mounted?2:cameraMode==0?0:1,zoom,yaw,pitch,delta,options:comfort.Options);
        motionOverlay?.UpdateFlight(camera,own.Root.Position,V(replica.Velocity),replica.LinearStoppingDistance,new Rect2(390,120,Mathf.Max(120,screen.Size.X-760),Mathf.Max(120,screen.Size.Y-430)),comfort.Options.VelocityIndicator&&!replica.State.Docked&&!replica.IsJumping);
        spaceEnvironment!.UpdateViewer(focus,camera,delta);
        pirateVisual.Update(replica.Pirate,delta,replica.DrivePhase!=JumpPhase.Transit,mounted&&replica.Pirate?.Target==snapshot.SelfId);
        if(replica.Pirate is {} pirate&&rows.TryGetValue(PirateController.Id,out var pirateRow))pirateRow.Text=$"MARAUDER PIRATE · {WorldUnits.Distance(NVector.Distance(replica.State.Position,pirate.Position))}\n{pirate.Behaviour}";
        overview.GetParent<PanelContainer>().Position=new Vector2(screen.Size.X-350,18);
        actionsPanel.Position=new Vector2(screen.Size.X-350,510);
        targetName.GetParent().GetParent<PanelContainer>().Position=new Vector2(screen.Size.X*.5f-190,18);
        foreach(var row in rows)
        {
            var colour=row.Key==selected?"204452":row.Key==replica.LockedTargetId?"163830":"101e29";
            row.Value.AddThemeStyleboxOverride("normal",new StyleBoxFlat {BgColor=new Color(colour),ContentMarginLeft=7,ContentMarginTop=4,ContentMarginBottom=4});row.Value.AddThemeFontSizeOverride("font_size",13);
        }
        var selectedInfo=LocationFor(selected);var lockId=replica.LockingTargetId??replica.LockedTargetId;var lockedInfo=lockId==null?null:LocationFor(lockId);
        if(selectedInfo!=null)overlay!.SetTargets(camera,V(selectedInfo.Position),selectedInfo.Radius,selectedInfo.Name,lockedInfo!=null?V(lockedInfo.Position):null,lockedInfo?.Radius??0,lockedInfo?.Name??"",selected==lockId,replica.LockingTargetId!=null,replica.LockProgress);
        targetName.Text=lockedInfo?.Name.ToUpperInvariant()??"NO TARGET LOCK";
        overlay!.SetNavigation(replica.StationControlled?V(replica.Destination):null,$"{replica.StationPhase} / {replica.DockingBayId} / {WorldUnits.Distance(replica.StationRouteRemaining)}");
        targetState.Text=lockedInfo==null?"Select another pilot, then lock.":replica.LockingTargetId!=null?$"ACQUIRING · {replica.LockProgress*100:0}%":$"TARGET LOCKED · {WorldUnits.Distance(NVector.Distance(replica.State.Position,lockedInfo.Position))}";
        var lockedShip=lockId==null?null:snapshot.Ships.FirstOrDefault(x=>x.Id==lockId);
        targetHealth.Text=lockedShip==null?"":$"SHIELD {lockedShip.State.Ship!.Shield:0}  ·  ARMOUR {lockedShip.State.Ship.Armour:0}\nHULL {lockedShip.State.Ship.Hull:0}";
        if(lockId==PirateController.Id&&replica.Pirate is {} enemy)targetHealth.Text=$"SHIELD {enemy.Shield:0} · ARMOUR {enemy.Armour:0}\nHULL {enemy.Hull:0} · {enemy.Behaviour}";
        information.Text=$"{replica.State.Name} / SENTINEL\n{(replica.State.Docked?"DOCKED":replica.Mode.ToUpperInvariant())} · {snapshot.Ships.Length} pilots · {(age>1?"WAITING":"CONNECTED")}";
        notice.Text=age>1?"CONNECTION LOST · Waiting to reconnect.":error.Length>0?error:replica.Status;
        recover.Disabled=!replica.State.Docked&&replica.Ship.Hull>0;
        hud.Refresh();hud.SaveFeedback("HOST AUTOSAVE · ONLINE");inventory?.View.Refresh();equipment!.Update(replica,delta,mounted);feedback!.Update(delta,automatic||DisplayServer.WindowIsFocused(),own.Asset.SocketWorld("MUZZLE_00"));
    }
    private Location? LocationFor(string id)
    {
        if(id==PirateController.Id&&replica?.Pirate is {} enemy)return new(id,enemy.Name,"Hostile pirate",enemy.Position.X,enemy.Position.Y,enemy.Position.Z,7);
        var pilot=snapshot?.Ships.FirstOrDefault(x=>x.Id==id);if(pilot!=null){var p=pilot.State.Position;return new(id,pilot.State.Name,"Player",p.X,p.Y,p.Z,6);}
        return content.Locations.FirstOrDefault(x=>x.Id==id);
    }
    public override void _Input(InputEvent input)
    {
        if(input is InputEventKey accessibleKey)bindings.ObserveKey(accessibleKey);
        if(controls!=null){if(input is InputEventKey key&&key.Pressed&&!key.Echo){controls.ReceiveKey(key);GetViewport().SetInputAsHandled();}return;}
        if(connection==null||replica==null)return;
        if(characterSkills!=null){if(input is InputEventKey closeSkills&&closeSkills.Pressed&&!closeSkills.Echo&&(closeSkills.Keycode==Key.Escape||GetViewport().GuiGetFocusOwner() is not LineEdit&&bindings.Matches("skills",closeSkills))){ToggleCharacterSkills();GetViewport().SetInputAsHandled();}return;}
        if(GetViewport().GuiGetFocusOwner() is not LineEdit&&input is InputEventKey openSkills&&openSkills.Pressed&&!openSkills.Echo&&bindings.Matches("skills",openSkills)){ToggleCharacterSkills();GetViewport().SetInputAsHandled();return;}
        if(transferPanel!=null){if(input is InputEventKey transferClose&&transferClose.Pressed&&transferClose.Keycode==Key.Escape){CloseTransfer();GetViewport().SetInputAsHandled();}return;}
        if(input is InputEventKey toggle&&toggle.Pressed&&!toggle.Echo&&bindings.Matches("inventory",toggle)){ToggleInventory();GetViewport().SetInputAsHandled();return;}
        if(inventory!=null){if(input is InputEventKey close&&close.Pressed&&close.Keycode==Key.Escape){ToggleInventory();GetViewport().SetInputAsHandled();}return;}
        if(input is InputEventMouseButton mouse)
        {
            if(mouse.ButtonIndex==MouseButton.Right){if(mouse.Pressed&&replica.ControlMode==FlightControlMode.Manual&&cameraMode!=1){if(!CommandCentreGameBridge.IsRemote(input))Input.MouseMode=Input.MouseModeEnum.Captured;}else if(!mouse.Pressed)ReleasePointer();}
            if(mouse.Pressed&&mouse.ButtonIndex==MouseButton.WheelUp){if(cameraMode==2)firstPersonFov=Math.Clamp(firstPersonFov-3*comfort.Options.ZoomSensitivity,40,80);else zoom=Math.Clamp(zoom*comfort.WheelFactor,18,1400);}
            if(mouse.Pressed&&mouse.ButtonIndex==MouseButton.WheelDown){if(cameraMode==2)firstPersonFov=Math.Clamp(firstPersonFov+3*comfort.Options.ZoomSensitivity,40,80);else zoom=Math.Clamp(zoom/comfort.WheelFactor,18,1400);}
        }
        if(input is InputEventMouseMotion motion&&Input.IsMouseButtonPressed(MouseButton.Right))
        {if(replica.ControlMode==FlightControlMode.Manual&&cameraMode!=1)steering+=motion.Relative;else{cameraMode=1;yaw-=motion.Relative.X*.006f*comfort.Options.OrbitSensitivity;pitch=Math.Clamp(pitch+motion.Relative.Y*.006f*comfort.Options.OrbitSensitivity,-1.45f,1.45f);}}
    }
    public override void _UnhandledInput(InputEvent input)
    {
        if(connection==null||replica==null||controls!=null||inventory!=null||transferPanel!=null)return;
        if(input is InputEventMouseButton mouse&&mouse.Pressed&&mouse.ButtonIndex==MouseButton.Left)
        {
            if(replica.Pirate is {Alive:true} enemy&&!camera.IsPositionBehind(V(enemy.Position))&&camera.UnprojectPosition(V(enemy.Position)).DistanceTo(mouse.Position)<45){selected=PirateController.Id;return;}
            var nearest=pilots.Where(x=>!camera.IsPositionBehind(x.Value.Root.Position)).Select(x=>new {x.Key,Distance=camera.UnprojectPosition(x.Value.Root.Position).DistanceTo(mouse.Position)}).Where(x=>x.Distance<45).OrderBy(x=>x.Distance).FirstOrDefault();if(nearest!=null){selected=nearest.Key;return;}
            if(replica.ControlMode==FlightControlMode.Tactical){var origin=camera.ProjectRayOrigin(mouse.Position);var ray=camera.ProjectRayNormal(mouse.Position);if(Math.Abs(ray.Y)>.001f){var distance=(replica.State.Y-origin.Y)/ray.Y;if(distance>0){var point=origin+ray*distance;Command(new(CommandKind.Move,Destination:new NVector(point.X,point.Y,point.Z)));}}}return;
        }
        if(input is not InputEventKey key||!key.Pressed||key.Echo)return;
        if(key.Keycode==Key.Escape){Logout();return;}
        if(bindings.Matches("first_person",key))ToggleFirstPerson();else if(bindings.Matches("lock",key))Lock();else if(bindings.Matches("mode",key))ToggleMode();else if(bindings.Matches("undock",key))Command(new(CommandKind.Undock));
        else if(bindings.Matches("controls",key))OpenControls();else if(bindings.Matches("fitting",key))ToggleInventory();else if(bindings.Matches("camera",key)){ReleasePointer();cameraMode=(cameraMode+1)%(replica.ControlMode==FlightControlMode.Manual?3:2);}
        else if(bindings.Matches("assist",key))Send(new(0,GameAction.Assist,Assist:!replica.FlightAssist));
        else if(bindings.Matches("jump",key))Command(new(CommandKind.Jump,selected));
        else if(bindings.Matches("focus",key)&&replica.ControlMode==FlightControlMode.Tactical)FocusSelection();
        else
        {
            for(var i=1;i<=6;i++)if(bindings.Matches("module"+i,key)){ToggleModule(replica.Equipment.Slots[i-1].Id);return;}
            if(replica.ControlMode==FlightControlMode.Tactical)
            {
                if(bindings.Matches("approach",key))Command(new(CommandKind.Approach,selected));else if(bindings.Matches("orbit",key))Command(new(CommandKind.Orbit,selected));else if(bindings.Matches("stop",key))Command(new(CommandKind.Stop));else if(bindings.Matches("dock",key))Command(new(CommandKind.Dock,"station"));
            }
        }
    }
    private async void Logout(bool quit=false)
    {
        if(leaving)return;leaving=true;ReleasePointer();feedback?.Shutdown();
        if(connection!=null){try{await connection.LogoutAsync();}catch{}connection.Dispose();connection=null;}
        if(!IsInsideTree())return;if(quit)GetTree().Quit();else GetTree().ChangeSceneToFile("res://OnlineGame.tscn");
    }
    public override void _ExitTree(){leaving=true;ReleasePointer();bindings.Dispose();connection?.Dispose();}
    private async void RunOnlineTest()
    {
        try
        {
            async Task Require(GameRequest request){var ack=await connection!.SendAsync(request);if(!ack.Accepted)throw new InvalidOperationException(ack.Status);}
            await Require(new(0,GameAction.Command,new(CommandKind.Undock)));
            var departureDeadline=DateTime.UtcNow.AddSeconds(90);
            while((replica!.State.Docked||replica.StationControlled)&&DateTime.UtcNow<departureDeadline)await Task.Delay(50);
            var until=DateTime.UtcNow.AddSeconds(20);
            while(snapshot!.Ships.Count(x=>!x.State.Docked)<2&&DateTime.UtcNow<until)await Task.Delay(50);
            if(snapshot.Ships.Length!=2)throw new InvalidOperationException("Two pilots did not join.");
            automaticInput=new(new NVector(0,0,-1),NVector.Zero);await Task.Delay(1100);automaticInput=new(NVector.Zero,NVector.Zero,true);await Task.Delay(750);automaticInput=default;
            var other=snapshot.Ships.Single(x=>x.Id!=snapshot.SelfId).Id;selected=other;FocusSelection();
            await Require(new(0,GameAction.Command,new(CommandKind.LockTarget,other)));until=DateTime.UtcNow.AddSeconds(5);
            while(replica!.LockedTargetId!=other&&DateTime.UtcNow<until)await Task.Delay(50);
            if(replica!.LockedTargetId!=other)throw new InvalidOperationException("Player target lock failed.");
            await Require(new(0,GameAction.Command,new(CommandKind.ToggleModule,"high2",ActionTarget:other)));until=DateTime.UtcNow.AddSeconds(8);
            while((snapshot!.Ships.Any(x=>x.DamagePulse<2)||!movementSeen)&&DateTime.UtcNow<until)await Task.Delay(50);
            if(snapshot!.Ships.Any(x=>x.DamagePulse<2)||!movementSeen)throw new InvalidOperationException("Movement or reciprocal damage did not replicate.");
            GD.Print($"ONLINE COMBAT {role.ToUpperInvariant()}: movement / lock / reciprocal damage / shields {string.Join(", ",snapshot.Ships.Select(x=>x.State.Name+":"+x.State.Ship!.Shield.ToString("0")))}");
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            var path=ProjectSettings.GlobalizePath($"res://../../builds/multiplayer-{role}.png");GetViewport().GetTexture().GetImage().SavePng(path);
            await Task.Delay(1200);await Require(new(0,GameAction.Command,new(CommandKind.Stop)));await Require(new(0,GameAction.Command,new(CommandKind.Dock,"station")));
            // Enlarged R04 station has a genuine internal approach (~31 s at normal speed).
            until=DateTime.UtcNow.AddSeconds(100);
            while((snapshot!.Ships.Length!=2||snapshot.Ships.Any(x=>!x.State.Docked))&&DateTime.UtcNow<until)await Task.Delay(50);
            if(snapshot!.Ships.Any(x=>!x.State.Docked)||snapshot.Ships.Length!=2)throw new InvalidOperationException("Both windows did not observe docking.");
            var expected=role=="alpha"?7:9;
            if(role=="alpha")await Require(new(0,GameAction.TransferItem,Recipient:other,ItemId:replica!.Ship.Hangar.First().Id));
            until=DateTime.UtcNow.AddSeconds(5);while(replica!.Ship.Hangar.Count!=expected&&DateTime.UtcNow<until)await Task.Delay(50);
            if(replica!.Ship.Hangar.Count!=expected)throw new InvalidOperationException("Owned equipment transfer did not replicate exactly once.");
            reconnecting=true;while(busy)await Task.Delay(20);
            var identity=snapshot.SelfId;await connection!.LogoutAsync();connection.Dispose();connection=await GameTransport.LoginAsync(host,new("test_"+role+"_"+run,"local-test-password"));Apply(await connection.SnapshotAsync());reconnecting=false;
            if(snapshot!.SelfId!=identity||!replica.State.Docked||replica.Ship.Hangar.Count!=expected)throw new InvalidOperationException("Reconnect lost pilot position or inventory.");
            await Require(new(0,GameAction.Command,new(CommandKind.Undock)));
            departureDeadline=DateTime.UtcNow.AddSeconds(90);
            while((replica!.State.Docked||replica.StationControlled)&&DateTime.UtcNow<departureDeadline)await Task.Delay(50);await Require(new(0,GameAction.Command,new(CommandKind.Jump,"belt")));
            var centre=content.Locations.First(x=>x.Id=="belt").Position;until=DateTime.UtcNow.AddSeconds(14);
            while((snapshot.Ships.Length!=2||snapshot.Ships.Any(x=>NVector.Distance(x.State.Position,centre)>40||x.JumpPhase!=JumpPhase.Idle))&&DateTime.UtcNow<until)await Task.Delay(50);
            if(snapshot.Ships.Length!=2||snapshot.Ships.Any(x=>NVector.Distance(x.State.Position,centre)>40||x.JumpPhase!=JumpPhase.Idle))throw new InvalidOperationException("Belt arrival did not agree between clients.");
            GD.Print($"ONLINE {role.ToUpperInvariant()} PASS: movement / target-distance / reciprocal fire-shields / docking / unique transfer / reconnect / inside-belt jump / owned hangar {expected}");
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath($"res://../../builds/multiplayer-belt-{role}.png"));
            await Task.Delay(1200);Logout(true);
        }
        catch(Exception ex){GD.PushError("ONLINE TEST FAILED: "+ex.Message);GetTree().Quit(1);}
    }
}
