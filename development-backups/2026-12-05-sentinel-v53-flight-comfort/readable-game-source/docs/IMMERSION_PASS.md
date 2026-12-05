# Immersion checkpoint 0.2.1 — 28 November 2026

## Play it

Run **Belt-Test.cmd** for a fresh isolated pilot who automatically jumps into the field. Each launch resets this playtest pilot; normal pilots retain their usual progression. It uses `saves/belt-playtest.db`, preserving normal offline and online characters. After arrival the camera is close and controls are manual. Use W/S, A/D and R/F to move, RMB to steer, Space to brake, and C to change camera. PANELS +/- collapses peripheral windows while keeping the circular HUD. Enter restores panels and focuses chat.

The nearby survey lists eight closest rocks with ore, distance from surface and remaining reserve. Select a rock and click Mine Selected or press M. The mining beam points to that rock; cargo receives its specific ore. Slot 1 toggles the installed miner. Ferros, Copper and Tin are provisional display names; stable resource IDs keep save compatibility. Dock at Aster to sell through the market or X (all ore cargo). Normal game travel can also visit the field.

## Implemented

- A deterministic three-dimensional field: 240 selectable/minable rocks, twelve irregular shared mesh shapes and 1,400 decorative debris instances. Jumps end in a tested clear pocket inside the field rather than outside its boundary. Surface distance governs mining range. There are no asteroid collisions yet.
- Per-rock saved depletion and mixed ore cargo with one shared capacity of 30. Legacy ferrite cargo and aggregate Ferros stock remain compatible. Copper and Tin have market offers; each resource sells at its own price.
- Shared offline/online procedural environment: pixel-resolution star sky, subtle nebula/galaxy, procedural planet surface/clouds, atmospheric rim, directional sunlight/shadows, sky reflections, approximate planetary colour fill and camera-relative ship readability light.
- Larger Aster assembly: four open docking tunnels, guide lights, structural ribs, container racks, tank bundles, command crown, antenna/dish structures and defensive housings. This is a functional scale blockout, **not finished station art**. It is still visibly simple and needs authored surfaces and geometry.
- Closer rear three-quarter camera, responsive viewport expansion, anchored target/overview panels and optional panel collapse. Freely movable/resizable windows and contextual menus remain future work.
- Existing ship model, engine response, turret aiming and equipment visuals retained. No new ship asset or creative approval is claimed.

## Measurements and visual review

Actual GPU captures were reviewed for station, belt and planet. Captured framebuffer was **2264 × 1250**, with logical UI **1628 × 900**, despite requesting 1920 × 1080 (desktop/window scaling affected actual dimensions). Gameplay fills the framebuffer; there are no fixed-aspect black bands. Images are retained in `assets/previews/immersion`.

| Capture | Reported FPS | Draw calls | Primitives |
| --- | ---: | ---: | ---: |
| Station scale | 60 | 1,865 | 323,200 |
| Belt | 60 | 1,025 | 936,678 |
| Planet | 60 | 759 | 149,200 |

Godot 4.5.2 .NET, OpenGL Compatibility, GTX 1660 SUPER. These are single preview-frame counters under a 60 FPS cap, **not sustained performance or multiplayer capacity benchmarks**. Station draw calls and belt triangle cost need optimisation before expansion. Logs: `builds/design_review/immersion-*.log`.

## Deliberate limits

The environment improves spatial cues, not physical universe scale. Station radius 180 and planet radius 9,000 are compressed scene units; there is no floating-origin universe or physically accurate planet illumination/scattering. Shadows, reflections and fill use Compatibility-renderer approximations. Procedural surfaces are not high-resolution licensed planetary imagery. Station and ship art remain development assets.

Offline mining has per-pilot depletion. The deterministic field is visible online, but online mining, shared resource depletion, refining and market transactions are not enabled. These require shared authoritative resource/economy transactions. Docked online module transfer is implemented separately. Future ore names can change without changing IDs.

Older undocked saves found within the enlarged station boundary are moved safely outside it on restoration; character/item identities are retained. Protocol 2 prevents a stale host using the previous station geometry. Restart an old host with Stop-GameHost.cmd before using Two-Players.cmd.
