# Asset Studio Preview 0.2 — 29 November 2026

**Subsequent owner decision:** Hybrid R01 is approved as the first Sentinel and integrated into the main game. Run `Sentinel-Test.cmd` to fly it immediately with a separate test pilot, or use normal launch/continue for existing characters. The original inspection tool remains available. Earlier pending-approval notes below describe the initial handover proof, before that decision.

This is the handover's first Sentinel proof, not the completed Asset Studio or approved final art. It leaves the working game, pilot data and ship catalogue untouched. No stations or additional fleet ships were generated.

## Inspect the actual exported model

Run `Inspect-Hybrid-Sentinel.cmd` from the project folder. This opens a separate Godot 4.5.2 application, using the project's existing engine. Drag with the left mouse button to orbit, scroll to zoom, Shift-drag to pan, R to reset and Escape to close. Buttons preview rotation, articulated turrets, engine emission, lighting direction, faction paint tints and four geometry levels. Save image writes into the candidate's review folder. Paint tints do not turn this TCD hull into another faction's design.

The editable source and textured GLB are in `assets/production/TCD_Sentinel_Hybrid_R01/`. The `review` folder contains front, rear, left, right, top, bottom, three-quarter and three component close-ups, plus actual Godot captures. The source is packed with its textures; use the camera view in Blender to inspect it. The supplied top reference is preserved in `assets/reference_artwork/sentinel/` and copied beside the candidate.

## What is implemented

- Source acquisition with GLB validation, archive path restrictions, hashes and attribution records.
- Actual Blender import/render review of two vinish.dev military hulls and 42 designersoup mechanical parts. Both military hulls were rejected as visual foundations. The freighter import failed because Blender's glTF importer does not support its BasisU textures; it was not silently substituted or used in the ship.
- A new original, reference-guided hull and armour assembly with selected imported machinery, original engine assemblies, five separate yaw/pitch turret rigs, ten muzzle sockets, engine/thruster/utility/docking/camera interfaces and three collision proxies.
- Five reusable material roles with portable base colour, metallic, roughness, normal and emissive maps. Paint uses zero metallic response outside exposed wear. Engine/window/beacon emission uses separate material slots. Wear tiles are generated without baked presentation lighting; ambientCG surface detail is reused with CC0 provenance.
- Evaluated export copies preserve editable source modifiers, material slots, component hierarchy and text markings. Four LODs are embedded in one GLB. No runtime Blender dependency.
- Existing Blender tools now expose source-file import and uniform length normalization, with source location and geometry inspection stored on the working-copy root. Native GLB/FBX import was exercised. OBJ/STL/PLY/BLEND routes exist but have not all received format-specific validation.
- Asset Studio Preview extension is installed in the project-local Blender extension repository. Its internal identifier remains `fractured_dominion_asset_builder` to preserve the existing installation. The installable ZIP is in `tools/asset_studio/dist/`.

## Source choices

The approved top image guides the broad layout. The inconsistent supplied side/rear engine arrangements cannot all describe one object. This review consistently uses two engines side by side; the side elevation remains an interpretation.

The requested Assault Frigate source identifies itself as a Star Wars Rebel Assault Frigate. Its listed CC BY licence does not clear underlying franchise rights; it is excluded. JazOone's SpaceShip lists CC BY, but its official download requires login. Orion Republic likewise requires login. No accounts were created, purchases made or viewer-download restrictions bypassed. None of those models is present in the Sentinel. Detailed source decisions are in `assets/source_models/acquisition_manifest.json`.

## Validation and practical limits

The GLB was imported back into Blender. Geometry counts, all four LODs, UV presence, 20 yaw/20 pitch nodes and 40 muzzle nodes across those four variants, three proxies, source preservation and an 80 m LOD0 length were checked. Import-operator tests cover registration, normalization under translated parents, rejected invalid lengths and cleanup after failed imports. Acquisition checks cover malformed GLBs, archive traversal, non-model exclusion and changed-source detection.

Godot loaded the actual GLB on the GTX 1660 Super, rendered at 1440×960 and captured each LOD. Automated preview checks exercise LOD visibility, engine emission, four tints and restored colours, and yaw/pitch transforms. Frame intervals are VSync limited observations from a single-ship review, not GPU timings or fleet/MMO capacity measurements. Saved evidence is under the candidate's `validation` folder and `builds/hybrid-review/`.

LOD0 is 191,322 triangles; other variants are 114,752 / 66,957 / 34,283. That is above the proposed frigate target. Dense kit geometry, fasteners and extruded text need baking/simplification once the shape is accepted. LODs are automatic development variants, not artist-finished topology. The most aggressive 6% version fractured the silhouette and was discarded; conservative variants replace it. Further distance-specific art review remains necessary.

The first Godot visual pass also exposed an incorrectly ordered LOD list and a pre-existing export transform problem. Both were fixed and the final 80 m round trip rechecked. Successful import alone was not treated as a visual pass.

The candidate still falls short of the concept's density, integrated structural detail and bespoke surface finish. It demonstrates a functioning hybrid workflow, not proof that the requested final art quality has been reached. The full add-on interface, reliable image-guided reconstruction, unique high-to-low detail baking, authored battle damage, production LODs, manufacturing blueprints, Aster Anchorage and fleet expansion remain future work. No art approval is assumed.

## Reproduce the proof

Run Blender in background with `tools/blender/build_hybrid_sentinel.py` to build and render the candidate. Add `-- --draft` for its first three-quarter render only. The recipe uses the local preserved sources and textures. `tools/blender/export_hybrid_review.py` re-exports the editable source, normalizes it to 80 m and checks its round trip without regenerating the ship.

`tools/blender/review_hybrid_sources.py` rebuilds candidate-source previews. `tools/blender/test_hybrid_tools.py` runs inside Blender; `tools/blender/test_hybrid_acquisition.py` runs with Python. Installing/updating the extension uses the existing `tools/blender/asset_builder/install_and_verify.py`; the additional `--verify` switch invokes the older, much broader material-baking fixture and is not necessary for this preview.

New work should respond to the owner's visual review of this candidate. Do not generate a fleet or station before the one-ship quality gate is satisfied.
