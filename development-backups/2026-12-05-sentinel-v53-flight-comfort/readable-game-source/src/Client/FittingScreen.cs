using Godot;
using FracturedDominion.Core;

public partial class FittingScreen : Control
{
    private Simulation simulation = null!;
    private Action changed = null!;
    private readonly Dictionary<string, Button> slots = new();
    private ItemList hangar = null!;
    private Label budgets = null!, description = null!, feedback = null!, station = null!;
    private Button fit = null!, remove = null!, repair = null!;
    private readonly List<ModuleInstance> choices = new();
    private string selectedSlot = "high1";
    private Guid? selectedItem;
    public event Action? CloseRequested;
    public string SelectedSlot => selectedSlot;
    public string Feedback => feedback.Text;
    public void Initialise(Simulation sim, Action onChanged)
    {
        simulation = sim; changed = onChanged; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Stop;
        var dim = new ColorRect { Color = new Color(0, .015f, .035f, .94f), MouseFilter = MouseFilterEnum.Stop }; AddChild(dim); dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { Position = new Vector2(75, 65), CustomMinimumSize = new Vector2(1290, 765) }; AddChild(panel);
        var root = new VBoxContainer(); root.AddThemeConstantOverride("separation", 16); panel.AddChild(root);
        var header = new HBoxContainer(); root.AddChild(header); var title = new Label { Text = "SHIP FITTING  /  SENTINEL", SizeFlagsHorizontal = SizeFlags.ExpandFill }; title.AddThemeFontSizeOverride("font_size", 25); header.AddChild(title);
        var close = new Button { Text = "CLOSE  [I / ESC]" }; header.AddChild(close); close.Pressed += () => CloseRequested?.Invoke();
        station = Text(root, "", 16);
        var columns = new HBoxContainer(); columns.AddThemeConstantOverride("separation", 24); root.AddChild(columns);
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(360, 0) }; left.AddThemeConstantOverride("separation", 9); columns.AddChild(left); Text(left, "INSTALLED EQUIPMENT", 18);
        foreach (var slot in sim.Equipment.Slots)
        {
            var button = new Button { ToggleMode = true, CustomMinimumSize = new Vector2(360, 56), Alignment = HorizontalAlignment.Left }; button.AddThemeFontSizeOverride("font_size", 15); left.AddChild(button); slots[slot.Id] = button;
            button.Pressed += () => SelectSlot(slot.Id);
        }
        remove = new Button { Text = "REMOVE TO STATION HANGAR" }; left.AddChild(remove); remove.Pressed += RemoveSelected;
        var centre = new VBoxContainer { CustomMinimumSize = new Vector2(380, 0) }; centre.AddThemeConstantOverride("separation", 9); columns.AddChild(centre);
        Text(centre, "OWNED HANGAR · COMPATIBLE ITEMS", 18);
        hangar = new ItemList { CustomMinimumSize = new Vector2(380, 360), SizeFlagsVertical = SizeFlags.ExpandFill }; hangar.AddThemeFontSizeOverride("font_size", 16); centre.AddChild(hangar);
        hangar.ItemSelected += index => { selectedItem = choices[(int)index].Id; Readouts(); };
        fit = new Button { Text = "INSTALL SELECTED MODULE" }; centre.AddChild(fit); fit.Pressed += InstallSelected;
        var right = new VBoxContainer { CustomMinimumSize = new Vector2(450, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill }; right.AddThemeConstantOverride("separation", 12); columns.AddChild(right);
        Text(right, "SHIP BUDGETS & CONDITION", 18); budgets = Text(right, "", 16);
        Text(right, "SELECTED MODULE", 18); description = Text(right, "", 15); description.AutowrapMode = TextServer.AutowrapMode.WordSmart; description.CustomMinimumSize = new Vector2(450, 175);
        repair = new Button(); right.AddChild(repair); repair.Pressed += () => { if (sim.Execute(new(CommandKind.RepairShip))) changed(); Refresh(); feedback.Text = sim.Status; };
        feedback = Text(root, "Modules are physical items. Removing or replacing returns them to your hangar. Changes autosave.", 15); feedback.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Text(root, "1–2: mining / weapons   ·   3: shield   ·   4: armour   ·   5: propulsion   ·   6: engineering", 14);
        Refresh();
    }
    private static Label Text(VBoxContainer parent, string text, int size)
    { var label = new Label { Text = text }; label.AddThemeFontSizeOverride("font_size", size); parent.AddChild(label); return label; }
    public void SelectSlot(string id) { selectedSlot = id; selectedItem = null; Refresh(); }
    public void SelectItem(Guid id)
    { var index = choices.FindIndex(x => x.Id == id); if (index >= 0) { selectedItem = id; hangar.Select(index); Readouts(); } }
    public void InstallSelected()
    {
        if (selectedItem == null) return;
        if (simulation.FitModule(selectedSlot, selectedItem.Value)) changed();
        Refresh(); feedback.Text = simulation.Status;
    }
    public void RemoveSelected()
    { if (simulation.RemoveModule(selectedSlot)) changed(); Refresh(); feedback.Text = simulation.Status; }
    public void Refresh()
    {
        foreach (var slot in simulation.Equipment.Slots)
        { slots[slot.Id].Text = slot.Name.ToUpper() + "\n" + (simulation.Installed(slot.Id)?.Name ?? "— EMPTY —"); slots[slot.Id].ButtonPressed = slot.Id == selectedSlot; }
        var allowed = simulation.Equipment.Slot(selectedSlot).Allowed;
        choices.Clear(); choices.AddRange(simulation.Ship.Hangar.Where(x => allowed.Contains(simulation.Equipment.Module(x.DefinitionId).Kind)));
        hangar.Clear();
        foreach (var item in choices)
        { var module = simulation.Equipment.Module(item.DefinitionId); var index = hangar.AddItem(module.Name); hangar.SetItemTooltip(index, $"{module.Description}\n{module.Power} MW · {module.Cpu} CPU\nSerial {item.Id.ToString()[..8]}"); }
        if (selectedItem == null || choices.All(x => x.Id != selectedItem)) selectedItem = choices.FirstOrDefault()?.Id;
        var selected = choices.FindIndex(x => x.Id == selectedItem); if (selected >= 0) hangar.Select(selected);
        Readouts();
    }
    public void Readouts()
    {
        var stats = simulation.Stats; var ship = simulation.Ship;
        station.Text = simulation.State.Docked ? "ASTER ANCHORAGE · FITTING SERVICES ONLINE · Changes save automatically" : "IN FLIGHT · INSPECTION ONLY · Dock to install, remove or repair";
        budgets.Text = $"REACTOR  {stats.PowerUsed}/{stats.PowerCapacity} MW\nCOMPUTING  {stats.CpuUsed}/{stats.CpuCapacity} CPU\n\nSHIELD  {ship.Shield:0}/{stats.MaxShield:0}\nARMOUR  {ship.Armour:0}/{stats.MaxArmour:0}\nHULL  {ship.Hull:0}/{stats.MaxHull:0}\nCAPACITOR  {ship.Capacitor:0}/{stats.MaxCapacitor:0}\nRecharge  {stats.CapacitorRecharge:0.#}/s  ·  Speed  {WorldUnits.Speed(stats.Speed)}";
        var item = choices.FirstOrDefault(x => x.Id == selectedItem);
        if (item != null)
        {
            var module = simulation.Equipment.Module(item.DefinitionId);
            description.Text = $"{module.Name}\n{module.Description}\n\n{module.Power} MW · {module.Cpu} CPU";
            if (module.Activatable) description.Text += $"\nCycle {module.CycleSeconds:0.#}s · Energy {module.EnergyCost:0.#}";
            if (module.MiningYield > 0) description.Text += $" · Yield {module.MiningYield}";
            if (module.Damage > 0) description.Text += $" · Damage {module.Damage:0}";
            if (module.Range > 0) description.Text += $"\nRange {WorldUnits.Distance(module.Range)}";
        }
        else description.Text = "No compatible spare modules. Remove an installed module to return it to the hangar.";
        fit.Disabled = !simulation.State.Docked || item == null;
        remove.Disabled = !simulation.State.Docked || simulation.Installed(selectedSlot) == null;
        repair.Text = $"STATION REPAIR & RECHARGE  ·  {simulation.RepairCost} CR";
        repair.Disabled = !simulation.State.Docked || simulation.State.Credits < simulation.RepairCost;
    }
}
