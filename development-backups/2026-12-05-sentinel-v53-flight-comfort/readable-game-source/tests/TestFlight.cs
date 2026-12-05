using FracturedDominion.Core;
using Xunit;

// Subsystem tests wait through the actual departure; they do not teleport past it.
internal static class TestFlight
{
    public static bool Undock(Simulation sim)
    {
        if(!sim.Execute(new(CommandKind.Undock)))return false;
        for(int i=0;i<12000&&sim.StationControlled;i++)sim.Tick(1.0/60);
        Assert.False(sim.StationControlled);return true;
    }
}
