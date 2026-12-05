# Fractured Dominion — Game Design Document

Historical prototype design/implementation commentary. The complete user-supplied [Master Game Design Document v1.0](GAME_DESIGN_DOCUMENT.md), saved 28 November 2026, is now the creative baseline. Use [current assessment](DEVELOPMENT_PROGRESS.md) to distinguish working features from intended systems. Earlier proposed lore, priorities and scope in this file do not override the master design or later user direction.

Design baseline 1.1 · 27 November 2026 · Windows PC · Original intellectual property

The ship-art handover establishes the canonical visual factions: Terran Colonial Directorate (TCD), Aurelian Federation (AF), Varkon Imperium (VI) and Outer Systems Coalition (OSC). Their full roster, palettes and shape rules are in `art/SHIP_DESIGN_BIBLE.md`. The Sentinel is a revised art draft and the other 35 are first-pass procedural models requiring substantial artistic work. Earlier setting names below are legacy prototype lore, not alternative ship-art standards. Corporation/reputation migration and fleet gameplay statistics remain future work.

## 1. Vision and scope

A persistent 3D science-fiction sandbox where independent pilots and corporations turn exploration and extraction into ships, infrastructure and territorial power. Economic logistics connect every battlefield: a planetary factory needs orbital deliveries; an orbital fleet depends on ground resources. Players choose activities freely and can eventually learn all skills.

The delivered v0.1 prototype is a local single-player vertical slice. Sections explicitly marked future define the intended game, rather than imply implementation. The authoritative master request is preserved in MASTER_BRIEF.md. This document resolves a first design baseline; numbers outside the prototype require balancing through playtests.

Player pillars: freedom of profession; meaningful loss; physical logistics; shared ownership; engineering trade-offs; cooperation without forced specialisation; readable strategic decisions. No pay-to-win sales, exclusive paid combat bonuses or payment-gated permanent professions. Monetisation remains undecided.

## 2. Original setting and identity

The ancient transit lattice fractured during the Meridian Cascade, isolating colonies for generations. Reopened routes expose abandoned industrial systems and contested settlement claims. The Dominion is an aspiration among competing powers, not a pre-existing player empire. Ancient ruins belong to the vanished Lattice Architects, whose devices are dangerous and only partially understood.

| Major faction | Outlook | Three NPC corporations |
| --- | --- | --- |
| Aster Compact | Civic federation; regulated trade and navigation | Aster Transit Authority; Nacre Resource Cooperative; Beacon Mutual |
| Helion Directorate | Centralised defence and heavy engineering | Helion Armature; Crucible Dynamics; Sentinel Procurement |
| Pelagic Concord | Habitat autonomy, exploration and life sciences | Pelagic Survey; Deep Current Biologics; Tidemark Logistics |
| Veyr Assemblies | Distributed research guilds and experimental industry | Veyr Instrumentation; Threadglass Laboratories; Mosaic Fabrication |

None restricts player careers or locks technology permanently. Reputation affects agent access, local fees and patrol responses. Standing recovery remains possible. Independent raider groups provide PvE threats without requiring hostility to all four factions.

The prototype takes place in Vesper, at Aster Anchorage near Nacre IV and the Cinder Reach ferrite belt. The flight hull now uses the original TCD Sentinel production-candidate GLB. Its existing starter fitting/balance remains prototype data, separate from the graphical model. Editable Blender sources, layered GIMP material libraries and a dedicated Godot inspection hangar support art production. Surface grain includes verified CC0 ambientCG Metal037; see the asset provenance record.

## 3. Player journey and progression

Create a named pilot, receive a Wren frigate and 1,000 credits, and begin docked. Learn target selection, undocking, warp, mining and trading in a short local loop. The prototype has no combat threat and no replacement ship cost. Future onboarding adds optional agents introducing fitting, manufacturing, scanning and fleet cooperation.

Longer loops: explore a signature and sell coordinates; mine resources and manufacture modules; accept a courier contract and arrange escorts; form a corporation and develop a station; supply a planetary war; register a proprietary hull design and licence production. Every loop must remain accessible through ordinary play.

