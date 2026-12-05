# Ship fitting, HUD, damage and automatic persistence — v0.1.3

v0.2.1: inventory displays mixed Ferros/Copper/Tin cargo using one shared capacity; individual asteroid reserves persist. Docked online pilots can hand over one unequipped module through TRANSFER EQUIPMENT; identity moves atomically between accounts and survives reconnect. Fitted modules cannot be transferred. Online fitting/market/mining remain disabled. The following sections describe the original offline fitting slice; current multiplayer scope is in MULTIPLAYER_TEST.md.

HUD update v0.1.5: the original bars/list described below have been replaced by bottom-centre defence arcs, capacitor segments, speed/thrust and grouped module dials. Exact current/max values and module details are available on hover; green rings use the real cycle clock and labels follow remapped keys. Fitting/ownership/damage/energy rules remain in effect. See [flight controls](FLIGHT_CONTROLS.md).

Implemented from the user's equipment/HUD request and follow-up preference for automatic saving. This is the first operational fitting and energy/combat slice; full hostile AI and online flight remain future milestones.

## Equipment and ownership

The Wren has two shared mining/weapon hardpoints, one shield slot, one armour slot, one propulsion slot and one engineering/capacitor slot. Every installed or stored module has a unique GUID and a stable type ID. Six starter fitted items plus eight spares are supplied once per pilot. Twelve types provide alternatives: Miner I/II, pulse laser/railgun, shield booster/extender, light/heavy armour, ion/cruise propulsion and capacitor battery/recharge coil.

The fitting screen [I] lists installed slots, compatible owned hangar items, reactor/computing use, capacities and selected-module characteristics. Installing removes exactly that owned item from the station hangar. Replacing returns the old module; removal returns it without destroying or duplicating it. Both require docking. Inspection is available in flight, but modification/repair controls are disabled. The simulation also rejects in-space refits, incompatible slots, foreign IDs and power/CPU overflow independently of the screen.

Wren budgets: 70 MW reactor power and 60 computing units. The initial fit uses 54 MW/50 CPU. An advanced miner is legal in the initial mining slot; combining it with a railgun can exceed the budget, requiring other fitting compromises. Rejection preserves the complete inventory/fit graph. Capacities update immediately after a valid fit; current hit points/energy are preserved and clamped, never refilled by swapping modules.

## HUD and use

The ship-condition panel shows shield, armour, hull and capacitor as coloured bars with labelled values and percentages. The equipment panel shows six module names and OFF/ON/PASSIVE/EMPTY state; click or press 1–6 to toggle an active module. Empty slots open fitting. Passive plates, extenders and engineering modules need no activation.

Select Cinder Reach and press M to start/stop all fitted miners, or use individual hardpoint controls. Mining requires range, available ore, cargo capacity and a fitted miner. Multiple miners contribute their own yields and energy costs. Select Training Target near the station, press T to acquire a lock, then activate a fitted weapon to fire. See [targeting](TARGETING.md). It is the only supported combat target in this version and patrols and returns fire after being attacked. Training fire damages all defence layers but ceases at one hull point. Reset Target restores its 350 hull, clears aggression and releases your lock while nearby.

Fitted hardpoints, armour plates, engines and support pieces appear on the 3D ship. Mining beams, weapon pulses and an active shield-booster bubble reflect actual simulation activity. These are procedural placeholders. Timed targeting and visual turret aiming are implemented in v0.1.6. Ammunition consumption, tracking accuracy, firing arcs and obstruction remain future work.

## Defence and energy rules

Base hull: 160 shield, 180 armour, 220 hull, 240 capacitor, 5 capacitor/s recharge and 2 shield/s recharge. Starter equipment makes shield 200, armour 220 and capacitor 340. Damage consumes shield first, then armour, then hull; there are no fitted resistances yet. Armour/hull do not regenerate. Zero hull disables navigation and modules through the core simulation; ship destruction, wrecks and recovery are later features.

