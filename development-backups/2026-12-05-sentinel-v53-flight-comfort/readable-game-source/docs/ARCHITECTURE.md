# v0.2.0 multiplayer update

The separate [local multiplayer test](MULTIPLAYER_TEST.md) now runs shared Core flight/combat on an authenticated host, with detached snapshots, interpolation and host-owned account/pilot saves. Historical single-player/future-host statements below describe the original baseline; public deployment and shared station/economy services remain future work. Offline gameplay is preserved.

# Technical architecture

v0.1.5 update: [TECHNICAL_ARCHITECTURE.md](TECHNICAL_ARCHITECTURE.md) and [FLIGHT_CONTROLS.md](FLIGHT_CONTROLS.md) describe current flight/render integration. The client now advances local authority in physics updates, with bounded Core movement integration and interpolated ship/camera presentation. `Core/Flight.cs` adds shared manual/tactical dynamics and additive saved orientation; `Client/Main.Flight.cs`, `FlightControls.cs` and the compact `ShipHud.cs` own input/presentation. Source ship GLBs, Blender/GIMP libraries and the inspection hangar supersede older native-only-art statements below. Multiplayer gameplay authority remains unimplemented.

Baseline 1 · 27 November 2026

## Implemented boundaries

`src/Core` is a net8.0 library with no Godot reference. It holds validated content, stable location/module IDs, character GUIDs, commands, navigation/mining/trade, fitting and live ship systems. Equipment.cs defines data/identity contracts; ShipSystems.cs extends the simulation with fit validation, stats, damage, capacitor and module cycles. `System.Numerics.Vector3` crosses the local simulation boundary. `src/Persistence` uses Microsoft.Data.Sqlite and parameterised SQL. `src/Client` owns Godot nodes, meshes, camera, input, HUD and conversion to Godot vectors. No scene computes item ownership, mining yield, damage, energy costs or sale arithmetic.

The local client instantiates one gameplay authority, submits commands and displays results. This is an architectural seam, not a secure network gameplay server. There is no shared flight transport or account authentication yet. v0.1.1 implements separate `src/Server` and `src/Networking` projects for actual loopback chat, with server-resolved channel scopes and identity, HTTP transport and SQLite history. `src/Simulation` remains a reserved expansion boundary. See CHAT.md for the chat protocol and its development scope.

## Authoritative command model

Core commands contain kind, stable target ID and optional destination. Validation checks docking state, target eligibility, range, finite coordinates, capacity and resource availability. Simulation ticks use caller-supplied intervals limited to one second; client caps wall-time catch-up to 0.1 seconds/frame. This intentionally slows simulation under a severe frame stall rather than granting instant travel/mining. No offline mining. Future server uses a fixed tick accumulator independent of rendering.

Production command envelope: protocol version, command GUID, authenticated actor, owned entity, expected aggregate revision, client sequence and payload. Server derives identity from session credentials, validates permissions and ignores client timestamps for rewards. Persist idempotency outcomes; repeat command GUIDs return original outcomes. Per-system authority owns movement and combat; cross-system transfers are explicit handoffs. Start with a single authoritative host before distributing systems.

## Persistence and accounting

SQLite schema v1 stores JSON snapshots in `characters(id,name,state,updated)` and wallet deltas in `ledger(id,character_id,delta,balance,created)`. Snapshot upsert and wallet entry commit in one SQL transaction. Integer credits use checked arithmetic. Entity IDs and snapshot SchemaVersion are persisted. Stale snapshots with a lower revision are rejected. Current single-writer local save model does not provide multi-session concurrency guarantees.

Saves live in project-local `saves/dominion.db`, keeping generated state on G:. Tests use isolated directories and smoke/preview runs use separate databases. The menu resumes the most recently saved pilot; creating another pilot preserves older rows but a character-selection list is future work. There is no manual Save control: normal close/menu exit, commands, fitting/removal and repairs save immediately, and ongoing simulation saves every five seconds. The HUD preserves save-failure/retry feedback separately from gameplay status. A process kill may lose up to five seconds of continuous state. Writes are synchronous local transactions. Database corruption is reported; automatic repair is not attempted.

ShipState is an additive character property with its own schema version 1, fitted slot-to-instance map, owned hangar items and current defence/capacitor amounts. A missing ShipState is initialised once from the content starter pack; subsequent loads validate identities, compatibility, budgets and current/max condition without granting new gear. Active cycles and the practice target are session state. See SHIP_FITTING.md. This local autosave implementation is not multiplayer authority; the future gameplay host will derive authenticated ownership and persist authoritative commands/state, rather than accepting client snapshots.

Forward-version refusal is implemented using SQLite user_version. Before schema v2 add ordered migrations and pre-migration backups. Future PostgreSQL adapter normalises inventory, owners, wallets, orders, blueprints, jobs and ownership claims. Transactions reserve/consume all affected rows together, using optimistic revisions or row locks. Append-only economic journals reference a command GUID with a unique constraint. Never store currency in binary floating point. Use an outbox for committed events; event delivery alone cannot authorise duplicate rewards.

## Content and identity

