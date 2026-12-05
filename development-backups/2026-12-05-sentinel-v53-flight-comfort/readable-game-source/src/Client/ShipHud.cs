using Godot;
using FracturedDominion.Core;

public partial class ShipHud : Control
{
    private Simulation simulation=null!;
    private readonly Dictionary<string,ModuleDialButton> modules=new();
    private readonly Dictionary<string,string> readouts=new();
    private readonly Dictionary<string,Label> percentages=new();
    private Label autosave=null!,condition=null!,speed=null!,capacitor=null!;
    private Button testHit=null!,modeButton=null!;
    private Button resetTarget=null!;
    private Button firstPersonButton=null!;
    private bool firstPerson;
    private bool utilitiesAllowed;
    private Vector2 Centre=>new(Size.X*.5f-80,Size.Y-135);
    private static readonly Color ShieldColour=new("b8d4de"),ArmourColour=new("929fa8"),HullColour=new("6c838f"),CapColour=new("dfac5e");
    public string ShieldReadout=>readouts["Shield"];
    public string CapacitorReadout=>readouts["Capacitor"];
    public string SaveReadout=>autosave.Text;
    public string ModuleReadout(string slot)=>modules[slot].Readout;
    public void Initialise(Simulation sim,Action<string> toggle,Action fitting,Action<CommandKind> issue,bool trainingControls=true)
    {
        simulation=sim;MouseFilter=MouseFilterEnum.Ignore;SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var c=Centre;
        modeButton=SmallButton("TACTICAL CONTROL",c+new Vector2(-108,-155),new Vector2(216,26),()=>ModeRequested?.Invoke());
        modeButton.TooltipText="Switch between manual chase-camera flight and tactical orders. Momentum is preserved.";
        firstPersonButton=SmallButton("FIRST PERSON [F8]",c+new Vector2(124,-155),new Vector2(180,26),()=>FirstPersonRequested?.Invoke());
        firstPersonButton.TooltipText="Toggle a forward-facing view from the ship. Flight mode, target lock and momentum are preserved.";
        condition=LabelAt("",c+new Vector2(-130,-123),260,10,new Color("899ca7"));
        var keys=new[]{"Shield","Armour","Hull"};
        for(int i=0;i<keys.Length;i++)percentages[keys[i]]=LabelAt("",c+new Vector2(-96+i*66,-66),64,9,i==0?ShieldColour:i==1?ArmourColour:HullColour);
        capacitor=LabelAt("",c+new Vector2(-47,30),94,11,CapColour);
        speed=LabelAt("",c+new Vector2(-68,61),136,15,new Color("d1e1e3"));
        var mode=LabelAt("",c+new Vector2(-58,44),116,10,new Color("7e9aa8"));mode.Name="NavigationMode";
        SmallButton("STOP",c+new Vector2(-108,88),new Vector2(100,25),()=>issue(CommandKind.Stop));
        SmallButton("ENGINE BOOST",c+new Vector2(8,88),new Vector2(100,25),()=>toggle("propulsion"));
        for(int i=0;i<sim.Equipment.Slots.Length;i++)
        {
            var slot=sim.Equipment.Slots[i];var row=i/2;var column=i%2;
            var button=new ModuleDialButton {Position=c+new Vector2(152+column*60,-76+row*58),Size=new Vector2(50,50),CustomMinimumSize=new Vector2(50,50),ShortcutNumber=i+1,FocusMode=FocusModeEnum.None,MouseDefaultCursorShape=CursorShape.PointingHand};
            AddChild(button);modules[slot.Id]=button;button.Pressed+=()=>{if(sim.Installed(slot.Id)==null)fitting();else toggle(slot.Id);};
            if(column==0){LabelAt(new[]{"WEAPONS / TOOLS","DEFENCE","ENGINEERING"}[row],c+new Vector2(276,-65+row*58),126,10,new Color("95aab4"));LabelAt(new[]{"MINING · WEAPONS","SHIELDS · ARMOUR","DRIVE · CAPACITOR"}[row],c+new Vector2(276,-49+row*58),126,9,new Color("677d88"));}
        }
        SmallButton(trainingControls?"SHIP FITTING":"LOADOUT / INVENTORY",c+new Vector2(152,108),new Vector2(142,25),fitting);
        SmallButton("CONTROLS",c+new Vector2(300,108),new Vector2(98,25),()=>ControlsRequested?.Invoke());
        autosave=LabelAt("AUTOSAVE · Starting…",c+new Vector2(-115,114),245,10,new Color("80aa9a"));
        testHit=SmallButton("DEFENCE TEST · 80",new Vector2(22,262),new Vector2(162,27),()=>issue(CommandKind.TrainingHit));testHit.TooltipText="Non-lethal damage test through shield, armour and hull. Repair at the station.";
        resetTarget=SmallButton("RESET TARGET",new Vector2(192,262),new Vector2(140,27),()=>issue(CommandKind.ResetTrainingTarget));utilitiesAllowed=trainingControls;SetUtilityVisible(true);Refresh();
    }
    public void SetUtilityVisible(bool visible){testHit.Visible=resetTarget.Visible=utilitiesAllowed&&visible;}
    public event Action? ModeRequested;
    public event Action? ControlsRequested;
    public event Action? FirstPersonRequested;
    public void SetFirstPerson(bool active,string key)
    {firstPerson=active;firstPersonButton.Text=$"{(active?"EXTERNAL VIEW":"FIRST PERSON")} [{key}]";QueueRedraw();}
    public Func<int,string>? ModuleKeyName {get;set;}
    private Label LabelAt(string text,Vector2 position,float width,int size,Color colour)
    {var label=new Label {Text=text,Position=position,Size=new Vector2(width,15),HorizontalAlignment=HorizontalAlignment.Center,MouseFilter=MouseFilterEnum.Ignore};label.AddThemeFontSizeOverride("font_size",size);label.AddThemeColorOverride("font_color",colour);AddChild(label);return label;}
    private Button SmallButton(string text,Vector2 position,Vector2 size,Action action)
    {
        var button=new Button {Text=text,Position=position,CustomMinimumSize=size,Size=size,FocusMode=FocusModeEnum.None};button.AddThemeFontSizeOverride("font_size",11);
        foreach(var state in new[]{"normal","hover","pressed"})button.AddThemeStyleboxOverride(state,new StyleBoxFlat {BgColor=new Color(state=="normal"?"0c171ed9":"1d303bdd"),BorderColor=new Color("354b56"),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,CornerRadiusBottomLeft=3,CornerRadiusBottomRight=3,CornerRadiusTopLeft=3,CornerRadiusTopRight=3,ContentMarginTop=3,ContentMarginBottom=3,ContentMarginLeft=6,ContentMarginRight=6});
        AddChild(button);button.Pressed+=action;return button;
    }
    public void SaveFeedback(string text,bool failed=false){autosave.Text=text;autosave.AddThemeColorOverride("font_color",new Color(failed?"f19393":"80aa9a"));}
    public void Refresh()
    {
        var stats=simulation.Stats;var ship=simulation.Ship;
        Meter("Shield",ship.Shield,stats.MaxShield);Meter("Armour",ship.Armour,stats.MaxArmour);Meter("Hull",ship.Hull,stats.MaxHull);Meter("Capacitor",ship.Capacitor,stats.MaxCapacitor);
        condition.Text=ship.Hull<=0?"HULL DISABLED":ship.Hull<stats.MaxHull*.25f?"HULL CRITICAL · REPAIR AT STATION":$"REACTOR {stats.PowerUsed}/{stats.PowerCapacity} MW  ·  CPU {stats.CpuUsed}/{stats.CpuCapacity}";condition.Modulate=ship.Hull<stats.MaxHull*.25f?new Color("ef7c76"):Colors.White;
        modeButton.Disabled=simulation.StationControlled;
        modeButton.Text=simulation.StationControlled?"STATION CONTROL":simulation.ControlMode==FlightControlMode.Manual?$"MANUAL · ASSIST {(simulation.FlightAssist?"ON":"OFF")}":"TACTICAL CONTROL";
        capacitor.Text=$"CAP {100*ship.Capacitor/Math.Max(1,stats.MaxCapacitor):0}%";
        speed.Text=simulation.IsJumping?"JUMP DRIVE":WorldUnits.Speed(simulation.CurrentSpeed);
        GetNode<Label>("NavigationMode").Text=simulation.State.Docked?"DOCKED":simulation.StationControlled?simulation.StationPhase.ToString().ToUpperInvariant():simulation.IsJumping?simulation.DrivePhase.ToString().ToUpperInvariant():$"THRUST {simulation.ThrustFraction*100:0}%";testHit.Disabled=simulation.State.Docked||simulation.IsJumping||ship.Hull<=0;
        for(int i=0;i<simulation.Equipment.Slots.Length;i++)
        {
            var slot=simulation.Equipment.Slots[i];var module=simulation.Installed(slot.Id);var button=modules[slot.Id];var state=module==null?"EMPTY":!module.Activatable?"PASSIVE":simulation.IsModuleActive(slot.Id)?"ON":"OFF";
            button.Readout=$"{i+1} · {module?.Name??slot.Name} [{state}]";button.Kind=module?.Kind;button.State=state;button.Cycle=simulation.ModuleCycleProgress(slot.Id);
            button.ShortcutLabel=ModuleKeyName?.Invoke(i+1)??(i+1).ToString();
            button.TooltipText=module==null?$"{slot.Name}: empty. Click to open fitting.":$"{button.Readout}\n{module.Description}\n{module.Power} MW · {module.Cpu} CPU"+(module.Activatable?$"\n{module.EnergyCost:0.#} capacitor / {module.CycleSeconds:0.#}s cycle":"\nPassive bonus; no activation required.");button.QueueRedraw();
        }
        QueueRedraw();
    }
    private void Meter(string id,float value,float max)
    {readouts[id]=$"{value:0}/{max:0} · {(max>0?value/max*100:0):0}%";if(percentages.TryGetValue(id,out var label)){label.Text=$"{id.ToUpperInvariant()} {(max>0?value/max*100:0):0}%";label.TooltipText=id+" "+readouts[id];label.MouseFilter=MouseFilterEnum.Stop;}if(id=="Capacitor"){capacitor.TooltipText=id+" "+readouts[id];capacitor.MouseFilter=MouseFilterEnum.Stop;}}
    public override void _Draw()
    {
        if(simulation==null)return;var c=Centre;var stats=simulation.Stats;var ship=simulation.Ship;
        if(firstPerson)
        {
            var aim=Size*.5f;var colour=new Color(.65f,.85f,.9f,.75f);
            foreach(var axis in new[]{Vector2.Right,Vector2.Left,Vector2.Up,Vector2.Down})DrawLine(aim+axis*7,aim+axis*17,colour,1,true);
            DrawCircle(aim,1.5f,colour);
        }
        DrawCircle(c,110,new Color("081017e8"));DrawArc(c,111,0,Mathf.Tau,128,new Color("34454e"),1,true);
        DefenceArc(c,99,ship.Shield/Math.Max(1,stats.MaxShield),ShieldColour);DefenceArc(c,88,ship.Armour/Math.Max(1,stats.MaxArmour),ArmourColour);DefenceArc(c,77,ship.Hull/Math.Max(1,stats.MaxHull),HullColour);
        var core=c+new Vector2(0,-10);DrawCircle(core,46,new Color("141d23"));DrawArc(core,47,0,Mathf.Tau,80,new Color("53616b"),2,true);
        var fraction=ship.Capacitor/Math.Max(1,stats.MaxCapacitor);
        for(int ring=0;ring<3;ring++)for(int segment=0;segment<16;segment++){var angle=segment*Mathf.Tau/16-Mathf.Pi/2;DrawArc(core,17+ring*8,angle+.055f,angle+Mathf.Tau/16-.055f,8,(ring*16+segment+.5f)/48<=fraction?CapColour:new Color("352e24"),5,true);}
        DrawCircle(core,7,new Color("b98543"));DrawCircle(core,3,new Color("1a1917"));DrawArc(c,62,Mathf.DegToRad(35),Mathf.DegToRad(145),36,new Color("293d49"),9,true);
        var speedFraction=Math.Clamp(simulation.CurrentSpeed/Math.Max(1,simulation.FlightSpeed),0,1);if(speedFraction>0)DrawArc(c,62,Mathf.DegToRad(145)-Mathf.DegToRad(110)*speedFraction,Mathf.DegToRad(145),36,new Color("5c9bae"),9,true);
        DrawLine(c+new Vector2(121,-72),c+new Vector2(121,97),new Color("34454e"),1,true);
    }
    private void DefenceArc(Vector2 centre,float radius,float fraction,Color colour)
    {for(int i=0;i<42;i++){var angle=Mathf.DegToRad(150+i*240f/42);DrawArc(centre,radius,angle,angle+Mathf.DegToRad(240f/42-1.2f),3,(i+.5f)/42<=fraction?colour:new Color("622d34"),7,true);}}
}

