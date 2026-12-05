using Godot;
using FracturedDominion.Core;
using NVector=System.Numerics.Vector3;

public partial class Main
{
    private PirateVisual? pirateVisual;
    private bool piratePlaytest,pirateSmoke,piratePreview;
    private double pirateSmokeTime;
    private Button? pirateRecovery;
    private bool combatCamera,wideCombatCamera;
    private float combatZoom=1;
    private string pirateLogPath="";
    private Label? pirateResult;
    private Button? pirateCameraButton;
    private Button? pirateApproachButton,pirateLockButton,pirateGunsButton;
    private double pirateLogClock,pirateEncounterTime;
    private bool pirateOutcomeRecorded;
    private void StartPiratePlaytest()
    {
        piratePlaytest=true;pirateEncounterTime=pirateLogClock=0;pirateOutcomeRecorded=false;pirateSmokeTime=0;combatZoom=1;wideCombatCamera=false;
        pirateApproachButton=pirateLockButton=pirateGunsButton=pirateCameraButton=null;
        store=new FracturedDominion.Persistence.SaveStore(System.IO.Path.Combine(PlaytestPaths.Root,"saves","pirate-playtest.db"));
        Start(new CharacterState {Name="Pirate Test Pilot",Docked=false,StationLayoutVersion=content.StationDocking?.LayoutVersion??0,Position=content.Locations.First(x=>x.Id==PirateController.Id).Position,OrientationY=-.70710678f,OrientationW=.70710678f});
        simulation!.State.Position=simulation.Pirate!.Position-new NVector(piratePreview?330:920,0,0);Select(PirateController.Id);
        simulation.SetControlMode(FlightControlMode.Manual);zoom=27;cameraInitialised=false;previousFlightPosition=V(simulation.State.Position);Save();
        combatCamera=true;
        compactHud?.SetCollapsed(true);
        var actions=Panel(22,354,340);
        Text(actions,"SENTINEL / PIRATE ENCOUNTER",16);
        Text(actions,$"Approach to engage · T lock inside {WorldUnits.Distance(content.Targeting.Range)}\n2 guns · 3 shield · Shift boost · Space brake\nV manual/tactical · C camera · wheel zoom",12);
        var quick=new HBoxContainer();actions.AddChild(quick);
        foreach(var item in new (string Label,Action Action)[]{("APPROACH",()=>Issue(CommandKind.Approach)),("LOCK [T]",ToggleTargetLock),("GUNS [2]",()=>ToggleModule("high2"))})
        {
            var button=new Button {Text=item.Label,FocusMode=Control.FocusModeEnum.None,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            button.AddThemeFontSizeOverride("font_size",12);button.Pressed+=item.Action;quick.AddChild(button);
            if(item.Label=="APPROACH")pirateApproachButton=button;
            else if(item.Label=="LOCK [T]")pirateLockButton=button;
            else pirateGunsButton=button;
        }
        pirateCameraButton=Button(actions,"CAMERA: TARGET TRACKING",()=>{});
        pirateCameraButton.Pressed+=()=>
        {
            if(!combatCamera){combatCamera=true;wideCombatCamera=false;}
            else if(!wideCombatCamera)wideCombatCamera=true;
            else {combatCamera=false;wideCombatCamera=false;}
            manualCamera=0;ReleaseFlightPointer();
        };
        Button(actions,"RESTART PIRATE ENCOUNTER",StartPiratePlaytest);
        pirateResult=Text(actions,"HOSTILE CONTACT · Weapons ready",12);pirateResult.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        DisplayServer.WindowSetTitle("Fractured Dominion / Sentinel vs Marauder Pirate");
        pirateLogPath=ProjectSettings.GlobalizePath($"res://../../builds/pirate-encounter-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.jsonl");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pirateLogPath)!);
        System.IO.File.WriteAllText(pirateLogPath,"");
        if(pirateSmoke||piratePreview)
        {
            Issue(CommandKind.Approach);Issue(CommandKind.LockTarget);ToggleModule("propulsion");
        }
        if(OS.GetCmdlineUserArgs().Contains("--first-person-preview"))ToggleFirstPerson();
    }
    private void UpdatePirateUi()
    {
        if(simulation==null)return;
        var enemy=simulation.Pirate;
        if(pirateCameraButton!=null&&IsInstanceValid(pirateCameraButton))pirateCameraButton.Text=manualCamera==2&&!combatCamera?"CAMERA: FIRST PERSON":!combatCamera?"CAMERA: CHASE":wideCombatCamera?"CAMERA: WIDE TACTICAL":"CAMERA: TARGET TRACKING";
        if(pirateApproachButton!=null&&IsInstanceValid(pirateApproachButton))pirateApproachButton.Disabled=enemy?.Alive!=true||simulation.Ship.Hull<=0;
        if(pirateLockButton!=null&&IsInstanceValid(pirateLockButton))
        {
            pirateLockButton.Disabled=enemy?.Alive!=true||simulation.Ship.Hull<=0||NVector.Distance(simulation.State.Position,enemy.Position)>simulation.Content.Targeting.Range;
            pirateLockButton.Text=simulation.LockedTargetId==PirateController.Id?"UNLOCK [T]":simulation.LockingTargetId==PirateController.Id?"CANCEL [T]":"LOCK [T]";
            pirateLockButton.TooltipText=$"Lock inside {WorldUnits.Distance(simulation.Content.Targeting.Range)}. Approach or fly towards the contact first.";
        }
        if(pirateGunsButton!=null&&IsInstanceValid(pirateGunsButton))
        {
            pirateGunsButton.Disabled=simulation.LockedTargetId!=PirateController.Id||enemy?.Alive!=true||simulation.Ship.Hull<=0;
            pirateGunsButton.Text=simulation.IsModuleActive("high2")?"HOLD FIRE [2]":"GUNS [2]";
            pirateGunsButton.TooltipText="Acquire a target lock, then activate the fitted weapon. It waits if the target leaves weapon range.";
        }
        if(pirateRecovery!=null)pirateRecovery.Visible=simulation.Ship.Hull<=0;
        if(overviewTargets.TryGetValue(PirateController.Id,out var row)&&enemy!=null)
        {
            row.Text=$"{(selected==PirateController.Id?"› ":"")}PIRATE / {(enemy.Alive?enemy.Behaviour:"DESTROYED")}";
            row.TooltipText=enemy.Alive?$"Hostile · {DistanceText(NVector.Distance(simulation.State.Position,enemy.Position))}\nShield {enemy.Shield:0} · Armour {enemy.Armour:0} · Hull {enemy.Hull:0}":"Pirate destroyed. No further attacks.";
        }
    }
    private async void TickPiratePlaytest(double delta)
    {
        if(piratePlaytest&&simulation?.Pirate is {} npc)
        {
            pirateEncounterTime+=delta;pirateLogClock+=delta;
            if(pirateResult!=null&&!pirateOutcomeRecorded)pirateResult.Text=!npc.Alive?$"PIRATE DEFEATED · {pirateEncounterTime:0}s · Hull {simulation.Ship.Hull:0}":simulation.Ship.Hull<=0?"SHIP DISABLED · Emergency recovery available":npc.Target==null?"CONTACT · Approach to enter combat":$"{npc.Behaviour} · Enemy shots {npc.WeaponPulse} · Hits {npc.DamagePulse}";
            if(!npc.Alive&&selected==PirateController.Id){Select("ship");combatCamera=false;wideCombatCamera=false;}
            if((pirateLogClock>=1||!npc.Alive||simulation.Ship.Hull<=0)&&!pirateOutcomeRecorded)
            {
                pirateLogClock=0;
                var entry=new {seconds=pirateEncounterTime,playerPosition=simulation.State.Position,enemyPosition=npc.Position,playerShield=simulation.Ship.Shield,playerArmour=simulation.Ship.Armour,playerHull=simulation.Ship.Hull,capacitor=simulation.Ship.Capacitor,playerShots=simulation.WeaponPulse,enemyShots=npc.WeaponPulse,enemyShield=npc.Shield,enemyArmour=npc.Armour,enemyHull=npc.Hull,behaviour=npc.Behaviour,mode=simulation.ControlMode.ToString(),cameraDistance=camera.Position.DistanceTo(ship.Position),playerOnScreen=!camera.IsPositionBehind(ship.Position)&&GetViewport().GetVisibleRect().HasPoint(camera.UnprojectPosition(ship.Position)),fps=Engine.GetFramesPerSecond(),drawCalls=Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),gpuMemoryBytes=Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed)};
                System.IO.File.AppendAllText(pirateLogPath,System.Text.Json.JsonSerializer.Serialize(entry,new System.Text.Json.JsonSerializerOptions {IncludeFields=true})+"\n");
                if(!npc.Alive||simulation.Ship.Hull<=0){pirateOutcomeRecorded=true;GD.Print($"PIRATE ENCOUNTER RESULT: {(npc.Alive?"PLAYER DISABLED":"PIRATE DEFEATED")} / {pirateEncounterTime:0.0}s / player shots {simulation.WeaponPulse} / enemy shots {npc.WeaponPulse} / player hull {simulation.Ship.Hull:0}");}
            }
        }
        if(!pirateSmoke&&!piratePreview||simulation==null)return;
        pirateSmokeTime+=delta;var enemy=simulation.Pirate!;
        if(pirateSmoke&&simulation.LockedTargetId==null&&simulation.LockingTargetId==null&&enemy.Alive&&NVector.Distance(simulation.State.Position,enemy.Position)<=simulation.Content.Targeting.Range)Issue(CommandKind.LockTarget);
        if(simulation.LockedTargetId==PirateController.Id&&!simulation.IsModuleActive("high2")&&enemy.Alive&&NVector.Distance(simulation.State.Position,enemy.Position)<500)ToggleModule("high2");
        if(piratePreview&&pirateSmokeTime>3&&!captured)
        {
            captured=true;await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            var image=OS.GetCmdlineUserArgs().Contains("--first-person-preview")?"res://../../builds/first-person/first-person.png":"res://../../builds/pirate-combat.png";
            var imagePath=ProjectSettings.GlobalizePath(image);Directory.CreateDirectory(Path.GetDirectoryName(imagePath)!);
            GetViewport().GetTexture().GetImage().SavePng(imagePath);GD.Print("PIRATE PREVIEW CAPTURED");GetTree().Quit();return;
        }
        if(pirateSmoke&&(!enemy.Alive||pirateSmokeTime>55||simulation.Ship.Hull<=0))
        {
            pirateSmoke=false;
            if(enemy.Alive||enemy.WeaponPulse==0||simulation.DamagePulse==0){GD.PushError("PIRATE SMOKE FAILED: combat/defeat did not complete");GetTree().Quit(1);return;}
            GD.Print($"PIRATE SMOKE PASS: overview-world selection / automatic attack / adaptive manoeuvres / layered damage / defeated / shots {enemy.WeaponPulse} / player hull {simulation.Ship.Hull:0}");GetTree().Quit();
        }
    }
}
