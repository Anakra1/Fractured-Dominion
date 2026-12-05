# Aster Anchorage R03 — station review, 29 November 2026

The owner requested a much larger station, internal docking, an upper central control tower and lower central living, market and storage districts, following the supplied TCD station image. This revision implements those visual sections and internal docking routes. It is ready for owner review; it is not automatically artistically approved.

## View and fly

- **Inspect-Station.cmd** opens the real station in Godot. Right-drag orbits; the wheel zooms. R shows the whole station, D approaches an internal bay, H shows the lower central districts, and U shows the control tower. B toggles work lights; L changes neutral/sun lighting. V cycles detail levels. The frigate and battleship inside the bay are scale references, not additional players.
- **Station-Test.cmd** starts a separate pilot near an entrance. REQUEST INTERNAL DOCK flies the actual approach, entrance and berth route, then opens the existing station services. INSPECT WHOLE STATION switches to the inspection scene. Normal launch/continue uses the same station and docking rules.

Both tools use the existing Godot engine and keep test pilots in separate project-local databases. The tactical flight camera's general slanted angle remains deferred as the owner requested.

## Scale and structure

The source construction conversion is now 240 metres per authoring unit, three times the prior 80. The nominal complex diameter is 85.92 km; the asymmetric exported bounds are approximately **79.04 × 78.51 × 49.68 km**. Godot keeps the established 0.15 presentation conversion for ships and station alike. The approved Sentinel remains 80 m and the battleship reference remains 1,000 m; the ships were not shrunk to fake the comparison.

There are twelve internal bay routes. Each declared opening is 5.76 km wide and 2.88 km high, with approximately 7.44 km of internal depth. They have floors, roofs, side walls, structural portals, guide lights, service cabinets, threshold markings and internal berth points. The open ring still carries three exterior manufacturing/repair yards; those are work areas and do not replace internal player docking.

The enlarged central tower includes command observation levels and communications equipment. Lower pressure decks have residential districts, a market galleria, logistics warehouses and service gantries around the engineering spine. These are visible architectural districts; walkable social interiors and station manufacturing jobs are not implemented by this art revision.

## Rendering and authoring

The original station BLEND/GLB remain untouched in `assets/stations/TCD/AsterAnchorage/`. The new editable source, GLB, metadata, portable PBR maps, Blender review renders and Godot evidence are in `assets/stations/TCD/AsterAnchorage_R03/`. Runtime files and credits are published to `src/Client/assets/stations/TCD/AsterAnchorage_R03/`.

R03 retains 8,792 editable static parts. Export batches those parts once while preserving material assignments, UVs and split normals; turrets and attachment/light/docking nodes retain their hierarchy. Three LODs contain **707,236 / 339,472 / 127,297 triangles**. The model is a large, single station review asset and still has optimisation opportunities.

The station uses the project's weathered TCD material tiles with adjusted albedo values and recorded CC0 ambientCG surface detail. There are 60 work-light sockets and 28 flashing navigation markers. At most eight nearby work lights are enabled at a time. Existing ambient ship traffic is repositioned for the enlarged layout while retaining real relative ship scale; it is presentation traffic, not evidence of hundreds of networked players. Four-sample antialiasing reduces jagged station edges in Forward+.

Collision-authoring boxes are hidden by their complete name family, including Blender-generated numeric suffixes. This was verified visually after exact-name hiding left proxy walls in early test renders. Those proxies do not implement general physical collision avoidance.

## Shared docking and persistence

`Core/StationDocking.cs` owns validated station-relative approach, threshold and berth coordinates. The authority selects a nearby bay and traverses those points before marking the ship docked. Services unlock at the internal berth rather than at the outer station radius. Stop/manual flight can interrupt tactical docking; a fresh docking order replans its route. On reload, docked pilots retain their berth and valid flight positions inside bays remain intact. Undocking currently places the pilot in the clear departure lane; an animated reverse departure sequence remains future work.

Station layout version 3 is additive save data. Older central flight positions affected by the expansion receive a one-time relocation to a clear approach lane, retaining character identity, credits, cargo and owned modules. After that migration, reload does not impose a permanent central-radius flight restriction. Older docked pilots enter an internal berth. Station geometry/range changes use gameplay protocol **6**, so old clients/hosts must be restarted together; old protocol versions are rejected. No accounts or ordinary save databases were deleted or replaced.

The practice target is moved near the default departure lane. The pirate spawn is moved beyond the larger station's safety envelope; its combat AI/balance is otherwise unchanged. This is separate from the owner's forthcoming combat-AI material.

## Verification

- Exported GLB imported back into Blender: UV presence, exact triangle counts, three LODs, preserved source and 108 docking markers across the LODs checked.
- 108 geometry clearance rays across all twelve corridors verify a 1.44 km wide, 360 m high envelope through the approach to the berth. This exceeds the current 1,000 m battleship reference's width and height. It is an authoring geometry check, not a gameplay physics implementation.
- Actual Godot import checks validate scale at each LOD, hidden proxy meshes, work lights/beacons and agreement between every rendered berth socket and its Core route coordinate.
- The real Sentinel docking run captures approach, entrance crossing and final berthed state. The run took about 32.8 simulation seconds and ended at the declared interior position, not the station centre or an exterior marker.
- 128 automated tests cover existing gameplay plus internal-route completion/cancellation, invalid configuration, save restoration and one-time layout migration. The complete client smoke loop checks flight, targeting, return fire, fitting, station commerce, chat, jump/mining/return, internal docking, sale and autosave reload.
- Multiple actual Forward+ captures show the full station, interior, lower hub, tower and repair yard. Observed frame-counter readings were approximately 51–60 FPS at 1440×900 on this GTX 1660 Super, with VSync enabled. These are single-station observations, not GPU timestamps, an MMO benchmark or a 500-ship capacity claim.

## Reproduction

`refine_aster_anchorage.py -- --draft` creates the base refinement from the preserved legacy source. `expand_aster_station.py` applies the owner-directed expansion once. `refine_aster_anchorage.py -- --finish` renders the expanded model and invokes the batched exporter. `export_aster_r03.py` re-exports the existing full editable source without rewriting it. `validate_aster_r03.py` performs the geometry/clearance round trip. `publish_station_r03.py` publishes the GLB and writes its docking coordinates into active system content.

Do not use the old station generator to overwrite R03 or infer artistic approval from passing technical checks. Review this revision with the owner before broader station/fleet work.
