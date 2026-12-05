# Advanced asset production restart — 28 November 2026

Checkpoint before the new local Blender add-on task preserves the interrupted station/environment work in place. The user rejected the turbine-like station reconstruction and stopped the previous work. The later station revision, traffic/light presentation, Forward+ switch and changed station scale remain development work; no final artistic approval or complete regression verification is claimed for that interrupted checkpoint. Existing source images are preserved. New task: verify installed free extensions, build Fractured Dominion Asset Builder separately from runtime, and focus on a reference-led Sentinel before returning to stations. Do not treat the earlier ship renders or franchise mood references as the user's approved original Sentinel concept.

# Previous session — immersion and authority validation, 28 November 2026

## v0.2.1 checkpoint

Implemented inside-belt arrival, 240 selectable resource rocks plus 1,400 debris instances, nearby survey, per-rock depletion, mixed Ferros/Copper/Tin cargo and saved sales/progress. Shared procedural sky/planet/atmosphere/lighting and a larger docking structure provide a first scale pass. Camera is closer; viewport expands and PANELS +/- hides peripheral windows while preserving the circular HUD. Belt-Test.cmd uses its own saved pilot. Existing Sentinel remains unapproved and station remains blockout-quality.

Passed 100 tests, complete offline Godot integration and warning-free build. Extended two-Godot-client run 9892b1ce passes reciprocal movement/lock/fire/damage, observed docking, unique equipment transfer (7/9 owned items), logout/login retention and both arrivals inside the belt. Separate real HTTP shutdown/restart test passes persistence. Destruction is authority-level zero-hull disable/recovery; no final explosion/wreck claim.

Reviewed actual station/belt/planet captures: framebuffer 2264x1250, logical UI 1628x900, no fixed-aspect bands. Reported 60 FPS at each captured frame, with draw calls 1865/1025/759 and primitives 323200/936678/149200 on GTX 1660 SUPER. These capped single-frame counters are not sustained benchmarks. Batching and optimisation remain necessary.

Normal accounts/saves preserved; old embedded undocked pilots move safely outside the expanded station. Protocol 2 requires restarting an old host normally. Online mining/commerce/refitting and shared resource stocks remain ahead. See IMMERSION_PASS.md, MULTIPLAYER_VALIDATION.md and assets/environment/PROVENANCE.txt. Final logs: builds/design_review/immersion-final-integration.log and immersion-two-window.log.

# Previous session — separate logins and shared PvP, 28 November 2026

## v0.2.0 local multiplayer delivered

Added a separate online login/play scene and local gameplay host. Different password-backed accounts own separate persistent pilots; the same account cannot occupy both windows. The host runs the existing Core manual/tactical flight, sensor lock, fitted weapon/capacitor and layered damage rules at 30 Hz. Clients send ordered input/commands, poll detached snapshots at about 20 Hz and interpolate ships. They cannot upload trusted positions, health, damage or character saves. Remote snapshots omit private wallet/cargo/hangar contents.

Both players appear in the same Vesper/Aster Frontier overview and world, with linked selection, acquired locks, target condition, existing ship HUD and visible/sounding shots/impacts. Added online inventory inspection, cameras, docking, disabled ships and free test recovery to berth. Input leases clear stale thrust and Shift boost; timeout/logouts clear actors and lost navigation targets brake safely. Host-owned account/pilot state saves to separate `saves/multiplayer/accounts.db`, with salted password hashes and memory-only client sessions. Added two-window/start/stop helpers; graceful stop requests run the host's save-on-shutdown path.

Verification: all 94 tests passed, client/server builds zero warnings/errors, complete existing offline Godot integration passed. Six multiplayer tests exercise authentication/ownership, replay/self/docked-target rejection, shared movement and reciprocal damage, detached/private snapshots, persistence/restart, two real HTTP clients, anonymous/browser rejection, stale thrust/boost, timeout/navigation cleanup, full-layer damage/disable/recovery and jump lock loss. `tools/Test-Multiplayer.ps1` additionally ran two actual GPU Godot processes: each registered a different disposable account, undocked, moved, observed the other moving, locked and fired; both independently logged PASS with shields around 150, then logged out and exited cleanly. Reviewed login and both combat captures are retained in `assets/previews/multiplayer`. Logs: `builds/design_review/multiplayer-integration.log` and `multiplayer-two-window.log`; individual disposable runs are under `.cache/multiplayer-tests`.

