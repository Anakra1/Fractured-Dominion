## 4 December 2026 - Supplied Sentinel v53 integration

New SC741 v53 adapted and imported on owner request. Source-safe normalisation, static mesh consolidation, ten movable turret rigs, engine/weapon sockets and four LODs are verified in Godot. Supplied materials retained. [Evidence and limits](SENTINEL_SC741_V53.md).

## Owner-directed R04 station game integration — 29 November 2026

The assembled olive/gunmetal station, including 10 railguns and 42 point-defence turrets, replaces R03 at its explicitly requested 200× size. Nominal outer ring: 2,120km. The 80m Sentinel is unchanged. Three LODs, portable PBR and two internal-entry docking routes are integrated; 131 tests and actual Godot import/scale checks pass. See ASTER_ANCHORAGE_R04.md for evidence, reproduction and limitations. Weapon art remains provisional.

# Ship production progress

## Aster Anchorage R03 — 29 November 2026

The owner requested a much larger station, internal docking and the supplied image's upper control tower/lower residential, market and storage districts. R03 is implemented and published for review. Scale is three times the prior construction conversion: 85.92 km nominal complex diameter, with asymmetric rendered bounds about 79.04 × 78.51 × 49.68 km. The 80 m Sentinel retains its scale. Twelve internal bays have 5.76 km × 2.88 km entrances, lit interiors and real shared-authority approach/threshold/berth routes. Services unlock after arrival inside.

The editable source is preserved separately; exported static geometry is batched. Three LODs, 60 work-light sockets, 28 flashing beacons and repositioned ambient traffic are validated in Godot. Blender geometry tests trace 108 clearance rays through the bays. A real Sentinel run crosses the entrance and docks inside. The full regression is 128 tests plus client smoke. Single-station render observations are not fleet capacity evidence. See `ASTER_ANCHORAGE_R03.md` for screenshots, reproduction, scope and remaining work. The station is awaiting owner review; Sentinel approval does not automatically approve it. General tactical-camera angle changes remain deferred.

## Owner approval and game integration — 29 November 2026

The owner approved **TCD_Sentinel_Hybrid_R01** as the first Sentinel, accepted later adaptation and requested immediate game integration. This supersedes the pending-approval notes below for this specific revision; it does not approve the older fleet drafts.

The main game catalogue now loads a published copy of the approved GLB for the offline player, multiplayer ships, inspection hangar and ambient Sentinel traffic. The editable source and original GLB are preserved. Only four legacy socket aliases are renamed in the published copy so fitted mining gear and weapon beams attach to the correct hardpoints/muzzles. Credits accompany the runtime copy. The general asset publisher reapplies this approved revision after legacy exports.

ShipAssetActor now handles three or four complete LOD branches and rotates actual yaw/pitch nodes only, preserving authored engine emission strength. Hull bounds exclude preview exhaust effects. Ambient traffic uses the lowest available LOD, and the inspection hangar shows the approval state and all four levels. No ship balance, fitting capacities, skills, economy or flight physics changed.

`Sentinel-Test.cmd` opens an isolated, already-undocked pilot outside the station cranes with a close chase camera. Normal launch/continue also uses the approved ship; normal character data is untouched. A real Forward+ flight capture on the GTX 1660 Super verifies the approved resource, 80 m source length, five turret rigs, four LODs, muzzle offset and manual acceleration to approximately 30.9 prototype speed units. Screenshot and report are preserved under the source candidate's review/validation folders. Asset smoke loads all 36 catalogue entries and exercises their interfaces; gameplay verification uses `tools/Test.ps1`.

## 29 November 2026 — Hybrid Sentinel proof

The owner's Asset Studio V2 handover and subsequent instruction authorise a separate one-ship proof. `TCD_Sentinel_Hybrid_R01` is now available with an editable packed BLEND, textured GLB, 25 portable material maps, four LODs, three collision proxies, sockets, five articulated turrets and ten Blender inspection renders. It is **a review candidate below concept-art finish, not approved final art**. The live game catalogue and pilot data were not changed.

Two actual imported vinish.dev hulls were rendered and rejected as visual foundations. Forty-two designersoup FBXs were imported and inspected; selected parts were reduced and used as machinery around a new original reference-guided hull. The tevy freighter's BasisU textures prevented native Blender import. The proposed Assault Frigate is explicitly Star Wars fan art and is excluded; other promising official downloads require login. No accounts, paid tools or external image-to-3D services were used.

The Studio Preview extension adds a tested model-working-copy import operator and source-safe normalization. Existing export code now preserves scaled hierarchies, includes text markings and supports four LODs. Actual GLB round-trip tests check 80 m length, counts, UVs and interfaces. Source-import and acquisition checks pass, including partial-import rollback and source-hash preservation.

A separate Godot review application (`Inspect-Hybrid-Sentinel.cmd`) renders the actual GLB with orbit/zoom/pan, engine emission, turret movement, lighting, paint tints and LOD controls. All four LOD visibility states and material/pivot actions were exercised. Godot captures were visually inspected; wrong LOD ordering was fixed, an overly destructive 6% variant discarded, and runtime texture mipmaps added. The review used the GTX 1660 Super at 1440×960. Frame measurements are single-ship, VSync-limited observations, not a fleet benchmark.

