**3 December combat refinement:** Pirate-Test.cmd now offers close target tracking, clear-space staging, range-aware pursuit, smoother pirate turns, readable shield impacts and range/readiness feedback. Start outside detection, Approach, lock inside 750 km, then activate Guns. See [the playtest report](docs/COMBAT_PLAYTEST_2026-12-03.md) for complete fight footage, checks and remaining limits.

# Fractured Dominion

Character skills are now available through **K / Character Skills** in offline play and the online test. All 362 source skills are listed with their original ranks, prerequisites and bonuses. Train levels I–V, edit the persistent queue, explore dependencies and calculate times. **Skills-Test.cmd** opens a separate saved test pilot. See [character skills](docs/CHARACTER_SKILLS.md) and the [complete sections 1–8](docs/SKILL_TRAINING_SECTIONS_1_TO_8.txt). Ship mastery certificates and future profession gameplay remain described design work, not completed features.

**0.2.2 pirate combat:** double-click **Pirate-Test.cmd** or choose **PIRATE COMBAT TEST** on the main menu. Fly the existing Sentinel against a basic Marauder NPC which attacks unprovoked, changes strafe/height, makes attack runs and attempts to outrange your fitted guns. Lock with T, fire with 2, boost with 5; V then A uses tactical pursuit. The test has its own pilot save, combat camera and restart button. Normal offline play and the local online host also contain the pirate. Restart an older gameplay host before connecting: wire protocol is now **4**. Ship, station and solar-system art production is paused at the owner's request.

Live Windows playtest: the operator used the actual game's mouse controls to lock, pursue, fire and boost. The final uncut 43.67-second recording, `builds/pirate-full-fight-corrected.mp4`, includes setup, a complete fight and victory. The pirate fired 18 shots; the Sentinel fired 13 and retained all 220 hull. The earlier 73.6-second recording `builds/pirate-full-fight.mp4` includes the first camera/import issue, subsequently corrected. Station LOD1/2 had an 80x conversion applied twice; the importer now corrects this known defect, with all three LOD bounds validated in Godot. This is a basic combat slice, without loot, bounties, persistent NPC state, firing arcs or weapon tracking accuracy.

**0.2.1 immersion and multiplayer validation:** run **Belt-Test.cmd** for an isolated pilot who jumps inside a field of selectable Ferros, Copper and Tin asteroids. Closer camera, shared space environment and PANELS +/- are ready to review. See [playtest and visual evidence](docs/IMMERSION_PASS.md) and [multiplayer checklist results](docs/MULTIPLAYER_VALIDATION.md). Station geometry remains a scale blockout; ships remain unapproved development art. Mining/market are offline; online supports docked equipment handoff. Use Stop-GameHost.cmd before Two-Players.cmd if a previous host is still running (protocol 2).

Creative baseline: [complete master design v1.0](docs/GAME_DESIGN_DOCUMENT.md). Read [current assessment](docs/DEVELOPMENT_PROGRESS.md), [immediate roadmap](docs/ROADMAP.md) and [project instructions](AGENTS.md) before further development. Prototype 0.2.1 includes manual/tactical flight, saved control remapping, a compact ship HUD and timed target locking with linked overview/world selection. All current ship art remains unapproved; one Sentinel must pass creative review before further fleet production.

Original Godot 4 .NET / C# science-fiction sandbox prototype. Native 3D spaceflight, jump travel, mining/selling, modular ship fitting, damage/capacitor HUD and channel chat. Progress saves automatically. A loopback chat host can connect multiple game instances on this PC. The separate local multiplayer test now supports password-backed accounts, host-owned flight/combat saves and two pilots exchanging fire in one shared system.

## Launch on Windows

Double-click **Launch.cmd** in this folder. It builds the C# projects and starts the game. The project-local Godot .NET engine is already installed for this session. Requires .NET 8 SDK or newer with net8 targeting support. First package restore needs internet access.

If cloning source elsewhere, run `powershell -ExecutionPolicy Bypass -File tools/Setup.ps1` first to download the pinned official Godot 4.5.2 .NET engine. For the editor: `powershell -ExecutionPolicy Bypass -File tools/Launch.ps1 -Editor`.

