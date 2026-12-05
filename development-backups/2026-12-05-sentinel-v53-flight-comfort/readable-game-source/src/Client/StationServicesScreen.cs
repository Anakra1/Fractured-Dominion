using Godot;
using FracturedDominion.Core;

public partial class StationServicesScreen : Control
{
    private Simulation sim=null!;
    private Action changed=null!,fit=null!,undock=null!;
    private VBoxContainer body=null!;
    private Label wallet=null!,status=null!,details=null!,owned=null!,home=null!;
    private ItemList offers=null!;
    private SpinBox quantity=null!;
    private Button buy=null!,sell=null!;
    private InventoryView? inventory;
    private string tab="home",selected="ferrite";
    public event Action? CloseRequested;
    public string CurrentTab=>tab;
    public InventoryView? Inventory=>inventory;
    public int Quantity {get=>(int)quantity.Value;set=>quantity.Value=value;}
    public void Initialise(Simulation simulation,Action onChanged,Action onFit,Action onUndock)
    {
        sim=simulation;changed=onChanged;fit=onFit;undock=onUndock;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);MouseFilter=MouseFilterEnum.Stop;
        var dim=new ColorRect {Color=new Color("06111af5"),MouseFilter=MouseFilterEnum.Stop};AddChild(dim);dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel=new PanelContainer {Position=new Vector2(45,40),CustomMinimumSize=new Vector2(1350,820)};AddChild(panel);
        var root=new VBoxContainer();root.AddThemeConstantOverride("separation",22);panel.AddChild(root);
        var header=new HBoxContainer();root.AddChild(header);var title=new Label {Text="ASTER ANCHORAGE / STATION SERVICES",SizeFlagsHorizontal=SizeFlags.ExpandFill};title.AddThemeFontSizeOverride("font_size",26);header.AddChild(title);
        wallet=new Label();header.AddChild(wallet);
        var columns=new HBoxContainer();columns.AddThemeConstantOverride("separation",24);root.AddChild(columns);
        var navigation=new VBoxContainer {CustomMinimumSize=new Vector2(230,0)};navigation.AddThemeConstantOverride("separation",14);columns.AddChild(navigation);
        Text(navigation,"SENTINEL · DOCKED",17);Text(navigation,"Berth 04\nAster Frontier",14);
        ActionButton(navigation,"STATION",()=>ShowTab("home"));ActionButton(navigation,"SHIP FITTING",()=>fit());ActionButton(navigation,"MARKET",()=>ShowTab("market"));ActionButton(navigation,"INVENTORY",()=>ShowTab("inventory"));ActionButton(navigation,"VIEW SHIP / CLOSE",()=>CloseRequested?.Invoke());ActionButton(navigation,"UNDOCK",()=>undock());
        body=new VBoxContainer {CustomMinimumSize=new Vector2(1015,620),SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",16);columns.AddChild(body);
        status=Text(root,"All transactions save automatically.",14);status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        ShowTab("home");
    }
    private static Label Text(VBoxContainer parent,string text,int size=17)
    {var label=new Label {Text=text};label.AddThemeFontSizeOverride("font_size",size);parent.AddChild(label);return label;}
    private static Button ActionButton(VBoxContainer parent,string text,Action action)
    {var button=new Button {Text=text,CustomMinimumSize=new Vector2(0,43),FocusMode=FocusModeEnum.None};button.AddThemeFontSizeOverride("font_size",15);parent.AddChild(button);button.Pressed+=action;return button;}
    public void ShowTab(string id)
    {
        tab=id;inventory=null;foreach(var node in body.GetChildren()){body.RemoveChild(node);node.QueueFree();}
        if(id=="inventory")
        {Text(body,"INVENTORY & EQUIPMENT",23);inventory=new InventoryView();body.AddChild(inventory);inventory.Initialise(sim);}
        else if(id=="market")BuildMarket();
        else
        {
            Text(body,"DOCKING COMPLETE",28);Text(body,"Your ship is secured. Station services are available.",18);
            home=Text(body,"",19);Text(body,"Fit owned modules, trade with station suppliers,\nor inspect your cargo and equipment before undocking.",17);
            ActionButton(body,"OPEN SHIP FITTING",()=>fit());ActionButton(body,"BROWSE MARKET",()=>ShowTab("market"));ActionButton(body,"VIEW INVENTORY",()=>ShowTab("inventory"));
            Text(body,"Modules bought here are delivered to this station's hangar.\nOre purchases go into your ship's cargo hold.",15);
        }
        Refresh();
    }
    private void BuildMarket()
    {
        Text(body,"STATION MARKET",25);Text(body,"NPC supplier · Unlimited prototype stock · Modules → hangar / Ore → cargo",15);
        var columns=new HBoxContainer();columns.AddThemeConstantOverride("separation",22);body.AddChild(columns);
        var left=new VBoxContainer {CustomMinimumSize=new Vector2(470,0)};columns.AddChild(left);
        offers=new ItemList {CustomMinimumSize=new Vector2(470,470),FocusMode=FocusModeEnum.None};offers.AddThemeFontSizeOverride("font_size",15);left.AddChild(offers);
        foreach(var offer in sim.Content.Market)offers.AddItem($"{sim.MarketName(offer)}    {offer.BuyPrice:N0} CR");
        offers.ItemSelected+=index=>{selected=sim.Content.Market[(int)index].Id;Refresh();};
        var right=new VBoxContainer {CustomMinimumSize=new Vector2(500,0)};right.AddThemeConstantOverride("separation",18);columns.AddChild(right);
        details=Text(right,"",17);details.AutowrapMode=TextServer.AutowrapMode.WordSmart;details.CustomMinimumSize=new Vector2(500,210);
        owned=Text(right,"",16);Text(right,"QUANTITY",14);quantity=new SpinBox {MinValue=1,MaxValue=1000,Step=1,Value=1,CustomMinimumSize=new Vector2(200,38)};right.AddChild(quantity);quantity.ValueChanged+=_=>Refresh();
        buy=ActionButton(right,"BUY",()=>Trade(true));sell=ActionButton(right,"SELL",()=>Trade(false));
        SelectOffer(selected);
    }
    public void SelectOffer(string id)
    {selected=id;var index=Array.FindIndex(sim.Content.Market,x=>x.Id==id);if(index>=0)offers.Select(index);Refresh();}
    public void Trade(bool purchase)
    {
        if(sim.TradeAtStation(selected,Quantity,purchase))changed();
        status.Text=sim.Status;Refresh();
    }
    public void Refresh()
    {
        wallet.Text=$"WALLET · {sim.State.Credits:N0} CR";
        if(tab=="home")home.Text=$"Shield {sim.Ship.Shield:0}/{sim.Stats.MaxShield:0}   ·   Armour {sim.Ship.Armour:0}/{sim.Stats.MaxArmour:0}\nHull {sim.Ship.Hull:0}/{sim.Stats.MaxHull:0}   ·   Capacitor {sim.Ship.Capacitor:0}/{sim.Stats.MaxCapacitor:0}\nCargo {sim.CargoUsed}/{sim.CargoCapacity} · {sim.CargoSummary}";
        inventory?.Refresh();
        if(tab!="market"||quantity==null)return;
        var offer=sim.Content.Market.FirstOrDefault(x=>x.Id==selected);if(offer==null)return;
        var module=Simulation.IsOre(offer.Id)?null:sim.Equipment.Module(offer.Id);
        details.Text=$"{sim.MarketName(offer)}\n\n{module?.Description??"Unrefined asteroid ore. Occupies one cargo unit per piece."}\n\nBuy: {offer.BuyPrice:N0} CR each\nSell: {offer.SellPrice:N0} CR each\nDelivery: {(module==null?"Ship cargo":"Station hangar")}";
        owned.Text=$"Available to sell: {sim.MarketOwned(offer.Id)} {(module==null?"in cargo":"unequipped in station hangar")}";
        var buyTotal=(decimal)offer.BuyPrice*Quantity;var sellTotal=(decimal)offer.SellPrice*Quantity;
        buy.Text=$"BUY {Quantity} · {buyTotal:N0} CR";sell.Text=$"SELL {Quantity} · {sellTotal:N0} CR";
        buy.Disabled=!sim.State.Docked||sim.State.Credits<buyTotal||Simulation.IsOre(offer.Id)&&Quantity>sim.CargoCapacity-sim.CargoUsed;
        sell.Disabled=!sim.State.Docked||sim.MarketOwned(offer.Id)<Quantity||sellTotal>long.MaxValue-sim.State.Credits;
    }
}
