using Godot;
using FracturedDominion.Core;

public partial class InventoryView : VBoxContainer
{
    private Simulation sim=null!;
    private Label cargo=null!,location=null!;
    private ProgressBar capacity=null!;
    private ItemList fitted=null!,hangar=null!;
    private string signature="";
    public string CargoText=>cargo.Text;
    public string HangarText {get;private set;}="";
    public void Initialise(Simulation simulation)
    {
        sim=simulation;AddThemeConstantOverride("separation",12);
        location=new Label();AddChild(location);
        cargo=new Label();cargo.AddThemeFontSizeOverride("font_size",20);AddChild(cargo);
        capacity=new ProgressBar {ShowPercentage=false,CustomMinimumSize=new Vector2(0,9)};AddChild(capacity);
        var columns=new HBoxContainer();columns.AddThemeConstantOverride("separation",18);AddChild(columns);
        fitted=List(columns,"FITTED ON YOUR SHIP");hangar=List(columns,"STATION HANGAR · ASTER ANCHORAGE");
        var note=new Label {Text="Hangar equipment stays at the station. Dock to fit, buy or sell it.",AutowrapMode=TextServer.AutowrapMode.WordSmart};note.AddThemeFontSizeOverride("font_size",13);AddChild(note);
        Refresh();
    }
    private static ItemList List(HBoxContainer columns,string title)
    {
        var box=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};columns.AddChild(box);
        var label=new Label {Text=title};label.AddThemeFontSizeOverride("font_size",12);box.AddChild(label);
        var list=new ItemList {CustomMinimumSize=new Vector2(0,300),SizeFlagsHorizontal=SizeFlags.ExpandFill,FocusMode=FocusModeEnum.None};list.AddThemeFontSizeOverride("font_size",13);box.AddChild(list);return list;
    }
    public void Refresh()
    {
        cargo.Text=$"SHIP CARGO · {sim.CargoUsed} / {sim.CargoCapacity}\n{(sim.CargoUsed==0?"Empty":sim.CargoSummary)}";
        location.Text=sim.State.Docked?"DOCKED · Cargo and station equipment":"IN FLIGHT · Cargo and equipment inspection";
        capacity.Value=100.0*sim.CargoUsed/sim.CargoCapacity;
        var current=sim.FittingSignature+"|"+string.Join(';',sim.Ship.Hangar.Select(x=>x.Id));if(current==signature)return;signature=current;
        fitted.Clear();hangar.Clear();
        foreach(var slot in sim.Equipment.Slots)
        {
            var item=sim.Ship.Fitted[slot.Id];var slotName=slot.Id switch {"high1"=>"Tool 1","high2"=>"Tool 2","shield"=>"Shield","armour"=>"Armour","propulsion"=>"Drive",_=>"Energy"};
            var index=fitted.AddItem(slotName+" / "+(item==null?"Empty":sim.Equipment.Module(item.DefinitionId).Name));
            if(item!=null)fitted.SetItemTooltip(index,$"{slot.Name}\n{sim.Equipment.Module(item.DefinitionId).Description}\nSerial {item.Id.ToString()[..8]}");
        }
        var groups=sim.Ship.Hangar.GroupBy(x=>x.DefinitionId).OrderBy(x=>sim.Equipment.Module(x.Key).Name).ToArray();
        HangarText=string.Join('\n',groups.Select(x=>$"{sim.Equipment.Module(x.Key).Name} × {x.Count()}"));
        foreach(var group in groups){var index=hangar.AddItem($"{sim.Equipment.Module(group.Key).Name} × {group.Count()}");hangar.SetItemTooltip(index,sim.Equipment.Module(group.Key).Description);}
        if(groups.Length==0)hangar.AddItem("Station hangar is empty");
    }
}

public partial class InventoryWindow : PanelContainer
{
    public InventoryView View {get;private set;}=null!;
    public event Action? CloseRequested;
    public void Initialise(Simulation sim,string key)
    {
        Position=new Vector2(480,185);CustomMinimumSize=new Vector2(590,520);MouseFilter=MouseFilterEnum.Stop;
        var box=new VBoxContainer();box.AddThemeConstantOverride("separation",14);AddChild(box);
        var header=new HBoxContainer();box.AddChild(header);
        var title=new Label {Text="INVENTORY",SizeFlagsHorizontal=SizeFlags.ExpandFill};title.AddThemeFontSizeOverride("font_size",22);header.AddChild(title);
        var close=new Button {Text=$"CLOSE [{key} / Esc]",FocusMode=FocusModeEnum.None};header.AddChild(close);close.Pressed+=()=>CloseRequested?.Invoke();
        View=new InventoryView();box.AddChild(View);View.Initialise(sim);
    }
}