Corrections during verification: one assertion initially omitted one tick of passive shield regeneration (174.0667 rather than 174), and the first two-process wrapper failed to retain process exit handles even though both clients logged combat PASS. The assertion now checks actual damage plus the bounded regenerated value, and retained process handles produce a clean two-window PASS. An optional shell shutdown/restart probe was rejected by automatic approval review before it ran; no separate result from that probe is claimed. Existing hosted HTTP tests exercise normal host shutdown.

Scope: this is an explicit same-PC combat test, with starter fittings and host-owned pilots separate from offline saves. Existing offline station/market/refitting/mining/chat/training features remain intact; their online integration is next. No internet deployment, production account recovery, client prediction, broad interest management, combat-logout protection, permanent ship loss, MMO capacity or new final art is claimed. See [two-player instructions](MULTIPLAYER_TEST.md).

# Previous session — docking, market and inventory, 28 November 2026

## v0.1.9 delivered

Added an automatic Aster Anchorage docking screen with station summary, existing fitting/repair services, a basic NPC market, inventory and undocking. The market offers ferrite and all 12 existing module types, with quantity selection, visible prices/totals, ownership/funds/capacity checks and immediate autosaves. Module purchases create unique owned station-hangar items; selling never consumes fitted modules. Ore trades use ship cargo and preserve the existing 24 CR sale rate. Local snapshot and wallet ledger commit together through the existing store; no save schema change.

Added inventory views separating ship cargo, fitted equipment and station hangar counts, including an in-flight Tab/HUD window. Inventory releases held controls and blocks flight shortcuts while open; chat typing remains isolated. Older custom Tab assignments survive migration. Docking services preserve I fitting, U undock and X ore-sale shortcuts outside text editing. The inventory window does not pause movement/combat, remotely move goods or enable in-space fitting/trading.

Validation: 88 tests pass, build zero warnings/errors. Eight new tests verify unique purchases, spreads, capacity, invalid/flight/funds/stock rejection, fitted-item protection, atomic failure/overflow, purchased fitting, catalogue validation and SQLite reload. Godot station smoke buys/sells ore/modules, fits a bought identity, checks docked/flight inventory and typing/input isolation, verifies X sale and saved key migration; all prior flight/targeting/opponent/audio/fitting/chat/jump/mining/dock/sale/reload checks pass. Four actual GPU captures were reviewed and saved under `assets/previews/station`. Log: `builds/design_review/station-market-integration.log`.

Limits: this is a local fixed-price NPC shop with unlimited prototype supply. General item cargo/transport, station ore storage/transfer, finite supply, player orders/history/fees and authenticated online commerce remain ahead. No final ship art or multiplayer economy is claimed. See [station/market/inventory guide](STATION_MARKET_INVENTORY.md).

# Previous session — combat hit feedback and sound, 28 November 2026

## v0.1.8 delivered

Added muzzle and impact flashes, centre hit confirmation with actual damage, camera-relative incoming direction/rear labels and layer-specific damage messages. Gameplay now exposes transient damage reports with actual shield/armour/hull amounts and optional source positions; weapon impacts retain the actual hit position. Training fire supplies its source. Rendering and sound consume these reports without changing combat balance, ownership or saves.

Added seven original synthesised combat clips, a clickable Audio panel with saved volume/mute/warning options, and low-shield/capacitor/critical-hull warnings with recovery hysteresis and eight-second audio reminders. Focus loss and menu/session changes stop audio; muting keeps visual alerts. WAV references and provenance are saved under `assets/audio/combat`. This is a first development sound palette; engine/hangar ambience, voice, music and final mixing remain ahead.

