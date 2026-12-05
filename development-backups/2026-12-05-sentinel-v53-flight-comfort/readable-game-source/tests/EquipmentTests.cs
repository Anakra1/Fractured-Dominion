using FracturedDominion.Core;
using FracturedDominion.Persistence;
using System.Numerics;
using System.Text.Json;
using Xunit;

public class EquipmentTests
{
    private static Content Content => Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "system.json")));
    private static Simulation New(Content? content = null) => new(content ?? Content, new CharacterState());
    private static ModuleInstance Spare(Simulation sim, string type) => sim.Ship.Hangar.First(x => x.DefinitionId == type);
    private static Guid[] Items(Simulation sim) => sim.Ship.Hangar.Concat(sim.Ship.Fitted.Values.OfType<ModuleInstance>()).Select(x => x.Id).Order().ToArray();
    private static void Advance(Simulation sim, double seconds)
    { while (seconds > 1e-7) { var delta = Math.Min(.1, seconds); sim.Tick(delta); seconds -= delta; } }
    [Fact] public void OlderCharacterGetsStarterFitOnce()
    {
        var state = new CharacterState(); Assert.Null(state.Ship); var sim = new Simulation(Content, state); var items = Items(sim);
        Assert.Equal(14, items.Length); Assert.Equal(6, sim.Ship.Fitted.Values.Count(x => x != null));
        Assert.Equal(200, sim.Ship.Shield); Assert.Equal(340, sim.Ship.Capacitor);
        var restored = new Simulation(Content, JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(state))!);
        Assert.Equal(items, Items(restored));
    }
    [Fact] public void InstallRemoveAndReplaceConserveEveryModuleIdentity()
    {
        var sim = New(); var all = Items(sim); var old = sim.Ship.Fitted["high1"]!; var replacement = Spare(sim, "miner-ii");
        Assert.True(sim.FitModule("high1", replacement.Id)); Assert.Contains(old, sim.Ship.Hangar); Assert.DoesNotContain(replacement, sim.Ship.Hangar);
        Assert.Equal(replacement, sim.Ship.Fitted["high1"]); Assert.Equal(all, Items(sim));
        Assert.True(sim.RemoveModule("high1")); Assert.Null(sim.Ship.Fitted["high1"]); Assert.Contains(replacement, sim.Ship.Hangar); Assert.Equal(all, Items(sim));
        Assert.True(sim.FitModule("high1", old.Id)); Assert.Equal(all, Items(sim));
    }
    [Fact] public void InvalidForeignAndInSpaceFitsDoNotMutateState()
    {
        var sim = New(); var item = Spare(sim, "miner-ii"); var before = JsonSerializer.Serialize(sim.Ship);
        Assert.False(sim.FitModule("shield", item.Id)); Assert.False(sim.FitModule("unknown", item.Id)); Assert.False(sim.FitModule("high1", Guid.NewGuid()));
        Assert.Equal(before, JsonSerializer.Serialize(sim.Ship));
        TestFlight.Undock(sim); Assert.False(sim.FitModule("high1", item.Id)); Assert.False(sim.RemoveModule("high1")); Assert.Equal(before, JsonSerializer.Serialize(sim.Ship));
    }
    [Fact] public void OverBudgetSwapIsAtomic()
    {
        var sim = New(); Assert.True(sim.FitModule("high2", Spare(sim, "railgun").Id));
        var before = JsonSerializer.Serialize(sim.Ship); var all = Items(sim);
        Assert.False(sim.FitModule("high1", Spare(sim, "miner-ii").Id)); Assert.Contains("budget", sim.Status);
        Assert.Equal(before, JsonSerializer.Serialize(sim.Ship)); Assert.Equal(all, Items(sim));
    }
    [Fact] public void CapacitySwapsDoNotHealOrCreateEnergy()
    {
        var sim = New(); sim.ApplyDamage(110); sim.Ship.Armour = 100; sim.Ship.Capacitor = 80;
        Assert.True(sim.FitModule("shield", Spare(sim, "shield-extender").Id)); Assert.Equal(280, sim.Stats.MaxShield); Assert.Equal(90, sim.Ship.Shield);
        Assert.True(sim.FitModule("armour", Spare(sim, "heavy-armour").Id)); Assert.Equal(300, sim.Stats.MaxArmour); Assert.Equal(100, sim.Ship.Armour);
        Assert.True(sim.FitModule("capacitor", Spare(sim, "flux-coil").Id)); Assert.Equal(240, sim.Stats.MaxCapacitor); Assert.Equal(80, sim.Ship.Capacitor);
        Assert.InRange(sim.Stats.Speed, 34.19, 34.21);
    }
    [Fact] public void RemovingCapacityClampsCurrentEnergyAndDefences()
    {
        var sim = New(); Assert.True(sim.RemoveModule("shield")); Assert.Equal(160, sim.Ship.Shield);
        Assert.True(sim.RemoveModule("capacitor")); Assert.Equal(240, sim.Ship.Capacitor);
        Assert.True(sim.RemoveModule("armour")); Assert.Equal(180, sim.Ship.Armour);
    }
    [Fact] public void DamagePassesThroughLayersAndTrainingIsNonLethal()
    {
        var sim = New(); sim.ApplyDamage(251); Assert.Equal(0, sim.Ship.Shield); Assert.Equal(169, sim.Ship.Armour); Assert.Equal(220, sim.Ship.Hull);
        sim.ApplyDamage(200); Assert.Equal(0, sim.Ship.Armour); Assert.Equal(189, sim.Ship.Hull);
        sim.ApplyDamage(10000, true); Assert.Equal(1, sim.Ship.Hull);
        Assert.Throws<ArgumentOutOfRangeException>(() => sim.ApplyDamage(float.NaN)); Assert.Throws<ArgumentOutOfRangeException>(() => sim.ApplyDamage(-1));
    }
    [Fact] public void DisabledHullCannotActivateOrFly()
    {
        var sim = New(); TestFlight.Undock(sim); sim.ApplyDamage(10000);
        Assert.Equal(0, sim.Ship.Hull); Assert.False(sim.Execute(new(CommandKind.Jump, "belt"))); Assert.False(sim.Execute(new(CommandKind.ToggleModule, "shield")));
        Advance(sim, 2); Assert.Equal(0, sim.Ship.Hull);
    }
    [Fact] public void TwoDifferentMinersHaveRealYieldAndEnergyCosts()
    {
        var sim = New(); Assert.True(sim.FitModule("high1", Spare(sim, "miner-ii").Id)); Assert.True(sim.FitModule("high2", Spare(sim, "miner-i").Id));
        TestFlight.Undock(sim); sim.Execute(new(CommandKind.Jump, "belt")); Advance(sim, 7); sim.Ship.Capacitor = 100;
        Assert.True(sim.Execute(new(CommandKind.Mine, "belt"))); Advance(sim, .8);
        Assert.Equal(3, sim.State.Ore); Assert.Equal(497, sim.State.BeltOre); Assert.InRange(sim.Ship.Capacitor, 86.99, 87.01);
        sim.Execute(new(CommandKind.Stop)); Assert.False(sim.IsModuleActive("high1")); Assert.False(sim.IsModuleActive("high2"));
    }
    [Fact] public void MiningRequiresInstalledHardware()
    {
        var sim = New(); sim.RemoveModule("high1"); TestFlight.Undock(sim); sim.Execute(new(CommandKind.Jump, "belt")); Advance(sim, 7);
        Assert.False(sim.Execute(new(CommandKind.Mine, "belt"))); Assert.Contains("No mining laser", sim.Status);
    }
    [Fact] public void DepletedCapacitorStopsMiningWithoutOverdrawing()
    {
        var content = Content; content = content with { Equipment = content.Equipment with { Hull = content.Equipment.Hull with { CapacitorRecharge = 0 } } };
        var sim = New(content); TestFlight.Undock(sim); sim.Execute(new(CommandKind.Jump, "belt")); Advance(sim, 7); sim.Ship.Capacitor = 6;
        sim.Execute(new(CommandKind.Mine, "belt")); Advance(sim, 2);
        Assert.Equal(1, sim.State.Ore); Assert.Equal(0, sim.Ship.Capacitor); Assert.False(sim.IsModuleActive("high1")); Assert.Equal("Stopped", sim.Mode);
    }
    [Fact] public void WeaponsValidateTargetConsumeEnergyAndStopOutOfRange()
    {
        var sim = New(); TestFlight.Undock(sim);sim.Execute(new(CommandKind.LockTarget,"drone"));Advance(sim,Content.Targeting.LockSeconds);sim.Ship.Capacitor = 100;
        Assert.False(sim.Execute(new(CommandKind.ToggleModule, "high2", ActionTarget: "station")));
        Assert.True(sim.Execute(new(CommandKind.ToggleModule, "high2", ActionTarget: "drone"))); Advance(sim, 1);
        Assert.Equal(324, sim.TrainingTargetHealth); Assert.InRange(sim.Ship.Capacitor, 92.99, 93.01); Assert.Equal(1, sim.WeaponPulse);
        sim.State.Position = new Vector3(10000, 0, 0); Advance(sim, 1); Assert.False(sim.IsModuleActive("high2")); Assert.Equal(324, sim.TrainingTargetHealth);
    }
    [Fact] public void ShieldBoosterRepairsUsingCapacitorAndPassiveModulesDoNotActivate()
    {
        var sim = New(); TestFlight.Undock(sim); sim.ApplyDamage(70); sim.Ship.Capacitor = 100;
        Assert.True(sim.Execute(new(CommandKind.ToggleModule, "shield"))); Advance(sim, 1.5);
        Assert.InRange(sim.Ship.Shield, 166.99, 167.01); Assert.InRange(sim.Ship.Capacitor, 89.49, 89.51);
        Assert.False(sim.Execute(new(CommandKind.ToggleModule, "armour"))); Assert.False(sim.Execute(new(CommandKind.ToggleModule, "capacitor")));
    }
    [Fact] public void PropulsionPrepaysItsBoostAndEmptyEngineUsesManoeuvreThrusters()
    {
        var sim = New(); TestFlight.Undock(sim); sim.Ship.Capacitor = 100;
        Assert.True(sim.Execute(new(CommandKind.ToggleModule, "propulsion"))); Assert.Equal(93, sim.Ship.Capacitor); Assert.InRange(sim.FlightSpeed, 68.39, 68.41);
        sim.Execute(new(CommandKind.ToggleModule, "propulsion")); Assert.Equal(93, sim.Ship.Capacitor); Assert.Equal(38, sim.FlightSpeed);
        var empty = New(); empty.RemoveModule("propulsion"); Assert.InRange(empty.FlightSpeed, 13.29, 13.31);
    }
    [Fact] public void JumpRequiresAndConsumesCapacitorAtChargeStart()
    {
        var sim = New(); TestFlight.Undock(sim); sim.Ship.Capacitor = 39;
        Assert.False(sim.Execute(new(CommandKind.Jump, "belt"))); Assert.False(sim.IsJumping); Assert.Equal(39, sim.Ship.Capacitor);
        sim.Ship.Capacitor = 40; Assert.True(sim.Execute(new(CommandKind.Jump, "belt"))); Assert.Equal(0, sim.Ship.Capacitor);
        sim.Execute(new(CommandKind.Stop)); Assert.Equal(0, sim.Ship.Capacitor);
    }
    [Fact] public void StationRepairIsAtomicAndChargesWalletOnce()
    {
        var sim = New(); sim.ApplyDamage(630); sim.Ship.Capacitor = 0; var cost = sim.RepairCost; Assert.Equal(158, cost);
        sim.State.Credits = cost - 1; var before = JsonSerializer.Serialize(sim.State);
        Assert.False(sim.Execute(new(CommandKind.RepairShip))); Assert.Equal(before, JsonSerializer.Serialize(sim.State));
        sim.State.Credits = 1000; Assert.True(sim.Execute(new(CommandKind.RepairShip))); Assert.Equal(1000 - cost, sim.State.Credits); Assert.Equal(sim.Stats.MaxHull, sim.Ship.Hull); Assert.Equal(sim.Stats.MaxCapacitor, sim.Ship.Capacitor);
        Assert.True(sim.Execute(new(CommandKind.RepairShip))); Assert.Equal(1000 - cost, sim.State.Credits);
    }
    [Fact] public void FittingsDamageAndEnergySurviveSQLiteReloadWithoutDuplicatingItems()
    {
        var sim = New(); sim.FitModule("high1", Spare(sim, "miner-ii").Id); sim.ApplyDamage(250); sim.Ship.Capacitor = 73; var all = Items(sim);
        var path = Path.Combine(AppContext.BaseDirectory, "test-work", Guid.NewGuid() + ".db");
        try { var store = new SaveStore(path); store.Save(sim.State); var restored = new Simulation(Content, store.Load()!); Assert.Equal(all, Items(restored)); Assert.Equal("miner-ii", restored.Installed("high1")!.Id); Assert.Equal(0, restored.Ship.Shield); Assert.Equal(170, restored.Ship.Armour); Assert.Equal(73, restored.Ship.Capacitor); }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(path); }
    }
    [Fact] public void DuplicateModuleIdsAndInvalidCataloguesAreRejected()
    {
        var sim = New(); sim.Ship.Hangar.Add(sim.Ship.Fitted["high1"]!);
        Assert.Throws<InvalidDataException>(() => new Simulation(Content, sim.State));
        var catalog = Content.Equipment; var bad = catalog with { Modules = catalog.Modules.Select((m, i) => i == 0 ? m with { Power = -1 } : m).ToArray() };
        Assert.Throws<InvalidDataException>(bad.Validate);
    }
}
