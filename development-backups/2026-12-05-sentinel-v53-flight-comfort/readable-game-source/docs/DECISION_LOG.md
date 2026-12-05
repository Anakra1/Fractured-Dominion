## 4 December 2026 - Use owner-supplied Sentinel SC741 v53

Owner requested the newest Sentinel from the folder. Preserve the source and prior approved Hybrid R01; adapt and publish v53 as the shared player visual at the existing 80 m length. Preserve gameplay stats and saves. Retain full close-up geometry with reduced distant LODs; further fleet optimisation and provenance confirmation remain separate work.

## Owner-directed 200× station integration — 29 November 2026

Replace R03 with the assembled station_armed_200x source, including the provisional weapon models. Preserve the full chosen physical size (2,120km outer ring), existing ship dimensions and normal sublight speeds. Use interior-entry berths near the huge hangar mouths; move intersecting compressed-system locations clear. Additive layout4 migration preserves owned state; protocol7 prevents old geometry clients joining new hosts. No unrelated AI/balance expansion. See art/ASTER_ANCHORAGE_R04.md.

# Decision log

## Exact character skill catalogue — 28 November 2026

Retrieved the complete eight-section specification from the user's Code A PC Game chat, rather than replacing its missing/truncated parts with an invented list. Preserve original JSON/text alongside a reproducible compiler and 362-entry data catalogue. All entries are currently available without data pads, with their prerequisite chains still enforced; the queue supports all five levels so those chains can be reached. Keep a 100-level queue and real individual rank-scaled durations. Online authority uses host UTC; presentation clients do not run catch-up even on initial construction. Gameplay wire protocol is 5.

Keep numerical effects tied to existing applicable mechanics. Retain qualitative/future unlocks without claiming those entire professions are implemented. Section 7 supplies mastery bands but no per-ship role requirements: do not fabricate certificates or silently equate skill V with ship mastery. Await the user's forthcoming handover for those specific requirements. Do not resume asset production.

## Visual benchmark clarification — 28 November 2026

User supplied the downloaded EVE monuments/landmarks tour as the required look/feel benchmark. Sampled local-video review and timestamped observations are recorded in docs/art/VISUAL_REFERENCES.md. Prior environment work is a functional blockout, not an acceptable finished visual standard. Judge original station/ship environments by authored silhouettes, detailed materials, coherent lighting, layered backgrounds, inhabited scale and moving-camera views. Retain all previously requested MMO scope; this visual reference does not prove engine/server capacity and does not approve existing art.

## Current checkpoint — v0.2.1

- Follow the user's three priorities: validate authority, improve one representative environment/ship view, refine flight/combat. Preserve the one-Sentinel approval gate.
- Belt arrival is inside a clear pocket with discrete selectable ore rocks. Ferros/Copper/Tin are provisional names; ferrite/copper/tin IDs persist. Stocks remain per offline pilot until a shared authoritative resource ledger exists.
- Station radius 180 and planet radius 9,000 are compressed-scene defaults, not final physical dimensions. Training return-fire range is now 220 to retain interaction outside the enlarged station; previous 160 is historical.
- Original procedural environment provides scale review. Station remains visibly blockout-quality; no finished art or external asset use is claimed.
- Protocol 2 rejects stale geometry hosts. Docked module handoff moves one existing identity with both saves in one transaction. Online market/mining/refitting remain ahead.
- Responsive viewport and panel collapse retain the circular HUD; freely movable/resizable UI remains future work. Evidence: IMMERSION_PASS.md and MULTIPLAYER_VALIDATION.md.

## User-established direction — 28 November 2026 review

- Complete supplied master design v1.0 preserved as `GAME_DESIGN_DOCUMENT.md`; future work consults it and relevant domain documents through project `AGENTS.md`.
- Original persistent classless space sandbox, connected economy/logistics and fully playable planetary RTS. Non-combat professions must remain viable and strategically important.
- Immediate emphasis: enjoyable third-person manual flight plus tactical control on one movement model, then a complete small mining/trading loop. Preserve working systems.
- Art quality gate: one original TCD Sentinel must receive creative-director approval before fleet production continues. Existing model/import validation does not count as approval.
- Supplied EVE HUD screenshot establishes functional grouping/bottom-centre placement. Supplied ship images establish industrial mass, structural depth, integrated detail and faction-specific references. Create original assets and UI rather than copying protected designs.
- Automatic saving remains the agreed UX; future online persistence belongs to the authoritative server.

