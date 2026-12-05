# Sentinel SC741 v53 integration - 4 December 2026

The owner requested the new Sentinel from the project folder. The latest supplied
revision was `G:/Codex/FracturedDominion-CommandCentre/workspace/sentinel-v53.glb`
and its matching `Sentinel_SC741_SquaredSmallRectangle_v53.blend`, both dated
4 December. Its preview was inspected before adaptation. This request authorises
game integration; it does not establish final art or fleet-performance approval.

## Preserved source and adaptation

`assets/production/TCD_Sentinel_SC741_v53/` contains an exact copy of the supplied
Blender source, a separate packed game-adaptation BLEND, game GLB and metadata.
The external source GLB hash is recorded and checked; the original source files
are unchanged. Hybrid R01 remains in its previous folders. The pre-change
catalogue is backed up in `builds/sentinel-v53/catalog-before.json`.

The adaptation normalises the existing X-forward hull into the game forward
axis, centres it and preserves the established 80 m length (16 m width, 25 m
height including masts). The hull silhouette, panels and embedded service-finish
materials are retained. Static parts are combined while preserving material and
UV assignments. Nine supplied PD rigs are adapted to the runtime pivot convention;
the main dorsal cannon gains independent traverse/elevation pivots. Two engine
sockets, weapon/muzzle sockets, thruster markers and three conservative inspection
collision proxies connect it to existing game effects. These proxies do not add
physical gameplay collision or damage routing.

LOD triangles: 364,484 / 174,935 / 65,598 / 20,041. There are 21 render meshes per
LOD, plus three proxies, versus 1,631 source meshes. The full hero detail is kept;
it exceeds the original frigate triangle target and is not a 500-ship performance
claim. Station background traffic uses the lowest LOD. The normal and online
player visual catalogue both use the new model; ship statistics, fitting budgets,
inventory and save schemas are unchanged.

The supplied materials include textured and solid emissive/glass surfaces.
No new texture bake or skin was made. Third-party source texture attribution
has not been independently established; retain source records and confirm
provenance before public asset distribution.

## Validation and use

Run `tools/blender/prepare_sentinel_v53.py` in Blender to reproduce the game copy,
then `tools/publish_sentinel_v53.py` and `tools/validate_sentinel_v53.py`.
The validator checks source preservation, embedded textures, UV/normal attributes,
finite transforms, four decreasing LOD counts, sockets, rigs and published bytes.
Godot's hangar smoke passed all 36 catalogue imports and confirmed 80 m length,
four LODs, ten turret rigs, material controls and proxy shapes. The actual GPU
flight capture passed under thrust; actual GPU hangar and combat screenshots were
reviewed. Automated pirate combat defeated the enemy in 21.7 seconds, 13 shots,
with 220 hull remaining. The full client gameplay smoke also passed. Detailed
logs, screenshots and structural report are in `builds/sentinel-v53/`.

Use the existing `Sentinel-Test.cmd` to inspect flight, or Ship Inspection Hangar
from the menu for orbit/zoom, lighting, paint, engines, turret preview and LODs.
The dedicated Sentinel test spawn is now above the encounter region, clear of
station geometry and outside pirate aggro range; normal pilot positions are
unchanged. Running game processes must be restarted to load the new catalogue.

All 144 unit/integration tests passed (0 failed). A fresh Sentinel test window
was launched after checks, using the dedicated test pilot save.
