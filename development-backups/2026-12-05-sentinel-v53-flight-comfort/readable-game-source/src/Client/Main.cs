using Godot;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using NVector = System.Numerics.Vector3;

public partial class Main : Node3D
{
    private Content content = null!;
    private SaveStore store = null!;
    private Simulation? simulation;
    private Camera3D camera = null!;
    private Node3D ship = null!;
    private Node3D world = null!;
    private SpaceEnvironmentVisuals spaceEnvironment=null!;
    private CompactFlightUi? compactHud;
    private CanvasLayer canvas = null!;
    private Control screen = null!;
    private Label telemetry = null!, status = null!, targetLabel = null!;
    private ChatPanel? chat;
    private ShipHud? shipHud;
    private FittingScreen? fittingScreen;
    private ShipEquipmentVisuals equipmentVisuals = null!;
    private CombatFeedback? combatFeedback;
    private ShipAssetActor? flightAsset;
    private string saveFeedback = "AUTOSAVE · Starting…";
    private bool saveFailed;
    private JumpDriveVisuals jumpVisuals = null!;
    private Node3D starfield = null!;
    private Label driveStatus = null!;
    private ProgressBar driveProgress = null!;
    private float jumpCameraBlend;
    private Vector3 jumpDirection = Vector3.Forward;
    private string selected = "belt";
    private float yaw = .6f, pitch = .45f, zoom = 70;
    private double saveClock;
    private bool smoke;
    private bool networkSmoke;
    private int smokeStage;
    private double smokeTime;
    private long smokeStartingCredits;
    private int smokeSaleOre;
    private bool preview, captured;
    private bool previewJump;
    private bool previewArrival;
    private bool previewFitting, previewHud;
    private bool flightPlaytest,controlsPreview,targetPreview,feedbackPreview,audioPreview;
    private string? servicesPreview;
    private double previewTime;
    private readonly Dictionary<string, Node3D> objects = new();
    private readonly HashSet<JumpPhase> jumpPhasesSeen = new();
    private string SavePath => System.IO.Path.Combine(PlaytestPaths.Root, "saves", smoke ? "smoke.db" : networkSmoke ? "network-smoke.db" : "dominion.db");
    public override void _Ready()
    {
        smoke = OS.GetCmdlineUserArgs().Contains("--smoke-test");
        networkSmoke = OS.GetCmdlineUserArgs().Contains("--chat-network-smoke");
        flightPlaytest=OS.GetCmdlineUserArgs().Contains("--flight-playtest");
        previewJump = OS.GetCmdlineUserArgs().Contains("--preview-jump");
        previewArrival = OS.GetCmdlineUserArgs().Contains("--preview-arrival");
        previewFitting = OS.GetCmdlineUserArgs().Contains("--preview-fitting"); previewHud = OS.GetCmdlineUserArgs().Contains("--preview-hud");
        manualFlightPreview=OS.GetCmdlineUserArgs().Contains("--preview-flight");
        controlsPreview=OS.GetCmdlineUserArgs().Contains("--preview-controls");
        audioPreview=OS.GetCmdlineUserArgs().Contains("--preview-audio");
        feedbackPreview=OS.GetCmdlineUserArgs().Contains("--preview-feedback")||audioPreview;
        targetPreview=OS.GetCmdlineUserArgs().Contains("--preview-targeting")||feedbackPreview;
        servicesPreview=new[]{"station","market","inventory","cargo"}.FirstOrDefault(id=>OS.GetCmdlineUserArgs().Contains("--preview-"+id));
        immersionPreview=new[]{"station-scale","belt","planet"}.FirstOrDefault(id=>OS.GetCmdlineUserArgs().Contains("--preview-"+id));
        beltPlaytest=OS.GetCmdlineUserArgs().Contains("--belt-playtest");
        piratePlaytest=OS.GetCmdlineUserArgs().Contains("--pirate-playtest");
        pirateSmoke=OS.GetCmdlineUserArgs().Contains("--pirate-smoke");
        piratePreview=OS.GetCmdlineUserArgs().Contains("--pirate-preview")||OS.GetCmdlineUserArgs().Contains("--first-person-preview");
        preview = OS.GetCmdlineUserArgs().Contains("--preview") || previewJump || previewArrival || previewFitting || previewHud || manualFlightPreview || controlsPreview || targetPreview || servicesPreview!=null || immersionPreview!=null;
        content = Content.Load(Godot.FileAccess.GetFileAsString("res://data/system.json"));
        store = new SaveStore(SavePath);
        world = new Node3D(); AddChild(world);
        camera = new Camera3D { Near = .5f, Far = 4000000, Fov = 58, Current = true }; AddChild(camera);
        spaceEnvironment=new SpaceEnvironmentVisuals();world.AddChild(spaceEnvironment);spaceEnvironment.Initialise(content);
        BuildWorld();
        equipmentVisuals = new ShipEquipmentVisuals(); AddChild(equipmentVisuals); equipmentVisuals.Initialise(ship,flightAsset);
        canvas = new CanvasLayer(); AddChild(canvas);
        jumpVisuals = new JumpDriveVisuals(); AddChild(jumpVisuals); jumpVisuals.Initialise(canvas);
        screen = new Control { LayoutMode = 3, MouseFilter = Control.MouseFilterEnum.Ignore }; screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); canvas.AddChild(screen);
        var theme = new Theme(); theme.DefaultFontSize = 17;
        var box = new StyleBoxFlat { BgColor = new Color("0d1b2ad9"), BorderColor = new Color("29485c"), BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 10, ContentMarginBottom = 10, CornerRadiusBottomLeft = 5, CornerRadiusBottomRight = 5, CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5 };
        theme.SetStylebox("panel", "PanelContainer", box);
        theme.SetStylebox("normal", "Button", box);
        var hover = (StyleBoxFlat)box.Duplicate(); hover.BgColor = new Color("1c3c50"); theme.SetStylebox("hover", "Button", hover);
        theme.SetColor("font_color", "Label", new Color("c7deea")); screen.Theme = theme;
        ShowMenu();
        skillsPreview=OS.GetCmdlineUserArgs().Contains("--skills-preview");
        if(OS.GetCmdlineUserArgs().Contains("--skills-playtest")||skillsPreview)StartSkillsPlaytest();
        if(OS.GetCmdlineUserArgs().Contains("--pirate-playtest")||pirateSmoke||piratePreview)StartPiratePlaytest();
        if(flightPlaytest){store=new SaveStore(System.IO.Path.Combine(PlaytestPaths.Root,"saves","flight-playtest.db"));Start(FlightTestPilot("Flight Test Pilot"));simulation!.SetControlMode(FlightControlMode.Manual);zoom=27;}
        if(beltPlaytest){store=new SaveStore(System.IO.Path.Combine(PlaytestPaths.Root,"saves","belt-playtest.db"));Start(FlightTestPilot("Belt Test Pilot"));Select("belt");Issue(CommandKind.Jump);}
        if (smoke) Start(new CharacterState { Name = "Integration Pilot" });
        if (networkSmoke) { Start(new CharacterState { Name = "Godot Chat Pilot" }); RunNetworkChatSmoke(); }
        if (preview)
        {
            store = new SaveStore(System.IO.Path.Combine(PlaytestPaths.Root, "saves", "preview.db")); Start(new CharacterState { Name = "Sable Renn" }); zoom = 130;
            if(immersionPreview!=null)SetImmersionPreview();
            else if(servicesPreview!=null)
            {
                simulation!.State.Ore=8;simulation.TradeAtStation("pulse-laser",1,true);Save();
                if(servicesPreview=="cargo"){Issue(CommandKind.Undock);ToggleInventory();}else OpenStation(servicesPreview=="station"?"home":servicesPreview);
            }
            else if(targetPreview){Issue(CommandKind.Undock);Select("drone");Issue(CommandKind.Approach);Issue(CommandKind.LockTarget);zoom=80;if(feedbackPreview){simulation!.Ship.Shield=45;simulation.Ship.Capacitor=60;}}
            else if(controlsPreview){Issue(CommandKind.Undock);simulation!.SetControlMode(FlightControlMode.Manual);zoom=35;OpenControls();}
            else if(manualFlightPreview){Issue(CommandKind.Undock);simulation!.SetControlMode(FlightControlMode.Manual);zoom=35;}
            else if (previewFitting) OpenFitting();
            else if (previewHud) { Issue(CommandKind.Undock); for (int i = 0; i < 6; i++) Issue(CommandKind.TrainingHit); Select("drone");Issue(CommandKind.LockTarget); }
            else { chat!.Draft = "Jump drive online. Next stop: Cinder Reach."; chat.SendDraft(); Issue(CommandKind.Undock); Issue(CommandKind.Jump); }
            if(audioPreview)combatFeedback!.ShowAudioSettings();
        }
        if(OS.GetCmdlineUserArgs().Contains("--sentinel-playtest")||OS.GetCmdlineUserArgs().Contains("--sentinel-capture"))StartSentinelPlaytest();
        if(OS.GetCmdlineUserArgs().Contains("--station-playtest")||OS.GetCmdlineUserArgs().Contains("--station-docking-capture"))StartStationPlaytest();
        if(OS.GetCmdlineUserArgs().Contains("--station-navigation-review"))StartStationNavigationReview();
        if(OS.GetCmdlineUserArgs().Contains("--camera-review")){StartPiratePlaytest();FlightCameraChecks.Run(this);cameraReview=true;zoom=27;}
    }
    static Vector3 V(NVector v) => new(v.X, v.Y, v.Z);
    static NVector N(Vector3 v) => new(v.X, v.Y, v.Z);
    private StandardMaterial3D Material(string color, bool glow = false) => new() { AlbedoColor = new Color(color), Metallic = .5f, Roughness = .5f, EmissionEnabled = glow, Emission = new Color(color), EmissionEnergyMultiplier = glow ? 2 : 0 };
    private MeshInstance3D Mesh(Node3D parent, Mesh mesh, Vector3 position, string color, bool glow = false)
    { var node = new MeshInstance3D { Mesh = mesh, Position = position, MaterialOverride = Material(color, glow) }; parent.AddChild(node); return node; }
    private void BuildWorld()
    {
        foreach (var location in content.Locations)
        {
            Node3D root=location.Id==PirateController.Id?new PirateVisual():new Node3D();
            root.Position=V(location.Position);world.AddChild(root);objects[location.Id]=root;
            if(root is PirateVisual pirate){pirateVisual=pirate;pirate.Initialise();}
            switch (location.Id)
            {
                case "star": break;
                case "planet":
                    break;
                case "station":
                    break;
                case "belt":
                    break;
                case "drone":
                    Mesh(root, new SphereMesh { Radius = 3, Height = 6, RadialSegments = 12, Rings = 8 }, Vector3.Zero, "bb7c61");
                    foreach(var side in new[]{-2f,2f})Mesh(root,new CylinderMesh {TopRadius=.4f,BottomRadius=.6f,Height=4},new Vector3(side,0,-3),"4e555c").RotationDegrees=new Vector3(90,0,0);
                    Mesh(root,new SphereMesh {Radius=1.1f,Height=1.3f},new Vector3(0,0,3),"6eb8ca",true);
                    Mesh(root, new TorusMesh { InnerRadius = 5, OuterRadius = 6, Rings = 32 }, Vector3.Zero, "e7be7e").RotationDegrees = new Vector3(90, 0, 0); break;
            }
            var label = new Label3D { Text = location.Name, Position = new Vector3(0, location.Radius + 10, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 48, PixelSize = .035f, Modulate = new Color("83bbd3") }; root.AddChild(label);
        }
        foreach(var rock in spaceEnvironment.AsteroidVisuals)objects[rock.Key]=rock.Value;
        starfield = new Node3D(); world.AddChild(starfield);
        ship = new Node3D(); world.AddChild(ship);
        if(Godot.FileAccess.FileExists("res://assets/ships/catalog.json"))
        {
            var library=ShipAssetCatalog.Load();var info=library.Ships.First(x=>x.Id=="TCD_Sentinel");
            flightAsset=new ShipAssetActor();ship.AddChild(flightAsset);flightAsset.LoadAsset(info,library.Palettes[info.Faction]);
            // Existing solar-system presentation exaggerates ships; source/hangar retain metre scale.
            flightAsset.Scale=Vector3.One*WorldUnits.UnitsPerMetre;flightAsset.SetLevel(0);flightAsset.SetEngines(true);
        }
        else
        {
            Mesh(ship, new PrismMesh { Size = new Vector3(5, 2, 10) }, Vector3.Zero, "b5c5cf");
            Mesh(ship, new BoxMesh { Size = new Vector3(10, .6f, 3) }, new Vector3(0, 0, 2), "465e73");
            Mesh(ship, new BoxMesh { Size = new Vector3(2, .6f, 2) }, new Vector3(0, .8f, -1), "57e6e0", true);
        }
    }
    private void ClearUI() { characterSkills=null;skillsButton=null; stationScreen=null;inventoryWindow=null;stationButton=null;if(combatFeedback!=null){combatFeedback.Shutdown();RemoveChild(combatFeedback);combatFeedback.QueueFree();combatFeedback=null;} ReleaseFlightPointer();flightAsset?.AimWeaponsAt(null);overviewTargets.Clear();targetCard=null;targetOverlay=null;chat?.CloseChat(); chat = null; shipHud = null;motionOverlay=null; fittingScreen = null;controlsScreen=null; foreach (var node in screen.GetChildren()) { screen.RemoveChild(node); node.QueueFree(); } }
    private VBoxContainer Panel(float left, float top, float width, float height = 0)
    {
        var panel = new PanelContainer { Position = new Vector2(left, top), CustomMinimumSize = new Vector2(width, height) }; screen.AddChild(panel);
        var column = new VBoxContainer(); column.AddThemeConstantOverride("separation", 9); panel.AddChild(column); return column;
    }
    private Label Text(VBoxContainer panel, string text, int size = 17)
    { var label = new Label { Text = text }; label.AddThemeFontSizeOverride("font_size", size); panel.AddChild(label); return label; }
    private Button Button(VBoxContainer panel, string text, Action action)
    { var button = new Button { Text = text, FocusMode=Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand }; button.Pressed += action; panel.AddChild(button);return button; }
    private void ShowMenu()
    {
        ClearUI(); simulation = null;piratePlaytest=false;skillPlaytest=false;combatCamera=false;pirateResult=null;pirateRecovery=null;store=new SaveStore(SavePath);
        var p = Panel(75, 85, 510);
        Text(p, "F R A C T U R E D", 35); Text(p, "D O M I N I O N", 35); Text(p, "VESPER FRONTIER  /  PROTOTYPE 0.2.2", 16);
        Text(p, "A ship. A claim. A place among the stars.\n\nBegin as an independent pilot at Aster Anchorage.\nHarvest ferrite in Cinder Reach and build your fortune.");
        var name = new LineEdit { PlaceholderText = "Pilot name", MaxLength = 32, Text = "" }; p.AddChild(name);
        var feedback = Text(p, "Create a pilot or resume your latest save.");
        Button(p, "CREATE NEW CHARACTER", () => { var value = name.Text.Trim(); if (value.Length < 2) { feedback.Text = "Enter a name of at least two characters."; return; } Start(new CharacterState { Name = value }); });
        Button(p, "CONTINUE SAVED CHARACTER", () => { try { var saved = store.Load(); if (saved == null) feedback.Text = "No saved pilot yet."; else Start(saved); } catch (Exception ex) { feedback.Text = "Unable to load save: " + ex.Message; } });
        Button(p, "SHIP INSPECTION HANGAR", () => GetTree().ChangeSceneToFile("res://ShipHangar.tscn"));
        Button(p, "STATION / ENVIRONMENT ART REVIEW", () => GetTree().ChangeSceneToFile("res://ArtworkReview.tscn"));
        Button(p, "ONLINE / TWO-PLAYER TEST", () => GetTree().ChangeSceneToFile("res://OnlineGame.tscn"));
        Button(p, "PIRATE COMBAT TEST", StartPiratePlaytest);
        Button(p, "EXIT", () => GetTree().Quit());
        Text(p, "Progress saves automatically · Original procedural 3D assets", 13);
    }
    private void Start(CharacterState state)
    {
        simulation = new Simulation(content, state); ClearUI(); saveClock = 0; selected = "belt";
        var header = Panel(22, 18, 430); Text(header, "FRACTURED DOMINION / VESPER", 20); Text(header, "ASTER FRONTIER · SECURITY 0.8 · INDEPENDENT SPACE", 11);
        var overview = Panel(1090, 18, 325); Text(overview, "SYSTEM OVERVIEW", 19);
        foreach (var l in content.Locations) overviewTargets[l.Id]=Button(overview, l.Id == "drone" ? "PRACTICE  /  Training Target" : $"{l.Kind.ToUpper()}  /  {l.Name}", () => Select(l.Id));
        overviewTargets["ship"]=Button(overview, "SHIP  /  Sentinel · prototype fitting", () => Select("ship"));
        targetLabel = Text(overview, "Target: Cinder Reach");
        overviewLock=Button(overview,"LOCK TARGET",ToggleTargetLock);
        Button(overview, "APPROACH  [A]", () => Issue(CommandKind.Approach));
        Button(overview, "ORBIT  [O]", () => Issue(CommandKind.Orbit));
        Button(overview, "JUMP DRIVE  [J / W]", () => Issue(CommandKind.Jump));
        Button(overview, "STOP  [S]", () => Issue(CommandKind.Stop));
        Button(overview, "DOCK AT STATION  [D]", () => { Select("station"); Issue(CommandKind.Dock); });
        Button(overview, "UNDOCK  [U]", () => Issue(CommandKind.Undock));
        pirateRecovery=Button(overview,"EMERGENCY TEST RECOVERY",()=>Issue(CommandKind.RecoverShip));pirateRecovery.Visible=false;
        Button(overview, "MINE SELECTED ORE  [M]", () => { if(!simulation.Asteroids.Any(x=>x.Id==selected))Select("belt");Issue(CommandKind.Mine); });
        Button(overview, "SELL ORE AT STATION  [X]", () => Issue(CommandKind.Sell));
        foreach(var button in overview.GetChildren().OfType<Button>())
        {button.Text=System.Text.RegularExpressions.Regex.Replace(button.Text,@"\s*\[[^\]]+\]","");button.AddThemeFontSizeOverride("font_size",13);foreach(var stateName in new[]{"normal","hover","pressed"})button.AddThemeStyleboxOverride(stateName,new StyleBoxFlat {BgColor=new Color(stateName=="normal"?"101e29":"243b49"),ContentMarginLeft=7,ContentMarginRight=7,ContentMarginTop=5,ContentMarginBottom=5,BorderColor=new Color("304653"),BorderWidthBottom=1});}
        var lower = Panel(22, 100, 430); telemetry = Text(lower, "", 16); status = Text(lower, "", 13); status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        driveStatus = Text(lower, "", 14); driveProgress = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 7) }; lower.AddChild(driveProgress);
        InitialiseFlightPresentation();
        shipHud = new ShipHud(); screen.AddChild(shipHud); shipHud.Initialise(simulation, ToggleModule, OpenFitting, Issue);
        shipHud.ModeRequested+=SwitchFlightMode;shipHud.ControlsRequested+=OpenControls;
        shipHud.FirstPersonRequested+=ToggleFirstPerson;
        shipHud.ModuleKeyName=i=>bindings.Name("module"+i);
        chat = new ChatPanel { Position = new Vector2(22, 600), Size = new Vector2(455, 280), CustomMinimumSize = new Vector2(455, 280) }; screen.AddChild(chat);
        var chatPath = System.IO.Path.Combine(PlaytestPaths.File("saves"), $"chat-{state.Id}.db");
        chat.Initialise(state, chatPath);
        InitialiseTargetPresentation();
        InitialiseStationServices();InitialiseCharacterSkillsButton();
        InitialiseBeltSurvey();
        motionOverlay=new FlightMotionOverlay();screen.AddChild(motionOverlay);
        combatFeedback=new CombatFeedback();AddChild(combatFeedback);
        combatFeedback.Initialise(simulation,screen,camera,ship,PlaytestPaths.File(smoke||preview?".cache/combat-audio-test.json":"settings/combat-audio.json"));
        compactHud=new CompactFlightUi();compactHud.Initialise(screen,shipHud,targetCard,chat);screen.AddChild(compactHud);
        Save(); UpdateHud();
        if(state.Docked&&!smoke&&!preview&&!networkSmoke&&!piratePlaytest&&!pirateSmoke&&!piratePreview&&!skillPlaytest)OpenStation();
    }
    private void Select(string id) { if(id!="ship"&&simulation?.KnownTarget(id)!=true)return;selected=id;targetLabel.Text=id=="ship"?"Sentinel · Selected":"Target: "+simulation!.Find(id).Name;UpdateHud(); }
    private void Issue(CommandKind kind)
    {
        if (simulation == null) return;
        var accepted=simulation.Execute(new Command(kind, selected));
        if(accepted&&kind==CommandKind.Undock&&!smoke&&!preview&&!networkSmoke){if(!simulation.StationControlled)simulation.SetControlMode(FlightControlMode.Manual);zoom=27;cameraInitialised=false;}
        if(accepted&&kind==CommandKind.Undock&&(smoke||preview||networkSmoke))
        {for(int i=0;i<12000&&simulation.StationControlled;i++)simulation.Tick(1.0/60);}
        Save(); UpdateHud();
    }
    private void Save()
    {
        if (simulation == null) return;
        shipHud?.SaveFeedback("AUTOSAVE · Saving…");
        try { store.Save(simulation.State); saveFailed = false; saveFeedback = $"AUTOSAVE · Saved {DateTime.Now:HH:mm:ss}"; }
        catch (Exception ex) { GD.PushError("Autosave failed: " + ex.Message); saveFailed = true; saveFeedback = "AUTOSAVE FAILED · Retrying"; }
        shipHud?.SaveFeedback(saveFeedback, saveFailed);
    }
    private void ToggleModule(string slot)
    { if (simulation == null) return; var aimTarget=simulation.Installed(slot)?.Kind==ModuleKind.Weapon?simulation.LockedTargetId:selected;simulation.Execute(new Command(CommandKind.ToggleModule, slot, ActionTarget: aimTarget)); Save(); UpdateHud(); }
    private void OpenFitting()
    {
        if (simulation == null || fittingScreen != null) return;
        CloseInventory();ReleaseOwnedBoost();simulation.SetManualInput(default);
        ReleaseFlightPointer();
        chat?.BlurComposer(); fittingScreen = new FittingScreen(); screen.AddChild(fittingScreen);
        fittingScreen.Initialise(simulation, () => { Save(); UpdateHud(); }); fittingScreen.CloseRequested += CloseFitting;
    }
    private void CloseFitting()
    { if (fittingScreen == null) return; screen.RemoveChild(fittingScreen); fittingScreen.QueueFree(); fittingScreen = null; }
    private void AutosaveIfDue(double delta)
    { saveClock += delta; if (saveClock >= 5) { Save(); saveClock = 0; } }
    private void UpdateHud()
    {
        if (simulation == null) return;
        var s = simulation.State;
        telemetry.Text = $"{s.Name}  /  SENTINEL  /  {s.Credits:N0} CR\nCARGO {simulation.CargoUsed}/{simulation.CargoCapacity}   ·   {(s.Docked ? "DOCKED" : simulation.Mode.ToUpper())}";
        status.Text = simulation.Status;
        chat?.RecordSystem(simulation.Status);
        shipHud?.Refresh(); fittingScreen?.Readouts();
        driveStatus.Text = simulation.StationControlled ? $"STATION CONTROL / {simulation.StationPhase.ToString().ToUpperInvariant()} / {simulation.StationRouteProgress*100:0}%" : simulation.IsJumping ? $"JUMP DRIVE  /  {simulation.DrivePhase.ToString().ToUpper()}  /  {simulation.JumpSecondsRemaining:0.0}s" : s.JumpCooldownRemaining > 0 ? $"JUMP DRIVE  /  RECHARGING  /  {s.JumpCooldownRemaining:0.0}s" : $"JUMP DRIVE  /  READY  [{bindings.Name("jump")}]";
        driveProgress.Value = simulation.StationControlled ? simulation.StationRouteProgress*100 : simulation.IsJumping ? simulation.JumpProgress * 100 : s.JumpCooldownRemaining > 0 ? (1 - s.JumpCooldownRemaining / Math.Max(.001f, content.JumpDrive.CooldownSeconds)) * 100 : 100;
        if (selected != "ship") targetLabel.Text = $"{simulation.Find(selected).Name} · {simulation.DistanceTo(selected).Text+" · "+simulation.DistanceTo(selected).Reference}";
        if (selected == "drone") targetLabel.Text += $"\nTARGET HULL · {simulation.TrainingTargetHealth:0}/{Simulation.TrainingTargetMaxHealth:0}\n{simulation.TrainingOpponentStatus}";
        UpdateTargetReadouts();
        UpdatePirateUi();
    }
    private static string DistanceText(float distance) => WorldUnits.Distance(distance);
    public override void _Process(double delta)
    {
        TickSkillsPreview(delta);
        if (simulation != null)
        {
            UpdateFlightPresentation(delta);
        }
        var focus = simulation == null ? new Vector3(0, 0, 0) : ship.Position;
        if(simulation==null){camera.Position=focus+new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*zoom;camera.LookAt(focus);}
        if (simulation?.IsJumping == true)
        {
            var direction = V(simulation.Destination) - focus; if (direction.LengthSquared() > 1) jumpDirection = direction.Normalized();
        }
        jumpCameraBlend = Mathf.MoveToward(jumpCameraBlend, simulation?.IsJumping == true ? 1 : 0, (float)delta * 1.4f);
        camera.Position = camera.Position.Lerp(focus - jumpDirection * zoom + Vector3.Up * 18, jumpCameraBlend);
        if(jumpCameraBlend>.001f)camera.LookAt(focus + jumpDirection * (24 * jumpCameraBlend));
        var viewFov=manualCamera==2&&!combatCamera?firstPersonFov:58;
        camera.Fov = Mathf.Lerp(camera.Fov, simulation?.DrivePhase == JumpPhase.Transit ? 78 : viewFov, Math.Min(1, (float)delta * 4));
        var inTransit = simulation?.DrivePhase == JumpPhase.Transit;
        if(simulation!=null)
        {
            var opponent=objects["drone"];opponent.Position=V(simulation.TrainingTargetPosition);
            if(simulation.TrainingTargetHealth>0 && opponent.Position.DistanceSquaredTo(ship.Position)>.01f)opponent.LookAt(ship.Position);
            opponent.Scale=Vector3.One*(simulation.TrainingTargetHealth>0?1:.75f);
        }
        foreach (var node in objects.Values) node.Visible = !inTransit;
        pirateVisual?.Update(simulation?.Pirate,delta,!inTransit,manualCamera==2&&!combatCamera);
        starfield.Position = focus; starfield.Visible = !inTransit; jumpVisuals.Update(simulation, focus, delta);
        UpdateTargetPresentation();
        equipmentVisuals.Update(simulation, delta,manualCamera==2&&!combatCamera);
        spaceEnvironment.Visible=!inTransit;spaceEnvironment.UpdateViewer(focus,camera,delta);
        UpdateBeltSurvey(delta);
        LayoutFlightUi();
        CaptureCameraReview();
        combatFeedback?.Update(delta,smoke||DisplayServer.WindowIsFocused(),flightAsset?.SocketWorld("MUZZLE_00")??ship.Position);
    }
    private async void CapturePreview()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        RenderingServer.ForceDraw(false);
        var path = ProjectSettings.GlobalizePath(immersionPreview!=null?$"res://../../builds/immersion-{immersionPreview}.png":servicesPreview!=null?$"res://../../builds/{servicesPreview}-preview.png":audioPreview?"res://../../builds/combat-audio-preview.png":feedbackPreview?"res://../../builds/combat-feedback-preview.png":targetPreview?"res://../../builds/targeting-preview.png":controlsPreview?"res://../../builds/flight-controls-preview.png":manualFlightPreview?"res://../../builds/manual-flight-preview.png":previewFitting ? "res://../../builds/fitting-preview.png" : previewHud ? "res://../../builds/ship-hud-preview.png" : previewArrival ? "res://../../builds/jump-arrival.png" : previewJump ? "res://../../builds/jump-preview.png" : "res://../../builds/preview.png");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        var error = GetViewport().GetTexture().GetImage().SavePng(path);
        if(immersionPreview!=null)GD.Print($"VISUAL QA: viewport {GetViewport().GetTexture().GetWidth()}x{GetViewport().GetTexture().GetHeight()} / UI {screen.Size} / FPS {Engine.GetFramesPerSecond()} / draw calls {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} / primitives {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)}");
        if(feedbackPreview)combatFeedback!.Audio.ExportPalette(ProjectSettings.GlobalizePath("res://../../builds/audio/combat"));
        GD.Print("Preview capture: " + error); GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
    public override void _Input(InputEvent input)
    {
        if(input is InputEventKey accessibleKey)bindings.ObserveKey(accessibleKey);
        if(OS.GetCmdlineUserArgs().Contains("--input-diagnostics")&&input is InputEventKey diagnostic)GD.Print($"INPUT KEY: logical={diagnostic.Keycode} physical={diagnostic.PhysicalKeycode} unicode={diagnostic.Unicode} pressed={diagnostic.Pressed} focus={GetViewport().GuiGetFocusOwner()?.Name}");
        if(controlsScreen!=null){if(input is InputEventKey settingsKey&&settingsKey.Pressed&&!settingsKey.Echo){controlsScreen.ReceiveKey(settingsKey);GetViewport().SetInputAsHandled();}return;}
        if (fittingScreen != null||chat?.IsTyping==true) return;
        if(characterSkills!=null){if(input is InputEventKey closeSkills&&closeSkills.Pressed&&!closeSkills.Echo&&(closeSkills.Keycode==Key.Escape||GetViewport().GuiGetFocusOwner() is not LineEdit&&bindings.Matches("skills",closeSkills))){ToggleCharacterSkills();GetViewport().SetInputAsHandled();}return;}
        if(simulation!=null&&GetViewport().GuiGetFocusOwner() is not LineEdit&&input is InputEventKey openSkills&&openSkills.Pressed&&!openSkills.Echo&&bindings.Matches("skills",openSkills)){ToggleCharacterSkills();GetViewport().SetInputAsHandled();return;}
        if(ServiceInput(input))return;
        if(simulation!=null&&input is InputEventKey chatKey&&chatKey.Pressed&&!chatKey.Echo&&chatKey.Keycode==Key.Enter){ReleaseFlightPointer();compactHud?.SetCollapsed(false);chat?.FocusComposer();GetViewport().SetInputAsHandled();return;}
        if(simulation?.ControlMode==FlightControlMode.Manual&&input is InputEventKey manualKey&&new[]{"forward","reverse","left","right","up","down","roll_left","roll_right","pitch_up","pitch_down","yaw_left","yaw_right","brake","boost"}.Any(id=>bindings.Matches(id,manualKey))){GetViewport().SetInputAsHandled();return;}
        if(input is InputEventMouseButton lookButton&&lookButton.ButtonIndex==MouseButton.Right)
        {if(lookButton.Pressed&&simulation?.ControlMode==FlightControlMode.Manual&&(manualCamera!=1||combatCamera)){if(!CommandCentreGameBridge.IsRemote(input))Input.MouseMode=Input.MouseModeEnum.Captured;}else if(!lookButton.Pressed)ReleaseFlightPointer();}
        if (input is InputEventMouseMotion motion && Input.IsMouseButtonPressed(MouseButton.Right))
        {if(simulation?.ControlMode==FlightControlMode.Manual&&(manualCamera!=1||combatCamera))steering+=motion.Relative;else{manualCamera=1;yaw-=motion.Relative.X*.006f*comfort.Options.OrbitSensitivity;pitch=Mathf.Clamp(pitch+motion.Relative.Y*.006f*comfort.Options.OrbitSensitivity,-1.45f,1.45f);}}
        if (input is InputEventMouseButton wheel && wheel.Pressed)
        { if(manualCamera==2&&!combatCamera){if(wheel.ButtonIndex==MouseButton.WheelUp)firstPersonFov=Mathf.Clamp(firstPersonFov-3*comfort.Options.ZoomSensitivity,40,80);if(wheel.ButtonIndex==MouseButton.WheelDown)firstPersonFov=Mathf.Clamp(firstPersonFov+3*comfort.Options.ZoomSensitivity,40,80);}else if(combatCamera){if(wheel.ButtonIndex==MouseButton.WheelUp)combatZoom=Mathf.Clamp(combatZoom*comfort.WheelFactor,.45f,4);if(wheel.ButtonIndex==MouseButton.WheelDown)combatZoom=Mathf.Clamp(combatZoom/comfort.WheelFactor,.45f,4);}else{if (wheel.ButtonIndex == MouseButton.WheelUp) zoom = Mathf.Clamp(zoom * comfort.WheelFactor, 18, 1400); if (wheel.ButtonIndex == MouseButton.WheelDown) zoom = Mathf.Clamp(zoom / comfort.WheelFactor, 18, 1400);} }
    }
    public override void _UnhandledInput(InputEvent input)
    {
        if (simulation == null||characterSkills!=null) return;
        if (fittingScreen != null)
        { if (input is InputEventKey close && close.Pressed && (close.Keycode == Key.Escape || bindings.Matches("fitting",close))) { CloseFitting(); GetViewport().SetInputAsHandled(); } return; }
        if (chat?.IsTyping == true) return;
        if(controlsScreen!=null)return;
        if(inventoryWindow!=null)return;
        if(stationScreen!=null)
        {
            if(GetViewport().GuiGetFocusOwner() is LineEdit)return;
            if(input is InputEventKey serviceKey&&serviceKey.Pressed&&!serviceKey.Echo)
            {
                if(bindings.Matches("fitting",serviceKey))OpenFitting();
                else if(bindings.Matches("sell",serviceKey))Issue(CommandKind.Sell);
                else if(bindings.Matches("undock",serviceKey)){Issue(CommandKind.Undock);if(!simulation.State.Docked)CloseStation();}
                else if(bindings.Matches("controls",serviceKey))OpenControls();
            }
            return;
        }
        if (input is InputEventKey key && key.Pressed && !key.Echo)
        {
            if(HandleFlightKey(key)){GetViewport().SetInputAsHandled();return;}
            switch (key.Keycode)
            {
                case Key.Enter: ReleaseFlightPointer();compactHud?.SetCollapsed(false);chat?.FocusComposer(); GetViewport().SetInputAsHandled(); break;
                case Key.Escape: Save(); ShowMenu(); break;
            }
        }
        if (input is InputEventMouseButton mouse && mouse.Pressed && mouse.ButtonIndex == MouseButton.Left)
        {
            float best = 45; string? hit = null;
            foreach (var pair in objects)
            {
                if(!pair.Value.IsVisibleInTree())continue;
                var position = V(simulation.Find(pair.Key).Position);
                if (camera.IsPositionBehind(position)) continue;
                var distance = camera.UnprojectPosition(position).DistanceTo(mouse.Position);
                if (distance < best) { best = distance; hit = pair.Key; }
            }
            if (hit != null) { Select(hit); return; }
            if (!camera.IsPositionBehind(ship.Position) && camera.UnprojectPosition(ship.Position).DistanceTo(mouse.Position) < 22) { Select("ship"); return; }
            if(simulation.ControlMode==FlightControlMode.Manual)return;
            var origin = camera.ProjectRayOrigin(mouse.Position); var ray = camera.ProjectRayNormal(mouse.Position);
            if (Math.Abs(ray.Y) > .001f) { var t = (ship.Position.Y-origin.Y) / ray.Y; if (t > 0) simulation.Execute(new Command(CommandKind.Move, Destination: N(origin + ray * t))); }
        }
    }
    private void Smoke(double delta)
    {
        smokeTime += delta;
        if(smokeStage==4)for(int i=0;i<60&&!simulation!.State.Docked;i++)simulation.Tick(.1);
        if (smokeTime > 45) { GD.PushError("CLIENT SMOKE TIMEOUT"); GetTree().Quit(1); }
        switch (smokeStage)
        {
            case 0:
                try { SmokeManualFlight();SmokeTargeting();SmokeTrainingOpponent();SmokeCombatFeedback();SmokeStationServices();SmokeFittingAndAutosave(); SmokeChat(); }
                catch (Exception ex) { GD.PushError("CLIENT SYSTEMS SMOKE FAILED: " + ex.Message); GetTree().Quit(1); return; }
                smokeStartingCredits = simulation!.State.Credits;
                Issue(CommandKind.Undock); Select("belt"); Issue(CommandKind.Jump); smokeStage++; break;
            case 1: if (simulation!.Mode == "Stopped") { Issue(CommandKind.Mine); smokeStage++; } break;
            case 2: if (simulation!.State.Ore >= 2 && simulation.State.JumpCooldownRemaining <= 0) { smokeSaleOre = simulation.State.Ore; Select("station"); Issue(CommandKind.Jump); smokeStage++; } break;
            case 3: if (simulation!.Mode == "Stopped") { Issue(CommandKind.Dock); smokeStage++; } break;
            case 4: if (simulation!.State.Docked) { Issue(CommandKind.Sell); Save(); if (store.Load()!.Credits != smokeStartingCredits + smokeSaleOre * content.OrePrice || jumpPhasesSeen.Count != 3) GetTree().Quit(1); else { GD.Print("CLIENT SMOKE PASS: jump charge / tunnel / arrival / fitted miner / return jump / dock / sell / autosave reload"); GetTree().Quit(); } } break;
        }
    }
    private void SmokeFittingAndAutosave()
    {
        var sim = simulation!; var initial = sim.Ship.Fitted["high1"]!;
        var advanced = sim.Ship.Hangar.First(x => x.DefinitionId == "miner-ii");
        chat!.FocusComposer(); OpenFitting();
        if (chat.IsTyping) throw new InvalidOperationException("Fitting screen left chat composer focused.");
        _UnhandledInput(new InputEventKey { Keycode = Key.U, Pressed = true });
        if (!sim.State.Docked) throw new InvalidOperationException("Fitting screen allowed flight hotkeys.");
        fittingScreen!.SelectSlot("high1"); fittingScreen.SelectItem(advanced.Id); fittingScreen.InstallSelected();
        if (store.Load()!.Ship!.Fitted["high1"]?.Id != advanced.Id || !shipHud!.ModuleReadout("high1").Contains("Miner II")) throw new InvalidOperationException("Fitting did not autosave or update module HUD.");
        fittingScreen.RemoveSelected();
        var removed = store.Load()!.Ship!;
        if (removed.Fitted["high1"] != null || !removed.Hangar.Any(x => x.Id == advanced.Id) || !shipHud.ModuleReadout("high1").Contains("EMPTY")) throw new InvalidOperationException("Removal did not return and autosave owned module.");
        fittingScreen.SelectItem(initial.Id); fittingScreen.InstallSelected(); CloseFitting();
        Issue(CommandKind.Undock); for (int i = 0; i < 3; i++) Issue(CommandKind.TrainingHit);
        if (!shipHud.ShieldReadout.Contains("0/200")) throw new InvalidOperationException("Damage meter did not reflect shield loss.");
        Select("drone");AcquireSmokeLock(sim,"drone"); ToggleModule("high2"); sim.Tick(1); UpdateHud();
        if (sim.TrainingTargetHealth != 324) throw new InvalidOperationException("Fitted weapon did not damage practice target.");
        AutosaveIfDue(5);
        if (Math.Abs(store.Load()!.Ship!.Capacitor - sim.Ship.Capacitor) > .001 || !shipHud.SaveReadout.Contains("Saved")) throw new InvalidOperationException("Periodic autosave did not persist live capacitor state.");
        Issue(CommandKind.Stop); Select("station"); Issue(CommandKind.Dock);
        for (int i = 0; i < 1500 && !sim.State.Docked; i++) sim.Tick(.1);
        if (!sim.State.Docked || !sim.Execute(new(CommandKind.RepairShip))) throw new InvalidOperationException("Station repair failed.");
        Save(); UpdateHud();
        GD.Print("FITTING SMOKE PASS: install / remove / owned hangar / damage HUD / weapon / automatic saves / repair / input isolation");
    }
    private void SmokeChat()
    {
        chat!.FocusComposer();
        if (!chat.IsTyping) throw new InvalidOperationException("Chat composer did not acquire focus.");
        _UnhandledInput(new InputEventKey { Keycode = Key.U, Pressed = true });
        if (!simulation!.State.Docked) throw new InvalidOperationException("Typing triggered a flight command.");
        chat.Draft = "Local smoke message [b]literal[/b]"; chat.SendDraft();
        if (!chat.DisplayedHistory.Contains("Local smoke message")) throw new InvalidOperationException("Local message missing.");
        chat.SelectChannel("trade");
        if (chat.DisplayedHistory.Contains("Local smoke message")) throw new InvalidOperationException("Chat leaked across channels.");
        chat.Draft = "Trade smoke message"; chat.SendDraft();
        if (!chat.DisplayedHistory.Contains("Trade smoke message")) throw new InvalidOperationException("Trade message missing.");
        chat.SelectChannel("corporation");
        if (!chat.Feedback.Contains("Join a corporation")) throw new InvalidOperationException("Corporation channel not gated.");
        chat.SelectChannel("fleet");
        if (!chat.Feedback.Contains("Join a fleet")) throw new InvalidOperationException("Fleet channel not gated.");
        var state = simulation.State; Start(state);
        if (!chat!.DisplayedHistory.Contains("Local smoke message")) throw new InvalidOperationException("Saved chat did not reload.");
        GD.Print("CHAT SMOKE PASS: channel isolation / saved history / membership gates / keyboard isolation");
    }
    private async void RunNetworkChatSmoke()
    {
        try
        {
            await chat!.ToggleConnectionAsync();
            if (!chat.IsOnline) throw new InvalidOperationException("Game panel did not connect.");
            using var peer = await FracturedDominion.Networking.HttpChatTransport.ConnectAsync(new Uri("http://127.0.0.1:5187/"), "HTTP Peer");
            var text = "Godot network smoke " + Guid.NewGuid();
            chat.Draft = text; await chat.SendDraftAsync();
            if (!(await peer.ReadAsync("local")).Any(m => m.Text == text)) throw new InvalidOperationException("Peer did not receive game message.");
            var reply = "HTTP peer reply " + Guid.NewGuid();
            await peer.SendAsync(new ChatSend(Guid.NewGuid(), "local", reply));
            for (int i = 0; i < 20 && !chat.DisplayedHistory.Contains(reply); i++) await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
            if (!chat.DisplayedHistory.Contains(reply)) throw new InvalidOperationException("Game panel did not display peer reply.");
            GD.Print("GODOT NETWORK CHAT PASS: connected panel / outbound message / inbound peer reply"); GetTree().Quit();
        }
        catch (Exception ex) { GD.PushError("GODOT NETWORK CHAT FAILED: " + ex.Message); GetTree().Quit(1); }
    }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) { Save(); GetTree().Quit(); } }
}