## Temporary technical defaults, not creative approvals

- v0.2.0 multiplayer: separate local test accounts and host-owned saves; loopback gameplay host on 5188, 30 Hz authority and about 20 Hz snapshot polling. Shared Core flight/combat, one Vesper test system, 16-session safety cap, 0.4-second input lease, 20-second silent-session cleanup. Disabled pilots can recover freely at berth for testing. These are development defaults, not final scale, death, security, logout or transport rules. Online station commerce/refitting/mining/chat integration remains ahead; existing offline features are preserved.
- v0.1.9 commerce: one Aster Anchorage NPC shop with unlimited prototype supply and data-defined buy/sell spread. Modules deliver to the existing station hangar; ferrite uses the existing ship cargo stack/capacity. Sales exclude fitted identities. In-flight inventory is inspection; remote hangar display does not transport goods. Station/module transport and the full regional player market remain future scope.
- v0.1.8 feedback: original synthesised combat palette at 65% default level, with saved mute/volume and optional warning audio. Visual shield/hull warnings start at 25%, capacitor at 20%, clearing ten percentage points higher; audio repeats at most every eight seconds. Camera-relative hit direction uses reported damage sources. This is presentation feedback, not an accuracy or full audio-simulation system.
- v0.1.7 training opponent: bounded patrol near its home, first player hit provokes return fire, 160 km range, 24 damage per two seconds. Fire goes through normal defence layers but stops at one hull point to preserve retreat/repair in this training slice. This does not settle future real-combat destruction/recovery rules. No rewards, loot or pursuit into distant mining areas are added.
- v0.1.6 targeting: one session-only sensor lock, 1.2-second acquisition and 750 km sensor range using compressed prototype units. Explicit locking is separate from selection; weapons require the completed lock. Known objects may be informational locks, while only the practice target supports damage. These are tunable defaults, not permanent combat restrictions.
- Godot 4.5.2 .NET, C# net8 libraries, Compatibility renderer; project-local SQLite and optional loopback chat host.
- Existing numeric balance, fitting slots and compressed distance presentation are prototype defaults. Existing tactical key bindings must coexist with a future explicit manual profile until a documented migration.
- Current 36 ship models and 21 component assemblies are development assets. The revised Sentinel remains unapproved and above the provisional frigate geometry target.

## Open decisions / next review

- 29 November 2026: after approving the Sentinel, the owner requests station visual refinement, then explicitly directs a much larger structure with internal docking, upper central control tower and lower living/market/storage areas. R03 uses a 3x construction conversion, enlarged clear internal bays and real Core-owned docking waypoints; the Sentinel remains 80 m. Existing exterior yards remain manufacturing areas. Station approval is pending; general tactical-camera angle work is deliberately deferred. No walkable interior, production-job capacity or general collision-avoidance implementation is implied.

- 29 November 2026, subsequent owner review: **Sentinel Hybrid R01 approved as the first ship**. Owner explicitly requests gameplay integration and permits later adaptation. Runtime catalogue now selects this version; original production source is preserved. `Sentinel-Test.cmd` provides an isolated manual-flight pilot and close camera outside station geometry. Broader AI changes await the user's incoming code/reference. This approval supersedes R01's earlier pending status; it does not approve the rest of the fleet.

- 29 November 2026: owner authorises the Asset Studio V2 first proof. Build one separate Sentinel candidate and an isolated Godot inspection app, with no gameplay asset replacement. Downloaded military hulls rejected after rendering; original structural construction plus selected licensed mechanical parts is the documented fallback. No fleet/station production until the one-ship art gate is met. Studio Preview 0.2 exposes working-copy import while broader Studio features remain deferred. R01 is functional but below concept finish and above the geometry target; no creative approval inferred.