Validation: 80 tests pass, build zero warnings/errors. New Godot smoke validates hit/sound dispatch, incoming direction, warnings, recovery/cooldown, mute/focus silence, preference persistence/corrupt recovery and seven PCM clips. All existing flight/targeting/opponent/fitting/chat/jump/mining/dock/sale/reload checks pass. Actual GPU combat/audio-panel captures were visually reviewed and retained in `assets/previews/combat`; the combat capture shows incoming shield damage, hit confirmation and simultaneous low shield/capacitor warnings. Logs: `builds/design_review/combat-feedback-integration.log`, `combat-feedback-render.log`, `combat-audio-render.log`. Audio synthesis/playback dispatch and exported files were verified; subjective speaker/headphone mix still needs owner listening/playtesting. See [feedback guide](COMBAT_FEEDBACK.md).

# Previous session — manoeuvring training opponent, 28 November 2026

## v0.1.7 delivered

The practice target now patrols laterally and vertically near its home and returns fire after receiving a player weapon hit. Content settings define patrol radius/angular speed, range, shot damage and cadence. Orange shots and blue shield/red hull-impact flashes reflect actual layered damage. Its target card and overview report patrol/return-fire/ceasefire state. Moving simulation positions feed selection, world presentation, beams, lock tracking and Approach navigation; the original content location stays immutable.

The encounter is deliberately a training exercise: damage stops at one hull point and the opponent ceases fire. You can retreat beyond weapon range, dock or jump; it does not chase into mining areas. Reset restores health/patrol, clears aggression and releases the player's lock. Disabled targets cannot fire. Reload restores the opponent peacefully, while the player's existing damage/condition still autosaves. No reward, loot, full destruction/recovery or broader NPC AI is claimed. Ship assets remain development art.

Verification: 76 tests passed, build zero warnings/errors, Godot opponent movement/return-fire/damage HUD/shot visibility/reset checks passed alongside manual flight, targeting, fitting, chat and the complete jump/mining/dock/sale/reload loop. Log: `builds/design_review/training-opponent-integration.log`. The first moving-target integration run exposed selection reading an old rendered position; click selection now reads the current simulation position and the full check passes. The actual GPU encounter capture shows return fire, target hull 272/350 and player shields at 88%; saved as `assets/previews/targeting/training-opponent-preview.png`. See [targeting guide](TARGETING.md) for controls/defaults.

# Previous session — target locking and linked selection, 28 November 2026

## v0.1.6 delivered

Added a remappable T action and overview lock button, timed acquisition, a top-centre target card with range/status/hull, cyan selection in the overview and world, green lock indicators and offscreen direction cues. Selection and weapon target are independent: selecting a station does not redirect fire. Turrets visually aim at the locked position. Releasing/replacing/losing a lock stops weapons; docking, jumping and disabled targets/ships clear it. Invalid replacement requests preserve a valid lock. Current defaults are one lock, 1.2-second acquisition and 750 km sensors; weapon ranges and energy costs remain unchanged. Locks are transient and existing saves remain compatible. Older saved T assignments are preserved by assigning a free key to the new action.

Validation: all 70 tests passed, client build zero warnings/errors, and complete Godot manual-flight, targeting, fitting, chat and jump/mining/dock/sale/reload smoke passed. Log: `builds/design_review/targeting-integration.log`. The live game test acquired the training target, fired (350 → 324 hull), selected the station while keeping the drone locked, and released the lock to stop weapons. Earlier approach/fire was also exercised in the game window. The isolated test uses its own database; normal pilot saves were preserved. An actual GPU capture was visually reviewed and saved under `assets/previews/targeting/targeting-preview.png`.

Limits: weapons still damage only the practice target. Visual turret aiming does not implement tracking accuracy, firing arcs or obstruction. Multiple simultaneous locks, hostile AI and shared online combat remain ahead. No new ship art or creative approval is claimed. See [targeting guide](TARGETING.md).

# Previous session — manual flight and compact HUD, 28 November 2026

## v0.1.5 delivered

Implemented local manual six-axis flight with acceleration, angular response, assisted/coasting movement, braking and fitted capacitor-limited boost. Manual and tactical orders share ship-frame thrust constraints and integration. Approach/orbit/dock/stop use progressive movement and mode changes retain momentum. Godot runs the simulation at physics cadence and interpolates presentation, with chase/orbit/mounted camera views and captured right-mouse steering.

