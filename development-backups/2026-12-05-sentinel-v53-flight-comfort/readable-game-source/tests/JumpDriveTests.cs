using Xunit;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using System.Numerics;

public class JumpDriveTests
{
    private static Content Content => Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "system.json")));
    private static Simulation Flying() { var sim = new Simulation(Content, new CharacterState()); TestFlight.Undock(sim); return sim; }
    private static void Advance(Simulation sim, double seconds, double step = .1)
    { while (seconds > 1e-7) { var delta = Math.Min(step, seconds); sim.Tick(delta); seconds -= delta; } }
    [Fact] public void LocationsAreFarApartAndJumpIsNeeded()
    {
        var sim = Flying();
        Assert.InRange(Vector3.Distance(sim.Find("station").Position, sim.Find("belt").Position), 780000, 800000);
        Assert.False(sim.Execute(new(CommandKind.Approach, "belt")));
        Assert.False(sim.Execute(new(CommandKind.Orbit, "belt")));
        Assert.False(sim.Execute(new(CommandKind.Move, Destination: sim.Find("belt").Position)));
        Assert.Contains("jump", sim.Status, StringComparison.OrdinalIgnoreCase);
        Assert.True(sim.Execute(new(CommandKind.Jump, "belt")));
    }
    [Fact] public void JumpHasChargeTransitArrivalAndCooldownWithoutIntermediateTravel()
    {
        var sim = Flying(); var origin = sim.State.Position; sim.State.Ore = 7;
        Assert.True(sim.Execute(new(CommandKind.Jump, "belt")));
        Assert.Equal(JumpPhase.Charging, sim.DrivePhase);
        Advance(sim, Content.JumpDrive.ChargeSeconds);
        Assert.Equal(JumpPhase.Transit, sim.DrivePhase); Assert.Equal(origin, sim.State.Position);
        Assert.False(sim.Execute(new(CommandKind.Stop))); Assert.False(sim.Execute(new(CommandKind.Dock, "station")));
        Advance(sim, Content.JumpDrive.TransitSeconds);
        Assert.Equal(JumpPhase.Arrival, sim.DrivePhase); Assert.Equal(sim.Destination, sim.State.Position);
        Assert.InRange(Vector3.Distance(sim.State.Position, sim.Find("belt").Position), 18, 25);
        Advance(sim, Content.JumpDrive.ArrivalSeconds);
        Assert.False(sim.IsJumping); Assert.Equal("Stopped", sim.Mode);
        Assert.InRange(sim.State.JumpCooldownRemaining, 3.99, 4.01);
        Assert.False(sim.Execute(new(CommandKind.Jump, "station")));
        Assert.Equal(7, sim.State.Ore); Assert.Equal(1000, sim.State.Credits); Assert.False(sim.State.Docked);
        Advance(sim, Content.JumpDrive.CooldownSeconds + .01);
        Assert.True(sim.Execute(new(CommandKind.Jump, "station")));
    }
    [Fact] public void ChargeCanBeCancelledAndLocalManoeuvresStillWork()
    {
        var sim = Flying(); var origin = sim.State.Position;
        sim.Execute(new(CommandKind.Jump, "belt")); sim.Tick(1);
        Assert.False(sim.Execute(new(CommandKind.Orbit, "station")));
        Assert.True(sim.Execute(new(CommandKind.Stop))); Assert.False(sim.IsJumping);
        Assert.Equal(origin, sim.State.Position); Assert.Equal(0, sim.State.JumpCooldownRemaining);
        Assert.True(sim.Execute(new(CommandKind.Move, Destination: origin + new Vector3(30, 0, 0))));
        Advance(sim,1);Assert.True(sim.State.X>origin.X);Assert.True(sim.State.X<origin.X+30);Advance(sim,5);Assert.Equal(origin+new Vector3(30,0,0),sim.State.Position);
        Assert.True(sim.Execute(new(CommandKind.Dock, "station"))); Advance(sim,90); Assert.True(sim.State.Docked);
        Assert.False(sim.Execute(new(CommandKind.Jump, "belt")));
    }
    [Fact] public void RemoteDockCannotBypassJumpAndNearbyJumpIsRejected()
    {
        var sim = Flying(); Assert.False(sim.Execute(new(CommandKind.Jump, "station")));
        sim.Execute(new(CommandKind.Jump, "belt")); Advance(sim, 7);
        Assert.False(sim.Execute(new(CommandKind.Dock, "station"))); Assert.False(sim.State.Docked);
        Assert.True(sim.Execute(new(CommandKind.Approach, "belt"))); Advance(sim, 1);
        Assert.True(sim.Execute(new(CommandKind.Mine, "belt")));
    }
    [Fact] public void LegacyWarpCommandUsesJumpAndOutOfRangeIsRejected()
    {
        var sim = Flying(); Assert.True(sim.Execute(new(CommandKind.Warp, "belt"))); Assert.Equal(JumpPhase.Charging, sim.DrivePhase);
        var content = Content with { JumpDrive = Content.JumpDrive with { MaxDistance = 10000 } };
        var limited = new Simulation(content, new CharacterState { Docked = false });
        Assert.False(limited.Execute(new(CommandKind.Jump, "belt"))); Assert.Contains("range", limited.Status);
    }
    [Fact] public void LargeCelestialArrivalCountsAsLocalSpace()
    {
        var sim = Flying(); sim.Execute(new(CommandKind.Jump, "star")); Advance(sim, 11);
        Assert.False(sim.Execute(new(CommandKind.Jump, "star")));
        Assert.True(sim.Execute(new(CommandKind.Orbit, "star")));
    }
    [Fact] public void DifferentTickSizesHaveEquivalentArrivalAndCooldown()
    {
        var fast = Flying(); var slow = Flying(); fast.Execute(new(CommandKind.Jump, "planet")); slow.Execute(new(CommandKind.Jump, "planet"));
        Advance(fast, 8, 1); Advance(slow, 8, .02);
        Assert.Equal(fast.State.Position, slow.State.Position); Assert.Equal(fast.DrivePhase, slow.DrivePhase);
        Assert.InRange(Math.Abs(fast.State.JumpCooldownRemaining - slow.State.JumpCooldownRemaining), 0, .001);
        Assert.True(fast.Execute(new(CommandKind.Orbit, "planet")));
    }
    [Fact] public void SavingDuringTransitRestoresAtDepartureWithCooldownAndInventoryIntact()
    {
        var sim = Flying(); var origin = sim.State.Position; sim.State.Ore = 9;
        sim.Execute(new(CommandKind.Jump, "belt")); Advance(sim, 3);
        var path = Path.Combine(AppContext.BaseDirectory, "test-work", Guid.NewGuid() + ".db");
        try
        {
            var store = new SaveStore(path); store.Save(sim.State);
            var restored = new Simulation(Content, store.Load()!);
            Assert.Equal(origin, restored.State.Position); Assert.False(restored.IsJumping);
            Assert.True(restored.State.JumpCooldownRemaining > 0); Assert.Equal(9, restored.State.Ore);
            Assert.False(restored.Execute(new(CommandKind.Jump, "belt")));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(path); }
    }
}
