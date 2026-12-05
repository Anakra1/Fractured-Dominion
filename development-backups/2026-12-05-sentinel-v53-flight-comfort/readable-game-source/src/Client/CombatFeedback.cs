using Godot;
using FracturedDominion.Core;

public partial class CombatFeedback : Node3D
{
    private Simulation sim=null!;
    private Camera3D camera=null!;
    private Node3D ship=null!;
    private CombatFeedbackOverlay overlay=null!;
    private MeshInstance3D targetImpact=null!,muzzleFlash=null!;
    private CombatAudio audio=null!;
    private PanelContainer audioPanel=null!;
    private string settingsPath="";
    private Label audioStatus=null!;
    private long shot,damage,enemyShot;
    private string? locked;
    private double hitTime,impactTime,warningCooldown;
    private bool shieldLow,capacitorLow,hullLow;
    private bool focused=true;
    public string WarningText=>overlay.Warning;
    public string HitText=>overlay.Hit;
    public bool DirectionVisible=>overlay.DamageTime>0&&overlay.Source.HasValue;
    public CombatAudio Audio=>audio;
    public void ShowAudioSettings()=>audioPanel.Show();

    public void Initialise(Simulation simulation,Control screen,Camera3D view,Node3D player,string path,Vector2? audioPosition=null,Vector2? audioPanelPosition=null)
    {
        sim=simulation;camera=view;ship=player;settingsPath=path;
        shot=sim.WeaponPulse;damage=sim.DamagePulse;enemyShot=sim.TrainingWeaponPulse+(sim.Pirate?.WeaponPulse??0);locked=sim.LockedTargetId;
        audio=new CombatAudio();AddChild(audio);audio.Initialise(CombatSoundSettings.Load(path));
        overlay=new CombatFeedbackOverlay();screen.AddChild(overlay);overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        targetImpact=Flash("e9c18b",1.8f);muzzleFlash=Flash("a4e5f3",.7f);
        var button=new Button {Text="AUDIO",Position=audioPosition??new Vector2(342,262),CustomMinimumSize=new Vector2(110,27),FocusMode=Control.FocusModeEnum.None};button.AddThemeFontSizeOverride("font_size",11);screen.AddChild(button);
        button.Pressed+=()=>{audioPanel.Visible=!audioPanel.Visible;if(!audioPanel.Visible)SaveAudio();};
        audioPanel=new PanelContainer {Position=audioPanelPosition??new Vector2(22,302),CustomMinimumSize=new Vector2(430,0),Visible=false};screen.AddChild(audioPanel);
        var column=new VBoxContainer();audioPanel.AddChild(column);
        column.AddChild(new Label {Text="COMBAT AUDIO"});
        var level=new Label {Text=$"Volume · {audio.Settings.Volume*100:0}%"};column.AddChild(level);
        var volume=new HSlider {MinValue=0,MaxValue=100,Step=1,Value=audio.Settings.Volume*100,FocusMode=Control.FocusModeEnum.None};column.AddChild(volume);
        volume.ValueChanged+=v=>{audio.Settings.Volume=(float)v/100;level.Text=$"Volume · {v:0}%";audio.ApplyVolume();};volume.DragEnded+=_=>SaveAudio();
        var mute=new CheckButton {Text="Mute combat audio",ButtonPressed=audio.Settings.Muted,FocusMode=Control.FocusModeEnum.None};column.AddChild(mute);mute.Toggled+=v=>{audio.Settings.Muted=v;audio.ApplyVolume();SaveAudio();};
        var warnings=new CheckButton {Text="Warning sounds (visual warnings stay on)",ButtonPressed=audio.Settings.Warnings,FocusMode=Control.FocusModeEnum.None};column.AddChild(warnings);warnings.Toggled+=v=>{audio.Settings.Warnings=v;audio.ApplyVolume();SaveAudio();};
        var test=new Button {Text="TEST SOUND",FocusMode=Control.FocusModeEnum.None};column.AddChild(test);test.Pressed+=()=>audio.Play("pulse");
        audioStatus=new Label {Text="Original synthesised combat effects"};audioStatus.AddThemeFontSizeOverride("font_size",12);column.AddChild(audioStatus);
        var close=new Button {Text="CLOSE",FocusMode=Control.FocusModeEnum.None};column.AddChild(close);close.Pressed+=()=>{SaveAudio();audioPanel.Hide();};
    }
    private MeshInstance3D Flash(string colour,float radius)
    {
        var mesh=new MeshInstance3D {Mesh=new SphereMesh {Radius=radius,Height=radius*2,RadialSegments=12,Rings=8},MaterialOverride=new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=new Color(colour),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,EmissionEnabled=true,Emission=new Color(colour)},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Visible=false};AddChild(mesh);return mesh;
    }
    private void SaveAudio()
    {
        try{audio.Settings.Save(settingsPath);audioStatus.Text="Audio settings saved";}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){audioStatus.Text="Unable to save audio settings; current session still works.";}
    }
    public void Shutdown(){audio.StopAll();}
    public void Update(double delta,bool hasFocus,Vector3 muzzle)
    {
        if(focused&&!hasFocus)audio.StopAll();focused=hasFocus;
        hitTime=Math.Max(0,hitTime-delta);impactTime=Math.Max(0,impactTime-delta);warningCooldown=Math.Max(0,warningCooldown-delta);
        overlay.DamageTime=Math.Max(0,overlay.DamageTime-delta);
        var localSpace=!sim.State.Docked&&!sim.IsJumping;
        if(shot!=sim.WeaponPulse)
        {
            if(sim.WeaponPulse>shot&&localSpace)
            {
                impactTime=.24;hitTime=.65;targetImpact.Position=V(sim.LastWeaponImpact);overlay.Hit=$"HIT · {sim.LastWeaponDamage:0} DAMAGE";
                if(hasFocus){audio.Play(sim.Installed(sim.LastWeaponSlot)?.Id=="railgun"?"rail":"pulse");audio.Play("metal",gainDb:-7);}
            }
            shot=sim.WeaponPulse;
        }
        var enemyPulse=sim.TrainingWeaponPulse+(sim.Pirate?.WeaponPulse??0);
        if(enemyShot!=enemyPulse)
        {
            if(enemyPulse>enemyShot&&localSpace&&hasFocus)audio.Play("enemy",gainDb:-6);
            enemyShot=enemyPulse;
        }
        if(damage!=sim.DamagePulse)
        {
            if(sim.DamagePulse>damage&&localSpace)
            {
                overlay.DamageTime=.85;overlay.Source=sim.LastDamage.Source.HasValue?V(sim.LastDamage.Source.Value):null;
                overlay.HullHit=sim.LastDamage.Hull>0;overlay.StructureHit=sim.LastDamage.Armour+sim.LastDamage.Hull>0;
                overlay.Damage=$"{(sim.LastDamage.Hull>0?"HULL":sim.LastDamage.Armour>0?"ARMOUR":"SHIELD")} HIT · {sim.LastDamage.Total:0}";
                if(hasFocus)audio.Play(overlay.StructureHit?"metal":"shield");
            }
            damage=sim.DamagePulse;
        }
        if(locked!=sim.LockedTargetId){if(sim.LockedTargetId!=null&&hasFocus&&localSpace)audio.Play("lock");locked=sim.LockedTargetId;}
        var stats=sim.Stats;
        shieldLow=Low(shieldLow,sim.Ship.Shield/stats.MaxShield,.25f);
        capacitorLow=Low(capacitorLow,sim.Ship.Capacitor/stats.MaxCapacitor,.2f);
        hullLow=Low(hullLow,sim.Ship.Hull/stats.MaxHull,.25f);
        overlay.Warning=!localSpace?"":string.Join("  ·  ",new[]{hullLow?"HULL CRITICAL":null,shieldLow?(sim.Ship.Shield<=0?"SHIELDS DOWN":"SHIELDS LOW"):null,capacitorLow?"CAPACITOR LOW":null}.Where(x=>x!=null));
        if(overlay.Warning.Length>0&&warningCooldown<=0&&hasFocus){audio.Play("warning",true);warningCooldown=8;}
        if(overlay.Warning.Length==0)warningCooldown=0;
        targetImpact.Visible=localSpace&&impactTime>0;muzzleFlash.Visible=targetImpact.Visible&&impactTime>.14;
        if(targetImpact.Visible){targetImpact.Scale=Vector3.One*(1+(float)(.24-impactTime)*9);var material=(StandardMaterial3D)targetImpact.MaterialOverride;var colour=material.AlbedoColor;colour.A=(float)(impactTime/.24);material.AlbedoColor=colour;}
        muzzleFlash.Position=muzzle;
        if(!localSpace){overlay.DamageTime=0;hitTime=0;}
        overlay.HitTime=hitTime;overlay.Camera=camera;overlay.Player=ship.GlobalPosition;overlay.QueueRedraw();
    }
    private static bool Low(bool previous,float fraction,float threshold)=>fraction<=(previous?threshold+.1f:threshold);
    private static Vector3 V(System.Numerics.Vector3 value)=>new(value.X,value.Y,value.Z);
}