public partial class ModuleDialButton : Button
{
    public int ShortcutNumber {get;set;}
    public string ShortcutLabel {get;set;}="";
    public ModuleKind? Kind {get;set;}
    public string State {get;set;}="EMPTY";
    public string Readout {get;set;}="";
    public float Cycle {get;set;}
    public override void _Ready()
    {foreach(var state in new[]{"normal","hover","pressed","focus"})AddThemeStyleboxOverride(state,new StyleBoxFlat {BgColor=new Color(state=="normal"?"17242b":"2a3c44"),BorderColor=new Color("5a6e77"),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,CornerRadiusBottomLeft=25,CornerRadiusBottomRight=25,CornerRadiusTopLeft=25,CornerRadiusTopRight=25});}
    public override void _Draw()
    {
        var c=Size*.5f;var colour=new Color(State=="ON"?"8dc8a9":State=="EMPTY"?"4a5b65":"c2c9c7");DrawArc(c,21,0,Mathf.Tau,64,new Color("3e535d"),2,true);
        if(State=="ON")DrawArc(c,23,-Mathf.Pi/2,-Mathf.Pi/2+Math.Max(.015f,Cycle)*Mathf.Tau,64,new Color("69c49a"),3,true);
        void Line(Vector2 a,Vector2 b,float width=2)=>DrawLine(c+a,c+b,colour,width,true);
        switch(Kind)
        {
            case ModuleKind.Mining:Line(new(-10,-7),new(8,9));Line(new(-8,-9),new(10,-1));Line(new(-1,-2),new(-9,10));break;
            case ModuleKind.Weapon:Line(new(-7,8),new(7,-7),6);Line(new(-1,9),new(11,-5));Line(new(2,-8),new(10,0));break;
            case ModuleKind.Shield:DrawPolyline(new[]{c+new Vector2(-10,-9),c+new Vector2(0,-12),c+new Vector2(10,-9),c+new Vector2(8,3),c+new Vector2(0,12),c+new Vector2(-8,3),c+new Vector2(-10,-9)},colour,2,true);break;
            case ModuleKind.Armour:DrawPolyline(new[]{c+new Vector2(-11,-5),c+new Vector2(0,-12),c+new Vector2(11,-5),c+new Vector2(11,6),c+new Vector2(0,12),c+new Vector2(-11,6),c+new Vector2(-11,-5)},colour,2,true);Line(new(-6,0),new(6,0));break;
            case ModuleKind.Propulsion:Line(new(-8,5),new(0,-11));Line(new(0,-11),new(8,5));Line(new(-5,8),new(-3,13));Line(new(0,6),new(0,14));Line(new(5,8),new(3,13));break;
            case ModuleKind.Capacitor:for(int i=0;i<3;i++)DrawRect(new Rect2(c+new Vector2(-9,-9+i*7),new Vector2(18,4)),colour);break;
            default:Line(new(-7,0),new(7,0),1);Line(new(0,-7),new(0,7),1);break;
        }
        var shortcut=string.IsNullOrEmpty(ShortcutLabel)?ShortcutNumber.ToString():ShortcutLabel;DrawString(ThemeDB.FallbackFont,new Vector2(3,12),shortcut.Length>3?shortcut[..3]:shortcut,fontSize:10,modulate:new Color("a3b2b9"));if(State=="PASSIVE")DrawCircle(c+new Vector2(14,15),2,new Color("a8b7c2"));
    }
}