Added saved remappable manual/tactical keyboard profiles, a working Controls window and input isolation for chat/fitting/controls/focus changes. Replaced large condition/equipment panels with an original bottom-centre HUD: defence arcs, capacitor segments, speed/thrust, grouped module icons and real cycle progress. Added `Flight-Test.cmd`, which uses its own pilot database. Normal automatic saving preserves pose/equipment/condition/cargo/wallet; reload starts at rest, and old saves remain readable.

Validation: all 60 tests passed; client build succeeded with zero warnings/errors. Godot manual input actions, mode/camera changes, overlay isolation, saved remapping and manual-pose reload passed before the existing fitting/damage/repair/autosave, chat and jump/mining/dock/sale loop. Actual GPU renders covered HUD damage/modules, manual view and controls; live native W input also visibly accelerated the isolated game. Raw results are in `builds/design_review/flight-integration.log`; [flight guide](FLIGHT_CONTROLS.md) records controls/limits. An early held-input smoke failure led to using Godot InputMap actions rather than relying on physical-key state injection; the final route and live keyboard operation both passed.

Remaining: handling/camera comfort needs owner playtesting; coordinate compression is provisional; collisions/avoidance, mass/cargo handling, asteroid survey/selection and network movement are not implemented. All ship/environment models remain development art. No fleet art production resumed or creative approval is claimed. The new radial HUD is functional prototype UI, not a fully draggable/window-configurable final interface.

Next: tune the playable flight/HUD from feedback, add the missing asteroid selection/survey step and improve the small loop's environmental presentation. Develop one curated Sentinel toward the separate creative approval gate; do not generate more fleet variants.

## Previous ship production milestone

## v0.1.4 asset work

Actual Blender source/GLB fleet drafts, four PBR libraries, four layered GIMP XCFs, a Material Maker graph, 21 reusable component libraries and the Godot inspection hangar are now in the project. The original slab hulls were rejected by the user; do not describe them as final-quality ships. The Sentinel was rebuilt with a tapering forward hull, pinched waist, stepped shoulders, raised command section, exposed engine cages, recessed service bays and dorsal/ventral movable turrets. The other 35 remain first-pass drafts requiring substantial art work.

All 36 model imports, scale/interface/LOD/proxy checks, 21 component structural checks, actual rendered hangar controls and eight priority-ship renderer measurements passed. Build and all 48 tests passed, followed by the complete fitting/autosave/chat/jump/mining/trade smoke. Sentinel LOD0 is 42,932 triangles and exceeds the provisional frigate target; no final artistic approval is claimed. See `art/PROGRESS_REPORT.md`, `art/ASSET_REGISTER.md`, `art/ASSET_PIPELINE.md` and their preserved JSON evidence. Double-click `Inspect-Ships.cmd` to inspect the revision. Existing gameplay stats remain separate from visuals.

The requested earlier “Code A PC Game” chat was read for faction descriptions/palettes. Accessible returns contained text and image-search moodboards, not image attachments. Only verified CC0 ambientCG Metal037 grain was incorporated from third-party art sources. GIMP 3.2.8 was found after reinstall through the C: WindowsApps alias and used successfully. Material Maker GUI/graph work was verified; its automated texture export remains incomplete and is not claimed as the source of shipped maps.

## Previous fitting milestone

## v0.1.3 delivered

Implemented the requested removable/swappable mining and weapon equipment, shield/armour/propulsion/engineering modules, live shield/armour/hull damage bars and capacitor meter. Six fitting slots accept 12 data-defined module types, with a once-only starter fit and finite spare items. Module instances have stable GUIDs; remove/replace returns owned items to the station hangar. Compatibility, power and CPU limits are validated before mutation. Fitting changes persist immediately; inspection is available in flight and refitting requires docking.

Capacitor now fuels module cycles and jump charge. Different miners change yield, weapons damage an inert training target, shield boosters restore shields, active propulsion changes speed, and passive modules change capacities/recharge/armour. Added layered damage, slow shield recharge, priced station repairs and a non-lethal Test Hit for inspecting the damage display. Equipped hardware, mining/weapon beams and a shield-booster bubble are visible 3D placeholders.

