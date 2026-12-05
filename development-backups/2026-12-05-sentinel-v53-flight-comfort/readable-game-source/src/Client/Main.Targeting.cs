using Godot;
using FracturedDominion.Core;
using NVector=System.Numerics.Vector3;

public partial class Main
{
    private readonly Dictionary<string,Button> overviewTargets=new();
    private readonly Dictionary<string,string> overviewNames=new();
    private readonly Dictionary<string,string> overviewStates=new();
    private Button overviewLock=null!;
    private PanelContainer? targetCard;
    private Label lockedName=null!,lockedDetails=null!,lockedStatus=null!,lockedHull=null!,lockedWeapons=null!;
    private ProgressBar lockBar=null!,targetHullBar=null!;
    private TargetSelectionOverlay? targetOverlay;
    private void InitialiseTargetPresentation()
    {
        overviewNames.Clear();overviewStates.Clear();foreach(var item in overviewTargets)overviewNames[item.Key]=item.Value.Text;
        targetOverlay=new TargetSelectionOverlay();screen.AddChild(targetOverlay);screen.MoveChild(targetOverlay,0);targetOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        targetCard=new PanelContainer {Position=new Vector2(screen.Size.X*.5f-190,18),CustomMinimumSize=new Vector2(380,0),Visible=false};screen.AddChild(targetCard);
        targetCard.AddThemeStyleboxOverride("panel",new StyleBoxFlat {BgColor=new Color("0b171eea"),BorderColor=new Color("567f78"),BorderWidthLeft=2,BorderWidthRight=1,BorderWidthTop=1,BorderWidthBottom=1,ContentMarginLeft=14,ContentMarginRight=14,ContentMarginTop=10,ContentMarginBottom=10});
        var column=new VBoxContainer();column.AddThemeConstantOverride("separation",3);targetCard.AddChild(column);
        lockedName=Text(column,"",18);lockedName.HorizontalAlignment=HorizontalAlignment.Center;
        lockedDetails=Text(column,"",11);lockedDetails.HorizontalAlignment=HorizontalAlignment.Center;
        lockedStatus=Text(column,"",12);lockedStatus.HorizontalAlignment=HorizontalAlignment.Center;
        lockedWeapons=Text(column,"",11);lockedWeapons.HorizontalAlignment=HorizontalAlignment.Center;
        lockBar=new ProgressBar {ShowPercentage=false,CustomMinimumSize=new Vector2(0,4)};column.AddChild(lockBar);
        lockBar.AddThemeStyleboxOverride("fill",new StyleBoxFlat {BgColor=new Color("d8b570")});lockBar.AddThemeStyleboxOverride("background",new StyleBoxFlat {BgColor=new Color("29353d")});
        lockedHull=Text(column,"",11);lockedHull.HorizontalAlignment=HorizontalAlignment.Center;
        targetHullBar=new ProgressBar {ShowPercentage=false,CustomMinimumSize=new Vector2(0,5)};column.AddChild(targetHullBar);
        targetHullBar.AddThemeStyleboxOverride("fill",new StyleBoxFlat {BgColor=new Color("8bbba6")});targetHullBar.AddThemeStyleboxOverride("background",new StyleBoxFlat {BgColor=new Color("4b3036")});
        var release=Button(column,"RELEASE TARGET LOCK",()=>Issue(CommandKind.UnlockTarget));release.AddThemeFontSizeOverride("font_size",11);release.FocusMode=Control.FocusModeEnum.None;
        foreach(var state in new[]{"normal","hover","pressed"})release.AddThemeStyleboxOverride(state,new StyleBoxFlat {BgColor=new Color("172d35"),ContentMarginTop=3,ContentMarginBottom=3});
    }
    private void ToggleTargetLock()
    {
        if(simulation==null)return;
        Issue(simulation.LockedTargetId==selected||simulation.LockingTargetId==selected?CommandKind.UnlockTarget:CommandKind.LockTarget);
    }
    private void UpdateTargetReadouts()
    {
        if(simulation==null||targetCard==null)return;var sim=simulation;
        foreach(var item in overviewTargets)
        {
            var state=(item.Key==selected?"selected":"")+(item.Key==sim.LockedTargetId?"locked":item.Key==sim.LockingTargetId?"acquiring":"");
            if(overviewStates.GetValueOrDefault(item.Key)==state)continue;overviewStates[item.Key]=state;
            var isSelected=item.Key==selected;var isLocked=item.Key==sim.LockedTargetId;var acquiring=item.Key==sim.LockingTargetId;
            var accent=new Color(isSelected?"77d5ed":isLocked?"8bceb2":acquiring?"d5b679":"304653");
            item.Value.Text=(isLocked?"[LOCK] ":acquiring?"[SCAN] ":isSelected?"› ":"")+overviewNames[item.Key];
            foreach(var style in new[]{"normal","hover","pressed"})item.Value.AddThemeStyleboxOverride(style,new StyleBoxFlat {BgColor=new Color(isSelected?"204452":isLocked?"163830":acquiring?"342d21":style=="normal"?"101e29":"243b49"),BorderColor=accent,BorderWidthLeft=isSelected||isLocked||acquiring?3:0,BorderWidthBottom=1,ContentMarginLeft=7,ContentMarginRight=7,ContentMarginTop=5,ContentMarginBottom=5});
            item.Value.AddThemeColorOverride("font_color",isSelected?new Color("bfeef5"):isLocked?new Color("a4dfc3"):new Color("c7deea"));
        }
        overviewLock.Text=sim.LockedTargetId==selected?"UNLOCK TARGET":sim.LockingTargetId==selected?"CANCEL TARGET LOCK":$"LOCK TARGET [{bindings.Name("lock")}]";
        overviewLock.Disabled=selected=="ship"||sim.State.Docked||sim.IsJumping;
        var id=sim.LockingTargetId??sim.LockedTargetId;targetCard.Visible=id!=null;
        controlHint.Position=new Vector2(472,id==null?18:200);
        if(id==null)return;var info=sim.Find(id);var distance=NVector.Distance(sim.State.Position,info.Position);
        lockedName.Text=info.Name.ToUpperInvariant();lockedDetails.Text=$"{info.Kind} · {sim.DistanceTo(id).Text} · {sim.DistanceTo(id).Reference}";
        lockedStatus.Text=sim.LockingTargetId!=null?$"ACQUIRING · {sim.LockSecondsRemaining:0.0}s":id=="drone"?$"TARGET LOCKED · {sim.TrainingOpponentStatus}":"TARGET LOCKED";
        lockedStatus.Modulate=new Color(sim.LockingTargetId!=null?"dfbc7d":"8cd3af");lockBar.Value=sim.LockProgress*100;lockBar.Visible=sim.LockingTargetId!=null;
        var guns=sim.Equipment.Slots.Select(x=>(Slot:x.Id,Module:sim.Installed(x.Id))).Where(x=>x.Module?.Kind==ModuleKind.Weapon).ToArray();
        var inRange=guns.Where(x=>distance<=x.Module!.Range).ToArray();
        var gunRange=guns.Select(x=>x.Module!.Range).DefaultIfEmpty(0).Max();
        var rangeText=guns.Length==0?"NO WEAPONS FITTED":inRange.Length==0?$"OUT OF RANGE · CLOSE {WorldUnits.Distance(distance-gunRange)}":inRange.All(x=>sim.Ship.Capacitor<x.Module!.EnergyCost)?"GUNS: CAPACITOR TOO LOW":inRange.Any(x=>sim.IsModuleActive(x.Slot))?"GUNS FIRING":"GUNS READY · ACTIVATE FITTED WEAPON";
        lockedWeapons.Text=rangeText;
        lockedWeapons.Modulate=new Color(inRange.Length==0?"e2bb76":"8fd3af");
        if(id==PirateController.Id&&sim.Pirate is {} contact&&distance>.01f)
        {
            var closing=NVector.Dot(sim.Velocity-contact.Velocity,(contact.Position-sim.State.Position)/distance);
            lockedDetails.Text+=$" · {(closing>=0?"closing":"opening")} {WorldUnits.Speed(closing)}";
        }
        targetHullBar.Visible=lockedHull.Visible=id=="drone"||id==PirateController.Id;
        if(id==PirateController.Id&&sim.Pirate is {} pirate)
        {
            lockedStatus.Text=sim.LockingTargetId!=null?$"ACQUIRING · {sim.LockSecondsRemaining:0.0}s":$"TARGET LOCKED · {pirate.Behaviour}";
            lockedHull.Text=$"SHIELD {pirate.Shield:0} / ARMOUR {pirate.Armour:0} / HULL {pirate.Hull:0}";
            targetHullBar.Value=(pirate.Shield+pirate.Armour+pirate.Hull)/(pirate.MaxShield+pirate.MaxArmour+pirate.MaxHull)*100;
        }
        if(id=="drone"){lockedHull.Text=$"HULL {sim.TrainingTargetHealth:0}/{Simulation.TrainingTargetMaxHealth:0}";targetHullBar.Value=sim.TrainingTargetHealth/Simulation.TrainingTargetMaxHealth*100;}
    }
    private void UpdateTargetPresentation()
    {
        if(simulation==null||targetOverlay==null)return;var sim=simulation;
        var selectedPosition=selected=="ship"?ship.Position:V(sim.ReferencePointFor(selected));
        var selectedRadius=selected=="ship"||selected=="station"?6:sim.Find(selected).Radius;
        var selectedName=selected=="ship"?"Sentinel":sim.Find(selected).Name;
        if(selected==PirateController.Id&&sim.LockedTargetId!=selected)selectedName+=$" · {DistanceText(NVector.Distance(sim.State.Position,sim.Find(selected).Position))}";
        if(selected==PirateController.Id&&sim.Pirate is {Alive:false})selectedName="";
        var id=sim.LockingTargetId??sim.LockedTargetId;
        targetOverlay.SetTargets(camera,selectedPosition,selectedRadius,selectedName,id!=null?V(sim.Find(id).Position):null,id!=null?sim.Find(id).Radius:0,id!=null?sim.Find(id).Name:"",id==selected,sim.LockingTargetId!=null,sim.LockProgress);
        targetOverlay.SetNavigation(sim.StationControlled?V(sim.Destination):null,$"{sim.StationPhase} / {sim.DockingBayId} / {WorldUnits.Distance(sim.StationRouteRemaining)}");
        targetOverlay.Visible=sim.DrivePhase!=JumpPhase.Transit;
        flightAsset?.AimWeaponsAt(sim.LockedTargetId!=null?V(sim.Find(sim.LockedTargetId).Position):null);
    }
    private static void AcquireSmokeLock(Simulation sim,string id)
    {
        if(!sim.Execute(new(CommandKind.LockTarget,id)))throw new InvalidOperationException("Test lock rejected: "+sim.Status);
        double remaining=sim.Content.Targeting.LockSeconds;
        while(remaining>1e-8){var dt=Math.Min(.1,remaining);sim.Tick(dt);remaining-=dt;}
        if(sim.LockedTargetId!=id)throw new InvalidOperationException("Target acquisition did not complete.");
    }
    private void SmokeTargeting()
    {
        var sim=simulation!;
        try
        {
            Issue(CommandKind.Undock);Select("drone");ToggleModule("high2");
            if(sim.IsModuleActive("high2"))throw new InvalidOperationException("Unlocked weapon was activated.");
            var key=new InputEventKey {Keycode=bindings.Code("lock"),PhysicalKeycode=bindings.Code("lock"),Pressed=true};
            chat!.FocusComposer();_UnhandledInput(key);if(sim.LockingTargetId!=null)throw new InvalidOperationException("Typing acquired a target.");chat.BlurComposer();
            _UnhandledInput(key);if(sim.LockingTargetId!="drone"||targetCard?.Visible!=true)throw new InvalidOperationException("Lock shortcut or acquiring card failed.");
            AcquireSmokeLock(sim,"drone");UpdateHud();UpdateTargetPresentation();
            if(!lockedStatus.Text.Contains("LOCKED")||lockBar.Value!=100||targetOverlay!.SelectedCaption!=sim.Find("drone").Name)throw new InvalidOperationException("Target HUD/overlay did not show acquired target.");
            ToggleModule("high2");sim.Tick(1);if(sim.TrainingTargetHealth!=324)throw new InvalidOperationException("Locked shot did not apply damage.");
            Select("station");UpdateTargetPresentation();
            if(sim.LockedTargetId!="drone"||!overviewStates["station"].Contains("selected")||!overviewStates["drone"].Contains("locked")||targetOverlay!.LockedCaption!=sim.Find("drone").Name)throw new InvalidOperationException("Selection and locked target were not independent.");
            ToggleModule("high2");ToggleModule("high2");sim.Tick(1);if(sim.TrainingTargetHealth!=298)throw new InvalidOperationException("Selection change redirected a locked weapon.");
            var location=V(sim.Find("drone").Position);camera.Position=location+new Vector3(0,40,80);camera.LookAt(location);
            _UnhandledInput(new InputEventMouseButton {ButtonIndex=MouseButton.Left,Pressed=true,Position=camera.UnprojectPosition(location)});UpdateTargetPresentation();
            if(selected!="drone"||!overviewStates["drone"].Contains("selected")||targetOverlay!.SelectedCaption!=sim.Find("drone").Name)throw new InvalidOperationException("World selection did not update overview and brackets.");
            Issue(CommandKind.UnlockTarget);if(sim.LockedTargetId!=null||sim.IsModuleActive("high2")||targetCard!.Visible)throw new InvalidOperationException("Unlock did not clear firing/card.");
            var path=ProjectSettings.GlobalizePath("res://../../.cache/target-binding-migration-smoke.json");
            try{File.WriteAllText(path,"{\"forward\":\"T\"}");using var migrated=new FlightControls(path);if(migrated.Code("forward")!=Key.T||migrated.Code("lock")==Key.T)throw new InvalidOperationException("New lock binding overwrote an existing custom control.");}
            finally{if(File.Exists(path))File.Delete(path);}
            GD.Print("TARGETING SMOKE PASS: lock key / acquisition panel / weapon gate / world-overview selection / independent firing target / unlock / typing isolation");
        }
        finally{Start(new CharacterState {Name="Integration Pilot"});}
    }
    private void SmokeTrainingOpponent()
    {
        var sim=simulation!;
        try
        {
            Issue(CommandKind.Undock);Select("drone");var initial=sim.Find("drone").Position;
            AcquireSmokeLock(sim,"drone");ToggleModule("high2");sim.Tick(1);ToggleModule("high2");
            for(var i=0;i<4;i++)sim.Tick(1);
            UpdateHud();UpdateTargetPresentation();equipmentVisuals.Update(sim,.01);
            if(sim.TrainingWeaponPulse<2||sim.Ship.Shield>=sim.Stats.MaxShield||initial==sim.Find("drone").Position||!lockedStatus.Text.Contains("RETURN FIRE"))throw new InvalidOperationException("Training opponent did not manoeuvre, return fire or update combat HUD.");
            if(!equipmentVisuals.EnemyShotVisible)throw new InvalidOperationException("Return-fire visual did not appear.");
            Issue(CommandKind.ResetTrainingTarget);var shots=sim.TrainingWeaponPulse;for(var i=0;i<4;i++)sim.Tick(1);
            if(sim.TrainingWeaponPulse!=shots||sim.LockedTargetId!=null)throw new InvalidOperationException("Reset did not clear training aggression and lock.");
            GD.Print("TRAINING OPPONENT SMOKE PASS: moving target / return fire / layered damage HUD / shot visual / reset ceasefire");
        }
        finally{Start(new CharacterState {Name="Integration Pilot"});}
    }
}

