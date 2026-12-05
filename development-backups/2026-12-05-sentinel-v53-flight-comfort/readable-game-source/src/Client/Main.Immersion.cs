using Godot;
using FracturedDominion.Core;
using NVector=System.Numerics.Vector3;

public partial class Main
{
    private string? immersionPreview;
    private bool beltPlaytest;
    private void SetImmersionPreview()
    {
        Issue(CommandKind.Undock);
        if(immersionPreview=="belt")
        {
            Select("belt");Issue(CommandKind.Jump);for(var i=0;i<70;i++)simulation!.Tick(.1);
            Select("rock_001");Issue(CommandKind.Mine);manualCamera=1;zoom=34;yaw=-.7f;pitch=.25f;
        }
        else
        {
            simulation!.State.Position=immersionPreview=="planet"?new NVector(2220,30,105):new NVector(-2400,650,-1450);manualCamera=1;zoom=32;
            yaw=immersionPreview=="planet"?-.8f:-2f;pitch=immersionPreview=="planet"?.12f:.32f;Select("ship");
        }
        simulation!.SetControlMode(FlightControlMode.Manual);previousFlightPosition=V(simulation.State.Position);cameraInitialised=false;
        compactHud?.SetCollapsed(true);
    }
}
