using Xunit;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using System.Numerics;

public class SimulationTests
{
    private static Content Content => Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "system.json")));
    private static void Travel(Simulation sim) { for (int i = 0; i < 2000 && sim.Mode != "Stopped"; i++) sim.Tick(.1); Assert.Equal("Stopped", sim.Mode); }
    [Fact] public void MiningTradeLoopPersistsWithoutDuplicateSale()
    {
        var sim = new Simulation(Content, new CharacterState { Name = "Tester" });
        Assert.False(sim.Execute(new(CommandKind.Mine, "belt")));
        Assert.True(TestFlight.Undock(sim));
        Assert.False(sim.Execute(new(CommandKind.Mine, "belt")));
        Assert.True(sim.Execute(new(CommandKind.Jump, "belt"))); Travel(sim);
        Assert.True(sim.Execute(new(CommandKind.Mine, "belt")));
        for (int i = 0; i < 400; i++) sim.Tick(.1);
        Assert.Equal(Content.CargoCapacity, sim.State.Ore); Assert.Equal(470, sim.State.BeltOre);
        Assert.False(sim.Execute(new(CommandKind.Sell)));
        Assert.True(sim.Execute(new(CommandKind.Jump, "station"))); Travel(sim);
        Assert.True(sim.Execute(new(CommandKind.Dock, "station"))); Travel(sim); Assert.True(sim.State.Docked);
        Assert.True(sim.Execute(new(CommandKind.Sell))); Assert.Equal(1720, sim.State.Credits);
        Assert.False(sim.Execute(new(CommandKind.Sell))); Assert.Equal(1720, sim.State.Credits);
        WithStore(store => { store.Save(sim.State); var loaded = store.Load()!; Assert.Equal(sim.State.Id, loaded.Id); Assert.Equal(1720, loaded.Credits); Assert.Equal(0, loaded.Ore); Assert.True(loaded.Docked); });
    }
    [Fact] public void StopOrbitAndCoordinatesAreValidated()
    {
        // Isolate orbit steering from the kilometre-scale station travel time.
        var content=Content with {StationDocking=null,Locations=Content.Locations.Select(x=>x.Id=="station"?x with {Radius=180}:x).ToArray()};
        var sim = new Simulation(content, new CharacterState()); TestFlight.Undock(sim);
        Assert.False(sim.Execute(new(CommandKind.Move, Destination: new Vector3(float.NaN, 0, 0))));
        sim.Execute(new(CommandKind.Orbit, "station")); for(int i=0;i<600;i++) sim.Tick(.1);
        var orbitRadius=sim.Find("station").Radius+Math.Clamp(sim.Find("station").Radius*.5f,14,500);
        Assert.InRange(Vector3.Distance(sim.State.Position, sim.Find("station").Position), orbitRadius-5,orbitRadius+5);
        sim.Execute(new(CommandKind.Stop));Assert.Equal("Braking",sim.Mode);Travel(sim);var p=sim.State.Position;sim.Tick(1);Assert.Equal(p,sim.State.Position);Assert.Equal(0,sim.CurrentSpeed);
    }
    [Fact] public void EmptyAndStaleSaves()
    {
        WithStore(store => { Assert.Null(store.Load()); var state = new CharacterState { Revision = 4 }; store.Save(state); state.Revision = 3; Assert.Throws<InvalidOperationException>(() => store.Save(state)); Assert.Equal(4, store.Load()!.Revision); });
    }
    [Fact] public void UndockedCoordinatesRoundTrip()
    {
        WithStore(store => {
            var state = new CharacterState { Docked = false, Position = new Vector3(-(Content.StationDocking?.RestoreExclusionRadius??Content.Locations.First(x=>x.Id=="station").Radius)-123, 4, 567), Ore = 7 };
            store.Save(state);
            var restored = new Simulation(Content, store.Load()!);
            Assert.Equal(state.Position, restored.State.Position); Assert.False(restored.State.Docked); Assert.Equal(7, restored.State.Ore);
        });
    }
    [Fact] public void NewerDatabaseSchemaIsRejected()
    {
        WithStore(store => {
            // Forward-version checks are covered against a separate isolated database.
            var path = Path.Combine(AppContext.BaseDirectory, "test-work", Guid.NewGuid() + ".db");
            try {
                using (var c = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + path)) { c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "PRAGMA user_version=2"; cmd.ExecuteNonQuery(); }
                Assert.Throws<InvalidDataException>(() => new SaveStore(path));
            } finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(path); }
        });
    }
    [Fact] public void OfflineTrainingCapsAndRejectsClockReversal()
    {
        var start = DateTimeOffset.UtcNow;
        Assert.Equal(100, Rules.SkillPoints(start, start.AddDays(4), 10, 1, 100));
        Assert.Equal(10, Rules.SkillPoints(start, start.AddSeconds(-30), 10, 1, 100));
    }
    [Theory] [InlineData(100, .3, 70)] [InlineData(100, 1, 0)] [InlineData(100, 0, 100)]
    public void CombatResistances(decimal raw, decimal resist, decimal expected) => Assert.Equal(expected, Rules.Damage(raw, resist));
    [Fact] public void ManufacturingRejectsInvalidOrInsufficientMaterials()
    {
        Assert.Equal(4, Rules.Manufacture(10, 3, 2));
        Assert.Throws<InvalidOperationException>(() => Rules.Manufacture(1, 3, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => Rules.Manufacture(10, -3, 2));
        Assert.Throws<OverflowException>(() => Rules.Manufacture(int.MaxValue, int.MaxValue, 2));
    }
    [Fact] public void SaveRejectsInvalidInventory() => Assert.Throws<InvalidDataException>(() => new Simulation(Content, new CharacterState { Ore = -1 }));
    private static void WithStore(Action<SaveStore> test)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "test-work", Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);
        try { test(new SaveStore(Path.Combine(dir, "test.db"))); }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Directory.Delete(dir, true); }
    }
}
