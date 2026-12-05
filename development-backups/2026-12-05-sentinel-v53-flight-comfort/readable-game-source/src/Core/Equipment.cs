namespace FracturedDominion.Core;

public enum ModuleKind { Mining, Weapon, Shield, Armour, Propulsion, Capacitor }
public record HullDefinition(float Shield, float Armour, float Hull, float Capacitor, float CapacitorRecharge, float ShieldRecharge, int Power, int Cpu, float JumpEnergyCost);
public record FittingSlot(string Id, string Name, ModuleKind[] Allowed);
public sealed record ModuleDefinition
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public ModuleKind Kind { get; init; }
    public int Power { get; init; }
    public int Cpu { get; init; }
    public float CycleSeconds { get; init; }
    public float EnergyCost { get; init; }
    public float Range { get; init; }
    public int MiningYield { get; init; }
    public float Damage { get; init; }
    public float ShieldBonus { get; init; }
    public float ArmourBonus { get; init; }
    public float CapacitorBonus { get; init; }
    public float CapacitorRechargeBonus { get; init; }
    public float ShieldRepair { get; init; }
    public float SpeedMultiplier { get; init; } = 1;
    public float ActiveSpeedMultiplier { get; init; } = 1;
    public SkillRequirement[] RequiredSkills {get;init;}=[];
    public bool Activatable => Kind is ModuleKind.Mining or ModuleKind.Weapon || ShieldRepair > 0 || ActiveSpeedMultiplier > 1;
}
public record EquipmentCatalog(HullDefinition Hull, FittingSlot[] Slots, ModuleDefinition[] Modules, Dictionary<string, string> StarterFit, string[] StarterHangar)
{
    public ModuleDefinition Module(string id) => Modules.FirstOrDefault(x => x.Id == id) ?? throw new InvalidDataException($"Unknown module: {id}");
    public FittingSlot Slot(string id) => Slots.FirstOrDefault(x => x.Id == id) ?? throw new InvalidDataException($"Unknown fitting slot: {id}");
    public void Validate()
    {
        if (Hull == null || Slots == null || Modules == null || StarterFit == null || StarterHangar == null || Slots.Length == 0 || Slots.Select(x => x.Id).Distinct().Count() != Slots.Length || Modules.Select(x => x.Id).Distinct().Count() != Modules.Length)
            throw new InvalidDataException("Invalid equipment catalogue.");
        if (!new[] { Hull.Shield, Hull.Armour, Hull.Hull, Hull.Capacitor, Hull.CapacitorRecharge, Hull.ShieldRecharge, Hull.JumpEnergyCost }.All(x => float.IsFinite(x) && x >= 0) || Hull.Hull <= 0 || Hull.Capacitor <= 0 || Hull.Power <= 0 || Hull.Cpu <= 0)
            throw new InvalidDataException("Invalid hull budgets.");
        foreach (var module in Modules)
        {
            if(module.RequiredSkills==null||module.RequiredSkills.Any(x=>x.Level is <1 or >5||!SkillCatalog.Default.Skills.Any(s=>s.Id==x.SkillId)))throw new InvalidDataException("Invalid equipment skill requirements.");
            var numbers = new[] { module.CycleSeconds, module.EnergyCost, module.Range, module.Damage, module.ShieldBonus, module.ArmourBonus, module.CapacitorBonus, module.CapacitorRechargeBonus, module.ShieldRepair };
            if (string.IsNullOrWhiteSpace(module.Id) || string.IsNullOrWhiteSpace(module.Name) || module.Power < 0 || module.Cpu < 0 || !Enum.IsDefined(module.Kind) || !numbers.All(x => float.IsFinite(x) && x >= 0)
                || !float.IsFinite(module.SpeedMultiplier) || module.SpeedMultiplier <= 0 || !float.IsFinite(module.ActiveSpeedMultiplier) || module.ActiveSpeedMultiplier < 1 || module.Activatable && module.CycleSeconds <= 0
                || module.Kind == ModuleKind.Mining && (module.MiningYield < 1 || module.Range <= 0) || module.Kind == ModuleKind.Weapon && (module.Damage <= 0 || module.Range <= 0))
                throw new InvalidDataException($"Invalid module: {module.Id}");
        }
        foreach (var slot in Slots)
            if (string.IsNullOrWhiteSpace(slot.Id) || slot.Allowed.Length == 0 || slot.Allowed.Any(x => !Enum.IsDefined(x))) throw new InvalidDataException("Invalid fitting slot.");
        foreach (var pair in StarterFit)
            if (!Slot(pair.Key).Allowed.Contains(Module(pair.Value).Kind)) throw new InvalidDataException("Invalid starter fitting.");
        foreach (var id in StarterHangar) Module(id);
    }
}
public record ModuleInstance(Guid Id, string DefinitionId);
public sealed class ShipState
{
    public int SchemaVersion { get; set; } = 1;
    public Dictionary<string, ModuleInstance?> Fitted { get; set; } = new();
    public List<ModuleInstance> Hangar { get; set; } = new();
    public float Shield { get; set; }
    public float Armour { get; set; }
    public float Hull { get; set; }
    public float Capacitor { get; set; }
}
public record ShipStats(float MaxShield, float MaxArmour, float MaxHull, float MaxCapacitor, float CapacitorRecharge, float ShieldRecharge, float PowerUsed, float CpuUsed, float PowerCapacity, float CpuCapacity, float Speed);