Per the follow-up request, saving is entirely automatic in the player UI: commands and fitting changes save immediately, ongoing state every five seconds, and normal close/menu exit flushes the snapshot. Removed the manual Save button. HUD reports save time and persistent retry/error feedback. Current storage is still local SQLite; authenticated server-owned gameplay persistence is the next architecture step, not an implemented online guarantee.

Files added: src/Core/Equipment.cs, src/Core/ShipSystems.cs, src/Client/ShipHud.cs, src/Client/FittingScreen.cs, src/Client/ShipEquipmentVisuals.cs, tests/EquipmentTests.cs and docs/SHIP_FITTING.md. Updated simulation/content definitions, Main.cs HUD/input/autosave/preview/smoke wiring, chat focus release, README, CHANGELOG, ROADMAP and design/architecture/session documents. Character/SQLite schema remains v1; optional ShipState initialises old pilots once. Content is now v3.

Build: passed with zero warnings/errors. Automated tests: 48 passed, zero failures/skips. Equipment tests cover identity conservation, budget/ownership rejection, damage, cap/yield/costs, propulsion, jump energy, repair and persisted fittings/condition. Godot smoke operates the real fitting screen, verifies immediate and periodic saves, checks damage HUD/weapon/repair/focus isolation, then passes chat and the jump/mining/sale loop with an exact reloaded wallet check. Final graphical fitting and damage HUD captures were reviewed at 1440×900 with all controls/indicators inside the viewport.

Known limits: practice target only, no hostile AI/PvP, ammo, tracking/locks, resistances, wrecks or full destruction/recovery. The defence test is deliberately non-lethal. One ship per pilot and one implicit station hangar; active cycles and target damage reset on session load. No offline recharge or mining. Ongoing local state may lose the last five-second interval after forced termination. Other earlier prototype limits remain.

Launch: Launch.cmd. Press I at the station to fit/remove owned items; press 1–6 or click modules in space. Select Training Target and press 2 for the starter gun. Test Hit demonstrates layered damage; dock and use fitting's Station Repair & Recharge to restore it. Select Cinder Reach/J/M for mining as before. No save action is needed.

Next milestone: general inventory/refining and an authenticated authoritative gameplay host with server-owned persistence, building on these validated fitting/energy commands. Hostile AI can then consume the same damage and weapon rules. Full details: SHIP_FITTING.md.

# Previous session — expanded system and jump drive, 27 November 2026

## v0.1.2 delivered

Moved the belt, planet and star 100 times farther from the station. Belt travel now covers about 39,000 km. Added Jump Drive [J / W] with 2.4-second charge, three-second transit, 0.8-second arrival and four-second recharge. Local movement/approach/orbit/docking have range checks, requiring jumps for distant destinations. Stop cancels charging; committed travel finishes before further flight orders are accepted.

Added native procedural charge rings, moving tunnel rings/streaks, camera alignment/FOV transition, arrival shock rings and blue tint. Normal objects are hidden in transit and return at arrival. HUD shows phase, countdown, recharge and progress. Enlarged planet/star geometry and extended the camera/starfield for the expanded system. Existing pilot saves remain compatible.

Files changed: src/Core/Simulation.cs, src/Client/Main.cs, src/Client/data/system.json, tests/SimulationTests.cs, README, CHANGELOG, ROADMAP and design/architecture/session documentation. Files added: src/Client/JumpDriveVisuals.cs, tests/JumpDriveTests.cs and docs/JUMP_DRIVE.md. Generated graphical captures are under builds.

Build status: solution and final client builds passed with zero warnings/errors. Tests: 30 passed, zero failures/skips. The final Godot smoke observed charge/transit/arrival, jumped to mine and home to dock/sell, and reloaded the correct SQLite balance; chat history/channel/focus checks also passed. Transit, arrival and post-arrival viewport captures were visually inspected on the installed GPU.

Technical decisions: jump phases and position commit live in the Godot-independent simulation; rendering consumes their phase/progress only. Transit retains departure coordinates until arrival commits, avoiding invalid intermediate saves. Cooldown is saved and counts down while playing. Active content schema advances to v2; character/SQLite schema remains v1 with an optional cooldown field. Legacy Warp input aliases the new drive.

