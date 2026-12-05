using Godot;

public static class FlightComfortChecks
{
    public static void Run(Node parent,FlightControls bindings)
    {
        void Require(bool value,string message){if(!value)throw new InvalidOperationException("Flight comfort: "+message);}
        var path=PlaytestPaths.File(".cache/flight-comfort-"+Guid.NewGuid().ToString("N")+".json");
        FlightControlsScreen? panel=null;
        try
        {
            var settings=new FlightComfort(path);settings.Save(new() {SteeringSensitivity=1.8f,OrbitSensitivity=.7f,ZoomSensitivity=1.3f,CameraResponse=12,InvertMouseY=true,AccelerationMotion=0});
            Require(new FlightComfort(path).Options==settings.Options,"preferences did not persist");
            try{settings.Save(settings.Options with {SteeringSensitivity=float.NaN});throw new InvalidOperationException("Invalid setting accepted");}catch(InvalidDataException){}
            var defaults=new FlightComfortOptions();var reference=FlightComfort.MouseRotation(new(2,1),1.0/60,defaults);
            foreach(var hz in new[]{20,30,60,120})
                Require((FlightComfort.MouseRotation(new(120f/hz,60f/hz),1.0/hz,defaults)-reference).Length()<.00001f,"mouse sensitivity changed with sampling rate");
            var inverted=FlightComfort.MouseRotation(new(2,1),1.0/60,defaults with {InvertMouseY=true});
            Require(Math.Abs(inverted.X+reference.X)<.00001&&Math.Abs(inverted.Y-reference.Y)<.00001,"invert pitch changed yaw");
            Require(FlightComfort.MouseRotation(Vector2.One,0,defaults)==Vector2.Zero,"invalid sample time produced steering");
            panel=new FlightControlsScreen();parent.AddChild(panel);panel.Initialise(bindings,settings);
            var sliders=panel.FindChildren("*","HSlider",true,false).OfType<HSlider>().ToArray();Require(sliders.Length==6,"camera settings missing from controls");
            sliders[0].Value=1.75;Require(Math.Abs(new FlightComfort(path).Options.SteeringSensitivity-1.75f)<.001f,"slider did not save the actual setting");
            var reset=panel.FindChildren("*","Button",true,false).OfType<Button>().First(x=>x.Text=="RESET FLIGHT FEEL");reset.EmitSignal(BaseButton.SignalName.Pressed);
            Require(new FlightComfort(path).Options==new FlightComfortOptions(),"flight feel reset changed defaults or key bindings");
            GD.Print("FLIGHT COMFORT PASS: saved sensitivity / invert / camera response / UI sliders / 20-120 Hz mouse consistency / bounded settings");
        }
        finally
        {
            if(panel!=null){parent.RemoveChild(panel);panel.Free();}
            if(File.Exists(path))File.Delete(path);
        }
    }
}