Future destruction consumes ships, installed modules and a probabilistic portion of cargo. Wrecks contain surviving loot and salvage. Skills are retained. Starter recovery grants a modest utility hull, avoiding a total progression dead end without replacing valuable fittings. Insurance is a future balancing decision and must not create profitable deliberate destruction.

## 4. Universe and navigation

Future launch content target: 30 systems, roughly 100 planets and 20 NPC stations, four factions and 12 corporations. Definitions use stable IDs, not fixed index positions. Systems support stars, planets, moons, asteroid and ice belts, gas clouds, stations, stargates, ruins and hidden exploration instances.

High security provides rapid but non-instant patrol intervention; low security allows greater aggression at reputational cost; lawless space permits sovereignty competition; wormhole regions lack permanent gate routes. Unknown regions become discoverable through scanning and expeditions. Security bands affect response and rewards, rather than guaranteeing safety.

Normal movement approaches positions or targets, orbit maintains a stand-off radius, and stop cancels local navigation. v0.1.2 uses a charged jump drive for long intrasystem travel, with committed tunnel transit and a local arrival envelope. Future travel adds interdiction and transport risk. Gates move ships between authoritative system owners. Prototype units are presentation kilometres with deliberately compressed astronomical distances. Celestial/belt positions are now 100 times their original distances from the station.

## 5. Prototype rules and acceptance

One solar system contains one star, one ringed planet, one modular-looking station and one asteroid belt. A flyable Wren can be selected and issued move, approach, orbit, stop, warp, dock and undock commands. Left click selects visible object centres or issues a move on the horizontal navigation plane; the overview selects distant objects. Right drag rotates the camera; wheel changes distance.

Current balance from src/Client/data/system.json (v0.1.3, content schema 3): base sublight speed 38 units/second, cargo 30 ore, starter mining cycle 0.8 seconds with one ore/six energy per cycle, station price 24 credits/ore, 500 persistent belt ore. Jump drive: 2.4-second charge, 3-second transit, 0.8-second arrival, 4-second cooldown, 40 capacitor cost and 200,000 km maximum range. Local commands are limited to 1,500 km; targeted commands measure from the target surface. Mining requires an installed miner and an undocked ship within 65 units of the belt centre. Mining stops at full cargo, depletion or insufficient energy. Selling requires docking and non-empty cargo. A full load yields 720 credits. The NPC buyer has unlimited demand only for this teaching slice.

Pass condition: create pilot → undock → select Cinder Reach → jump → mine → select Aster Anchorage → jump → dock → sell → quit → continue with correct cargo, credits and location. Movement saves on a five-second interval and commands; closing normally saves immediately. Mining has no offline yield. Belt depletion persists without regeneration in this version.

## 6. Ships, fitting and combat roles — future

The first Wren fitting implementation is operational in v0.1.3: two shared mining/weapon hardpoints, shield, armour, propulsion and capacitor slots; 12 data-driven module types; finite uniquely identified owned spares; docked installation/removal; reactor/computing validation. A damage/capacitor HUD and practice weapon target exercise the first ship systems. Broader classes, PvE/PvP and fitting features below remain future work. See SHIP_FITTING.md.

| Family | Function |
| --- | --- |
| Frigate / destroyer | Agile screening, tackle and anti-small-ship fire |
| Cruiser / battlecruiser / battleship | Fleet line ships with increasing commitment and slower deployment |
| Mining frigate / barge / advanced miner / command ship | Entry extraction, throughput, hazardous operations and fleet coordination |
| Hauler / blockade runner / freighter | General logistics, covert risky delivery and bulk carriage |
| Logistics / exploration / electronic warfare | Repair, scanning and sensor disruption |

Capital ships follow later. Fitting definitions specify weapon hardpoints, module slot categories, reactor output, computing capacity, capacitor, shields, armour, hull, engines, cargo, drone capacity, sensors and damage resistances. Power and computing constrain simultaneous modules; mass and signature constrain survivability and mobility. Roles emerge from fittings and skills, never permanent classes.