For immediate flight practice, double-click **Flight-Test.cmd**. It starts an already-undocked test pilot in a separate save database. See the [flight controls guide](docs/FLIGHT_CONTROLS.md).

## Two-player login and combat test

Double-click **Two-Players.cmd**. It starts the local gameplay host and opens two game windows. Create a different test account in each window (password at least eight characters), then **Undock** both. Select the other pilot in the overview, **T** to lock, wait for acquisition, then **2** to fire. Both windows see the same ships, movement and damage. Focus Selection helps frame the opponent; Test Recovery restores a disabled/docked pilot at berth.

The host saves online pilots separately in "saves/multiplayer/accounts.db". Use **Log Out** to release a login, and **Stop-GameHost.cmd** for a saving shutdown. **Start-GameHost.cmd** offers a visible host console. This first test is for two windows on this PC; online station trading/refitting/mining/chat integration and internet hosting remain ahead. Existing offline pilots and features stay available through Launch.cmd. See the [two-player guide](docs/MULTIPLAYER_TEST.md).

## Inspect the new ship assets

Double-click **Inspect-Ships.cmd**, or choose **SHIP INSPECTION HANGAR** in the game menu. Orbit with right-drag and zoom with the wheel. Select ships/factions, lighting, engine illumination/exhaust, independent turret motion, LODs, wireframes, collision proxies, paint colours and scale references.

This asset milestone provides a revised Sentinel and 35 first-pass procedural fleet drafts, with editable Blender sources, embedded-texture GLBs, PBR maps and multi-angle renders. They require artistic review before final approval. The revised Sentinel visual replaces the starter hull while the existing prototype fitting/balance remains separate. See [ship design bible](docs/art/SHIP_DESIGN_BIBLE.md), [asset register](docs/art/ASSET_REGISTER.md), [pipeline](docs/art/ASSET_PIPELINE.md) and [production report](docs/art/PROGRESS_REPORT.md). Preview sheet: `assets/previews/priority-review.png`.

## Flight loop

1. Enter a pilot name and choose Create New Character, or Continue Saved Character. Docked pilots open station services: fitting, market, inventory and undock.
2. Press **U** to undock into manual flight. Try W/S thrust, A/D strafe, Q/E roll, R/F vertical thrust, right-mouse steering and Space braking. **V** switches to tactical mode. Select **Cinder Reach**, then **J** to jump.
3. At arrival press **M** to activate fitted mining lasers. The starter miner fills 30 ferrite in about 24 seconds; fitting two or a higher-yield miner changes output and energy demand.
4. Select **Aster Anchorage**, press **J**, wait for arrival, then **D** to dock.
5. Press **X** to sell. A full cargo earns 720 credits. Repeat or press Esc to return to menu. Progress saves automatically.

| Control | Action |
| --- | --- |
| V / C / B | Manual/tactical mode / chase-orbit-mounted camera / flight assistance |
| W/S · A/D · Q/E · R/F | Manual forward-reverse / strafe / roll / vertical thrust |
| Space / Shift | Manual brake-stabilise / fitted energy-consuming engine boost |
| Left click | Select object/ship; empty-space coordinate orders in tactical mode |
| Right drag / wheel | Manual chase/mounted steering, or orbit-camera drag / zoom |
| A / O / S | Tactical approach / orbit / brake-stop; S cancels a jump charge |
| J / W | Jump in either profile / legacy jump in tactical profile only |
| D / U | Tactical docking / undock into manual flight |
| M / X | Start/stop fitted mining lasers / sell docked ore |
| I | Open/close ship fitting; refit while docked, inspect in space |
| Tab | Inventory: docked services or an in-flight cargo/equipment window |
| T | Lock selected object / cancel acquisition / release its existing lock |
| 1–6 | Toggle installed active module in the corresponding HUD slot |
| F / F10 | Tactical selection focus / open saved control remapping |
| Enter / Esc | Focus chat / leave typing, close fitting, or return to menu |

Overview buttons provide selection at any distance. Commands report invalid state/range in the HUD. The station-to-belt distance is roughly 39,000 km; the planet and star are farther out. Local navigation is limited to 1,500 km per order (targeted manoeuvres measure from the target surface), so use Jump Drive for travel between destinations.