Known limitations: no fuel cost, jump-fitting requirements, interdiction, intersystem jumping, collision avoidance or server-hosted jump simulation. Reload cancels the active visual trip and restores the last committed position with remaining saved cooldown. Graphics remain procedural placeholders. No new build/runtime errors were observed in final verification.

Launch: double-click Launch.cmd; continue or create a pilot, U to undock, select Cinder Reach and J to jump, then M to mine. Select Aster Anchorage and J to return once the drive is ready; D docks and X sells. Next milestone remains inventory/refining and extending the networking seam to authoritative flight. Full rules and save semantics: JUMP_DRIVE.md.

# Previous session — chat and networking, 27 November 2026

## v0.1.1 delivered

Added seven chat tabs: Local, Global, Trade, Help, Corporation, Fleet and read-only System. Chat has saved per-pilot history, timestamps, selectable/scrollable plain text, Enter-to-compose/send and Esc-to-leave. Flight hotkeys are suppressed while typing. Corporation/Fleet require membership and do not simulate nonexistent groups. The HUD was rearranged to make space for comms.

Implemented a renderer-independent chat authority with system/region/group scopes, message length and control-character validation, rate limiting and idempotent request IDs. Added SQLite chat history separate from existing character saves. Added local and asynchronous HTTP transports plus an ASP.NET Core development host. The server assigns sender/context, rejects unsupported protocol versions and exposes only IPv4 loopback. Two game windows on this PC can exchange actual messages after connecting. This is progress toward v0.2 networking; gameplay movement, mining and wallets remain local.

New files: src/Core/Chat.cs, src/Persistence/ChatStore.cs, src/Client/ChatPanel.cs, src/Networking project/ChatTransport.cs, src/Server project/Program.cs, tests/ChatTests.cs, Start-ChatHost.cmd, tools/ChatHost.ps1 and docs/CHAT.md. Updated client, test and solution references; Main.cs input/HUD/smoke wiring; README, CHANGELOG, ROADMAP, design/architecture and boundary documentation.

Verification: solution builds with zero warnings/errors; 22 xUnit tests pass, including a real two-client Kestrel HTTP test. Godot chat smoke passes saved-history reload, channel isolation, membership gates and keyboard isolation. Original undock/warp/mine/dock/sell/save-reload smoke still passes. Additional Godot network-panel test sends to an HTTP peer and displays its reply. Graphical preview checked at 1440×900 with readable, non-overlapping panels. The test host was stopped after verification.

Known limits: loopback development host only, temporary unverified display names and eight-hour sessions; no public account authentication, direct messages, mute/report/moderation, unread indicators or history archival yet. Public channels have 200-message read windows. Corporation/Fleet membership provisioning is not implemented. Offline messages are not uploaded on Connect. Do not run the same character save in two simultaneous windows; use separate pilots for this harness. Other flight limitations listed in the initial session remain.

Launch: Launch.cmd as before. Enter opens chat. For shared chat, start Start-ChatHost.cmd, run two windows with separate new pilots, and click Connect in each chat panel. Host console Ctrl+C stops it. Current source checkpoint is in Git.

Next milestone: v0.2 general inventory/refining and an authoritative gameplay command host, extending this tested networking seam. Account/session integration and private-channel membership will precede public chat deployment.

# Initial session — v0.1.0, 27 November 2026

## Delivered

Local playable v0.1 prototype in a dedicated Git repository under G:/Codex. Main menu, character creation and latest-save continuation. One native 3D system with Vesper star, Nacre IV ringed planet, Aster Anchorage station, Cinder Reach asteroid belt, starfield and Wren frigate. Original procedural placeholders throughout.

Flight includes camera orbit/zoom, ship and target selection, overview, click-to-move on a plane, approach, orbit, stop, basic warp and docking/undocking. The HUD exposes target range, status, cargo and credits. Mining consumes a finite deposit, respects cargo/range, and produces ferrite that can be sold only while docked. Character position, cargo, balance, docking state and deposit quantity persist in SQLite. A transactional ledger records wallet changes.

## Files created