Snipers exchange tracking and mobility for range; brawlers commit to close range; tackle prevents escape; logistics restores allied defences; electronic warfare contests locks and targeting. Fitting validation runs on the authority. UI explains which budget a rejected module exceeds.

## 7. Combat and consequences — future

PvE and PvP share targeting and damage rules. Locks require sensor range and acquisition time, with signature and electronic warfare modifiers. Turret families include railguns, lasers, plasma and projectile weapons. Missiles and torpedoes have flight time, interception and application limits. Drones are persistent inventory objects with recall, range and vulnerability.

Damage resolves on shield, armour and hull layers using per-type resistances. Initial scalar calculator is raw damage × (1 − resistance); production combat adds typed damage and application. Repair consumes capacitor and time. Fleet formations affect movement; command bonuses have stacking limits and require an active eligible command ship.

Authority creates wrecks on hull depletion, removes the ship once, and rolls loot deterministically from recorded event seeds. Salvage yields materials separately from surviving cargo. Criminal aggression records attacker, victim, jurisdiction and timestamp, updating security and faction responses. Friendly fire and war permissions are validated before weapon activation. Renderer plays effects from outcomes and never computes hits or rewards.

## 8. Skills and mastery — future

All skills have five levels with cumulative point thresholds multiplied by complexity. Baseline thresholds are 250, 1,415, 8,000, 45,255 and 256,000 points at complexity 1; balance may change through versioned migrations. Store progress at an authoritative UTC timestamp and calculate elapsed points as max(0, now − start) × rate, capped at the target level. Queue advancement consumes remaining elapsed time across successive entries, without per-second offline simulation.

Persist the queue, training-rate snapshot, prerequisites, unallocated points and completed levels. Reject unmet prerequisites and invalid level ordering. Changing rate first settles accrued progress, then begins a new interval. Training plans are versioned JSON containing skill IDs and desired levels; support import, export and corporation publication. Mastery is a derived checklist for ship roles, not a separate restriction or character class. Destruction never removes points.

Categories: Spaceship Command, Gunnery, Missile Systems, Drone Systems, Engineering, Shields, Armour, Navigation, Targeting, Electronic Warfare, Mining, Resource Processing, Industry, Science, Blueprint Engineering, Exploration, Trade, Logistics, Corporation Management, Fleet Command, Station Engineering, Planetary Industry, Planetary Command, Diplomacy and Colonisation. All definitions, prerequisites, multipliers and effects will be content-driven. The prototype includes only a tested elapsed-time calculation helper, not a functioning skill queue.

## 9. Resources, extraction and processing — future

Asteroid ore feeds basic metals; ice feeds station fuel and cooling; gas feeds reactions and advanced composites; planetary deposits provide bulk industrial inputs. Rare materials are distributed across security bands and environmental conditions. Mining lasers, drones and command bonuses trade yield against exposure and fitting budget.

Resource nodes hold finite quantities. Regeneration occurs through scheduled ecological/resource events, not arbitrary client timers; heavily exploited regions may require exploration or imports. Ore compression reduces transport volume at a facility cost. Refining consumes batches and yields materials according to facility efficiency, skill effects and waste. Authority rejects partial underfunded batches; reprocessing modules recovers bounded material fractions to prevent profitable infinite loops.

## 10. Inventory, economy and contracts — future

Items have type IDs, quantities, physical locations and owners. Unique ships, modules and blueprints also have instance IDs. Transfers enforce capacity, ownership, access and available quantity in one transaction. Wallet amounts use integer minor units. No currency is represented by a floating-point number.

Markets have station-local delivery with regional search visibility. Buy orders escrow currency; sell orders escrow items. Matching follows price, then creation sequence. Cancellation releases remaining escrow; partially filled orders preserve accounting. Fees and taxes are explicit before confirmation. Market history aggregates completed trades, excluding cancelled orders. Personal and corporate wallets have append-only ledgers and role-controlled access.

Contracts cover item exchange, courier, manufacturing and exploration information. Courier collateral, deadlines, start/end locations and acceptance permissions are explicit. Manufacturing contracts define licensed blueprint version, quantities, quality requirements and delivery. NPC participants seed essentials and limited buy demand; supply schedules and spreads should make player industry competitive as population grows. Prototype station selling bypasses an order book and has no fees.