Final triangle counts: **191,322 / 114,752 / 66,957 / 34,283**. The hero variant is above the provisional frigate target and needs substantial baking/optimisation. Bespoke detailing, armour integration and final finish still need art review. This is evidence that the tools operate together, not evidence that the requested artistic standard has been achieved. See `HYBRID_STUDIO_PREVIEW.md`, the candidate's metadata, credits, review images and validation records.

## Current visual result

The user rejected the original slab hulls as a “shoe box with an engine”. That criticism is accepted. The generated fleet is **not final-quality artwork**, and successful technical checks do not change that assessment.

The TCD Sentinel has now been rebuilt around a different silhouette: a tapering forward fighting compartment, pinched waist, stepped shoulder armour, raised command section, ventral pressure hull, exposed engine cages, thrust-transfer braces and recessed service bays. The dorsal and ventral turrets have independent yaw/pitch rigs; the ventral mount retains its downward rest orientation during Godot animation. Its Blender source, GLB, five shaded elevations/perspectives and unlit silhouette are on disk, and the revision is loaded into both the inspection hangar and flight prototype.

The other **35 models remain first-pass procedural drafts**. Their colours, interfaces and technical structures can be reused, but they need individual silhouette and mechanical design work. Do not carry the rejected hull recipe across further art production or call the initial eight completed finished ships. No design has received final creative approval.

## Delivered authoring and runtime work

- Blender 5.2.3 LTS used for actual editable sources, UV mapping, embedded PBR GLBs, three LODs and review renders.
- GIMP 3.2.8 found after reinstall through its WindowsApps alias on C:. Actual GIMP batch saved four seven-layer XCF material libraries and verified PNG exports. These use the corrected dark structure / restrained accent material roles.
- Material Maker 1.8 verified and the project weathered-steel graph opened. Automated texture export did not produce output; the shipped maps do not claim Material Maker provenance. That integration still needs work.
- 21 editable prototype component libraries with metre-scale GLBs, mount nodes and registry records. These prepare authoring reuse, not a finished player blueprint/manufacturing system.
- Dedicated Godot hangar with faction/ship selection, orbit/zoom, lighting, custom paint, engine glow/exhaust, turret movement, LODs, wireframes, collision proxies, dimensions, triangle counts and scale references. Sentinel is selected first.
- Existing fitting, shield/armour/hull/capacitor, local chat, jumps, mining/trading and autosaves preserved. Ship graphical roles/lengths do not define gameplay balance or implement all 36 gameplay classes.

## Verification on this PC

All **36 GLBs pass structural checks** and all **36 load in Godot**, with metre-scale AABB verification, required interfaces, LOD switching, material controls, convex proxy construction and turret rigs. All **21 component GLBs pass their separate structural checks**. Reports and source hashes are preserved beside this report.

The revised Sentinel is **80 m long**, with **42,932 / 20,580 / 6,829 triangles** across its three LODs. LOD0 exceeds the proposed 15–30k frigate target; it needs further optimisation once the design direction is accepted. Five other draft models are below their provisional class target ranges. These warnings are recorded, not hidden or treated as failed file imports.

Rendered hangar paint, wireframe, collision/scale and exhaust previews were captured and visually inspected in actual Godot OpenGL Compatibility. The flight HUD render showed the revised ship firing at the practice target. Build succeeded; **48 tests passed**, followed by fitting/damage/repair/autosave, chat/input-isolation and jump/mining/dock/sale/reload Godot smoke passes.

The eight priority ships were measured at 1440×900 on **NVIDIA GeForce GTX 1660 SUPER**, VSync disabled, 40 warmup and 120 sampled frames per ship. For the revised Sentinel the recorded mean main-loop frame interval was **1.10 ms**, p95 **1.39 ms**, with **103 draw calls** and approximately **85 MB of renderer-tracked video resources** at that point in the run. This is an asynchronous single-ship hangar observation, **not a GPU timestamp measurement or an online fleet performance claim**. Load timings depend on caching. Tracked resources accumulated to about 470 MB by the eighth model; texture/material/resource lifetime and fleet batching need further work before multiplayer-scale use. See `godot_gpu_benchmark.json` for all samples.

## Remaining art work

Review the new Sentinel shape before extending its design approach. Refine armour intersections, physical machinery access, bespoke surface wear, additional decals and close-up material quality. Optimise the approved shape to its geometry/draw-call budget. Rebuild the other faction hulls individually rather than adding details to the rejected slab silhouettes. Some first-pass top/silhouette studies still need framing/flat-shading corrections.

Hero bake UVs, unique detail bakes, damage-specific material layers, final thruster/firing effects, sound, authored animations, actual gameplay collision routing, engineering adapters and validated player manufacturing remain future work. No final fleet art approval or production multiplayer readiness is claimed.
