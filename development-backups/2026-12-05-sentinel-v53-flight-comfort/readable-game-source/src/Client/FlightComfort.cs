using Godot;
using System.Text.Json;

public sealed record FlightComfortOptions
{
    public float SteeringSensitivity {get;init;}=1;
    public float OrbitSensitivity {get;init;}=1;
    public float ZoomSensitivity {get;init;}=1;
    public float CameraResponse {get;init;}=8;
    public float ChaseHeight {get;init;}=.28f;
    public float AccelerationMotion {get;init;}=.15f;
    public bool InvertMouseY {get;init;}
    public bool VelocityIndicator {get;init;}=true;
    public void Validate()
    {
        static bool Range(float n,float min,float max)=>float.IsFinite(n)&&n>=min&&n<=max;
        if(!Range(SteeringSensitivity,.25f,3)||!Range(OrbitSensitivity,.25f,3)||!Range(ZoomSensitivity,.25f,2.5f)||
           !Range(CameraResponse,3,20)||!Range(ChaseHeight,.05f,.8f)||!Range(AccelerationMotion,0,1))throw new InvalidDataException("Invalid flight comfort settings.");
    }
}

public sealed class FlightComfort
{
    private readonly string path;
    public FlightComfortOptions Options {get;private set;}=new();
    public FlightComfort(string? settingsPath=null)
    {
        path=settingsPath??PlaytestPaths.File("settings/flight-comfort.json");
        try{if(File.Exists(path)){var saved=JsonSerializer.Deserialize<FlightComfortOptions>(File.ReadAllText(path))??throw new InvalidDataException("Missing flight comfort options");saved.Validate();Options=saved;}}
        catch(Exception error) when(error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException){GD.PushWarning("Using default flight comfort settings: "+error.Message);}
    }
    public void Save(FlightComfortOptions options)
    {
        options.Validate();Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp=path+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(options,new JsonSerializerOptions {WriteIndented=true}));File.Move(temp,path,true);Options=options;
    }
    // Convert accumulated pixels to a rate. The same hand motion has the same
    // requested angular response at 30/60/120 Hz and at the online send interval.
    public static Vector2 MouseRotation(Vector2 pixels,double elapsed,FlightComfortOptions options)
    {
        if(!pixels.IsFinite()||!double.IsFinite(elapsed)||elapsed<=0)return Vector2.Zero;
        var gain=.001f*options.SteeringSensitivity/(float)elapsed;
        return new(-pixels.Y*gain*(options.InvertMouseY?-1:1),-pixels.X*gain);
    }
    public float WheelFactor=>Mathf.Pow(.88f,Options.ZoomSensitivity);
    public void AddControls(VBoxContainer parent)
    {
        parent.AddChild(new Label {Text="FLIGHT FEEL / CAMERA",Modulate=new Color("a7d1da")});
        var feedback=new Label {Text="Changes apply immediately. Scroll down for key bindings.",AutowrapMode=TextServer.AutowrapMode.WordSmart};
        void Change(Func<FlightComfortOptions,FlightComfortOptions> edit)
        {try{Save(edit(Options));feedback.Text="Flight comfort saved.";}catch(Exception error){feedback.Text="Could not save: "+error.Message;}}
        HSlider Slider(string title,float min,float max,float step,float value,Func<FlightComfortOptions,float,FlightComfortOptions> edit)
        {
            var row=new HBoxContainer();parent.AddChild(row);row.AddChild(new Label {Text=title,CustomMinimumSize=new Vector2(270,0)});
            var slider=new HSlider {MinValue=min,MaxValue=max,Step=step,Value=value,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(130,26)};row.AddChild(slider);
            var number=new Label {Text=value.ToString("0.00"),CustomMinimumSize=new Vector2(48,0)};row.AddChild(number);
            slider.ValueChanged+=v=>{number.Text=v.ToString("0.00");Change(o=>edit(o,(float)v));};return slider;
        }
        var steering=Slider("Ship mouse sensitivity",.25f,3,.05f,Options.SteeringSensitivity,(o,v)=>o with {SteeringSensitivity=v});
        var orbit=Slider("Orbit camera sensitivity",.25f,3,.05f,Options.OrbitSensitivity,(o,v)=>o with {OrbitSensitivity=v});
        var zoom=Slider("Wheel / zoom sensitivity",.25f,2.5f,.05f,Options.ZoomSensitivity,(o,v)=>o with {ZoomSensitivity=v});
        var response=Slider("Camera response (higher = quicker)",3,20,.5f,Options.CameraResponse,(o,v)=>o with {CameraResponse=v});
        var height=Slider("Chase camera height",.05f,.8f,.01f,Options.ChaseHeight,(o,v)=>o with {ChaseHeight=v});
        var motion=Slider("Acceleration camera motion (0 = off)",0,1,.05f,Options.AccelerationMotion,(o,v)=>o with {AccelerationMotion=v});
        var invert=new CheckBox {Text="Invert ship mouse pitch",ButtonPressed=Options.InvertMouseY};parent.AddChild(invert);invert.Toggled+=v=>Change(o=>o with {InvertMouseY=v});
        var vector=new CheckBox {Text="Show velocity direction and braking distance",ButtonPressed=Options.VelocityIndicator};parent.AddChild(vector);vector.Toggled+=v=>Change(o=>o with {VelocityIndicator=v});
        var reset=new Button {Text="RESET FLIGHT FEEL"};parent.AddChild(reset);
        reset.Pressed+=()=>{try{var defaults=new FlightComfortOptions();Save(defaults);steering.Value=defaults.SteeringSensitivity;orbit.Value=defaults.OrbitSensitivity;zoom.Value=defaults.ZoomSensitivity;response.Value=defaults.CameraResponse;height.Value=defaults.ChaseHeight;motion.Value=defaults.AccelerationMotion;invert.ButtonPressed=defaults.InvertMouseY;vector.ButtonPressed=defaults.VelocityIndicator;feedback.Text="Flight feel defaults saved.";}catch(Exception error){feedback.Text="Could not save: "+error.Message;}};
        parent.AddChild(feedback);
    }
}
