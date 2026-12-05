using Godot;
using System.Text.Json;

public sealed class FlightControls : IDisposable
{
    public sealed record Binding(string Id,string Label,string Profile,Key Default);
    public static readonly Binding[] Definitions =
    [
        new("skills","Character skills","Shared",Key.K),new("mode","Switch manual / tactical","Shared",Key.V),new("camera","Cycle chase / orbit / first person","Shared",Key.C),new("assist","Toggle flight assistance","Shared",Key.B),new("controls","Open controls","Shared",Key.F10),
        new("first_person","Toggle first-person view","Shared",Key.F8),
        new("inventory","Inventory","Shared",Key.Tab),new("jump","Jump drive","Shared",Key.J),new("lock","Lock / unlock selection","Shared",Key.T),new("undock","Undock","Shared",Key.U),new("fitting","Ship fitting","Shared",Key.I),new("mine","Mining equipment","Shared",Key.M),new("sell","Sell docked ore","Shared",Key.X),
        new("module1","Module 1","Shared",Key.Key1),new("module2","Module 2","Shared",Key.Key2),new("module3","Module 3","Shared",Key.Key3),new("module4","Module 4","Shared",Key.Key4),new("module5","Module 5","Shared",Key.Key5),new("module6","Module 6","Shared",Key.Key6),
        new("forward","Forward thrust","Manual",Key.W),new("reverse","Reverse thrust","Manual",Key.S),new("left","Strafe left","Manual",Key.A),new("right","Strafe right","Manual",Key.D),new("up","Vertical thrust up","Manual",Key.R),new("down","Vertical thrust down","Manual",Key.F),
        new("roll_left","Roll left","Manual",Key.Q),new("roll_right","Roll right","Manual",Key.E),new("pitch_up","Pitch up","Manual",Key.Up),new("pitch_down","Pitch down","Manual",Key.Down),new("yaw_left","Yaw left","Manual",Key.Left),new("yaw_right","Yaw right","Manual",Key.Right),new("brake","Brake / stabilise","Manual",Key.Space),new("boost","Fitted engine boost","Manual",Key.Shift),
        new("approach","Approach selection","Tactical",Key.A),new("orbit","Orbit selection","Tactical",Key.O),new("stop","Brake to stop","Tactical",Key.S),new("dock","Dock at station","Tactical",Key.D),new("focus","Focus selection","Tactical",Key.F),new("legacy_jump","Legacy jump shortcut","Tactical",Key.W)
    ];
    private readonly Dictionary<string,Key> keys=Definitions.ToDictionary(x=>x.Id,x=>x.Default);
    private readonly string path;
    private readonly string actionPrefix="fd_"+Guid.NewGuid().ToString("N")+"_";
    private readonly HashSet<Key> accessibilityHeld=new();
    public FlightControls(string? settingsPath=null)
    {
        path=settingsPath??PlaytestPaths.File("settings/flight-controls.json");
        try
        {
            if(!File.Exists(path))return;
            var saved=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(path))!;
            var proposed=new Dictionary<string,Key>(keys);
            foreach(var item in saved)if(proposed.ContainsKey(item.Key)&&Enum.TryParse<Key>(item.Value,out var key)&&Enum.IsDefined(key)&&key!=Key.None)proposed[item.Key]=key;
            // New actions must not displace a key in an older custom profile.
            foreach(var added in new[]{"lock","inventory","skills","first_person"})
                if(!saved.ContainsKey(added)&&Conflict(added,proposed[added],proposed)!=null)
                    proposed[added]=new[]{Key.L}.Concat(Enumerable.Range(0,24).Select(i=>(Key)((long)Key.F1+i))).Concat(Enumerable.Range(0,26).Select(i=>(Key)((long)Key.A+i))).First(key=>Conflict(added,key,proposed)==null);
            foreach(var definition in Definitions)if(Conflict(definition.Id,proposed[definition.Id],proposed)!=null)throw new InvalidDataException("Conflicting saved control bindings.");
            foreach(var item in proposed)keys[item.Key]=item.Value;
        }
        catch(Exception error){GD.PushWarning("Using default controls: "+error.Message);}
        finally{RegisterActions();}
    }
    public string Name(string id)=>OS.GetKeycodeString(keys[id]);
    public Key Code(string id)=>keys[id];
    public string ActionName(string id)=>actionPrefix+id;
    public bool Held(string id)=>Input.IsActionPressed(ActionName(id))||accessibilityHeld.Contains(keys[id]);
    private static bool AccessibleEvent(InputEventKey input)=>input.PhysicalKeycode==Key.Pause&&input.Keycode!=Key.Pause&&input.Keycode!=Key.None;
    public void ObserveKey(InputEventKey input)
    {
        // Some on-screen/automation keyboards report a Pause scan code alongside
        // the correct logical key. Real layout-dependent physical keys retain priority.
        if(!AccessibleEvent(input))return;
        if(input.Pressed)accessibilityHeld.Add(input.Keycode);else accessibilityHeld.Remove(input.Keycode);
    }
    public void ReleaseAccessibleKeys()=>accessibilityHeld.Clear();
    public bool Matches(string id,InputEventKey input)=>(input.PhysicalKeycode==Key.None||AccessibleEvent(input)?input.Keycode:input.PhysicalKeycode)==keys[id];
    public bool Assign(string id,Key key,out string feedback)
    {
        if(!Enum.IsDefined(key)||key is Key.None or Key.Escape or Key.Enter or Key.KpEnter){feedback="That key is reserved for menus or chat.";return false;}
        var conflict=Conflict(id,key,keys);if(conflict!=null){feedback="Already assigned to "+conflict+" in this control profile.";return false;}
        var previous=keys[id];keys[id]=key;
        try{Save();RegisterActions();feedback="Saved "+Definitions.First(x=>x.Id==id).Label+" → "+Name(id);return true;}
        catch(Exception error){keys[id]=previous;feedback="Could not save controls: "+error.Message;return false;}
    }
    private static string? Conflict(string id,Key key,Dictionary<string,Key> values)
    {
        var source=Definitions.First(x=>x.Id==id);
        return Definitions.FirstOrDefault(x=>x.Id!=id&&values[x.Id]==key&&(source.Profile=="Shared"||x.Profile=="Shared"||source.Profile==x.Profile))?.Label;
    }
    public void Reset(){var previous=new Dictionary<string,Key>(keys);foreach(var item in Definitions)keys[item.Id]=item.Default;try{Save();RegisterActions();}catch{foreach(var item in previous)keys[item.Key]=item.Value;throw;}}
    private void RegisterActions(){foreach(var item in keys){var action=ActionName(item.Key);if(!InputMap.HasAction(action))InputMap.AddAction(action);Input.ActionRelease(action);InputMap.ActionEraseEvents(action);InputMap.ActionAddEvent(action,new InputEventKey {PhysicalKeycode=item.Value});}}
    public void Dispose(){foreach(var item in keys.Keys)if(InputMap.HasAction(ActionName(item)))InputMap.EraseAction(ActionName(item));}
    private void Save(){Directory.CreateDirectory(Path.GetDirectoryName(path)!);var temp=path+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(keys.ToDictionary(x=>x.Key,x=>x.Value.ToString()),new JsonSerializerOptions{WriteIndented=true}));File.Move(temp,path,true);}
}

