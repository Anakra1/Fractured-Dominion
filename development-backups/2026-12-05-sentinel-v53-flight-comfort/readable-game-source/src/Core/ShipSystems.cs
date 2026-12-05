using System.Numerics;

namespace FracturedDominion.Core;

public sealed record DamageFeedback(Vector3? Source, float Shield, float Armour, float Hull)
{
    public float Total => Shield + Armour + Hull;
}

public sealed partial class Simulation
{
    public long DamagePulse { get; private set; }
    public DamageFeedback LastDamage { get; private set; } = new(null, 0, 0, 0);
    public Vector3 LastWeaponImpact { get; private set; }
    public float LastWeaponDamage { get; private set; }
    private readonly HashSet<string> activeModules = new();
    private readonly Dictionary<string, double> moduleClocks = new();
    public ShipState Ship => State.Ship!;
    public EquipmentCatalog Equipment => Content.Equipment;
    public bool IsModuleActive(string slot) => activeModules.Contains(slot);
    public ModuleDefinition? Installed(string slot) => Ship.Fitted.TryGetValue(slot, out var instance) && instance != null ? SkilledModule(Equipment.Module(instance.DefinitionId)) : null;
    public float TrainingTargetHealth { get; private set; } = 350;
    public const float TrainingTargetMaxHealth = 350;
    public long WeaponPulse { get; private set; }
    public string LastWeaponSlot { get; private set; } = "";
    public ShipStats Stats => CalculateStats(Ship.Fitted);
    public float FlightSpeed => Stats.Speed * activeModules.Select(Installed).Where(x => x?.Kind == ModuleKind.Propulsion).Select(x => x!.ActiveSpeedMultiplier).DefaultIfEmpty(1).Max();
    public long RepairCost => (long)Math.Ceiling((Stats.MaxShield - Ship.Shield + Stats.MaxArmour - Ship.Armour + Stats.MaxHull - Ship.Hull) / 4);
    public string FittingSignature => string.Join(";", Ship.Fitted.OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value?.Id));

    private ShipStats CalculateStats(IReadOnlyDictionary<string, ModuleInstance?> fitted)
    {
        var modules = fitted.Values.Where(x => x != null).Select(x => Equipment.Module(x!.DefinitionId)).ToArray();
        var hull = Equipment.Hull;
        var speed = modules.Where(x => x.Kind == ModuleKind.Propulsion).Select(x => x.SpeedMultiplier).DefaultIfEmpty(.35f).Single();
        foreach (var module in modules.Where(x => x.Kind != ModuleKind.Propulsion)) speed *= module.SpeedMultiplier;
        return new((hull.Shield + modules.Sum(x => x.ShieldBonus))*SkillFactor("shield_capacity"), hull.Armour + modules.Sum(x => x.ArmourBonus)*SkillFactor("armour_plate_effectiveness"), hull.Hull*SkillFactor("hull_durability")*SkillFactor("structural_strength"), (hull.Capacitor + modules.Sum(x => x.CapacitorBonus))*SkillFactor("energy_capacity"), (hull.CapacitorRecharge + modules.Sum(x => x.CapacitorRechargeBonus))*SkillFactor("energy_regeneration"), hull.ShieldRecharge*SkillFactor("shield_recharge_efficiency"), modules.Sum(x => x.Power)*SkillFactor("equipment_power_requirements")*SkillFactor("module_fitting_requirements"), modules.Sum(x => x.Cpu)*SkillFactor("equipment_processing_requirements")*SkillFactor("module_fitting_requirements"), hull.Power*SkillFactor("reactor_output"), hull.Cpu*SkillFactor("processing_capacity"), Content.Speed * speed*SkillFactor("maximum_sublight_speed"));
    }
    private void InitialiseShip()
    {
        if (State.Ship == null)
        {
            var ship = new ShipState();
            foreach (var slot in Equipment.Slots) ship.Fitted[slot.Id] = Equipment.StarterFit.TryGetValue(slot.Id, out var type) ? new ModuleInstance(Guid.NewGuid(), type) : null;
            ship.Hangar = Equipment.StarterHangar.Select(x => new ModuleInstance(Guid.NewGuid(), x)).ToList();
            State.Ship = ship;
            var stats = Stats; ship.Shield = stats.MaxShield; ship.Armour = stats.MaxArmour; ship.Hull = stats.MaxHull; ship.Capacitor = stats.MaxCapacitor;
            State.Revision++;
        }
        if (Ship.SchemaVersion != 1 || Ship.Fitted == null || Ship.Hangar == null || Ship.Fitted.Count != Equipment.Slots.Length || Equipment.Slots.Any(x => !Ship.Fitted.ContainsKey(x.Id))) throw new InvalidDataException("Invalid saved fitting.");
        var all = Ship.Hangar.Concat(Ship.Fitted.Values.OfType<ModuleInstance>()).ToArray();
        if (all.Any(x => x.Id == Guid.Empty) || all.Select(x => x.Id).Distinct().Count() != all.Length) throw new InvalidDataException("Duplicate module identity in save.");
        foreach (var item in all) Equipment.Module(item.DefinitionId);
        foreach (var pair in Ship.Fitted)
            if (pair.Value != null && !Equipment.Slot(pair.Key).Allowed.Contains(Equipment.Module(pair.Value.DefinitionId).Kind)) throw new InvalidDataException("Incompatible saved module.");
        var maximum = Stats;
        if (maximum.PowerUsed > maximum.PowerCapacity || maximum.CpuUsed > maximum.CpuCapacity) throw new InvalidDataException("Saved fit exceeds hull budgets.");
        if (!Valid(Ship.Shield, maximum.MaxShield) || !Valid(Ship.Armour, maximum.MaxArmour) || !Valid(Ship.Hull, maximum.MaxHull) || !Valid(Ship.Capacitor, maximum.MaxCapacitor)) throw new InvalidDataException("Invalid saved ship condition.");
        static bool Valid(float value, float maximum) => float.IsFinite(value) && value >= 0 && value <= maximum;
    }
    public bool FitModule(string slotId, Guid instanceId)
    {
        if (!State.Docked) return ShipReject("Dock at a station to change fittings.");
        var slot = Equipment.Slots.FirstOrDefault(x => x.Id == slotId);
        var item = Ship.Hangar.FirstOrDefault(x => x.Id == instanceId);
        if (slot == null || item == null) return ShipReject("Choose an owned hangar module and a valid slot.");
        var module = Equipment.Module(item.DefinitionId);
        if(!MeetsSkillRequirements(module.RequiredSkills,out var skillReason))return ShipReject(skillReason);
        if (!slot.Allowed.Contains(module.Kind)) return ShipReject("That module is incompatible with this slot.");
        var proposed = new Dictionary<string, ModuleInstance?>(Ship.Fitted) { [slotId] = item };
        var stats = CalculateStats(proposed);
        if (stats.PowerUsed > stats.PowerCapacity || stats.CpuUsed > stats.CpuCapacity) return ShipReject($"Fit exceeds power or computing budget ({stats.PowerUsed}/{stats.PowerCapacity} MW, {stats.CpuUsed}/{stats.CpuCapacity} CPU).");
        var previous = Ship.Fitted[slotId]; Ship.Hangar.Remove(item);
        if (previous != null) Ship.Hangar.Add(previous);
        Ship.Fitted[slotId] = item; ClampCondition(); State.Revision++; Status = $"Installed {module.Name}. Previous module returned to the hangar."; return true;
    }
    public bool RemoveModule(string slotId)
    {
        if (!State.Docked) return ShipReject("Dock at a station to remove modules.");
        if (!Ship.Fitted.TryGetValue(slotId, out var item) || item == null) return ShipReject("This slot is empty.");
        Ship.Hangar.Add(item); Ship.Fitted[slotId] = null; ClampCondition(); State.Revision++; Status = "Module removed and returned to the hangar."; return true;
    }
    private void ClampCondition()
    {
        var stats = Stats; Ship.Shield = Math.Min(Ship.Shield, stats.MaxShield); Ship.Armour = Math.Min(Ship.Armour, stats.MaxArmour); Ship.Capacitor = Math.Min(Ship.Capacitor, stats.MaxCapacitor);
    }
    private bool ShipReject(string message) { Status = message; return false; }
    private bool RepairShip()
    {
        if (!State.Docked) return ShipReject("Station repairs require docking.");
        var cost = RepairCost;
        if (State.Credits < cost) return ShipReject("Insufficient credits for station repairs.");
        var stats = Stats; State.Credits -= cost; Ship.Shield = stats.MaxShield; Ship.Armour = stats.MaxArmour; Ship.Hull = stats.MaxHull; Ship.Capacitor = stats.MaxCapacitor;
        State.Revision++; Status = $"Station repairs and capacitor recharge complete: {cost} CR."; return true;
    }
    public void ApplyDamage(float amount, bool nonLethal = false, Vector3? source = null)
    {
        if (!float.IsFinite(amount) || amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (source.HasValue && !Finite(source.Value)) throw new ArgumentOutOfRangeException(nameof(source));
        var beforeHull = Ship.Hull;
        var remaining = amount;
        var shieldDamage = Math.Min(Ship.Shield, remaining); Ship.Shield -= shieldDamage; remaining -= shieldDamage;
        var armourDamage = Math.Min(Ship.Armour, remaining); Ship.Armour -= armourDamage; remaining -= armourDamage;
        Ship.Hull = Math.Max(nonLethal ? Math.Min(Ship.Hull, 1) : 0, Ship.Hull - remaining);
        var report = new DamageFeedback(source, shieldDamage, armourDamage, beforeHull - Ship.Hull);
        if (report.Total > 0) { LastDamage = report; DamagePulse++; }
        if (Ship.Hull <= 0) { ClearTargetLock();StopModules(); DrivePhase = JumpPhase.Idle; Mode = "Disabled"; }
        State.Revision++;
    }
    private bool ToggleModule(string slotId, string? targetId)
    {
        if (activeModules.Contains(slotId)) { Deactivate(slotId); Status = "Module deactivated."; return true; }
        var module = Installed(slotId);
        if (module == null) return ShipReject("No module fitted in that slot.");
        if(!MeetsSkillRequirements(module.RequiredSkills,out var skillReason))return ShipReject(skillReason);
        if (!module.Activatable) return ShipReject("This passive module is already providing its fitting bonus.");
        if (State.Docked || Ship.Hull <= 0 || IsJumping) return ShipReject("Modules require an operational, undocked ship outside jump transit.");
        if (module.Kind == ModuleKind.Mining)
        {
            var node=MiningNode(targetId,Math.Min(Content.MiningRange,module.Range));
            if(node==null||Vector3.Distance(State.Position,node.Position)-node.Radius>Math.Min(Content.MiningRange,module.Range))return ShipReject("Select an asteroid and approach within mining range.");
            if(CargoUsed>=CargoCapacity||Remaining(node)<=0)return ShipReject("Cargo full or asteroid exhausted.");
            miningTarget=node.Id;
        }
        if(module.Kind==ModuleKind.Weapon)
        {
            if(LockedTargetId==null||LockedTargetId!=targetId)return ShipReject("Lock the target before activating weapons.");
            if(!CombatTarget(targetId)||Vector3.Distance(State.Position,Find(targetId!).Position)>module.Range)return ShipReject("Locked combat target must be available and within weapon range.");
        }
        if (Ship.Capacitor < module.EnergyCost) return ShipReject("Insufficient capacitor. Wait for recharge.");
        if (module.Kind == ModuleKind.Propulsion) { Ship.Capacitor -= module.EnergyCost; State.Revision++; }
        if (module.Kind == ModuleKind.Mining) { target = null; Mode = "Mining"; }
        activeModules.Add(slotId); moduleClocks[slotId] = 0;
        Status = $"{module.Name} online."; return true;
    }
    private bool BeginMining(string targetId="belt")
    {
        var miners = Equipment.Slots.Where(x => Installed(x.Id)?.Kind == ModuleKind.Mining).Select(x => x.Id).ToArray();
        if (miners.Length == 0) return ShipReject("No mining laser fitted. Dock and fit a miner in a hardpoint slot.");
        if (activeModules.Any(x => Installed(x)?.Kind == ModuleKind.Mining))
        { foreach (var slot in miners) Deactivate(slot); Status = "Mining lasers stopped."; return true; }
        var accepted = false;
        foreach (var slot in miners) accepted |= ToggleModule(slot, targetId);
        return accepted;
    }
    private void Deactivate(string slot)
    {
        activeModules.Remove(slot); moduleClocks.Remove(slot);
        if (Mode == "Mining" && !activeModules.Any(x => Installed(x)?.Kind == ModuleKind.Mining)) Mode = "Stopped";
    }
    private void StopModules() { activeModules.Clear(); moduleClocks.Clear(); if (Mode == "Mining") Mode = "Stopped"; }
    private void TickShipSystems(double seconds)
    {
        if (Ship.Hull <= 0) return;
        var stats = Stats;
        var cap = Math.Min(stats.MaxCapacitor, Ship.Capacitor + stats.CapacitorRecharge * (float)seconds);
        var shield = Math.Min(stats.MaxShield, Ship.Shield + stats.ShieldRecharge * (float)seconds);
        if (cap != Ship.Capacitor || shield != Ship.Shield) { Ship.Capacitor = cap; Ship.Shield = shield; State.Revision++; }
        foreach (var slot in activeModules.OrderBy(x => x).ToArray())
        {
            var module = Installed(slot)!; moduleClocks[slot] += seconds;
            while (activeModules.Contains(slot) && moduleClocks[slot] + 1e-7 >= module.CycleSeconds)
            {
                moduleClocks[slot] -= module.CycleSeconds;
                if(module.Kind==ModuleKind.Weapon&&!CombatTarget(LockedTargetId)){Deactivate(slot);Status="Weapon stopped: no valid target lock.";break;}
                var miningNode=module.Kind==ModuleKind.Mining?MiningNode(miningTarget,module.Range):null;
                if(module.Kind==ModuleKind.Mining&&(miningNode==null||CargoUsed>=CargoCapacity||Remaining(miningNode)<=0)){Deactivate(slot);Status="Mining complete: cargo full or asteroid exhausted.";break;}
                if(module.Kind==ModuleKind.Mining&&Vector3.Distance(State.Position,miningNode!.Position)-miningNode.Radius>Math.Min(Content.MiningRange,module.Range)){Deactivate(slot);Status="Mining laser stopped: asteroid out of range.";break;}
                if (Ship.Capacitor + .0001f < module.EnergyCost) { Deactivate(slot); Status = $"{module.Name} stopped: capacitor depleted."; break; }
                if (module.Kind == ModuleKind.Weapon && Vector3.Distance(State.Position, Find(LockedTargetId!).Position) > module.Range)
                {
                    if(LockedTargetId==PirateController.Id){moduleClocks[slot]=0;Status="Weapon tracking pirate: waiting for range.";}
                    else {Deactivate(slot);Status="Weapon deactivated: target out of range.";}
                    break;
                }
                Ship.Capacitor = Math.Max(0, Ship.Capacitor - module.EnergyCost);
                if (module.Kind == ModuleKind.Mining)
                {
                    var node=miningNode!;var yieldKey=Ship.Fitted[slot]!.Id.ToString();
                    var yield=module.MiningYield*SkillFactor("ore_extraction")*SkillFactor("extraction_efficiency")+State.MiningYieldRemainders.GetValueOrDefault(yieldKey);
                    var whole=(int)Math.Floor(yield);State.MiningYieldRemainders[yieldKey]=yield-whole;
                    var amount=Math.Min(whole,Math.Min(CargoCapacity-CargoUsed,Remaining(node)));
                    AddCargo(node.OreId,amount);State.AsteroidRemaining[node.Id]=Remaining(node)-amount;if(node.OreId=="ferrite")State.BeltOre-=amount;
                    if(CargoUsed==CargoCapacity||Remaining(node)==0){Deactivate(slot);Status="Mining complete. Return to the station to sell cargo.";}
                }
                else if (module.Kind == ModuleKind.Weapon)
                {
                    LastWeaponImpact=Find(LockedTargetId!).Position;LastWeaponDamage=module.Damage;
                    if(LockedTargetId=="drone")
                    {
                        LastWeaponDamage=Math.Min(TrainingTargetHealth,module.Damage);TrainingTargetHealth=Math.Max(0,TrainingTargetHealth-module.Damage);trainingEngaged=!trainingCeasefire;
                        if(TrainingTargetHealth<=0){Deactivate(slot);Status="Training target disabled. Reset it for another test.";}
                    }
                    else if(LockedTargetId==PirateController.Id&&localPirate!=null)
                    {
                        LastWeaponDamage=localPirate.TakeDamage(module.Damage,State.Position,State.Id.ToString());
                        if(!localPirate.Alive){Deactivate(slot);Status="Pirate destroyed. Hostile signal neutralised.";}
                    }
                    else
                    {
                        LastWeaponDamage=sharedDamage!(LockedTargetId!,module.Damage,State.Position);
                        if(LockedTargetId==PirateController.Id&&sharedTarget?.Invoke(PirateController.Id)==null){Deactivate(slot);Status="Pirate destroyed. Hostile signal neutralised.";}
                    }
                    LastWeaponSlot=slot;WeaponPulse++;
                }
                else if (module.ShieldRepair > 0) Ship.Shield = Math.Min(stats.MaxShield, Ship.Shield + module.ShieldRepair);
                State.Revision++;
            }
        }
    }
}
