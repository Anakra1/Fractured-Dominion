## 4 December 2026 - Active Sentinel SC741 v53

The owner requested the newest supplied Sentinel. Runtime now uses `SentinelSC741v53/TCD_Sentinel_SC741_v53.glb`; Hybrid R01 is preserved. 80 m length, ten turrets, four LODs (364,484 / 174,935 / 65,598 / 20,041 triangles). [Source, adaptation and evidence](SENTINEL_SC741_V53.md). Supersedes older active-Sentinel statements below.

R04 station integration: `assets/stations/TCD/AsterAnchorage_R04/` preserves the 200× assembled source and new runtime GLB. Outer ring 2,120km; 10 railguns and 42 point-defence turrets. Explicitly authorised game replacement, with weapon artwork still provisional. See ASTER_ANCHORAGE_R04.md.

# Ship asset register

**Station revision R03, awaiting owner review:** [editable Aster Anchorage](../../assets/stations/TCD/AsterAnchorage_R03/TCD_AsterAnchorage_R03.blend) and [GLB](../../assets/stations/TCD/AsterAnchorage_R03/TCD_AsterAnchorage_R03.glb). Threefold construction scale; upper central control tower, lower habitation/market/storage districts and twelve enlarged internal bays. LODs: 707,236 / 339,472 / 127,297 triangles. Actual docking, geometry clearance and Godot evidence are recorded in `ASTER_ANCHORAGE_R03.md` and the asset's `evidence/` folder. This is a separate station review, not a change to the approved Sentinel design.

**Approved first gameplay Sentinel, 29 November 2026:** the owner accepted `TCD_Sentinel_Hybrid_R01` and requested integration. The runtime `TCD_Sentinel` catalogue entry now points to `res://assets/ships/TCD/SentinelHybrid/TCD_Sentinel_Hybrid_R01.glb`. Original editable source remains in `assets/production/TCD_Sentinel_Hybrid_R01/`. This supersedes pending-approval statements for Hybrid R01 below; the older fleet register remains historical. See its credits and `Sentinel-Test.cmd`.

**Separate 29 November hybrid candidate:** `assets/production/TCD_Sentinel_Hybrid_R01/` — 80 m; four LODs at 191,322 / 114,752 / 66,957 / 34,283 triangles. Packed BLEND, textured GLB, 25 material maps, ten Blender renders and actual Godot captures. Original hull/armour plus credited designersoup mechanical meshes and CC0 ambientCG detail. Not a replacement for the gameplay ship; not artistically approved or production-optimised. See `HYBRID_STUDIO_PREVIEW.md` and the candidate's `CREDITS.md`. The following register describes the older development fleet.

Generated from on-disk asset metadata, not a planned production list. The Sentinel has a silhouette revision following user rejection of the original slab hull. The other 35 remain first-pass procedural drafts requiring substantial art work. No ship is final approved artwork. All geometry is original project work; surface grain includes CC0 ambientCG Metal037. See [provenance](../../assets/licences/ASSET_PROVENANCE.md).