## 11. Industry and blueprint identity — future

Blueprint originals and limited-run copies are distinct inventory instances with unique IDs, immutable design revision, provenance, material requirements and facility requirements. Originals can undergo material/time efficiency research and copying. Copies track remaining runs. Jobs escrow inputs, reserve facility capacity, record start/completion timestamps, and commit outputs once. A cancellation policy must be visible before starting; completed jobs cannot be replayed for additional output.

Recipes cover ships, modules, ammunition, drones, ground vehicles and station modules, as well as advanced materials and reactions. Manufacturing time, required quantities and efficiency bounds are data. Job results record producer, serial numbers and source blueprint version.

## 12. Proprietary engineering — future v0.10

Player designs combine approved hull sections and budgeted hardpoints, armour, shields, reactor, capacitor, propulsion, cargo, drones, sensors and electronic warfare. Mass, volume, heat, power, computation and structural integrity form constrained budgets. Large reactor output must consume volume and mass; cargo competes with defence; hardpoints affect cost and signature. Automated validation and simulator trials reject illegal designs before registration.

Prototypes consume experimental materials and never guarantee success. Design registration records owner, revision, manufacturer identity and appearance metadata, including corporation markings. Licences define manufacturing rights, allowed quantities, expiry and royalties. Atomic manufacturing completion credits royalties and emits serialised products. Copies can be sold through contracts without transferring original ownership. Revisions are immutable and existing ships retain their production history. Within-game intellectual property permissions are gameplay rules, not claims over users' external inventions.

## 13. Factions, agents and missions — future

NPC corporations operate agents with standing and security requirements. Missions combine configurable objectives, locations, timers, rewards and failure conditions. Categories include combat, mining, logistics, courier, exploration, rescue, escort, salvage, manufacturing, scientific research, faction warfare, planetary assault/defence and blockade running.

Objective progression listens to authoritative events rather than client claims. Rewards settle once per mission ID. Shared objectives define contribution and payout policy. Standing is tracked separately for pilot/corporation relationships; faction loyalty rewards and political relationships can open alternative opportunities without permanent profession locks.

## 14. Corporations, alliances and sovereignty — future

Corporations support creation, applications, membership, divisions, roles, taxation, shared hangars, wallets, contracts, skill plans and asset ownership. Permission checks use scoped capabilities such as withdraw-wallet, manage-roles and launch-industry. Audit logs identify actor, target and change. Granting a role cannot exceed the grantor's authority.

Alliances coordinate diplomacy, fleets and territorial claims. War declarations and territorial vulnerability windows have public notice and anti-abuse rules. Station and planetary ownership use the same owner IDs as inventory and wallets. Sovereignty requires sustained logistical presence, infrastructure and contestable objectives rather than only a single timed capture. Ownership transfer defines what happens to tenants, jobs, fuel and docked assets before resolution.

## 15. Exploration and wormholes — future

Probe scanning narrows hidden signatures by strength and geometry. Data/relic hacking is an interactive risk/reward activity with seeded rewards and authoritative completion. Sites include ancient installations, abandoned stations, derelicts, rare designs and unknown systems. Discoveries are information objects usable in contracts; sale does not guarantee exclusivity unless the contract expressly does so.

Wormhole connections track endpoints, creation/expiry timestamps, total remaining mass and per-jump mass limits. Authority reserves mass before transfer and reconciles travel if one endpoint fails. Environmental modifiers are system data and visible to arriving pilots. Wormhole colonies and stations require local supply chains and may become isolated when routes collapse.

## 16. Modular stations — future

Modules: command centre, docking bays, shipyards, research labs, manufacturing, refinery, market, warehouse, reactor, shield generator, defence battery, sensors, barracks, fuel depot and repair facilities. Attachment rules enforce physical occupancy, power, fuel and service dependencies. Industrial hubs, fortresses, trade centres and frontier outposts emerge from module choices.