The drive charges for 2.4 seconds, crosses a three-second tunnel and plays a 0.8-second arrival effect. A four-second recharge follows. Watch the drive status/progress bar. Stop cancels during charging; committed transit must finish. Charging rings, moving streaks, tunnel rings, camera/FOV changes and arrival shock rings are original native 3D effects. The normal scene is hidden while in the tunnel. Existing pilot saves remain compatible.

## Ship equipment and condition

Press **I** at the station. Select a slot, choose a compatible owned hangar item and click Install. Remove returns equipment to the hangar; replacing also returns the previous module. Power/CPU budgets and slot compatibility are enforced. The starter ship has a mining laser, pulse laser, shield booster, armour mesh, ion thruster and capacitor battery. Spare miners, railgun, defence, engine and engineering alternatives are supplied once per pilot.

The bottom-centre HUD shows shield/armour/hull arcs, capacitor segments, speed/thrust, active module-cycle rings, passive markers, save feedback and fitting/controls buttons. Missing defence segments turn red; hover readouts/module icons for exact values and details. Damage goes through shield → armour → hull. Shield regenerates slowly; armour/hull need station repairs. Capacitor powers mining, weapons, shield boosting, fitted boost and jump charges. Modules stop when energy is insufficient. Click an icon or use its shown key; passive modules do not need activation. Mining needs the belt selected; guns need the training target locked and within weapon range.

To try weapons: undock, select **Training Target** in the overview, press **T** or **Lock Target**, wait for **TARGET LOCKED**, then press **2** for the starter pulse laser. Approach if outside weapon range. The top-centre card shows acquisition, distance and target hull. Cyan marks selection in space and the overview; green marks the locked target. Selecting another object preserves the firing target. Release Target Lock stops weapons. See the [targeting guide](docs/TARGETING.md). The target patrols in three dimensions and returns fire when attacked. Orange shots damage shield, armour and hull; training fire stops at one hull point. Retreat beyond 160 km or jump away to escape. Reset Target restores it, clears aggression and releases your lock. **Test Hit · 80** applies non-lethal damage to your ship so you can inspect all damage layers; it bottoms out at one hull point. Dock, open fitting and use **Station Repair & Recharge** to restore condition for the displayed credit fee. This is a training setup, not full NPC combat.

Combat now has muzzle/impact flashes, hit confirmation, incoming-fire direction, layer-specific impact sounds and low shield/capacitor/hull warnings. Click **AUDIO** beside Reset Target for saved volume, mute and warning-sound controls. Muting keeps visual warnings active. See the [combat feedback guide](docs/COMBAT_FEEDBACK.md).

Fittings, hangar items and ship condition persist. Older pilots receive the starter equipment once when first loaded by this version. Fitting in space is read-only. See docs/SHIP_FITTING.md for module/capacitor rules.

## Docking, market and inventory

Docking opens **Aster Anchorage / Station Services**. Choose **Ship Fitting**, **Market**, **Inventory** or **Undock**. View Ship closes services while staying docked; the HUD Station Services button reopens them. The market buys and sells ferrite plus mining lasers, weapons, shields, armour, drives and energy modules. Select an item and quantity to see the totals before trading. Bought modules arrive in the station hangar; fitted items must be removed before sale. Ore uses ship cargo capacity. Transactions save automatically.

Press **Tab** or click **Inventory** in flight to see cargo, fitted gear and separate station hangar stock. It is inspection only in space; the game keeps running. Tab is remappable in Controls. See the [station/market/inventory guide](docs/STATION_MARKET_INVENTORY.md).

## Automatic saving

There is no manual Save button. Character creation, commands, fitting/removal and repairs save immediately. Ongoing flight, damage, mining and energy state save every five seconds; leaving to the menu or closing normally also saves. The HUD reports the last successful save and persistent retry/error status if a write fails. Local synchronous writes may be too quick to display the intermediate Saving message for a whole frame.

This prototype writes to project-local SQLite. In the online version, the authenticated authoritative server will own progression and persistence; clients will not upload trusted character snapshots. That server migration is still ahead. A forced termination can currently lose the latest five-second interval of ongoing simulation.

## Chat