- 28 November 2026: stop ship/station/solar-system artwork and prioritise a playable basic pirate, as directly requested. Reuse existing Sentinel; add no authored art production. One world-owned NPC uses the same controller offline and on the host. Protocol 4 adds public pirate snapshots without inserting NPCs into the player roster. NPC state resets with the world/server; loot, rewards and production death/insurance remain unimplemented. Offline zero-hull recovery is free and explicitly labelled test recovery.
- Temporary pirate balance: detection 800, guns 650, damage 16 every 1.8 seconds, cruise 30, short burst 46, defence 80/90/150, leash 2,200. It attempts to sit beyond shorter player guns but within its own range, and weaves against longer-range fits. These compressed prototype distances and values are reversible playtest defaults.

Implementation checkpoint v0.1.5: local manual/tactical dynamics, chase/orbit/mounted cameras, compact flight HUD and separate saved keyboard profiles are now functional and tested. Default bindings/handling are temporary technical choices, not final creative approval. The first isolated flight test uses a separate pilot database. Review actual handling before adding more menus or resuming fleet art.

- Sentinel silhouette/proportions and subsequent production-quality art: owner review required at the one-ship gate.
- Manual flight feel, unit scale, thrust/assistance defaults, mode transitions and key remapping: prepare a playable demonstration; record measured/tuned defaults.
- Final HUD artwork, heat/energy prioritisation, insurance/asset recovery, monetisation and permanent restrictions are not settled by this document.
- VPS sizing/budget and universe content counts are planning targets; no provider or player capacity is proven.

- 3 December 2026: owner requests completion of the rolled/vertical camera and directional-control fix. External cameras use a stable world horizon; mounted view follows the hull. External lateral/vertical thrust and pitch/yaw use screen axes, converted into existing authority-owned ship-local inputs; forward/reverse and explicit roll remain ship-relative. Manual/tactical profiles and gameplay statistics are retained. These handling defaults are reversible and require owner playtesting. Wide combat framing prioritises keeping both ships clear of HUD panels; camera collision avoidance and close target-relative framing remain unresolved.

- 3 December 2026: owner prioritises a hands-on Sentinel/pirate combat session. Preserve approved assets and existing game systems. Reversible encounter defaults now use a close target-tracking camera, 72% of the shortest fitted weapon range for pirate pursuit/orbit, a forward pirate firing cone and an initial safe detection-range gap. This is a playable combat refinement, not approval of new art or production weapon balance. Evidence: COMBAT_PLAYTEST_2026-12-03.md.


## 3 December 2026 — Command Centre player testing

Owner requested ChatGPT launch, keyboard/mouse play, visual feedback, telemetry,
isolated experiments and recordings. Use an explicit, expiring, game-scoped
channel and Godot input events; do not inject desktop input. Keep saves/settings
under each approved session and retain them on restart. Block existing online
accounts/shared chat during isolated tests; a separate multiplayer-host sandbox
is future work. Sampled game-only MP4/JSONL evidence is a bounded development
tool; it is not continuous video streaming or gameplay authority.


## 4 December 2026 — First independent-playtest correctness sprint

Preserve legacy coordinates and the shared 0.15 world-units/metre asset scale;
correct the misleading kilometre labels rather than silently migrate all saves
and rebalance combat. Standardise readout references, with local station berth/
approach and asteroid surface distances. Add authority-owned clearance/departure/
docking states and conservative harbour safety/jump restrictions. Existing saved
characters retain ownership and coordinates. Wire protocol 8 carries navigation
state; host/client must restart together. General collisions, final docking
cinematics/audio, astronomical scale and floating-origin architecture remain
separate work. Approved artwork is preserved.


## 4 December 2026 — Flight comfort following correctness

Normalise mouse input by sample time so offline/online use the same requested
steering rate. Keep authoritative acceleration/turning limits, keyboard profiles
and existing ship balance. Expose bounded client camera/input preferences in
F10, store separately from bindings and isolate them in playtests. Blend external
views, retain a level horizon, and keep mounted/teleport changes immediate until
physical camera avoidance exists. Show actual velocity and a clearly labelled
linear stopping estimate. Preserve approved artwork and normal character saves.