Owners set access, docking fees, market taxes and service permissions. Fuel and maintenance affect service availability. Announced vulnerability windows and staged reinforcement permit organised defence without mandatory continuous attendance. Destruction and ownership transfer settle stored jobs and assets under a documented recovery policy; final balance remains open.

## 17. Planetary industry — future

Deposits, extractors, factories, refineries, power stations, settlements, warehouses, spaceports, military installations, transport networks and defences form a logistics graph. Facilities consume power, workforce/supply and transported inputs. Planets expose varied deposits and buildable terrain. Transport capacity and contested links constrain output. Surface-to-orbit delivery requires spaceport capacity and available orbital transport, sharing the ordinary inventory model.

## 18. Planetary RTS — future

Separate native 3D mode with terrain, selection groups, move/attack orders, formations, fog of war, bases, defences, resource/supply management, capture objectives and reinforcements. Units include infantry, heavy infantry, light/heavy tanks, artillery, walkers, fighters, bombers, transports, anti-air, engineers and logistics vehicles. AI armies use the same legal commands as players.

Players can control different divisions in one battle. Command permissions allocate tank, artillery, air, infantry and orbital support groups without duplicate ownership. Server pathfinding and simulation own outcomes; clients interpolate visible entities and never receive hidden enemy state. Reinforcements consume persistent equipment committed from hangars. Casualties settle against the same economic ledger. Battle objectives determine temporary control and contribute to planetary ownership, taxation and infrastructure access.

## 19. Combined warfare — future

Orbital fleets blockade ports, deliver troops, provide surveillance and request bombardment. Ground forces operate planetary shields and defence batteries. Bombardment has targeting, cooldown, ammunition and defence interactions rather than an unlimited instant win. Supply interception affects reinforcements. Cross-mode actions use reserved inventory and timestamped requests; a system outage must not duplicate troops or apply strikes twice. Both simulations share persistent owner IDs and war permissions.

## 20. Interface, accessibility and assets

Original navy/teal interface, warm stellar accents, readable typography, restrained animation and clear action feedback. Prototype includes menu, name entry, save continuation, overview, target range, command buttons, cargo/credit HUD and camera controls. Future screens: character, catalogue/queue, fitting, inventory/cargo, overview/targeting, system/galaxy maps, market, manufacturing, blueprint catalogue/designer, corporation/fleet, missions, scanner, station, planetary industry and RTS.

Canvas scaling is implemented at a 1440×900 design size. v0.1.3 adds installed-module controls, labelled shield/armour/hull/capacitor bars and an operational fitting screen. Saving is automatic with visible success/retry feedback; there is no manual Save control. The online gameplay authority will own persistence when that service is implemented. Future work adds remappable bindings, text scaling, UI reflow, keyboard focus improvements, colour-vision options, subtitles and audio controls. Warnings must use text/icons as well as colour. Fixed panel placements remain a prototype limitation.

v0.1.1 communications adds Local (system), Global, Trade (region), Help, Corporation, Fleet and read-only System tabs. Private channels require authority-provided membership. Offline preview retains local history; the optional development host connects game instances on one PC. This is an early multiplayer seam; account authentication and shared flight remain future work. Chat must retain sender identity, prevent cross-channel leaks, render plain text, apply length/rate limits and avoid triggering flight shortcuts while typing. Direct messages, unread indicators, blocking/reporting and moderation follow before a public online release. See CHAT.md.

Use Blender source assets and glTF 2.0 exports with metre-scale conventions, named sockets and collision meshes. Keep source files and licences alongside assets. Current procedural placeholders need no third-party licence. Audio and permanent art are deferred.

## 21. Delivery, measurement and open decisions

Measure command rejection reasons, economy conservation, loop completion time, server tick budget and player abandonment during onboarding. Target prototype: full load-and-sale loop in under two minutes. Establish measured server entity counts before committing production population limits.

Public release requires account security, moderation, deployment/backup procedures, exploit response, load testing, accessibility review and sustained economy testing. Open design decisions: monetisation, insurance, high-security response timing, sovereignty windows, station asset recovery, resource regeneration cadence, battle sizes and offline industry cancellation losses. ROADMAP.md gives exit criteria and dependencies for each milestone.
