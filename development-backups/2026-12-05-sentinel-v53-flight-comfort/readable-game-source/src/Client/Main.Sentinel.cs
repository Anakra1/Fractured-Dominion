using Godot;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using NVector=System.Numerics.Vector3;

public partial class Main
{
    private bool sentinelCapture;
    private double sentinelCaptureTime;
    private void StartSentinelPlaytest()
    {
        sentinelCapture=OS.GetCmdlineUserArgs().Contains("--sentinel-capture");
        store=new SaveStore(PlaytestPaths.File("saves/sentinel-playtest.db"));
        Start(FlightTestPilot("Sentinel Test Pilot"));
        // Clear inspection space above the encounter region, away from station geometry
        // and outside the pirate's detection range. This affects only the test profile.
        simulation!.State.Position=content.Locations.First(x=>x.Id==PirateController.Id).Position+new NVector(0,3000,3000);
        simulation.SetControlMode(FlightControlMode.Manual);zoom=18;cameraInitialised=false;
        previousFlightPosition=V(simulation.State.Position);Save();
        DisplayServer.WindowSetTitle("Fractured Dominion / Approved Sentinel flight test");
    }
    private async void TickSentinelCapture(double delta)
    {
        if(!sentinelCapture||simulation==null)return;
        sentinelCaptureTime+=delta;
        if(sentinelCaptureTime<4)return;
        sentinelCapture=false;
        if(flightAsset==null||flightAsset.Info.Status!="approved_first_ship"||flightAsset.LevelCount!=4||flightAsset.TurretCount!=flightAsset.Info.ExpectedTurretCount||simulation.CurrentSpeed<1||flightAsset.SocketWorld("MUZZLE_00").DistanceTo(ship.GlobalPosition)<.1f)
        {GD.PushError("Sentinel flight integration failed");GetTree().Quit(1);return;}
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var folder=ProjectSettings.GlobalizePath("res://../../builds/sentinel-integration");Directory.CreateDirectory(folder);
        var error=GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder,"sentinel-in-flight.png"));
        File.WriteAllText(Path.Combine(folder,"flight-validation.json"),System.Text.Json.JsonSerializer.Serialize(new {asset=flightAsset.Info.Resource,length_m=flightAsset.Bounds.Size.Z,turrets=flightAsset.TurretCount,lods=flightAsset.LevelCount,speed=simulation.CurrentSpeed,muzzle_distance=flightAsset.SocketWorld("MUZZLE_00").DistanceTo(ship.GlobalPosition),screenshot=error.ToString(),renderer=RenderingServer.GetCurrentRenderingMethod()}));
        GD.Print($"SENTINEL FLIGHT PASS: {flightAsset.Info.VisualRevision} / four LODs / {flightAsset.TurretCount} turrets / muzzle sockets / real manual thrust / screenshot "+error);
        GetTree().Quit(error==Error.Ok?0:1);
    }
}
