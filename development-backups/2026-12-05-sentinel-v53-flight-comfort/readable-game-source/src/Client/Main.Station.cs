using Godot;
using FracturedDominion.Core;

public partial class Main
{
    private StationServicesScreen? stationScreen;
    private InventoryWindow? inventoryWindow;
    private Button? stationButton,inventoryButton;
    private bool wasDocked;
    private void InitialiseStationServices()
    {
        wasDocked=simulation!.State.Docked;
        inventoryButton=new Button {Text=$"INVENTORY [{bindings.Name("inventory")}]",Position=new Vector2(22,302),CustomMinimumSize=new Vector2(162,29),FocusMode=Control.FocusModeEnum.None};inventoryButton.AddThemeFontSizeOverride("font_size",12);screen.AddChild(inventoryButton);inventoryButton.Pressed+=ToggleInventory;
        stationButton=new Button {Text="STATION SERVICES",Position=new Vector2(192,302),CustomMinimumSize=new Vector2(260,29),FocusMode=Control.FocusModeEnum.None};stationButton.AddThemeFontSizeOverride("font_size",12);screen.AddChild(stationButton);stationButton.Pressed+=()=>OpenStation();
    }
    private void ReleaseServiceInput()
    {ReleaseFlightPointer();ReleaseOwnedBoost();simulation?.SetManualInput(default);chat?.BlurComposer();}
    private void OpenStation(string tab="home")
    {
        if(simulation?.State.Docked!=true)return;
        CloseInventory();ReleaseServiceInput();
        if(stationScreen==null)
        {
            stationScreen=new StationServicesScreen();screen.AddChild(stationScreen);
            stationScreen.Initialise(simulation,()=>{Save();UpdateHud();},OpenFitting,()=>{Issue(CommandKind.Undock);if(simulation?.State.Docked==false)CloseStation();});
            stationScreen.CloseRequested+=CloseStation;
        }
        stationScreen.ShowTab(tab);
    }
    private void CloseStation()
    {if(stationScreen==null)return;screen.RemoveChild(stationScreen);stationScreen.QueueFree();stationScreen=null;}
    private void ToggleInventory()
    {
        if(simulation==null)return;
        if(inventoryWindow!=null){CloseInventory();return;}
        if(simulation.State.Docked){if(stationScreen?.CurrentTab=="inventory")CloseStation();else OpenStation("inventory");return;}
        ReleaseServiceInput();inventoryWindow=new InventoryWindow();screen.AddChild(inventoryWindow);inventoryWindow.Initialise(simulation,bindings.Name("inventory"));inventoryWindow.CloseRequested+=CloseInventory;
    }
    private void CloseInventory()
    {if(inventoryWindow==null)return;screen.RemoveChild(inventoryWindow);inventoryWindow.QueueFree();inventoryWindow=null;}
    private void SyncDockingScreen()
    {
        if(simulation==null)return;
        if(wasDocked!=simulation.State.Docked)
        {
            wasDocked=simulation.State.Docked;
            if(wasDocked&&!smoke&&!preview&&!networkSmoke)OpenStation();
            if(!wasDocked)CloseStation();
        }
        if(stationButton!=null)stationButton.Disabled=!simulation.State.Docked;
        if(inventoryButton!=null)inventoryButton.Text=$"INVENTORY [{bindings.Name("inventory")}]";
        stationScreen?.Refresh();inventoryWindow?.View.Refresh();
    }
    private bool ServiceInput(InputEvent input)
    {
        if(simulation==null)return false;
        if(input is InputEventKey key&&key.Pressed&&!key.Echo)
        {
            if(bindings.Matches("inventory",key)){ToggleInventory();GetViewport().SetInputAsHandled();return true;}
            if(key.Keycode==Key.Escape&&(inventoryWindow!=null||stationScreen!=null))
            {CloseInventory();CloseStation();GetViewport().SetInputAsHandled();return true;}
        }
        return inventoryWindow!=null||stationScreen!=null;
    }
    private void SmokeStationServices()
    {
        var sim=simulation!;
        try
        {
            OpenStation("market");var station=stationScreen!;var before=sim.Ship.Hangar.Select(x=>x.Id).ToHashSet();
            station.SelectOffer("pulse-laser");station.Quantity=1;station.Trade(true);
            var purchased=sim.Ship.Hangar.Single(x=>!before.Contains(x.Id));
            if(sim.State.Credits!=750||!store.Load()!.Ship!.Hangar.Any(x=>x.Id==purchased.Id))throw new InvalidOperationException("Market buy failed to deliver/autosave.");
            station.SelectOffer("ferrite");station.Quantity=2;station.Trade(true);station.Quantity=1;station.Trade(false);
            if(sim.State.Ore!=1||sim.State.Credits!=714)throw new InvalidOperationException("Ore market buy/sell failed.");
            station.ShowTab("inventory");if(!station.Inventory!.CargoText.Contains("× 1")||!station.Inventory.HangarText.Contains("Beacon Pulse Laser"))throw new InvalidOperationException("Station inventory did not reflect trades.");
            OpenFitting();fittingScreen!.SelectSlot("high2");fittingScreen.SelectItem(purchased.Id);fittingScreen.InstallSelected();CloseFitting();
            if(sim.Ship.Fitted["high2"]?.Id!=purchased.Id)throw new InvalidOperationException("Purchased module could not be fitted.");
            _UnhandledInput(new InputEventKey {Keycode=bindings.Code("sell"),PhysicalKeycode=bindings.Code("sell"),Pressed=true});
            if(sim.State.Ore!=0||sim.State.Credits!=738)throw new InvalidOperationException("Docking menu blocked the existing ore-sale shortcut.");
            station.ShowTab("market");station.SelectOffer("ferrite");station.Quantity=1;station.Trade(true);
            CloseStation();Issue(CommandKind.Undock);SyncDockingScreen();
            var key=new InputEventKey {Keycode=bindings.Code("inventory"),PhysicalKeycode=bindings.Code("inventory"),Pressed=true};
            chat!.FocusComposer();_Input(key);if(inventoryWindow!=null)throw new InvalidOperationException("Typing opened inventory.");chat.BlurComposer();
            _Input(key);if(inventoryWindow==null||!inventoryWindow.View.CargoText.Contains("× 1"))throw new InvalidOperationException("In-flight inventory key/readout failed.");
            _UnhandledInput(new InputEventKey {Keycode=Key.J,Pressed=true});if(sim.IsJumping)throw new InvalidOperationException("Inventory allowed flight shortcuts.");
            if(sim.TradeAtStation("ferrite",1,true))throw new InvalidOperationException("In-flight trade accepted.");
            _Input(key);if(inventoryWindow!=null)throw new InvalidOperationException("Inventory did not close.");
            var saved=store.Load()!;if(saved.Credits!=708||saved.Ore!=1||saved.Ship!.Fitted["high2"]?.Id!=purchased.Id)throw new InvalidOperationException("Station changes did not persist.");
            sim.Execute(new(CommandKind.Dock,"station"));for(var i=0;i<1500&&!sim.State.Docked;i++)sim.Tick(.1);
            if(!sim.State.Docked)throw new InvalidOperationException("Return docking failed.");
            var originalSmoke=smoke;
            try{smoke=false;SyncDockingScreen();if(stationScreen==null)throw new InvalidOperationException("Docking did not automatically open station services.");}
            finally{smoke=originalSmoke;}
            _UnhandledInput(new InputEventKey {Keycode=bindings.Code("undock"),PhysicalKeycode=bindings.Code("undock"),Pressed=true});
            if(sim.State.Docked||stationScreen!=null)throw new InvalidOperationException("Station undock shortcut did not return to flight.");
            var path=ProjectSettings.GlobalizePath("res://../../.cache/inventory-binding-smoke.json");
            try{File.WriteAllText(path,"{\"forward\":\"Tab\"}");using var migrated=new FlightControls(path);if(migrated.Code("forward")!=Key.Tab||migrated.Code("inventory")==Key.Tab)throw new InvalidOperationException("Inventory key migration overwrote old custom bindings.");}
            finally{if(File.Exists(path))File.Delete(path);}
            GD.Print("STATION SERVICES SMOKE PASS: market buy/sell / identity delivery / fitting / docked-flight inventory / typing-input isolation / autosave / binding migration");
        }
        finally{CloseInventory();CloseStation();Start(new CharacterState {Name="Integration Pilot"});}
    }
}
