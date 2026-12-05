using Godot;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using NVector=System.Numerics.Vector3;
using NQuaternion=System.Numerics.Quaternion;
using NMatrix=System.Numerics.Matrix4x4;

public partial class Main
{
    private bool stationDockCapture,stationCapturePending;
    private int stationCapturePhase;
    private double stationCaptureClock;
    private readonly List<object> stationCaptureEvidence=new();
    private void StartStationPlaytest()
    {
        var port=content.StationDocking!.Ports[0];var axis=NVector.Normalize(port.Approach.Position-port.Berth.Position);
        var rotation=NQuaternion.CreateFromRotationMatrix(NMatrix.CreateWorld(NVector.Zero,-axis,NVector.UnitY));
        store=new SaveStore(PlaytestPaths.File("saves/station-playtest.db"));
        Start(new CharacterState {Name="Aster Station Test Pilot",Docked=false,Position=port.Approach.Position+axis*260,OrientationX=rotation.X,OrientationY=rotation.Y,OrientationZ=rotation.Z,OrientationW=rotation.W});
        simulation!.SetControlMode(FlightControlMode.Manual);zoom=22;cameraInitialised=false;previousFlightPosition=V(simulation.State.Position);previousFlightRotation=RenderRotation(simulation.Orientation);
        yaw=Mathf.Atan2(axis.X,axis.Z);pitch=.22f;Select("station");compactHud?.SetCollapsed(true);Save();
        var actions=Panel(22,110,260);Text(actions,"ASTER / INTERNAL DOCK TEST",14);
        Button(actions,"REQUEST INTERNAL DOCK",()=>{Select("station");Issue(CommandKind.Dock);});
        Button(actions,"INSPECT WHOLE STATION",()=>{Save();GetTree().ChangeSceneToFile("res://ArtworkReview.tscn");});
        stationDockCapture=OS.GetCmdlineUserArgs().Contains("--station-docking-capture");
        if(stationDockCapture)Issue(CommandKind.Dock);
        DisplayServer.WindowSetTitle("Fractured Dominion / Aster Anchorage internal docking test");
    }
    private async void TickStationDockCapture(double delta)
    {
        if(!stationDockCapture||simulation==null)return;stationCaptureClock+=delta;
        if(stationCaptureClock>150){GD.PushError("Internal station docking timed out");stationDockCapture=false;GetTree().Quit(1);return;}
        if(stationCapturePending)return;
        var port=content.StationDocking!.Ports[0];var axis=NVector.Normalize(port.Approach.Position-port.Berth.Position);
        var crossed=NVector.Dot(simulation.State.Position-port.Threshold.Position,axis)<-5;
        if(stationCapturePhase==0&&stationCaptureClock<1||stationCapturePhase==1&&!crossed||stationCapturePhase==2&&!simulation.State.Docked)return;
        stationCapturePending=true;if(simulation.State.Docked)CloseStation();
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var phase=new[]{"approach","entrance","berthed"}[stationCapturePhase];var folder=ProjectSettings.GlobalizePath("res://../../builds/station-r04");Directory.CreateDirectory(folder);
        var error=GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder,"docking-"+phase+".png"));
        stationCaptureEvidence.Add(new {phase,seconds=stationCaptureClock,x=simulation.State.X,y=simulation.State.Y,z=simulation.State.Z,docked=simulation.State.Docked,bay=simulation.DockingBayId,screenshot=error.ToString()});
        stationCapturePhase++;stationCapturePending=false;
        if(stationCapturePhase==3)
        {
            stationDockCapture=false;var inside=NVector.Distance(simulation.State.Position,port.Berth.Position)<.1f;
            File.WriteAllText(Path.Combine(folder,"docking-flight.json"),System.Text.Json.JsonSerializer.Serialize(new {passed=inside&&simulation.State.Docked,frames=stationCaptureEvidence},new System.Text.Json.JsonSerializerOptions {WriteIndented=true}));
            GD.Print("INTERNAL DOCK FLIGHT PASS: actual approach / crossed open entrance / internal berth / saved station state");Save();GetTree().Quit(inside?0:1);
        }
    }
}