public partial class TargetSelectionOverlay : Control
{
    private Camera3D? camera;
    private Vector3 selectedPosition;
    private Vector3? lockPosition;
    private float selectedRadius,lockRadius,progress;
    private string selectedName="",lockName="";
    private Vector3? navigationPoint;
    private string navigationCaption="";
    public void SetNavigation(Vector3? point,string caption){navigationPoint=point;navigationCaption=caption;}
    private bool same,acquiring;
    public string SelectedCaption=>selectedName;
    public string LockedCaption=>lockName;
    public override void _Ready(){MouseFilter=MouseFilterEnum.Ignore;}
    public void SetTargets(Camera3D view,Vector3 selected,float radius,string name,Vector3? locked,float lockedRadius,string lockedName,bool selectedIsLocked,bool locking,float lockProgress)
    {camera=view;selectedPosition=selected;selectedRadius=radius;selectedName=name;lockPosition=locked;lockRadius=lockedRadius;lockName=lockedName;same=selectedIsLocked;acquiring=locking;progress=lockProgress;QueueRedraw();}
    public override void _Draw()
    {
        if(camera==null||!IsInstanceValid(camera))return;
        if(navigationPoint is Vector3 waypoint)Marker(waypoint,5,navigationCaption,new Color("e4c681"),false,false);
        if(selectedName.Length>0)Marker(selectedPosition,selectedRadius,selectedName,new Color("78d7ed"),false,same);
        if(lockPosition is Vector3 position)Marker(position,lockRadius,lockName,new Color(acquiring?"e2bb76":"8fd3af"),true,false);
    }
    private void Marker(Vector3 world,float radius,string name,Color colour,bool locked,bool skipLabel)
    {
        var point=camera!.UnprojectPosition(world);var centre=Size*.5f;var behind=camera.IsPositionBehind(world);
        if(!float.IsFinite(point.X)||!float.IsFinite(point.Y)){var local=camera.ToLocal(world);var direction=new Vector2(local.X,-local.Y);if(direction.LengthSquared()<1)direction=Vector2.Up;point=centre+direction.Normalized()*100000;}
        var visible=new Rect2(new Vector2(15,40),Size-new Vector2(30,80));
        if(behind||!visible.HasPoint(point))
        {
            var direction=point-centre;if(behind)direction=-direction;if(direction.LengthSquared()<1)direction=Vector2.Up;direction=direction.Normalized();
            // Place off-screen cues inside the clear central play area, away from overview/chat panels.
            var half=new Vector2(Math.Max(80,(Size.X-1040)*.5f),Math.Max(80,(Size.Y-440)*.5f));var origin=new Vector2(Size.X*.5f+60,Size.Y*.5f-65);
            var scale=Math.Min(half.X/Math.Max(.001f,Math.Abs(direction.X)),half.Y/Math.Max(.001f,Math.Abs(direction.Y)));point=origin+direction*scale;
            if(locked)point+=direction*10;
            var side=new Vector2(-direction.Y,direction.X);DrawPolyline(new[]{point-direction*10+side*6,point,point-direction*10-side*6},colour,2,true);
            if(!skipLabel)Label(point+new Vector2(-90,20),name+(locked?acquiring?" · LOCKING":" · LOCKED":" · SELECTED"),colour);return;
        }
        var extent=Mathf.Clamp(camera.UnprojectPosition(world+camera.GlobalBasis.X*Math.Min(radius,50)).DistanceTo(point)+8,18,90);
        if(locked)
        {
            DrawArc(point,extent+6,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*(acquiring?Math.Max(.02f,progress):1),64,colour,1.5f,true);
            DrawCircle(point,3,colour);
        }
        else foreach(var corner in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(1,1)})
        {var p=point+corner*extent;DrawLine(p,p-new Vector2(corner.X*12,0),colour,2,true);DrawLine(p,p-new Vector2(0,corner.Y*12),colour,2,true);}
        if(!skipLabel)Label(point+new Vector2(-90,extent+22),name+(locked?acquiring?" · LOCKING":" · LOCKED":" · SELECTED"),colour);
    }
    private void Label(Vector2 at,string text,Color colour)
    {var width=ThemeDB.FallbackFont.GetStringSize(text,fontSize:12).X;at.X=Mathf.Clamp(at.X,15,Math.Max(15,Size.X-width-15));at.Y=Mathf.Clamp(at.Y,55,Size.Y-25);DrawRect(new Rect2(at-new Vector2(4,14),new Vector2(width+8,20)),new Color("07121bdf"));DrawString(ThemeDB.FallbackFont,at,text,fontSize:12,modulate:colour);}
}
