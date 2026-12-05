using Godot;
using FracturedDominion.Core;
using NVector=System.Numerics.Vector3;

public partial class Main
{
    private bool cameraReview,cameraReviewCapturing;
    private double cameraReviewClock;
    private int cameraReviewStage=-1;
    private readonly List<object> cameraReviewResults=new();
    private static readonly string[] CameraReviewNames=["chase-roll","orbit-steer","mounted","tactical","combat-steer","chase-return"];
    private void PrepareCameraReview(double delta)
    {
        if(!cameraReview||simulation==null)return;
        cameraReviewClock+=delta;
        var stage=Math.Min(5,(int)(cameraReviewClock/2));
        if(stage!=cameraReviewStage)
        {
            if(cameraReviewStage<0)cameraInitialised=false;cameraReviewStage=stage;combatCamera=stage==4;
            manualCamera=stage==1||stage==3?1:stage==2?2:0;
            simulation.SetControlMode(stage==3?FlightControlMode.Tactical:FlightControlMode.Manual);
            if(stage==3)simulation.Execute(new(CommandKind.Stop));
        }
        var rotation=stage==0?new NVector(0,.25f,.7f):stage==1?new NVector(.3f,-.3f,0):stage==4?new NVector(.2f,.25f,0):NVector.Zero;
        simulation.SetManualInput(FlightCamera.ViewInput(new(new NVector(.15f,stage==1?.3f:0,-.6f),rotation),camera.Basis,RenderRotation(simulation.Orientation),stage==2));
    }
    private async void CaptureCameraReview()
    {
        if(!cameraReview||cameraReviewCapturing||cameraReviewStage<0||cameraReviewClock%2<1.5)return;
        cameraReviewCapturing=true;var stage=cameraReviewStage;
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        try
        {
            var folder=ProjectSettings.GlobalizePath("res://../../builds/flight-comfort");Directory.CreateDirectory(folder);
            var result=GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder,CameraReviewNames[stage]+".png"));
            if(result!=Error.Ok||!camera.Basis.IsFinite())throw new InvalidOperationException("Invalid camera render");
            if(stage is 1 or 3 or 4&&Mathf.Abs(camera.Basis.X.Y)>.001f)throw new InvalidOperationException("External view retained bank");
            cameraReviewResults.Add(new {settings=comfort.Options,velocity=simulation!.Velocity.Length(),stopping_distance_metres=WorldUnits.Metres(simulation.LinearStoppingDistance),view=CameraReviewNames[stage],speed=simulation!.CurrentSpeed,ship_roll=ship.Rotation.Z,camera_bank=camera.Basis.X.Y,camera_distance=camera.Position.DistanceTo(ship.Position),image=result.ToString()});
            GD.Print("CAMERA RENDER PASS: "+CameraReviewNames[stage]);
            if(stage==5)
            {
                File.WriteAllText(Path.Combine(folder,"render-review.json"),System.Text.Json.JsonSerializer.Serialize(cameraReviewResults,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
                GD.Print("CAMERA FLIGHT REVIEW PASS: six real rendered views during steering / roll / tactical / combat / mode return");GetTree().Quit();
            }
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
        // One capture per stage, while normal flight continues between screenshots.
        while(cameraReviewStage==stage&&IsInsideTree())await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        cameraReviewCapturing=false;
    }
}