- Root: solution, build properties, NuGet configuration, Git ignore, Launch.cmd, README, CHANGELOG and ROADMAP.
- src/Core: C# project and Simulation.cs with content, state, commands, navigation, mining, sales and calculation helpers.
- src/Persistence: C# project and SaveStore.cs with parameterised SQLite transactions, ledger and version protection.
- src/Client: Godot project, .NET project, Main.tscn, Main.cs, stable script UID and data/system.json.
- tests: xUnit project and SimulationTests.cs.
- tools: project-local official engine, setup, launch and test scripts. Engine binaries are not committed.
- docs: preserved master brief, full design baseline, architecture, environment inventory and this report.
- assets/data: documented future categories; src/Simulation, Server and Networking: explicit expansion boundaries.
- builds: test-results/results.trx and preview.png, generated and excluded from Git.

## Verification

`dotnet build src/Client/FracturedDominion.csproj`: passed, zero warnings and zero errors.

`tools/Test.ps1`: passed. 11 tests, zero failed/skipped. Covers full cargo mining/sale loop, rejected remote sale and duplicate sale, persisted balance/cargo, invalid inventory, invalid coordinates, orbit/stop, stale save rejection, non-zero undocked coordinate roundtrip, newer SQLite schema refusal, timestamp progression, resistance calculation and manufacturing arithmetic/validation. Three resistance cases count separately. Skills, combat and manufacturing tests exercise helpers only, not implemented gameplay screens.

Godot headless smoke: passed with exit code 0. Actual scene initialisation, undock, warp to belt, mine, warp home, dock, sell and SQLite reload all completed. Uses an isolated smoke save.

Godot graphical preview: passed on NVIDIA GTX 1660 SUPER / OpenGL Compatibility. Captured the rendered 1440×900 viewport and visually checked that panels fit, labels are readable and ship/belt meshes appear. Corrected initial frigate mesh orientation. Preview uses an isolated pilot/database. Capture explicitly draws before framebuffer readback to avoid intermittent incomplete OpenGL screenshots; this extra draw applies only to preview mode.

Fixed during verification: ambiguous FileAccess C# import; System.Numerics computed Position JSON property overwriting saved coordinate fields. Added an undocked-coordinate regression test. Forward SQLite schema versions are refused without rewriting the version.

## Known limitations and remaining risks

No observed build failures or runtime errors in final verification. This does not establish a bug-free release. No collision avoidance; ships can pass through celestial geometry. Warp is straight-line accelerated travel. Selection uses projected centres, not mesh collision picking. Mining has no laser animation or audio. Belt exhaustion is permanent for that pilot; no regeneration yet. Each pilot currently has a separate local resource state.

No production multiplayer or authentication, general inventory, refining gameplay, fitted modules, combat, market order book, skill queue or planetary features. Currency settlement is atomic for the single local writer; multi-session concurrency and idempotent distributed economic commands are future work. Latest pilot resume is implemented; a multi-pilot selection screen is not. Creating a pilot preserves existing rows.

UI is scaled from a fixed design canvas; no reflow or remappable controls. A forced process kill may lose up to five seconds of movement/mining. Resuming cancels active navigation/mining and restores the ship stopped. No standalone Windows export or installer; use included engine launcher. Export templates, packaged licences and release signing remain a distribution milestone.

## Technical decisions

Pinned Godot 4.5.2 .NET, net8.0 libraries and GL Compatibility. Shared simulation has no Godot dependency. JSON defines system/balance data; SQLite stores versioned snapshots plus wallet ledger. Guid character identity, stable content IDs and integer credits. Keep networking/service directories documented without speculative service implementations. Future authoritative host and network abuse tests start at v0.2/v0.3, long before v0.11. PostgreSQL remains a future adapter.

All source and configurable build caches remain in this G: project; existing projects and the Documents junction were untouched. Git repository includes a source checkpoint; generated caches, database saves, engine and build outputs are ignored.

## Launch and next milestone

Double-click Launch.cmd. Enter a pilot name, Create New Character, U to undock, select Cinder Reach, W to warp, M to mine, select Aster Anchorage, W to return, D to dock and X to sell. Esc saves to menu; Continue restores the latest pilot.

Next: v0.2 inventory/refining and first headless network host. Prioritise item/transfer invariants, versioned content validation, migrations/backups, resource regeneration policy and a two-client command harness before broadening content or starting combat.
