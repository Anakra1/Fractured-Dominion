# Aster Anchorage R04 — owner-directed 200× game integration

29 November 2026. The owner explicitly requested that the complete station with
the provisional railguns and twin Gatling turrets replace the old game asset at
the newly chosen size. This authorises this integration, not a claim that the
weapon artwork matches the supplied references exactly.

The preserved editable source is `TCD_AsterAnchorage_R04.blend`, copied from
`G:/Codex/Station-Armed/output/station_armed_200x.blend`. The outer ring is
**2,120,000 metres in diameter**. The inherited authoring scale is 100m/unit and
the complete assembly was enlarged 200×. Export applies those units explicitly;
the game retains its common 0.15 presentation conversion for ships and station.
The Sentinel remains 80m, and the battleship reference remains 1,000m. Nothing
was made smaller to suggest a larger station.

The new resource is used by both offline play and the existing online scene.
It includes 10 railguns and 42 point-defence assemblies, their fitted seats,
the ring/spokes, upper command tower, lower districts and two enclosed hangars.
Camera, studio lights, hidden authoring parts and static ship/planet/asteroid
reference scenery are excluded from the game export. Actual game traffic uses
the original ship sizes and follows the new entrance lanes.

The GLB has three LODs (10,023,100 / 4,008,886 / 1,224,274 instanced triangles,
before later runtime culling), independent weapon node hierarchies and portable
PBR materials. Mesh data is shared across repeated weapon instances. The
authoring static structure is batched; the original editable source is kept.
These are substantial station review assets, not fleet performance guarantees.

Two shared-authority routes follow the actual exported hangar mouths. Bay A is
500km wide; bay B is 340km wide; the conservative clearance height is 198km.
Playable berths are 4km beyond the entrance, with an approach 2.67km outside it,
so routine docking does not require flying across the entire vast hall.
Station jumps arrive at the nearest entrance lane. Sublight speed, ship size,
weapon balance, inventory, fitting and character skills are unchanged.

The station's enlarged footprint overlaps the previous compressed system's
nearby locations. Star, planet and belt coordinates are moved out of the
structure; jump maximum distance grows accordingly. The pirate spawn stays
outside the station exclusion volume. Existing saves migrate once using
station layout version 4 while retaining identity, property and credits.
Gameplay protocol 7 rejects stale clients/hosts; restart them together.

Rendering uses an extended camera far plane. Pirate orientation now builds a
basis from its direction, avoiding a Godot approximate-world-position LookAt
failure exposed by the larger coordinates. This is not a conversion to a
double-precision universe or a floating-origin implementation. Hidden collision
proxies are included; general physical collision avoidance remains unimplemented.

Verification: all 131 automated tests pass, including the actual content's
jump-to-lane/dock loop, one-time save migration and clear system locations.
Godot import smoke checks every LOD's bounds, hidden proxies, two matching berth
sockets and lights/beacons. Rendered Forward+ inspection views demonstrate the
new geometry and scale on the GTX 1660 Super. VSync-limited frame counters are
not an MMO benchmark. Raw logs and captures are in `builds/station-r04*`.

Rebuild: run `tools/blender/export_station_200x.py` with Blender, then
`tools/publish_station_r04.py`. Use `Station-Test.cmd` for a separate pilot at
the new entrance, or `Inspect-Station.cmd` for whole-station inspection.

The rendered real-time Sentinel docking flight completed in 31.18 simulation seconds: approach, entrance crossing and an internal berth at (58078.992, -36600, 216753.75) scene units. The final frame shows DOCKED, and the saved test pilot retains that berth. Final client smoke passed without the earlier LookAt errors. Screenshots and route JSON are preserved in the asset review folder.
