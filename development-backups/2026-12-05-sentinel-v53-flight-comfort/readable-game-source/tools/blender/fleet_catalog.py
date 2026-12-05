"""Original visual specifications. No damage, fitting or economic statistics live here."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[2]
PALETTES = {
    "TCD": ["292E32", "4B5140", "17191B", "858986", "B29B49"],
    "AF": ["B3B9BD", "454E57", "D4D8D9", "245778", "6DBBD4"],
    "VI": ["17191C", "36393D", "681F26", "696969", "A46C39"],
    "OSC": ["554B40", "777873", "B36B32", "303B38", "C0A052"],
}
NAMES = {
    "TCD": ["Sentinel", "Enforcer", "Longbow", "Ironclad", "Dreadguard", "Excavator", "Atlas", "Lifeline", "Pathfinder"],
    "AF": ["Spectre", "Pulsar", "Aurora", "Equinox", "Ascendant", "Prospector", "Meridian", "Aegis", "Horizon"],
    "VI": ["Reaper", "Ravager", "Punisher", "Tyrant", "Obliterator", "Drudge", "Colossus", "Custodian", "Stalker"],
    "OSC": ["Nomad", "Outrider", "Marauder", "Pioneer", "Behemoth", "Harvester", "Wayfarer", "Mechanic", "Trailblazer"],
}
PRIORITY = ["TCD_Sentinel", "TCD_Excavator", "AF_Spectre", "AF_Horizon", "VI_Reaper", "VI_Obliterator", "OSC_Harvester", "OSC_Wayfarer"]
ROLES = ["Frigate", "Destroyer", "Cruiser", "Battlecruiser", "Battleship", "Mining", "Industrial", "Logistics", "Exploration"]
LENGTHS = [80, 160, 350, 650, 1000, 150, 260, 190, 125]

def fleet():
    result = []
    for faction_index, (faction, names) in enumerate(NAMES.items()):
        for i, name in enumerate(names):
            role = ROLES[i]
            result.append(dict(id=f"{faction}_{name}", name=name, faction=faction, role=role,
                length_m=LENGTHS[i] * (1.2 if faction == "OSC" and i in (5, 6) else 1),
                seed=1701 + faction_index * 100 + i * 19, variant=i,
                priority=f"{faction}_{name}" in PRIORITY,
                registration=f"{faction}-{(faction_index+1)*1000+i*71+47:04}",
                status="art_revision" if f"{faction}_{name}"=="TCD_Sentinel" else "procedural_draft"))
    return sorted(result, key=lambda x: (PRIORITY.index(x["id"]) if x["priority"] else 100 + x["seed"]))

if __name__ == "__main__":
    path = ROOT / "assets/ships/fleet_specifications.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(dict(schema_version=1, coordinate_system="metres; Blender +Y forward/+Z up; Godot -Z forward/+Y up", factions=PALETTES, ships=fleet()), indent=2))