public partial class FlightControlsScreen : PanelContainer
{
    private FlightControls bindings=null!;
    private Label feedback=null!;
    private readonly Dictionary<string,Button> buttons=new();
    private string? capturing;
    public event Action? CloseRequested;
    public void Initialise(FlightControls controls,FlightComfort? comfort=null)
    {
        bindings=controls;var viewport=GetViewport().GetVisibleRect().Size;Size=new Vector2(Math.Min(760,viewport.X-32),Math.Min(820,viewport.Y-40));Position=(viewport-Size)*.5f;CustomMinimumSize=Size;MouseFilter=MouseFilterEnum.Stop;
        var column=new VBoxContainer();column.AddThemeConstantOverride("separation",10);AddChild(column);
        var title=new Label {Text="FLIGHT CONTROLS"};title.AddThemeFontSizeOverride("font_size",24);column.AddChild(title);
        column.AddChild(new Label {Text="Click a key, then press its replacement. Esc cancels.\nManual: hold right mouse to steer; wheel zooms.\nEnter chat / Esc menu remain reserved."});
        feedback=new Label {Text="Profiles prevent manual thrust from triggering tactical commands.",AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new Vector2(0,40)};feedback.AddThemeFontSizeOverride("font_size",13);column.AddChild(feedback);
        var scroll=new ScrollContainer {CustomMinimumSize=new Vector2(0,Math.Max(140,Size.Y-300)),SizeFlagsVertical=SizeFlags.ExpandFill};column.AddChild(scroll);var rows=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};scroll.AddChild(rows);
        comfort?.AddControls(rows);
        string last="";
        foreach(var definition in FlightControls.Definitions.OrderBy(x=>x.Profile))
        {
            if(last!=definition.Profile){last=definition.Profile;rows.AddChild(new Label {Text="— "+last.ToUpper()+" —"});}
            var row=new HBoxContainer();rows.AddChild(row);var label=new Label {Text=definition.Label,SizeFlagsHorizontal=SizeFlags.ExpandFill};label.AddThemeFontSizeOverride("font_size",14);row.AddChild(label);
            var button=new Button {Text=bindings.Name(definition.Id),CustomMinimumSize=new Vector2(130,28)};row.AddChild(button);buttons[definition.Id]=button;button.Pressed+=()=>{capturing=definition.Id;feedback.Text="Press a key for "+definition.Label+". Esc cancels.";button.Text="PRESS KEY…";};
        }
        var actions=new HBoxContainer();column.AddChild(actions);var reset=new Button {Text="RESET KEY BINDINGS",SizeFlagsHorizontal=SizeFlags.ExpandFill};actions.AddChild(reset);reset.Pressed+=()=>{try{bindings.Reset();feedback.Text="Key defaults saved.";Refresh();}catch(Exception error){feedback.Text=error.Message;}};
        var close=new Button {Text="CLOSE",SizeFlagsHorizontal=SizeFlags.ExpandFill};actions.AddChild(close);close.Pressed+=()=>CloseRequested?.Invoke();
    }
    public void ReceiveKey(InputEventKey key)
    {
        if(capturing==null){if(key.Keycode==Key.Escape)CloseRequested?.Invoke();return;}
        if(key.Keycode==Key.Escape){capturing=null;feedback.Text="Rebinding cancelled.";Refresh();return;}
        if(bindings.Assign(capturing,key.PhysicalKeycode==Key.None?key.Keycode:key.PhysicalKeycode,out var message))capturing=null;
        feedback.Text=message;Refresh();
    }
    private void Refresh(){foreach(var item in buttons)item.Value.Text=bindings.Name(item.Key);}
}