| Asset | Role | Length m | LOD0 / LOD1 / LOD2 triangles | Review status | Sources |
| --- | --- | ---: | --- | --- | --- |
| TCD_Sentinel | Frigate | 80 | 42,932 / 20,580 / 6,829 | Silhouette revision | [BLEND](../../assets/ships/TCD/Sentinel/TCD_Sentinel.blend) · [GLB](../../assets/ships/TCD/Sentinel/TCD_Sentinel.glb) · [metadata](../../assets/ships/TCD/Sentinel/metadata.json) |
| TCD_Excavator | Mining | 150 | 32,336 / 15,504 / 5,124 | First-pass draft | [BLEND](../../assets/ships/TCD/Excavator/TCD_Excavator.blend) · [GLB](../../assets/ships/TCD/Excavator/TCD_Excavator.glb) · [metadata](../../assets/ships/TCD/Excavator/metadata.json) |
| AF_Spectre | Frigate | 80 | 27,548 / 13,212 / 4,370 | First-pass draft | [BLEND](../../assets/ships/AF/Spectre/AF_Spectre.blend) · [GLB](../../assets/ships/AF/Spectre/AF_Spectre.glb) · [metadata](../../assets/ships/AF/Spectre/metadata.json) |
| AF_Horizon | Exploration | 125 | 28,724 / 13,774 / 4,556 | First-pass draft | [BLEND](../../assets/ships/AF/Horizon/AF_Horizon.blend) · [GLB](../../assets/ships/AF/Horizon/AF_Horizon.glb) · [metadata](../../assets/ships/AF/Horizon/metadata.json) |
| VI_Reaper | Frigate | 80 | 28,176 / 13,508 / 4,467 | First-pass draft | [BLEND](../../assets/ships/VI/Reaper/VI_Reaper.blend) · [GLB](../../assets/ships/VI/Reaper/VI_Reaper.glb) · [metadata](../../assets/ships/VI/Reaper/metadata.json) |
| VI_Obliterator | Battleship | 1000 | 75,604 / 36,266 / 12,030 | First-pass draft | [BLEND](../../assets/ships/VI/Obliterator/VI_Obliterator.blend) · [GLB](../../assets/ships/VI/Obliterator/VI_Obliterator.glb) · [metadata](../../assets/ships/VI/Obliterator/metadata.json) |
| OSC_Harvester | Mining | 180.0 | 29,372 / 14,076 / 4,638 | First-pass draft | [BLEND](../../assets/ships/OSC/Harvester/OSC_Harvester.blend) · [GLB](../../assets/ships/OSC/Harvester/OSC_Harvester.glb) · [metadata](../../assets/ships/OSC/Harvester/metadata.json) |
| OSC_Wayfarer | Industrial | 312.0 | 29,180 / 13,980 / 4,609 | First-pass draft | [BLEND](../../assets/ships/OSC/Wayfarer/OSC_Wayfarer.blend) · [GLB](../../assets/ships/OSC/Wayfarer/OSC_Wayfarer.glb) · [metadata](../../assets/ships/OSC/Wayfarer/metadata.json) |
| TCD_Enforcer | Destroyer | 160 | 30,340 / 14,546 / 4,808 | First-pass draft | [BLEND](../../assets/ships/TCD/Enforcer/TCD_Enforcer.blend) · [GLB](../../assets/ships/TCD/Enforcer/TCD_Enforcer.glb) · [metadata](../../assets/ships/TCD/Enforcer/metadata.json) |
| TCD_Longbow | Cruiser | 350 | 41,516 / 19,908 / 6,590 | First-pass draft | [BLEND](../../assets/ships/TCD/Longbow/TCD_Longbow.blend) · [GLB](../../assets/ships/TCD/Longbow/TCD_Longbow.glb) · [metadata](../../assets/ships/TCD/Longbow/metadata.json) |
| TCD_Ironclad | Battlecruiser | 650 | 52,804 / 25,326 / 8,393 | First-pass draft | [BLEND](../../assets/ships/TCD/Ironclad/TCD_Ironclad.blend) · [GLB](../../assets/ships/TCD/Ironclad/TCD_Ironclad.glb) · [metadata](../../assets/ships/TCD/Ironclad/metadata.json) |
| TCD_Dreadguard | Battleship | 1000 | 76,392 / 36,640 / 12,149 | First-pass draft | [BLEND](../../assets/ships/TCD/Dreadguard/TCD_Dreadguard.blend) · [GLB](../../assets/ships/TCD/Dreadguard/TCD_Dreadguard.glb) · [metadata](../../assets/ships/TCD/Dreadguard/metadata.json) |
| TCD_Atlas | Industrial | 260 | 34,104 / 16,348 / 5,407 | First-pass draft | [BLEND](../../assets/ships/TCD/Atlas/TCD_Atlas.blend) · [GLB](../../assets/ships/TCD/Atlas/TCD_Atlas.glb) · [metadata](../../assets/ships/TCD/Atlas/metadata.json) |
| AF_Pulsar | Destroyer | 160 | 28,644 / 13,740 / 4,546 | First-pass draft | [BLEND](../../assets/ships/AF/Pulsar/AF_Pulsar.blend) · [GLB](../../assets/ships/AF/Pulsar/AF_Pulsar.glb) · [metadata](../../assets/ships/AF/Pulsar/metadata.json) |
| TCD_Lifeline | Logistics | 190 | 31,464 / 15,084 / 4,984 | First-pass draft | [BLEND](../../assets/ships/TCD/Lifeline/TCD_Lifeline.blend) · [GLB](../../assets/ships/TCD/Lifeline/TCD_Lifeline.glb) · [metadata](../../assets/ships/TCD/Lifeline/metadata.json) |
| AF_Aurora | Cruiser | 350 | 40,828 / 19,584 / 6,488 | First-pass draft | [BLEND](../../assets/ships/AF/Aurora/AF_Aurora.blend) · [GLB](../../assets/ships/AF/Aurora/AF_Aurora.glb) · [metadata](../../assets/ships/AF/Aurora/metadata.json) |
| TCD_Pathfinder | Exploration | 125 | 30,444 / 14,594 / 4,822 | First-pass draft | [BLEND](../../assets/ships/TCD/Pathfinder/TCD_Pathfinder.blend) · [GLB](../../assets/ships/TCD/Pathfinder/TCD_Pathfinder.glb) · [metadata](../../assets/ships/TCD/Pathfinder/metadata.json) |
| AF_Equinox | Battlecruiser | 650 | 51,340 / 24,634 / 8,170 | First-pass draft | [BLEND](../../assets/ships/AF/Equinox/AF_Equinox.blend) · [GLB](../../assets/ships/AF/Equinox/AF_Equinox.glb) · [metadata](../../assets/ships/AF/Equinox/metadata.json) |
| AF_Ascendant | Battleship | 1000 | 72,912 / 34,984 / 11,621 | First-pass draft | [BLEND](../../assets/ships/AF/Ascendant/AF_Ascendant.blend) · [GLB](../../assets/ships/AF/Ascendant/AF_Ascendant.glb) · [metadata](../../assets/ships/AF/Ascendant/metadata.json) |
| AF_Prospector | Mining | 150 | 31,272 / 14,998 / 4,960 | First-pass draft | [BLEND](../../assets/ships/AF/Prospector/AF_Prospector.blend) · [GLB](../../assets/ships/AF/Prospector/AF_Prospector.glb) · [metadata](../../assets/ships/AF/Prospector/metadata.json) |
| AF_Meridian | Industrial | 260 | 33,040 / 15,844 / 5,243 | First-pass draft | [BLEND](../../assets/ships/AF/Meridian/AF_Meridian.blend) · [GLB](../../assets/ships/AF/Meridian/AF_Meridian.glb) · [metadata](../../assets/ships/AF/Meridian/metadata.json) |
| VI_Ravager | Destroyer | 160 | 29,336 / 14,064 / 4,653 | First-pass draft | [BLEND](../../assets/ships/VI/Ravager/VI_Ravager.blend) · [GLB](../../assets/ships/VI/Ravager/VI_Ravager.glb) · [metadata](../../assets/ships/VI/Ravager/metadata.json) |
| AF_Aegis | Logistics | 190 | 29,832 / 14,306 / 4,732 | First-pass draft | [BLEND](../../assets/ships/AF/Aegis/AF_Aegis.blend) · [GLB](../../assets/ships/AF/Aegis/AF_Aegis.glb) · [metadata](../../assets/ships/AF/Aegis/metadata.json) |
| VI_Punisher | Cruiser | 350 | 42,432 / 20,346 / 6,725 | First-pass draft | [BLEND](../../assets/ships/VI/Punisher/VI_Punisher.blend) · [GLB](../../assets/ships/VI/Punisher/VI_Punisher.glb) · [metadata](../../assets/ships/VI/Punisher/metadata.json) |
| VI_Tyrant | Battlecruiser | 650 | 55,736 / 26,734 / 8,843 | First-pass draft | [BLEND](../../assets/ships/VI/Tyrant/VI_Tyrant.blend) · [GLB](../../assets/ships/VI/Tyrant/VI_Tyrant.glb) · [metadata](../../assets/ships/VI/Tyrant/metadata.json) |
| VI_Drudge | Mining | 150 | 31,900 / 15,294 / 5,057 | First-pass draft | [BLEND](../../assets/ships/VI/Drudge/VI_Drudge.blend) · [GLB](../../assets/ships/VI/Drudge/VI_Drudge.glb) · [metadata](../../assets/ships/VI/Drudge/metadata.json) |
| OSC_Nomad | Frigate | 80 | 23,688 / 11,350 / 3,736 | First-pass draft | [BLEND](../../assets/ships/OSC/Nomad/OSC_Nomad.blend) · [GLB](../../assets/ships/OSC/Nomad/OSC_Nomad.glb) · [metadata](../../assets/ships/OSC/Nomad/metadata.json) |
| VI_Colossus | Industrial | 260 | 33,668 / 16,138 / 5,340 | First-pass draft | [BLEND](../../assets/ships/VI/Colossus/VI_Colossus.blend) · [GLB](../../assets/ships/VI/Colossus/VI_Colossus.glb) · [metadata](../../assets/ships/VI/Colossus/metadata.json) |
| OSC_Outrider | Destroyer | 160 | 24,848 / 11,906 / 3,922 | First-pass draft | [BLEND](../../assets/ships/OSC/Outrider/OSC_Outrider.blend) · [GLB](../../assets/ships/OSC/Outrider/OSC_Outrider.glb) · [metadata](../../assets/ships/OSC/Outrider/metadata.json) |
| VI_Custodian | Logistics | 190 | 30,460 / 14,602 / 4,829 | First-pass draft | [BLEND](../../assets/ships/VI/Custodian/VI_Custodian.blend) · [GLB](../../assets/ships/VI/Custodian/VI_Custodian.glb) · [metadata](../../assets/ships/VI/Custodian/metadata.json) |
| OSC_Marauder | Cruiser | 350 | 36,312 / 17,410 / 5,750 | First-pass draft | [BLEND](../../assets/ships/OSC/Marauder/OSC_Marauder.blend) · [GLB](../../assets/ships/OSC/Marauder/OSC_Marauder.glb) · [metadata](../../assets/ships/OSC/Marauder/metadata.json) |
| VI_Stalker | Exploration | 125 | 29,416 / 14,100 / 4,663 | First-pass draft | [BLEND](../../assets/ships/VI/Stalker/VI_Stalker.blend) · [GLB](../../assets/ships/VI/Stalker/VI_Stalker.glb) · [metadata](../../assets/ships/VI/Stalker/metadata.json) |
| OSC_Pioneer | Battlecruiser | 650 | 47,480 / 22,770 / 7,536 | First-pass draft | [BLEND](../../assets/ships/OSC/Pioneer/OSC_Pioneer.blend) · [GLB](../../assets/ships/OSC/Pioneer/OSC_Pioneer.glb) · [metadata](../../assets/ships/OSC/Pioneer/metadata.json) |
| OSC_Behemoth | Battleship | 1000 | 69,916 / 33,540 / 11,127 | First-pass draft | [BLEND](../../assets/ships/OSC/Behemoth/OSC_Behemoth.blend) · [GLB](../../assets/ships/OSC/Behemoth/OSC_Behemoth.glb) · [metadata](../../assets/ships/OSC/Behemoth/metadata.json) |
| OSC_Mechanic | Logistics | 190 | 25,972 / 12,444 / 4,098 | First-pass draft | [BLEND](../../assets/ships/OSC/Mechanic/OSC_Mechanic.blend) · [GLB](../../assets/ships/OSC/Mechanic/OSC_Mechanic.glb) · [metadata](../../assets/ships/OSC/Mechanic/metadata.json) |
| OSC_Trailblazer | Exploration | 125 | 24,928 / 11,942 / 3,932 | First-pass draft | [BLEND](../../assets/ships/OSC/Trailblazer/OSC_Trailblazer.blend) · [GLB](../../assets/ships/OSC/Trailblazer/OSC_Trailblazer.glb) · [metadata](../../assets/ships/OSC/Trailblazer/metadata.json) |