`src/Client/data/system.json` is the canonical active prototype balance and system definition, shared with tests by output copying. It is content schema version 3 as of v0.1.3, adding hull/slot/module definitions and the training location; the separate character/SQLite schema remains version 1. Locations/types use string content IDs; characters and module instances use GUIDs. Future content layout under `data/` separates types, recipes, skills, factions, missions and systems; compile a validated content pack before shipping. Asset paths, localisation keys and immutable blueprint revisions are separate from runtime entity IDs.

The slice exposes flight speed, jump timings/ranges, hull defence/capacitor, fitting slots/budgets, module effects/cycles, cargo capacity and ore price in JSON. Mining throughput/energy and weapon damage now come from fitted modules. The former warp speed has been replaced by a phased jump drive; the legacy Warp command is an alias. Model construction and Wren appearance remain renderer code. Future skill prerequisites/effects, mission objectives and recipes must not require scene code edits.

## Module growth

| Module | Responsibility and important invariants |
| --- | --- |
| Character/skills | Account-to-pilot ownership; timestamp queue settlement; prerequisite validation |
| Universe/navigation | Seeded generation, spatial queries, legal routes, authority handoff |
| Combat/fitting | Fit budget checks, locks, typed damage, death exactly once |
| Inventory | Stack conservation, capacity, locations, unique instances, ownership |
| Economy | Escrow, price/time matching, integer ledgers, idempotent settlement |
| Industry/blueprints | Input reservation, versioned recipes, bounded copies, timestamp jobs |
| Corporations/factions | Scoped roles, standings, diplomacy, audit records |
| Missions/exploration | Configurable objectives, seeded sites, single reward settlement |
| Stations/planetary industry | Module graph, fuel, jobs, shared ownership and logistics |
| Planetary warfare | Fixed-tick units, terrain/pathfinding, visibility, inventory-backed losses |
| UI/tools | Presentation, input, inspection and content validation; no reward authority |

## Networking development schedule

v0.1.1 establishes the first ASP.NET Core host for scoped chat and real two-client HTTP tests. v0.2 adds a headless authoritative gameplay host and command serialisation contract tests. v0.3 runs two game clients against it, testing ownership, replay, disconnect and invalid coordinates. ASP.NET Core will also host account/session, catalogue and administrative HTTP endpoints where appropriate; high-frequency simulation transport should be measured before choosing reliable datagrams versus WebSockets. Keep administrative services off the gameplay command channel. v0.4 introduces economic concurrency tests before exposing markets to multiple clients. v0.11 scales an already-tested network model.

Snapshots contain tick and revision; clients interpolate remote motion. Prediction may improve local steering but cannot commit mining, inventory or combat. Visibility filters run before network encoding. Maximum command sizes, rate limits and actor permissions belong at the ingress. Never trust a client-reported position, cargo, skill rate or balance.

## Rendering and asset pipeline

Godot 4.5.2 .NET pinned, .NET 8 libraries, GL Compatibility renderer for broad initial hardware support. Native meshes and materials provide all current art. Camera orbits the player; click navigation ray-intersects the horizontal plane and object selection projects target centres. This is not collision picking or obstacle avoidance. Local flight traverses straight lines without collision; jump travel commits a destination after a fixed transit phase rather than traversing intermediate coordinates. Future spatial navigation and combat must use physical radii separate from mesh geometry.

v0.1.2 JumpDriveVisuals reads simulation phase/progress but never changes position or timing. Preallocated ring/streak geometry is reused; camera alignment, FOV and scene visibility are presentation only. A camera far plane of 250,000 units and a following distant starfield cover the enlarged single system. Very large future universes will need system-local coordinates/floating origins. See JUMP_DRIVE.md for validation, persistence and phase semantics.

Blender-compatible workflow: `.blend` sources in assets, reviewed `.glb` exports in client content. Record provenance, poly budget, collision proxies, LODs, sockets and unit scale. No external assets or Blender automation required for this slice.

## Testing and release discipline

xUnit checks the complete core mining/economy loop, capacity, remote sale rejection, duplicate sale, SQLite reload and stale-save rejection, orbit/stop/invalid coordinates, skill elapsed-time cap, scalar damage resistance and manufacturing validation/overflow. Skill and manufacturing tests cover helpers only; those gameplay systems are not implemented.

Godot `--headless -- --smoke-test` exercises scene creation, command wiring, simulation, native SQLite loading and save reload. `-- --preview` renders a separate test pilot and captures builds/preview.png. These checks complement each other: a compilation cannot demonstrate graphics rendering, and a smoke test cannot prove production economy concurrency.

`tools/Test.ps1` runs xUnit (including real HTTP chat integration), builds and runs the Godot chat/input and mining smoke session. The supplemental `--chat-network-smoke` mode validates the actual Godot panel against a running development host. NuGet, CLI home and configurable temporary paths stay project-local. Git ignores caches, engine binaries, build results and saves. `tools/Setup.ps1` restores the pinned official engine. Source code, documentation and content are versioned. No production server, Windows standalone export, CI host or distribution certificate is configured yet.

Commerce v0.1.9: Core/Market.cs validates docked NPC buy/sell transactions, checked integer credits, cargo limits and owned station-hangar identities before mutation. Client station/market/inventory screens display those results and request immediate existing snapshot saves. Snapshot ownership and wallet ledger commit together. This remains local single-writer authority; public/account-scoped idempotent commerce is not implemented. See STATION_MARKET_INVENTORY.md.
