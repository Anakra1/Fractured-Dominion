using Godot;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using NVector=System.Numerics.Vector3;

public partial class Main
{
    private bool navigationReview,navigationCaptureBusy;
    private int navigationReviewStage;
    private double navigationReviewSeconds;
    private readonly List<object> navigationEvidence=new();
    private string NavigationReviewFolder=>ProjectSettings.GlobalizePath("res://../../builds/correctness-review");
    private void StartStationNavigationReview()
    {
        Directory.CreateDirectory(NavigationReviewFolder);
        store=new SaveStore(Path.Combine(NavigationReviewFolder,"navigation-review.db"));
        Start(new CharacterState {Name="Navigation Review Pilot"});Select("station");CloseStation();
        compactHud?.SetCollapsed(true);zoom=27;navigationReview=true;
        DisplayServer.WindowSetTitle("Fractured Dominion / spatial correctness review");
    }
    private async void TickStationNavigationReview(double delta)
    {
        if(!navigationReview||simulation==null)return;
        navigationReviewSeconds+=delta;
        if(navigationReviewSeconds>300){GD.PushError("Navigation review timed out: "+simulation.Status);navigationReview=false;GetTree().Quit(1);return;}
        if(navigationCaptureBusy)return;
        var sim=simulation;var port=content.StationDocking!.Ports[0];string? name=null;
        switch(navigationReviewStage)
        {
            case 0: if(navigationReviewSeconds>1)name="docked-local-distance";break;
            case 1: if(sim.StationPhase==StationFlightPhase.DepartureClearance)name="departure-clearance";break;
            case 2: if(sim.StationPhase==StationFlightPhase.Departing&&NVector.Distance(sim.State.Position,port.Berth.Position)>300)name="departure-corridor";break;
            case 3: if(!sim.StationControlled)name="free-flight-exit";break;
            case 4:
                if(!sim.IsJumping&&sim.State.JumpCooldownRemaining<=0&&NVector.Distance(sim.State.Position,sim.Find("belt").Position)<40)
                {Select("station");Issue(CommandKind.Jump);navigationReviewStage++;}
                return;
            case 5: if(!sim.IsJumping)name="station-arrival-holding";break;
            case 6: if(sim.StationPhase==StationFlightPhase.Approaching)name="docking-approach";break;
            case 7: if(sim.StationPhase==StationFlightPhase.Docking)name="docking-internal";break;
            case 8: if(sim.State.Docked)name="docked-reload-check";break;
        }
        if(name==null)return;navigationCaptureBusy=true;
        try
        {
            CloseStation();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var frame=GetViewport().GetTexture().GetImage();var result=frame.SavePng(Path.Combine(NavigationReviewFolder,name+".png"));
            if(result!=Error.Ok)throw new IOException("Capture failed: "+result);
            navigationEvidence.Add(new {name,seconds=navigationReviewSeconds,telemetry=CommandCentreTelemetry});
            GD.Print($"NAVIGATION REVIEW {name}: {sim.StationPhase} / {sim.DistanceTo("station").Text} / {WorldUnits.Speed(sim.CurrentSpeed)}");
            navigationReviewStage++;
            if(navigationReviewStage==1){Issue(CommandKind.Undock);if(!sim.StationControlled)throw new InvalidOperationException("Departure was not controlled");}
            else if(navigationReviewStage==4){Select("belt");Issue(CommandKind.Jump);if(!sim.IsJumping)throw new InvalidOperationException(sim.Status);}
            else if(navigationReviewStage==6)
            {if(sim.InsideStationHangar||sim.State.Docked)throw new InvalidOperationException("Jump arrived inside hangar");Issue(CommandKind.Dock);}
            else if(navigationReviewStage==9)
            {
                Save();var loaded=store.Load()!;var restored=new Simulation(content,loaded);
                if(!restored.State.Docked||restored.DistanceTo("station").Units!=0||restored.State.Id!=sim.State.Id)throw new InvalidOperationException("Docked save did not restore at its berth");
                File.WriteAllText(Path.Combine(NavigationReviewFolder,"navigation-review.json"),System.Text.Json.JsonSerializer.Serialize(new {passed=true,frames=navigationEvidence},new System.Text.Json.JsonSerializerOptions {WriteIndented=true}));
                navigationReview=false;GD.Print("STATION NAVIGATION REVIEW PASS: berth / clearance / departure / external jump arrival / internal docking / saved reload");GetTree().Quit();
            }
        }
        catch(Exception error){navigationReview=false;GD.PushError(error.ToString());GetTree().Quit(1);}
        finally{navigationCaptureBusy=false;}
    }
}