Every ship includes six review images under `assets/previews/<id>/`: perspective, front, rear, side, top and transparent silhouette. Render coverage is not a claim of final artistic approval.

## Reusable component library

Collection BLEND files are opened through Blender File → Append → Collection; complete ship BLEND files open directly. Components are centred metre-scale prototype assemblies with a versioned mount interface. Arbitrary cross-hull interchange still needs mount adapters and engineering rules.

| Component | Source ship | Files |
| --- | --- | --- |
| AF_Armour | AF_Spectre | [BLEND](../../assets/components/AF/AF_Armour.blend) · [GLB](../../assets/components/AF/AF_Armour.glb) |
| AF_Bridge | AF_Spectre | [BLEND](../../assets/components/AF/AF_Bridge.blend) · [GLB](../../assets/components/AF/AF_Bridge.glb) |
| AF_Engine | AF_Spectre | [BLEND](../../assets/components/AF/AF_Engine.blend) · [GLB](../../assets/components/AF/AF_Engine.glb) |
| AF_Hull | AF_Spectre | [BLEND](../../assets/components/AF/AF_Hull.blend) · [GLB](../../assets/components/AF/AF_Hull.glb) |
| AF_TurretYaw | AF_Spectre | [BLEND](../../assets/components/AF/AF_TurretYaw.blend) · [GLB](../../assets/components/AF/AF_TurretYaw.glb) |
| VI_Armour | VI_Reaper | [BLEND](../../assets/components/VI/VI_Armour.blend) · [GLB](../../assets/components/VI/VI_Armour.glb) |
| VI_Bridge | VI_Reaper | [BLEND](../../assets/components/VI/VI_Bridge.blend) · [GLB](../../assets/components/VI/VI_Bridge.glb) |
| VI_Engine | VI_Reaper | [BLEND](../../assets/components/VI/VI_Engine.blend) · [GLB](../../assets/components/VI/VI_Engine.glb) |
| VI_Hull | VI_Reaper | [BLEND](../../assets/components/VI/VI_Hull.blend) · [GLB](../../assets/components/VI/VI_Hull.glb) |
| VI_TurretYaw | VI_Reaper | [BLEND](../../assets/components/VI/VI_TurretYaw.blend) · [GLB](../../assets/components/VI/VI_TurretYaw.glb) |
| OSC_Armour | OSC_Harvester | [BLEND](../../assets/components/OSC/OSC_Armour.blend) · [GLB](../../assets/components/OSC/OSC_Armour.glb) |
| OSC_Bridge | OSC_Harvester | [BLEND](../../assets/components/OSC/OSC_Bridge.blend) · [GLB](../../assets/components/OSC/OSC_Bridge.glb) |
| OSC_Engine | OSC_Harvester | [BLEND](../../assets/components/OSC/OSC_Engine.blend) · [GLB](../../assets/components/OSC/OSC_Engine.glb) |
| OSC_Hull | OSC_Harvester | [BLEND](../../assets/components/OSC/OSC_Hull.blend) · [GLB](../../assets/components/OSC/OSC_Hull.glb) |
| OSC_MiningArmPivot | OSC_Harvester | [BLEND](../../assets/components/OSC/OSC_MiningArmPivot.blend) · [GLB](../../assets/components/OSC/OSC_MiningArmPivot.glb) |
| OSC_TurretYaw | OSC_Harvester | [BLEND](../../assets/components/OSC/OSC_TurretYaw.blend) · [GLB](../../assets/components/OSC/OSC_TurretYaw.glb) |
| TCD_Armour | TCD_Sentinel | [BLEND](../../assets/components/TCD/TCD_Armour.blend) · [GLB](../../assets/components/TCD/TCD_Armour.glb) |
| TCD_Bridge | TCD_Sentinel | [BLEND](../../assets/components/TCD/TCD_Bridge.blend) · [GLB](../../assets/components/TCD/TCD_Bridge.glb) |
| TCD_Engine | TCD_Sentinel | [BLEND](../../assets/components/TCD/TCD_Engine.blend) · [GLB](../../assets/components/TCD/TCD_Engine.glb) |
| TCD_Hull | TCD_Sentinel | [BLEND](../../assets/components/TCD/TCD_Hull.blend) · [GLB](../../assets/components/TCD/TCD_Hull.glb) |
| TCD_TurretYaw | TCD_Sentinel | [BLEND](../../assets/components/TCD/TCD_TurretYaw.blend) · [GLB](../../assets/components/TCD/TCD_TurretYaw.glb) |