public partial class CombatFeedbackOverlay : Control
{
    public Camera3D Camera=null!;
    public Vector3 Player;
    public Vector3? Source;
    public string Hit="",Damage="",Warning="";
    public double HitTime,DamageTime;
    public bool StructureHit,HullHit;
    public override void _Ready(){MouseFilter=MouseFilterEnum.Ignore;}
    public override void _Draw()
    {
        var centre=Size*.5f;
        if(HitTime>0)
        {
            var colour=new Color("b7e2db");colour.A=(float)Math.Min(1,HitTime*4);
            foreach(var corner in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(1,1)})DrawLine(centre+corner*10,centre+corner*16,colour,2,true);
            Caption(Hit,centre+new Vector2(0,41),colour);
        }
        if(DamageTime>0)
        {
            var colour=new Color(HullHit?"ed776b":StructureHit?"e0ab70":"8bcbe4");colour.A=(float)Math.Min(1,DamageTime*2);
            Caption(Damage,centre+new Vector2(0,-57),colour);
            if(Source.HasValue&&Camera!=null)
            {
                var local=Camera.GlobalBasis.Inverse()*(Source.Value-Player);var direction=new Vector2(local.X,-local.Y);
                if(direction.LengthSquared()<.01f)direction=local.Z>0?Vector2.Down:Vector2.Up;
                direction=direction.Normalized();var angle=direction.Angle();var at=centre+direction*91;var side=new Vector2(-direction.Y,direction.X);
                DrawArc(centre,91,angle-.22f,angle+.22f,20,colour,4,true);
                DrawPolyline(new[]{at-direction*12+side*6,at,at-direction*12-side*6},colour,2,true);
                Caption(local.Z>0?"INCOMING · BEHIND":"INCOMING",centre+new Vector2(0,-80),colour);
            }
        }
        if(Warning.Length>0)Caption(Warning,new Vector2(Size.X*.5f,Size.Y-320),new Color("e5af71"));
    }
    private void Caption(string text,Vector2 at,Color colour)
    {
        var width=ThemeDB.FallbackFont.GetStringSize(text,fontSize:13).X;var pos=at-new Vector2(width/2,0);
        DrawRect(new Rect2(pos-new Vector2(8,16),new Vector2(width+16,23)),new Color("071019df"));DrawString(ThemeDB.FallbackFont,pos,text,fontSize:13,modulate:colour);
    }
}
