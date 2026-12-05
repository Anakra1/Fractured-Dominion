using Godot;
using FracturedDominion.Core;
using NVector=System.Numerics.Vector3;

public partial class Main
{
    private readonly FlightControls bindings=new();
    private readonly FlightComfort comfort=new();
    private FlightMotionOverlay? motionOverlay;
    private FlightControlsScreen? controlsScreen;
    private Vector2 steering;
    private Vector3 previousFlightPosition;
    private Quaternion previousFlightRotation=Quaternion.Identity;
    private bool cameraInitialised,boostOwned,boostHeldLast,flightInputSmoke;
    private int manualCamera;
    private int previousExternalCamera;
    private bool previousCombatCamera,previousWideCombatCamera;
    private float firstPersonFov=60;
    private readonly FlightCamera flightCamera=new();
    private Label controlHint=null!;
    private bool manualFlightPreview;
    private CharacterState FlightTestPilot(string name)=>new() {Name=name,Docked=false,StationLayoutVersion=content.StationDocking?.LayoutVersion??0,Position=content.StationDocking?.Ports[0].Approach.Position??System.Numerics.Vector3.Zero};
    private void ReleaseFlightPointer(){Input.MouseMode=Input.MouseModeEnum.Visible;steering=Vector2.Zero;}
    public override void _ExitTree(){ReleaseFlightPointer();bindings.Dispose();}
    private static Quaternion RenderRotation(System.Numerics.Quaternion q)=>new(q.X,q.Y,q.Z,q.W);
    private void InitialiseFlightPresentation()
    {
        previousFlightPosition=V(simulation!.State.Position);previousFlightRotation=RenderRotation(simulation.Orientation);cameraInitialised=false;
        controlHint=new Label {Position=new Vector2(472,18),Size=new Vector2(600,70),AutowrapMode=TextServer.AutowrapMode.WordSmart,MouseFilter=Control.MouseFilterEnum.Ignore};controlHint.AddThemeFontSizeOverride("font_size",12);controlHint.AddThemeColorOverride("font_color",new Color("89a5b3"));screen.AddChild(controlHint);
    }
    public override void _PhysicsProcess(double delta)
    {
        if(simulation==null)return;
        var sim=simulation;previousFlightPosition=V(sim.State.Position);previousFlightRotation=RenderRotation(sim.Orientation);
        PollFlightInput(delta);
        PrepareCameraReview(delta);
        if(sentinelCapture)sim.SetManualInput(new(new NVector(0,0,-.55f),default));
        sim.Tick(delta);
        if(beltPlaytest&&!sim.IsJumping&&NVector.Distance(sim.State.Position,sim.Find("belt").Position)<40){beltPlaytest=false;sim.SetControlMode(FlightControlMode.Manual);zoom=27;cameraInitialised=false;}
        if(preview&&(targetPreview||previewHud)&&sim.LockedTargetId=="drone"&&!sim.IsModuleActive("high2")&&sim.WeaponPulse<2)ToggleModule("high2");
        if(previousFlightPosition.DistanceTo(V(sim.State.Position))>500)previousFlightPosition=V(sim.State.Position);
        AutosaveIfDue(delta);SyncDockingScreen();UpdateHud();
        if(sim.IsJumping)jumpPhasesSeen.Add(sim.DrivePhase);
        if(smoke)Smoke(delta);
        TickPiratePlaytest(delta);
        TickSentinelCapture(delta);
        TickStationDockCapture(delta);TickStationNavigationReview(delta);
        if(preview)
        {
            previewTime+=delta;
            if(manualFlightPreview)RunManualPreview(delta);
            if(!captured&&(immersionPreview!=null?previewTime>3:servicesPreview!=null?previewTime>2:targetPreview?sim.WeaponPulse>=2&&sim.TrainingWeaponPulse>0&&equipmentVisuals.EnemyShotVisible:controlsPreview?previewTime>2:manualFlightPreview?previewTime>6:previewFitting?previewTime>2:previewHud?sim.WeaponPulse>=2:previewArrival?sim.DrivePhase==JumpPhase.Arrival&&sim.JumpProgress>.35f:previewJump?sim.DrivePhase==JumpPhase.Transit&&sim.JumpProgress>.4f:sim.Mode=="Stopped"&&previewTime>3)){captured=true;CapturePreview();}
        }
    }
    private void PollFlightInput(double elapsed=1.0/60)
    {
        if(simulation==null)return;var sim=simulation;
        var available=chat?.IsTyping!=true&&characterSkills==null&&fittingScreen==null&&controlsScreen==null&&inventoryWindow==null&&stationScreen==null&&(smoke||CommandCentreGameBridge.RemoteControl||DisplayServer.WindowIsFocused());
        if(sim.ControlMode!=FlightControlMode.Manual||!available||sim.State.Docked||sim.IsJumping)
        {bindings.ReleaseAccessibleKeys();sim.SetManualInput(default);ReleaseFlightPointer();ReleaseOwnedBoost();return;}
        if(cameraReview||manualFlightPreview||(smoke&&!flightInputSmoke))return;
        float Axis(string positive,string negative)=>(bindings.Held(positive)?1:0)-(bindings.Held(negative)?1:0);
        var thrust=new NVector(Axis("right","left"),Axis("up","down"),Axis("reverse","forward"));
        var mouse=FlightComfort.MouseRotation(steering,elapsed,comfort.Options);
        var rotation=new NVector(Axis("pitch_up","pitch_down")+mouse.X,Axis("yaw_left","yaw_right")+mouse.Y,Axis("roll_left","roll_right"));
        steering=Vector2.Zero;sim.SetManualInput(FlightCamera.ViewInput(new(thrust,rotation,bindings.Held("brake")),camera.Basis,RenderRotation(sim.Orientation),manualCamera==2&&!combatCamera));
        var held=bindings.Held("boost");
        if(held&&!boostHeldLast&&!sim.IsModuleActive("propulsion")){ToggleModule("propulsion");boostOwned=sim.IsModuleActive("propulsion");}
        if(!held)ReleaseOwnedBoost();boostHeldLast=held;
    }
    private void ReleaseOwnedBoost(){if(boostOwned&&simulation?.IsModuleActive("propulsion")==true)ToggleModule("propulsion");boostOwned=false;boostHeldLast=false;}
    private void SwitchFlightMode()
    {
        if(simulation==null)return;ReleaseOwnedBoost();ReleaseFlightPointer();
        var next=simulation.ControlMode==FlightControlMode.Manual?FlightControlMode.Tactical:FlightControlMode.Manual;
        if(simulation.SetControlMode(next))
        {
            var firstPerson=manualCamera==2&&!combatCamera;
            manualCamera=firstPerson?2:next==FlightControlMode.Manual?0:1;
            if(!combatCamera||wideCombatCamera)zoom=next==FlightControlMode.Manual?27:70;
            UpdateHud();
        }
    }
    private void ToggleFirstPerson()
    {
        if(simulation==null)return;
        if(manualCamera==2&&!combatCamera)
        {manualCamera=previousExternalCamera;combatCamera=previousCombatCamera&&simulation.Pirate?.Alive==true;wideCombatCamera=previousWideCombatCamera;}
        else
        {previousExternalCamera=manualCamera;previousCombatCamera=combatCamera;previousWideCombatCamera=wideCombatCamera;manualCamera=2;combatCamera=false;wideCombatCamera=false;}
        ReleaseFlightPointer();cameraInitialised=false;
    }
    private void UpdateFlightPresentation(double delta)
    {
        if(simulation==null)return;var sim=simulation;var blend=(float)Engine.GetPhysicsInterpolationFraction();
        ship.Position=previousFlightPosition.Lerp(V(sim.State.Position),blend);ship.Quaternion=previousFlightRotation.Slerp(RenderRotation(sim.Orientation),blend);
        flightAsset?.SetEngines(!sim.State.Docked&&!sim.IsJumping&&NVector.Dot(sim.AppliedAcceleration,sim.Forward)>.03f);
        controlHint.Text=sim.ControlMode==FlightControlMode.Manual?$"MANUAL · {bindings.Name("mode")} tactical · {bindings.Name("camera")} camera · {(manualCamera==1&&!combatCamera?"RMB orbit / arrows steer":"RMB steer")}\n{bindings.Name("forward")}/{bindings.Name("reverse")} thrust · {bindings.Name("left")}/{bindings.Name("right")} strafe · {bindings.Name("roll_left")}/{bindings.Name("roll_right")} roll · {bindings.Name("up")}/{bindings.Name("down")} vertical\n{bindings.Name("brake")} brake · {bindings.Name("boost")} boost · ASSIST {(sim.FlightAssist?"ON":"OFF")} [{bindings.Name("assist")}] · {bindings.Name("lock")} lock · {bindings.Name("controls")} controls":$"TACTICAL · {bindings.Name("mode")} manual flight · {bindings.Name("approach")} approach · {bindings.Name("orbit")} orbit\n{bindings.Name("stop")} brake · {bindings.Name("jump")} jump · {bindings.Name("dock")} dock · RMB orbit camera\n{bindings.Name("lock")} lock · {bindings.Name("controls")} controls · {bindings.Name("fitting")} fitting · Enter chat";
        var mounted=manualCamera==2&&!combatCamera;
        if(mounted)controlHint.Text=$"FIRST PERSON · {(sim.ControlMode==FlightControlMode.Manual?"RMB steer":"TACTICAL AUTOPILOT")} · {bindings.Name("first_person")} external\n{bindings.Name("mode")} manual/tactical · wheel magnification · {bindings.Name("lock")} lock · fitted modules unchanged";
        camera.Fov=mounted?firstPersonFov:58;
        shipHud?.SetFirstPerson(mounted,bindings.Name("first_person"));
        ship.Visible=(!sim.State.Docked||content.StationDocking!=null)&&!mounted;
        if(!cameraInitialised){flightCamera.Reset();cameraInitialised=true;}
        flightCamera.Update(camera,ship.Transform,mounted?2:manualCamera==0?0:1,zoom,yaw,pitch,delta,
            combatCamera&&sim.Pirate is {Alive:true} enemy&&!sim.State.Docked?V(enemy.Position):null,combatZoom,CombatViewArea(),wideCombatCamera,comfort.Options,V(sim.AppliedAcceleration));
        motionOverlay?.UpdateFlight(camera,ship.Position,V(sim.Velocity),sim.LinearStoppingDistance,CombatViewArea(),comfort.Options.VelocityIndicator&&!sim.State.Docked&&!sim.IsJumping);

        if(sim.StationControlled)controlHint.Text=$"STATION CONTROL · {sim.StationPhase} · {sim.StationRouteProgress*100:0}%\nClearance {sim.DockingBayId} · {WorldUnits.Distance(sim.StationRouteRemaining)} remaining\nStop cancels the route · Manual flight returns after exit clearance";
    }
    private Rect2 CombatViewArea()
    {
        var size=GetViewport().GetVisibleRect().Size;
        var left=compactHud?.Collapsed==true?25:Mathf.Min(490,size.X*.34f);
        var right=compactHud?.Collapsed==true?25:Mathf.Min(370,size.X*.26f);
        return new Rect2(left,110,Mathf.Max(100,size.X-left-right),Mathf.Max(100,size.Y-420));
    }
    private void OpenControls()
    {
        if(controlsScreen!=null)return;ReleaseFlightPointer();chat?.BlurComposer();ReleaseOwnedBoost();simulation?.SetManualInput(default);
        controlsScreen=new FlightControlsScreen();screen.AddChild(controlsScreen);controlsScreen.Initialise(bindings,comfort);controlsScreen.CloseRequested+=CloseControls;
    }
    private void CloseControls(){if(controlsScreen==null)return;screen.RemoveChild(controlsScreen);controlsScreen.QueueFree();controlsScreen=null;}
    private bool HandleFlightKey(InputEventKey key)
    {
        if(simulation==null)return false;
        if(bindings.Matches("first_person",key)){ToggleFirstPerson();return true;}
        if(bindings.Matches("inventory",key)){ToggleInventory();return true;}
        if(bindings.Matches("controls",key)){OpenControls();return true;}
        if(bindings.Matches("mode",key)){SwitchFlightMode();return true;}
        if(bindings.Matches("camera",key)){combatCamera=false;ReleaseFlightPointer();manualCamera=(manualCamera+1)%(simulation.ControlMode==FlightControlMode.Manual?3:2);return true;}
        if(bindings.Matches("assist",key)){simulation.SetFlightAssist(!simulation.FlightAssist);return true;}
        if(bindings.Matches("fitting",key)){OpenFitting();return true;}
        if(bindings.Matches("undock",key)){Issue(CommandKind.Undock);return true;}
        if(bindings.Matches("jump",key)){Issue(CommandKind.Jump);return true;}
        if(bindings.Matches("lock",key)){ToggleTargetLock();return true;}
        if(bindings.Matches("mine",key)){if(!simulation.Asteroids.Any(x=>x.Id==selected))Select("belt");Issue(CommandKind.Mine);return true;}
        if(bindings.Matches("sell",key)){Issue(CommandKind.Sell);return true;}
        for(int i=1;i<=6;i++)if(bindings.Matches("module"+i,key)){ToggleModule(new[]{"high1","high2","shield","armour","propulsion","capacitor"}[i-1]);return true;}
        if(simulation.ControlMode==FlightControlMode.Manual)return false;
        if(bindings.Matches("approach",key))Issue(CommandKind.Approach);
        else if(bindings.Matches("orbit",key))Issue(CommandKind.Orbit);
        else if(bindings.Matches("stop",key))Issue(CommandKind.Stop);
        else if(bindings.Matches("legacy_jump",key))Issue(CommandKind.Jump);
        else if(bindings.Matches("dock",key)){Select("station");Issue(CommandKind.Dock);}
        else if(bindings.Matches("focus",key))zoom=selected!="ship"?Mathf.Clamp(NVector.Distance(simulation.State.Position,simulation.Find(selected).Position)*1.5f,40,1400):65;
        else return false;
        return true;
    }
    private void RunManualPreview(double delta)
    {
        simulation!.SetManualInput(new(new NVector(.1f,0,-.7f),new NVector(0,.15f,.06f)));
    }
    private void SmokeManualFlight()
    {
        FlightComfortChecks.Run(this,bindings);
        FlightCameraChecks.Run(this);
        var sim=simulation!;flightInputSmoke=true;
        var accessible=new InputEventKey {Keycode=bindings.Code("forward"),PhysicalKeycode=Key.Pause,Pressed=true};
        bindings.ObserveKey(accessible);
        if(!bindings.Held("forward")||!bindings.Matches("forward",accessible))throw new InvalidOperationException("Accessible keyboard press did not reach flight controls.");
        accessible.Pressed=false;bindings.ObserveKey(accessible);
        if(bindings.Held("forward"))throw new InvalidOperationException("Accessible keyboard release left thrust held.");
        accessible.Pressed=true;bindings.ObserveKey(accessible);bindings.ReleaseAccessibleKeys();
        if(bindings.Held("forward"))throw new InvalidOperationException("Accessible keys survived input isolation.");
        InputEventKey KeyEvent(string id,bool pressed=true)=>new(){Keycode=bindings.Code(id),PhysicalKeycode=bindings.Code(id),Pressed=pressed};
        void Hold(string id,bool pressed){if(pressed)Input.ActionPress(bindings.ActionName(id));else Input.ActionRelease(bindings.ActionName(id));}
        void Advance(int ticks){for(int i=0;i<ticks;i++){PollFlightInput();sim.Tick(1.0/60);}}
        try
        {
            Issue(CommandKind.Undock);if(sim.ControlMode!=FlightControlMode.Manual)_UnhandledInput(KeyEvent("mode"));
            if(sim.ControlMode!=FlightControlMode.Manual)throw new InvalidOperationException("Mode shortcut failed.");
            var origin=sim.State.Position;Hold("forward",true);Advance(90);Hold("forward",false);
            if(sim.CurrentSpeed<15||sim.State.Position==origin)throw new InvalidOperationException("Held manual thrust did not reach the simulation.");
            Hold("yaw_right",true);Advance(30);Hold("yaw_right",false);
            if(Math.Abs(sim.Orientation.Y)<.01)throw new InvalidOperationException("Manual steering did not rotate the ship.");
            chat!.FocusComposer();Hold("forward",true);PollFlightInput();
            if(sim.ManualInput.Thrust!=NVector.Zero)throw new InvalidOperationException("Typing leaked manual thrust.");
            _UnhandledInput(KeyEvent("mode"));if(sim.ControlMode!=FlightControlMode.Manual)throw new InvalidOperationException("Typing changed control mode.");
            chat.BlurComposer();OpenFitting();PollFlightInput();
            if(sim.ManualInput.Thrust!=NVector.Zero)throw new InvalidOperationException("Fitting leaked manual thrust.");
            _UnhandledInput(KeyEvent("mode"));if(sim.ControlMode!=FlightControlMode.Manual)throw new InvalidOperationException("Fitting changed control mode.");CloseFitting();
            OpenControls();PollFlightInput();if(sim.ManualInput.Thrust!=NVector.Zero)throw new InvalidOperationException("Controls window leaked thrust.");
            _Input(new InputEventKey {Keycode=Key.Escape,Pressed=true});if(controlsScreen!=null)throw new InvalidOperationException("Controls did not close.");
            Hold("forward",false);Hold("brake",true);Advance(120);Hold("brake",false);
            if(sim.CurrentSpeed>.01)throw new InvalidOperationException("Manual brake did not stop the ship.");
            var position=sim.State.Position;_UnhandledInput(KeyEvent("mode"));if(sim.ControlMode!=FlightControlMode.Tactical||sim.State.Position!=position)throw new InvalidOperationException("Mode switch displaced the ship.");
            _UnhandledInput(KeyEvent("mode"));previousFlightPosition=V(sim.State.Position);previousFlightRotation=RenderRotation(sim.Orientation);
            var oldZoom=zoom;combatCamera=true;wideCombatCamera=false;zoom=31;
            SwitchFlightMode();if(zoom!=31)throw new InvalidOperationException("Tactical mode changed target-tracking zoom.");
            SwitchFlightMode();if(zoom!=31)throw new InvalidOperationException("Manual mode changed target-tracking zoom.");
            combatCamera=false;zoom=oldZoom;
            var fpPosition=sim.State.Position;var fpOrientation=sim.Orientation;var fpLock=sim.LockedTargetId;var fpMode=sim.ControlMode;
            combatCamera=true;wideCombatCamera=false;manualCamera=0;
            _UnhandledInput(KeyEvent("first_person"));UpdateFlightPresentation(.016);
            if(manualCamera!=2||ship.Visible||camera.Fov!=firstPersonFov||sim.ControlMode!=fpMode||sim.LockedTargetId!=fpLock||sim.State.Position!=fpPosition||sim.Orientation!=fpOrientation)throw new InvalidOperationException("First-person switch changed gameplay state or exposed the own hull.");
            var previousFov=firstPersonFov;
            _Input(new InputEventMouseButton {ButtonIndex=MouseButton.WheelUp,Pressed=true});UpdateFlightPresentation(.016);
            if(camera.Fov>=previousFov)throw new InvalidOperationException("First-person magnification did not respond.");
            SwitchFlightMode();UpdateFlightPresentation(.016);
            if(manualCamera!=2||ship.Visible)throw new InvalidOperationException("Tactical mode lost the first-person view.");
            SwitchFlightMode();_UnhandledInput(KeyEvent("first_person"));UpdateFlightPresentation(.016);
            if(!combatCamera||manualCamera!=0||!ship.Visible)throw new InvalidOperationException("First person did not restore target tracking.");
            combatCamera=false;firstPersonFov=previousFov;
            GD.Print("FIRST PERSON PASS: toggle / retained flight-state and lock / hidden hull / reticle / magnification / tactical preservation / restored tracking");
            for(int i=0;i<3;i++){_UnhandledInput(KeyEvent("camera"));UpdateFlightPresentation(.1);if(!float.IsFinite(camera.Position.X)||!float.IsFinite(camera.Quaternion.W))throw new InvalidOperationException("Invalid camera pose.");}
            Save();var saved=store.Load()!;var restoredFlight=new Simulation(content,saved);
            if(Math.Abs(System.Numerics.Quaternion.Dot(sim.Orientation,restoredFlight.Orientation))<.9999f||restoredFlight.CurrentSpeed!=0||restoredFlight.State.Position!=sim.State.Position)throw new InvalidOperationException("Manual pose did not autosave/reload safely.");
            var path=ProjectSettings.GlobalizePath("res://../../.cache/flight-controls-smoke.json");
            try
            {
                if(File.Exists(path))File.Delete(path);using var testBindings=new FlightControls(path);
                if(!testBindings.Assign("forward",Key.P,out _))throw new InvalidOperationException("Control remap failed.");
                using var restoredBindings=new FlightControls(path);if(restoredBindings.Code("forward")!=Key.P)throw new InvalidOperationException("Control remap did not persist.");
                if(testBindings.Assign("forward",Key.V,out _)||testBindings.Assign("forward",Key.Escape,out _))throw new InvalidOperationException("Control conflicts/reserved keys were accepted.");
            }
            finally{if(File.Exists(path))File.Delete(path);}
            GD.Print("MANUAL FLIGHT SMOKE PASS: held input actions / steering / brake / mode transitions / cameras / chat-fitting-controls isolation / saved remapping");
        }
        finally
        {
            foreach(var id in new[]{"forward","yaw_right","brake"})Hold(id,false);
            flightInputSmoke=false;CloseFitting();CloseControls();Start(new CharacterState {Name="Integration Pilot"});
        }
    }
}