The HUD's Test Hit applies 80 non-lethal damage to the player's undocked ship for inspecting damage layers. It is blocked during jumps and cannot reduce hull below one. This is an explicit training action, not an ambient hazard. Dock and use Station Repair & Recharge in fitting to restore all layers and energy. Price is ceil(total missing defence points / 4) credits; capacitor recharge is included. Insufficient funds rejects the whole repair. Wallet changes and condition are persisted in one existing snapshot/ledger transaction.

Mining cycles charge their module energy cost before granting ore. Weapons charge before damage. Shield boosters charge before repair. Propulsion prepays a cycle when activated and at subsequent cycle boundaries, preventing free boost through rapid toggling. An empty main propulsion slot retains slow manoeuvring thrusters at 35% base speed, allowing local recovery/docking. Heavy armour reduces speed; cruise drives increase it; active propulsion multiplies fitted speed. Passive capacitor alternatives trade capacity for recharge.

Jump charging consumes 40 capacitor immediately and turns off active modules. Cancelling a charge does not refund that energy. Capacitor still recharges during travel. Low energy rejects a jump. All active modules stop when energy or required target/range/resources are unavailable; balances never go negative. Each module cycle is processed in stable slot order. Stop halts engines and active modules. Docking also deactivates all modules.

## Persistence and autosave

There is no manual Save button. Character creation, commands, fitting/removal and repairs save immediately. Ongoing energy, defence, movement and mining changes save every five seconds. Returning to the menu and normal window close also save. The equipment HUD shows Saving / last successful save time; failed writes leave a retry/error indicator and are retried by subsequent autosaves. Local synchronous saves may complete before the Saving label renders for a frame.

CharacterState gains optional ShipState, which contains an independent schema version, slot map, hangar instance list and current defence/capacitor values. Character/SQLite schema remains v1. Missing ship state on older pilots initialises the pack once, then the immediate autosave persists it. Repeated loads preserve exactly the same IDs. Duplicate IDs, unknown modules, illegal fitting or invalid condition values fail validation rather than silently granting replacements. Content schema is v3 and defines all hull/module values.

Module activations, cycle clocks and the practice target are session state; loading starts modules off. No offline mining, passive recharge or weapon fire is simulated. A forced process termination can lose the latest five-second interval of ongoing local simulation. Immediate fitting changes are already committed.

The current prototype remains local SQLite authority. The online version must use authenticated server-owned commands, inventory/wallet transactions and durable state; it must never trust a client save snapshot. The autosave-only player experience will remain, while the storage owner moves to the gameplay service. Loopback network chat is separate and does not yet share ships or inventory.

## Verification and next steps

88 automated tests pass across the current prototype. Equipment coverage includes one-time legacy initialisation, identity conservation, invalid/foreign/in-space fits, budget rollback, no free healing/energy, capacity clamping, layered damage, disabled hull, different mining yields, capacitor starvation, weapon target/range/cost, shield booster, prepaid propulsion, jump energy, atomic repairs, SQLite reload and corrupt identity/catalog rejection.

Godot smoke operates the real fitting controls, installs/removes/reinstalls, checks immediate SQLite saves and HUD changes, verifies keyboard/chat focus isolation, applies damage, fires at the dummy, checks periodic capacitor autosave, docks and repairs. It then runs the existing chat/jump/mining/selling loop and checks the exact wallet result after reload. Graphical captures builds/fitting-preview.png and builds/ship-hud-preview.png were reviewed at 1440×900; regenerate with --preview-fitting or --preview-hud.

Remaining work: general item stacks/transport, refining, authenticated gameplay authority and server-owned persistence, then hostile AI, typed damage/resistances, ammunition, wrecks and broader fitting content. Station hangar is currently implicit to the one station, and only one Wren is owned per character.

Station update v0.1.9: the docking menu opens fitting alongside market and inventory. Bought modules arrive as owned station-hangar items and appear in compatible fitting choices. Remove fitted items before market sale. Tab opens inventory in flight for inspection. See [station guide](STATION_MARKET_INVENTORY.md).
