using Godot;

public partial class CompactFlightUi : Control
{
    private Control root=null!;
    private ShipHud hud=null!;
    private readonly List<Control> panels=new();
    private Button toggle=null!;
    public bool Collapsed {get;private set;}
    public override void _Ready(){SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);}
    public void Initialise(Control parent,ShipHud shipHud,Control? keepTarget,Control? chat=null)
    {
        root=parent;hud=shipHud;MouseFilter=MouseFilterEnum.Ignore;
        panels.AddRange(parent.GetChildren().OfType<Control>().Where(x=>x!=keepTarget&&x.Visible&&(x is PanelContainer||x is Button)));
        if(chat!=null&&!panels.Contains(chat))panels.Add(chat);
        toggle=new Button {Text="PANELS −",CustomMinimumSize=new Vector2(100,26),FocusMode=FocusModeEnum.None,TooltipText="Collapse or restore information panels. Ship instruments and target lock remain visible."};toggle.AddThemeFontSizeOverride("font_size",11);AddChild(toggle);toggle.Pressed+=()=>SetCollapsed(!Collapsed);
    }
    public void SetCollapsed(bool collapsed)
    {Collapsed=collapsed;foreach(var panel in panels)if(IsInstanceValid(panel))panel.Visible=!collapsed;hud.SetUtilityVisible(!collapsed);toggle.Text=collapsed?"PANELS +":"PANELS −";}
    public override void _Process(double delta){if(root!=null&&toggle!=null)toggle.Position=new Vector2(root.Size.X-122,root.Size.Y-34);}
}
