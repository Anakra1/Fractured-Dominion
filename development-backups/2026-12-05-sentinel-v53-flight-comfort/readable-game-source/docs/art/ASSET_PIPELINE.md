# Ship asset production pipeline

## Installed and exercised tools

All project work, generated maps, imports, temporary build data and reports belong in this G: project.

| Tool | Verified installation | Use in this milestone |
| --- | --- | --- |
| Blender 5.2.3 LTS | `G:\Blender\blender.exe` | Original modular geometry, UVs, PBR, three LODs, packed editable sources, GLB exports and review renders |
| GIMP 3.2.8 | `C:\Users\Chris\AppData\Local\Microsoft\WindowsApps\gimp-3.exe` | Four real layered XCF material libraries and PNG round trips, seven layers each |
| Material Maker 1.8 | `D:\Googlebackup\material_maker_1_8_windows\material_maker_1_8_windows\material_maker.exe` | Verified GUI and editable original weathered-steel graph; automated texture export remains unverified |
| Godot 4.5.2 .NET | project `tools/engine/` | Actual import, scene construction, inspection controls, flight integration and rendered performance checks |

Material Maker's tested command-line export switches launched its GUI without producing maps. `FD_WeatheredSteel.ptex` is an editable graph, not a claimed finished texture export. Shipped surface maps are generated in Blender from original procedural weathering and the verified CC0 ambientCG Metal037 source. Do not claim Material Maker generated those shipped maps. `material_maker_export.gd` is an experimental helper, not part of the release build.

## Build and inspect

Double-click `Inspect-Ships.cmd` for the Godot inspection hangar. Select a faction/ship, right-drag to orbit and use the wheel to zoom. Controls include four light setups, paint colours, engines, independent turret motion, three LODs, wireframe, collision proxies and 80 m / 1.8 m scale references. The main game menu also opens the hangar.

`tools/Build-ShipAssets.ps1` defaults to the revised Sentinel and runs generation, component preparation, surface refresh, structural validation and publishing. `-Ships priority` and `-Ships all` also regenerate the retained first-pass recipes; those rejected baseline shapes are development drafts, not recommended art production. Generation overwrites sources, so copy artistic hand edits into a separate revision before regenerating. This is an explicit authoring operation, never part of normal game launch.

Manual equivalents, from the project root:

```powershell
& G:\Blender\blender.exe -b --threads 6 --python-exit-code 1 --python tools/blender/ship_generator.py -- --ships all
& G:\Blender\blender.exe -b --threads 4 --python-exit-code 1 --python tools/blender/finish_priority_assets.py
& G:\Blender\5.2\python\bin\python.exe tools/blender/validate_assets.py
& G:\Blender\5.2\python\bin\python.exe tools/blender/export_ships.py
./tools/Inspect-Ships.ps1 -Smoke
./tools/Inspect-Ships.ps1 -Benchmark
```

After editing faction maps, run `refresh_surfaces.py` in Blender to reload and repack images, re-export ships/components and rebuild six-view review sets. Use `Create-ShipReviewSheets.ps1` to compose priority/faction sheets. Run the GIMP Python batch helper to update XCF libraries after texture changes.

## Asset contract

- One Blender unit equals one metre. Sources face Blender +Y, with +Z up; glTF/Godot faces -Z with +Y up. Source root recentres the visual bounding box and applies the declared length. Godot measures the imported LOD0 AABB against that length.
- Each ship includes `LOD0`, `LOD1`, `LOD2`, component groups and independent yaw/pitch pivots. Decimation ratios are approximately 0.48 and 0.16; metadata records actual triangles. Godot explicitly switches complete LOD branches; these are not MSFT_lod extensions.
- Geometry has tiled planar UVs, normals and tangent bases. Tiling allows reusable material sets; this is not a unique non-overlapping bake/lightmap unwrap. A later hero-art pass can add dedicated decal and bake UV sets.
- PBR sets are 1024 px per faction, with hull/paint/dark/steel/marking base colours, metallic, roughness, OpenGL tangent normal, emissive, paint mask and packed ORM (R=1, G=roughness, B=metallic). Base/emission are sRGB; data maps are linear. Packed textures travel inside GLBs and BLENDs.
- Customisable material roles are separate from the five reference palette colours. Dark recesses stay dark; crimson/orange/blue recognition colours are restricted to marking roles. Godot livery preview recolours PAINT through a wear mask while keeping hull/steel intact.
- `HARDPOINT_nn`, `MUZZLE_nn`, `ENGINE_nn`, `THRUSTER_*`, hull/bridge interfaces and `CORPORATION_LOGO` are named attachment nodes with interface metadata. Socket positions in ship metadata are construction coordinates beneath `AssetScale`; use the node transform, or apply `construction_to_metres` plus root offset. Do not treat raw metadata positions as global metres.
- `COLLISIONS` contains convex box proxies for major hull, armour, engines and role assemblies. Godot constructs convex shapes with layer/mask zero in the inspection actor. These are inspected asset proxies, not an implementation of gameplay collision/damage routing.
- Turret yaw and pitch nodes are independently movable in all LODs. No firing animations or combat balance are embedded. Mining arm pivots are available for future animation.
- Gameplay damage, fitting budgets, economy and manufacturing recipes stay in Core/content data. Visual specifications contain length, role, seed, registration and asset references only.

## Modular blueprint preparation

The complete ships retain named hull, bridge, armour, engine, weapons, cargo, sensor, mining and repair groups. A first standalone library is in `assets/components/registry.json`: metre-scale GLBs and editable Blender collection libraries, centred on `ASSEMBLY_MOUNT`. In Blender use File → Append → Collection for these component BLEND libraries. They are not complete ship scenes.

Component interfaces are version 1. They support reusable authoring, not automatic compatibility of arbitrary components. Blueprint engineering must still define mount adapters, mass, connections, clearance, power/CPU/heat and manufacturing validation. Reusing a component must not copy the parent ship's gameplay statistics.

## Quality gates and limits

`validate_assets.py` verifies binary GLB integrity, texture embedding, UV/normal/tangent attributes, materials, required interfaces, sources, decreasing LOD counts, finite bounds and metadata. Budget deviations are warnings requiring review. Proposed LOD0 ranges: frigates 15–30k, destroyers 25–45k, cruisers 40–65k, battlecruisers 50–90k, battleships 75–150k, industrial/support 20–60k.

`--asset-smoke` loads every published model into actual Godot nodes, measures scale and exercises material, rig, LOD and proxy controls. `--asset-benchmark` uses the real display renderer, no VSync, 40 warmup frames and 120 sampled frames per priority ship, with engines and turrets enabled. It records mean/p95 frame time, draw calls, rendered primitives, texture memory and adapter. This is a single-ship hangar measurement, not a multiplayer fleet-capacity claim.

`--hangar-controls-preview` renders paint, wireframe and collision/scale screenshots in the actual renderer. `tools/Test.ps1` runs the existing simulation/network unit tests and gameplay smoke. Reports live in ignored `builds/asset_pipeline/`; the authored progress report preserves release findings.

Every ship has front, rear, side, top, perspective and silhouette studies. The Sentinel has corrected top framing and a true unlit silhouette; some first-pass fleet silhouette studies still show shading and need replacement. The original slab hulls were rejected visually. The revised Sentinel and the other 35 first-pass drafts require art review for silhouette, mechanical plausibility, UV density, weathering, close-up detail and faction identity. Do not describe technical validation as artistic approval or this milestone as finished AAA artwork.