The bottom-left comms panel has **Local, Global, Trade, Help, Corporation, Fleet and System** tabs. Press Enter or click the composer, type up to 400 characters and press Enter/Send. Flight hotkeys are ignored while typing. Esc leaves the composer. System is a read-only flight log. Corporation and Fleet show a membership requirement until those gameplay systems exist.

By default, chat is an explicitly labelled **offline preview** with saved per-pilot history. It does not invent other players or broadcast offline messages later.

To test shared chat:

1. Double-click **Start-ChatHost.cmd** and leave its console running.
2. Launch the game in two windows; use separate new pilots so their flight saves remain separate.
3. Click **Connect** in each comms panel. Messages in the same public channel are now shared, normally within about a second.
4. Click Disconnect to return to offline history. Close the host console or press Ctrl+C there to stop it.

This first host binds only to `127.0.0.1:5187`. It is a development harness for this PC, with temporary session identities, not public account authentication. No firewall changes or public server setup are needed. Shared chat history is saved in saves/chat-host.db; offline chat and flight notices use saves/chat-{pilot-id}.db. Flight, ore and wallets are still local to each game window.

## Build and test

`dotnet build src/Client/FracturedDominion.csproj`

`powershell -ExecutionPolicy Bypass -File tools/Test.ps1`

Automated tests cover authenticated shared movement/combat, session ownership/replay/timeout/recovery/persistence, station-market ownership/capacity/credit/rollback rules, applied-damage/source feedback, training patrol, return-fire range, retreat, reset, non-lethal ceasefire, disabled opponents, timed target acquisition, lock loss/replacement, weapon gating and flight acceleration/braking/inertia/rotation, shared tactical/manual limits, tick partitioning, saved orientation, speed/boost, input validation, module cycles and the existing fitting, inventory, damage, energy, jump, economy, SQLite and two-client chat rules. Godot smoke checks input actions, cameras, mode switching, remapping, manual pose autosaves, chat/fitting/controls isolation and the full jump/mining/dock/sale loop. Test reports are generated in builds/test-results. No Windows standalone export is provided; Launch.cmd runs through the included engine.

For the additional Godot network-panel check, start the chat host, then run `tools/engine/Godot_v4.5.2-stable_mono_win64/Godot_v4.5.2-stable_mono_win64_console.exe --headless --path src/Client -- --chat-network-smoke`. This sends test messages to the development host using a separate test pilot.

## Storage and source

Save database: `saves/dominion.db`. Latest saved pilot is resumed; older pilots remain in the database. Smoke and visual checks use separate saves. Normal close and Esc save immediately; periodic autosave is every five seconds. Mining does not progress offline.

Jump cooldown is saved and counts down while playing, including while docked. Reloading a save cancels active travel: before arrival the ship is still at departure; after arrival it is at the destination. Cargo and credits remain intact. The prototype does not resume the visual tunnel after loading.

`src/Core`: renderer-independent simulation and chat authority. `src/Persistence`: SQLite transactions, wallet ledger and chat history. `src/Client`: Godot scene, input, HUD and chat panel. `src/Networking`: local/HTTP chat transports. `src/Server`: ASP.NET Core loopback chat host. `tests`: xUnit plus actual HTTP integration. `data` and `assets`: expansion categories. `docs`: design, architecture, original brief, environment and session report. Engine, dependencies, saves and generated files stay local and are excluded from Git.

## Current limits

Normal play remains the offline station/mining/trading prototype. The separate online test shares flight, locking and PvP damage through the local gameplay host. Weapons currently target a practice drone; one simple training opponent only; no broader hostile AI, wrecks, ammunition inventory, market order book, manufacturing gameplay, refining, online station/economy integration, full ambience/music, collisions, planetary mode or final art. Chat is networked only through the optional local development host. Belt has 500 ore and does not yet regenerate. A new character has an independent local belt state. UI uses fixed design positions scaled to the window; keyboard bindings are remappable, while HUD layout is not yet freely configurable. See docs/SESSION_REPORT.md for verification and next work.

Design: docs/GAME_DESIGN.md · Technical boundaries: docs/ARCHITECTURE.md · Release gates: ROADMAP.md. Engine source/download: https://github.com/godotengine/godot-builds/releases/tag/4.5.2-stable . No proprietary game assets or code are included.
