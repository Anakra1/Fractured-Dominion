using Godot;
using FracturedDominion.Core;

public partial class FlightMotionOverlay : Control
{
    private Camera3D? camera;
    private Vector3 origin,velocity;
    private float stoppingDistance;
    private Rect2 safeArea;
    public override void _Ready(){MouseFilter=MouseFilterEnum.Ignore;SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);}
    public void UpdateFlight(Camera3D view,Vector3 ship,Vector3 motion,float stop,Rect2 area,bool enabled)
    {camera=view;origin=ship;velocity=motion;stoppingDistance=stop;safeArea=area;Visible=enabled&&motion.Length()>.15f;QueueRedraw();}
    public override void _Draw()
    {
        if(camera==null||velocity.LengthSquared()<.0001f)return;
        var world=origin+velocity.Normalized()*1000;var point=camera.UnprojectPosition(world);var centre=safeArea.GetCenter();
        var behind=camera.IsPositionBehind(world);var outside=behind||!safeArea.Grow(-16).HasPoint(point);
        if(outside)
        {
            var local=camera.GlobalBasis.Inverse()*velocity;var direction=new Vector2(local.X,-local.Y);
            if(direction.LengthSquared()<.001f)direction=Vector2.Down;direction=direction.Normalized();
            var half=safeArea.Size*.5f-new Vector2(24,24);var factor=Mathf.Min(half.X/Mathf.Max(.001f,Mathf.Abs(direction.X)),half.Y/Mathf.Max(.001f,Mathf.Abs(direction.Y)));point=centre+direction*factor;
            var side=new Vector2(-direction.Y,direction.X);DrawPolyline(new[]{point-direction*10+side*6,point,point-direction*10-side*6},new Color("a2d3b6"),2,true);
        }
        else
        {
            var colour=new Color("a2d3b6");DrawArc(point,7,0,Mathf.Tau,32,colour,1.5f,true);
            DrawLine(point+new Vector2(-12,0),point+new Vector2(-5,0),colour,1.5f,true);DrawLine(point+new Vector2(5,0),point+new Vector2(12,0),colour,1.5f,true);
        }
        var label=point+new Vector2(13,-12);label.X=Mathf.Clamp(label.X,safeArea.Position.X,Mathf.Max(safeArea.Position.X,safeArea.End.X-140));
        DrawString(ThemeDB.FallbackFont,label,behind?"VELOCITY BEHIND":"VELOCITY",fontSize:11,modulate:new Color("a2d3b6"));
        var at=new Vector2(Mathf.Clamp(Size.X*.5f+120,safeArea.Position.X,Mathf.Max(safeArea.Position.X,safeArea.End.X-210)),Mathf.Min(safeArea.End.Y-8,Size.Y-320));var text=$"LINEAR STOP ≈ {WorldUnits.Distance(stoppingDistance)}";
        DrawRect(new Rect2(at-new Vector2(3,13),new Vector2(210,19)),new Color("07121bba"));DrawString(ThemeDB.FallbackFont,at,text,fontSize:12,modulate:new Color("b5ccd2"));
    }
}
