using Godot;
using System.Net.Http;
using HttpClient = System.Net.Http.HttpClient;
using System.Text;
using System.Text.Json;

// Optional, authenticated game-only input bridge. It never injects Windows input.
public partial class CommandCentreGameBridge : Node
{
    public static bool RemoteControl {get;private set;}
    public static bool IsRemote(InputEvent input)=>input.HasMeta("fd_game_remote");
    private HttpClient? client;
    private Uri? endpoint;
    private readonly Dictionary<Key,double> keys=new();
    private readonly Dictionary<MouseButton,double> buttons=new();
    private readonly List<object> results=new();
    private Vector2 pointer=new(720,450);
    private double nextPoll,lastReply;
    private readonly System.Diagnostics.Process process=System.Diagnostics.Process.GetCurrentProcess();
    private double metricsAt;
    private long workingSet,privateBytes;
    private bool busy,localOverride,exiting;
    private static double Now=>Time.GetTicksMsec()/1000.0;

    public override void _Ready()
    {
        ProcessMode=ProcessModeEnum.Always;
        _ = PlaytestPaths.Root;
        var key=System.Environment.GetEnvironmentVariable("FDCC_GAME_KEY");
        var url=System.Environment.GetEnvironmentVariable("FDCC_GAME_URL");
        if(!OS.GetCmdlineUserArgs().Contains("--command-centre-game")||string.IsNullOrEmpty(key)||key.Length<32||
           !Uri.TryCreate(url,UriKind.Absolute,out endpoint)||endpoint.Scheme!="http"||endpoint.Host!="127.0.0.1"||endpoint.AbsolutePath!="/game-bridge")return;
        client=new HttpClient(new HttpClientHandler {UseProxy=false}) {Timeout=TimeSpan.FromSeconds(2)};
        client.DefaultRequestHeaders.Authorization=new("Bearer",key);
        System.Environment.SetEnvironmentVariable("FDCC_GAME_KEY",null);
        lastReply=Now;
    }
    public override void _Process(double delta)
    {
        if(client==null||exiting)return;
        foreach(var key in keys.Where(x=>x.Value<=Now).Select(x=>x.Key).ToArray())KeyEvent(key,false);
        foreach(var button in buttons.Where(x=>x.Value<=Now).Select(x=>x.Key).ToArray())ButtonEvent(button,false);
        if(RemoteControl&&Now-lastReply>2.5){RemoteControl=false;ReleaseAll();}
        if(!busy&&Now>=nextPoll){nextPoll=Now+.05;_ = Exchange();}
    }
    public override void _Input(InputEvent input)
    {
        if(!RemoteControl||IsRemote(input))return;
        if(input is InputEventKey {Pressed:true}||input is InputEventMouseButton {Pressed:true})
        {
            if(input is InputEventKey key)keys.Remove(key.PhysicalKeycode!=Key.None?key.PhysicalKeycode:key.Keycode);
            if(input is InputEventMouseButton button)buttons.Remove(button.ButtonIndex);
            localOverride=true;RemoteControl=false;ReleaseAll();
        }
    }
    private object State()
    {
        var size=GetViewport().GetVisibleRect().Size;
        if(Now>=metricsAt){process.Refresh();workingSet=process.WorkingSet64;privateBytes=process.PrivateMemorySize64;metricsAt=Now+1;}
        return new {bridge_version=2,isolated=PlaytestPaths.Isolated,
            performance=new {fps=Engine.GetFramesPerSecond(),frame_ms=Godot.Performance.GetMonitor(Godot.Performance.Monitor.TimeProcess)*1000,
                physics_ms=Godot.Performance.GetMonitor(Godot.Performance.Monitor.TimePhysicsProcess)*1000,working_set_bytes=workingSet,private_bytes=privateBytes,
                video_memory_bytes=Godot.Performance.GetMonitor(Godot.Performance.Monitor.RenderVideoMemUsed),
                draw_calls=Godot.Performance.GetMonitor(Godot.Performance.Monitor.RenderTotalDrawCallsInFrame)},width=(int)size.X,height=(int)size.Y,keys_down=keys.Keys.Select(x=>x.ToString()).ToArray(),
            mouse_buttons=buttons.Keys.Select(x=>x.ToString()).ToArray(),
            flight=GetTree().CurrentScene is Main main?main.CommandCentreTelemetry:GetTree().CurrentScene is OnlineGame online?online.CommandCentreTelemetry:null};
    }
    private async Task Exchange()
    {
        if(client==null||endpoint==null)return;busy=true;
        var outgoing=results.ToArray();results.Clear();
        try
        {
            var payload=JsonSerializer.Serialize(new {state=State(),local_override=localOverride,results=outgoing});
            using var response=await client.PostAsync(endpoint,new StringContent(payload,Encoding.UTF8,"application/json"));
            response.EnsureSuccessStatusCode();using var data=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if(exiting)return;lastReply=Now;RemoteControl=data.RootElement.GetProperty("active").GetBoolean()&&!localOverride;
            if(!RemoteControl){ReleaseAll();return;}
            foreach(var command in data.RootElement.GetProperty("commands").EnumerateArray())Execute(command);
        }
        catch(Exception) {if(!exiting){RemoteControl=false;ReleaseAll();}}
        finally {busy=false;}
    }
    private static Key ParseKey(string name)=>name.Length==1&&char.IsDigit(name[0])?(Key)((long)Key.Key0+name[0]-'0'):
        name switch {"UP"=>Key.Up,"DOWN"=>Key.Down,"LEFT"=>Key.Left,"RIGHT"=>Key.Right,"SPACE"=>Key.Space,"SHIFT"=>Key.Shift,"ENTER"=>Key.Enter,"ESCAPE"=>Key.Escape,"TAB"=>Key.Tab,_=>Enum.Parse<Key>(name,true)};
    private void Inject(InputEvent input){input.SetMeta("fd_game_remote",true);Input.ParseInputEvent(input);}
    private void KeyEvent(Key key,bool pressed)
    {
        if(!pressed)keys.Remove(key);
        Inject(new InputEventKey {Keycode=key,PhysicalKeycode=key,Pressed=pressed,ShiftPressed=keys.ContainsKey(Key.Shift)});
    }
    private MouseButtonMask Mask()=>buttons.Keys.Aggregate((MouseButtonMask)0,(mask,b)=>mask|(MouseButtonMask)(1<<((int)b-1)));
    private void ButtonEvent(MouseButton button,bool pressed)
    {
        if(!pressed)buttons.Remove(button);
        Inject(new InputEventMouseButton {Position=pointer,GlobalPosition=pointer,ButtonIndex=button,Pressed=pressed,ButtonMask=Mask()});
    }
    private void ReleaseAll()
    {
        foreach(var key in keys.Keys.ToArray())KeyEvent(key,false);
        foreach(var button in buttons.Keys.ToArray())ButtonEvent(button,false);
    }
    private void Execute(JsonElement c)
    {
        var id=c.GetProperty("id").GetString()!;
        try
        {
            switch(c.GetProperty("kind").GetString())
            {
                case "text":
                    var text=c.GetProperty("text").GetString()!;
                    if(text.Length is <1 or >256||text.Any(char.IsControl))throw new InvalidOperationException("Invalid game text input");
                    foreach(var rune in text.EnumerateRunes())
                    {Inject(new InputEventKey {Unicode=(uint)rune.Value,Pressed=true});Inject(new InputEventKey {Unicode=(uint)rune.Value,Pressed=false});}
                    results.Add(new {id,status="typed",characters=text.EnumerateRunes().Count()});break;
                case "keys":
                    var duration=c.GetProperty("duration_ms").GetInt32();
                    if(duration is <30 or >5000)throw new InvalidOperationException("Invalid hold interval");
                    foreach(var item in c.GetProperty("keys").EnumerateArray())
                    {var key=ParseKey(item.GetString()!);keys[key]=Now+duration/1000.0;KeyEvent(key,true);}
                    results.Add(new {id,status="holding",release_in_ms=duration});break;
                case "mouse":
                    var size=GetViewport().GetVisibleRect().Size;var before=pointer;
                    if(c.TryGetProperty("x",out var x)&&x.ValueKind!=JsonValueKind.Null)pointer=new((float)x.GetDouble(),(float)c.GetProperty("y").GetDouble());
                    else pointer+=new Vector2((float)c.GetProperty("dx").GetDouble(),(float)c.GetProperty("dy").GetDouble());
                    if(!new Rect2(Vector2.Zero,size).HasPoint(pointer))throw new InvalidOperationException("Mouse position is outside the game frame");
                    var buttonName=c.GetProperty("button").GetString();
                    // Press before relative motion, so a right drag reaches normal steering.
                    if(buttonName!="none")
                    {var b=Enum.Parse<MouseButton>(buttonName!,true);buttons[b]=Now+c.GetProperty("duration_ms").GetInt32()/1000.0;ButtonEvent(b,true);}
                    Inject(new InputEventMouseMotion {Position=pointer,GlobalPosition=pointer,Relative=pointer-before,ButtonMask=Mask()});
                    var wheel=c.GetProperty("wheel").GetInt32();
                    for(int i=0;i<Math.Abs(wheel);i++)
                    {var b=wheel>0?MouseButton.WheelUp:MouseButton.WheelDown;ButtonEvent(b,true);ButtonEvent(b,false);}
                    results.Add(new {id,status="applied",x=pointer.X,y=pointer.Y});break;
                case "capture":Capture(id);break;
                case "quit":
                    ReleaseAll();if(GetTree().CurrentScene is Main main)main.CommandCentreSave();GetTree().Quit();break;
                case "release":ReleaseAll();results.Add(new {id,status="released"});break;
                default:throw new InvalidOperationException("Unsupported game command");
            }
        }
        catch(Exception error){results.Add(new {id,error=error.Message});}
    }
    private async void Capture(string id)
    {
        try
        {
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(exiting||!RemoteControl)return;
            using var image=GetViewport().GetTexture().GetImage();
            // Encode the detached image away from the scene thread to reduce capture hitches.
            var png=await Task.Run(()=>image.SavePngToBuffer());
            if(exiting||!RemoteControl)return;
            if(png.Length>8*1024*1024)throw new InvalidOperationException("Game frame exceeds 8 MiB");
            results.Add(new {id,png_base64=Convert.ToBase64String(png),width=image.GetWidth(),height=image.GetHeight()});
        }
        catch(Exception error){if(!exiting)results.Add(new {id,error=error.Message});}
    }
    public override void _ExitTree(){exiting=true;RemoteControl=false;ReleaseAll();client?.Dispose();process.Dispose();}
}
