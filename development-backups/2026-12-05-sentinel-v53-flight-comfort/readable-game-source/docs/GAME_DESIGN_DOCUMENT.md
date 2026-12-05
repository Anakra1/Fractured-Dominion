# FRACTURED DOMINION
## Master Game Design Document
### Version 1.0 — Creative Vision, Gameplay Mechanics and Technical Development

**Platform:** Windows PC  
**Genre:** Persistent science-fiction space sandbox MMORPG and planetary real-time strategy  
**Engine:** Godot 4 .NET  
**Language:** C#  
**Visual style:** Realistic, dark, gritty, military-industrial science fiction  
**Development model:** Modular, incremental development from single-player prototype to persistent multiplayer universe.

---

# PART ONE — CREATIVE VISION

## 1. Purpose of the game

Fractured Dominion is a persistent science-fiction universe in which players are not restricted to a predetermined character class, profession or storyline.

Players enter a living universe populated by competing political factions, NPC corporations, independent settlements, pirates, industrial organisations and player-controlled corporations.

The universe must support multiple interconnected careers.

A player may become a miner, combat pilot, explorer, industrialist, trader, logistics pilot, scientist, ship designer, corporate director, planetary governor, military commander or any combination of these.

A player who never engages in combat should still be capable of becoming wealthy, influential and strategically important.

Players should be able to establish their own corporations, construct stations, discover new territories, design proprietary ships, build industrial empires and fight for ownership of planets and solar systems.

The universe must feel like a functioning civilisation rather than a collection of disconnected gameplay activities.

## 2. Creative influences

Take conceptual inspiration from:

- EVE Online: persistent economy, corporations, mining, industry, character progression and political warfare.
- Elite Dangerous: direct spaceship control, immersion, scale and exploration.
- Star Citizen: physical spaceship presence and believable industrial environments.
- Homeworld: tactical fleet command and three-dimensional space battles.
- Supreme Commander: large-scale strategic warfare.
- Command & Conquer: accessible and responsive planetary combat.
- Planetary Annihilation: planetary warfare and territorial conquest.
- Aliens: military-industrial science-fiction aesthetics.
- Alien: Isolation: believable industrial technology and atmosphere.
- The Expanse: realistic spacecraft engineering and military tension.
- Battlestar Galactica: fleet warfare, military atmosphere and ship design.

These are creative references, not assets or systems to copy directly.

Fractured Dominion must establish its own intellectual property, mechanics, visual identity, lore and universe.

## 3. Fundamental design pillars

1. Freedom of profession.
2. Meaningful player ownership.
3. A persistent player-driven economy.
4. Interconnected gameplay systems.
5. Immersive spaceflight.
6. Tactical and strategic combat.
7. Player-created industry and technology.
8. Exploration and discovery.
9. Meaningful consequences.
10. Realistic military-industrial aesthetics.
11. Long-term progression without mandatory repetitive grinding.
12. Respect for players' time.
13. A shared universe rather than unnecessary separate game worlds.
14. Originality rather than imitation.

Every major development decision should support these principles.

## 4. The desired player experience

The game should create a sense of scale, freedom, isolation, discovery, danger and achievement.

Space must feel enormous.

Flying through a busy industrial system should feel completely different from entering an unexplored wormhole system.

A battleship should inspire respect when passing alongside a small mining vessel.

Arriving at a corporation's station should feel like approaching a real industrial or military installation.

A player should feel that their actions contribute to the wider universe.

Mining supplies manufacturers. Manufacturers supply fleets. Fleets defend territory. Territorial ownership supplies new resources. Exploration introduces new technology. Logistics connects every activity.

No major profession should exist entirely in isolation.

---

# PART TWO — THE UNIVERSE

## 5. Universe structure

The universe consists of interconnected solar systems.

Each solar system may contain:

- One or more stars.
- Planets.
- Moons.
- Asteroid belts.
- Ice belts.
- Gas clouds.
- NPC stations.
- Player-built stations.
- Stargates.
- Trade routes.
- Pirate installations.
- Military installations.
- Exploration signatures.
- Hidden locations.
- Wormhole connections.
- Planetary industrial facilities.

The initial development universe will contain one solar system.

The long-term initial release target is approximately 30 interconnected systems, four major factions, 12 NPC corporations, 100 planets and 20 NPC stations.

These are content targets, not hardcoded limits.

The universe must support expansion through additional systems, regions, factions and procedurally generated locations.

## 6. Security regions

### High-security space

Controlled predominantly by established NPC governments.

NPC law enforcement responds to illegal attacks.

Provide relatively safe opportunities for new players, traders, industrialists and casual players.

Security should not necessarily guarantee complete immunity, but criminal activity must have meaningful and predictable consequences.

### Low-security space

Limited government enforcement.

Greater rewards, higher-value resources and increased danger.

Pirates, mercenaries and faction warfare are common.

### Unregulated space

No central NPC law enforcement.

Corporations and alliances establish their own control.

Territorial ownership, military power and diplomatic relationships determine access and security.

### Wormhole space

Uncharted or poorly understood systems accessed through temporary spatial anomalies.

Dangerous, valuable and unpredictable.

No permanent universal navigation network.

## 7. Travel and navigation

Provide several distinct movement systems:

- Conventional sublight flight.
- Boosted propulsion.
- Tactical autopilot.
- Interplanetary warp travel.
- Stargate travel between systems.
- Temporary wormhole travel.

Players must be able to navigate using both the galaxy map and local solar system map.

Provide travel route planning with:

- Shortest route.
- Safest route.
- Avoid hostile territories.
- Avoid specified corporations.
- Prefer known trade routes.
- Custom waypoints.

Physical distances and rendered scale may be compressed where necessary, but the illusion of a vast universe must be maintained.

Use appropriate coordinate management, sector-local simulation and floating origins to prevent precision problems in large 3D environments.

Do not attempt to represent an entire solar system as a single conventional physics scene.

---

# PART THREE — SPACESHIP FLIGHT AND PLAYER INTERACTION

## 8. Flight control philosophy

The game must not restrict players to passive point-and-click movement.

Players should have meaningful direct control over their ships while retaining the convenience of tactical commands.

Provide three interchangeable control modes.

### Direct flight

First-person or ship-mounted camera.

Players manually control:

- Pitch.
- Yaw.
- Roll.
- Forward thrust.
- Reverse thrust where supported.
- Lateral thrust.
- Vertical thrust.
- Engine boost.
- Flight stabilisation.

### Third-person flight

External chase or orbital camera.

Players retain direct control while viewing their ship and surroundings.

This should be the initial primary manual flight mode during development.

### Tactical command mode

Players can issue orders such as:

- Approach.
- Orbit.
- Maintain distance.
- Intercept.
- Follow.
- Align.
- Warp.
- Dock.
- Stop.
- Engage.
- Disengage.
- Join formation.

Manual control and tactical commands must use the same underlying movement system.

A player should be able to switch between these modes instantly.

## 9. Proposed initial controls

Provide fully remappable keyboard and mouse controls.

Suggested starting layout:

- W/S: Increase or decrease thrust.
- A/D: Lateral thrust.
- Q/E: Roll.
- Mouse movement: Pitch and yaw during direct flight.
- R/F: Vertical thrust.
- Shift: Engine boost.
- Space: Brake or stabilise flight.
- V: Change camera or control mode.
- Tab: Tactical overlay.
- T: Select or lock target.
- G: Cycle weapon groups.
- Number keys: Activate fitted equipment.
- Mouse wheel: Camera zoom.
- Right mouse button: Camera or contextual interaction depending on mode.

These are provisional bindings. Avoid conflicting controls and provide separate profiles for manual and tactical modes.

Support controllers later.

Joystick and HOTAS support may be introduced once the primary flight mechanics are established.

## 10. Flight physics

Use believable, assisted spaceflight rather than an uncompromising real-world physics simulator.

Ships should have:

- Mass.
- Thrust.
- Acceleration.
- Maximum assisted flight speed.
- Angular acceleration.
- Manoeuvring capability.
- Inertia.
- Engine efficiency.
- Cargo-related mass effects.

Small vessels should respond rapidly.

Large vessels should require considerable time to accelerate, turn and brake.

The flight assistance system may automatically stabilise movement.

Advanced pilots may disable selected flight assistance features where appropriate.

Movement should remain enjoyable and manageable.

Avoid both instantaneous arcade movement and excessively slow simulation.

## 11. Camera systems

Implement:

- External orbit camera.
- Chase camera.
- Ship-mounted camera.
- Tactical battlefield camera.
- Target tracking.
- Adjustable zoom.
- Optional cinematic views.

The camera must not cause clipping, disorientation or unnecessary input lag.

When zoomed out, provide clear tactical indicators and distance markers.

Players must remain capable of understanding their surroundings regardless of ship size.

## 12. Ship interaction

Players should interact with ships, stations, structures and objects through contextual commands.

Selecting an object should display relevant information and available actions.

Examples:

Asteroid:

- Approach.
- Orbit.
- Scan.
- Mine.
- Survey composition.

Station:

- Approach.
- Dock.
- Request access.
- View station services.
- View market.
- View ownership.

Ship:

- Lock target.
- Inspect.
- Follow.
- Engage.
- Repair.
- Invite to fleet.
- Request communication.

Interaction must be consistent across the game.

---

# PART FOUR — COMBAT

## 13. Combat philosophy

Space combat must reward positioning, preparation, tactical awareness and ship fitting.

Do not reduce combat entirely to locking a target and waiting for automatic weapon cycles.

Players should make meaningful decisions about:

- Engagement distance.
- Approach angle.
- Relative velocity.
- Weapon selection.
- Shield and armour management.
- Reactor output.
- Heat.
- Electronic warfare.
- Target priority.
- Retreat.
- Fleet coordination.

Character skills should improve capabilities without completely replacing player ability.

New players must remain useful in properly organised fleets.

## 14. Weapon systems

Support:

- Railguns.
- Conventional projectile cannons.
- Autocannons.
- Plasma weapons.
- Lasers.
- Guided missiles.
- Rockets.
- Torpedoes.
- Point-defence weapons.
- Combat drones.
- Electronic warfare systems.

Weapons should have distinct characteristics.

Railguns:

- Long effective range.
- High projectile velocity.
- Strong precision damage.
- Reduced effectiveness against fast close targets when using heavy turrets.

Autocannons:

- Strong sustained close-range combat.
- Rapid firing.
- Ammunition dependency.

Lasers:

- High accuracy under suitable conditions.
- High energy demand.
- Heat management requirements.

Missiles:

- Guided flight.
- Travel time.
- Vulnerability to selected countermeasures.
- Effectiveness dependent on missile and target characteristics.

Torpedoes:

- Heavy damage.
- Slow movement or limited manoeuvrability.
- Designed primarily against large targets.

Drones:

- Flexible combat and support functions.
- Vulnerable to enemy weapons.
- Require command capacity and drone bays.

## 15. Weapon control

Weapon turrets should physically rotate towards their targets.

Provide:

- Automatic target tracking.
- Manual aim for suitable weapons.
- Weapon grouping.
- Individual weapon activation.
- Independent secondary weapon targets where supported.
- Point-defence automation.
- Hold fire and weapons-free settings.

Forward-fixed weapons should reward ship orientation.

Turret tracking should depend on the characteristics of the weapon and target.

Direct and tactical controls must remain competitive with each other.

## 16. Damage model

Ships contain several defensive layers:

- Shields.
- Armour.
- Structural integrity.

Advanced combat may support damage to individual subsystems:

- Engines.
- Sensors.
- Weapons.
- Shield generators.
- Reactors.
- Communication systems.
- Drone bays.
- Propulsion equipment.

Subsystem targeting should create tactical opportunities without making every combat encounter unnecessarily complicated.

A damaged engine could reduce a ship's mobility.

Damaged sensors could reduce targeting range.

Weapons may become temporarily disabled.

Internal reactor damage may cause reduced power availability.

The initial implementation may use simplified subsystem health.

## 17. Damage types

Provide configurable damage categories, potentially including:

- Kinetic.
- Thermal.
- Electromagnetic.
- Explosive.
- Plasma.

Different defensive systems should have different strengths and weaknesses.

No faction or ship should be universally superior.

## 18. Energy and heat management

Ships have finite reactor and energy storage capacity.

Players may prioritise:

- Weapons.
- Shields.
- Propulsion.
- Electronic warfare.
- Repairs.
- Auxiliary equipment.

High energy demand may reduce the performance of other systems.

Sustained weapon use or engine boosting may generate heat.

Overheating should provide temporary tactical benefits at the risk of equipment damage.

These systems should be understandable without forcing players to micromanage every component continuously.

## 19. Electronic warfare

Include:

- Sensor jamming.
- Targeting disruption.
- Guidance interference.
- Warp disruption.
- Propulsion interference.
- Sensor dampening.
- Electronic countermeasures.
- Signal detection.

Provide appropriate counters and recovery mechanisms.

Avoid combat mechanics that routinely leave players completely unable to participate for extended periods.

## 20. Ship destruction

Ship destruction is economically meaningful.

When a ship is destroyed:

- The hull is lost.
- Some equipment may be destroyed.
- Some equipment may remain in the wreck.
- Materials may be salvaged.
- Cargo recovery may be possible.
- Insurance may provide partial compensation.

Characters retain their trained skills.

New-player protection, replacement starter ships and optional insurance should prevent a single loss from ending a player's ability to continue playing.

## 21. Fleet warfare

Players may establish fleets with:

- Fleet commander.
- Wing commanders.
- Squadron commanders.
- Combat pilots.
- Logistics support.
- Electronic warfare support.
- Reconnaissance.
- Industrial support.

Support:

- Fleet formations.
- Shared target priorities.
- Broadcast orders.
- Rally points.
- Fleet movement.
- Escort assignments.
- Repair requests.
- Coordinated jumps.

The commander should have access to a tactical view without requiring full control of every participating player's ship.

NPC squadron command may be introduced separately.

---

# PART FIVE — CHARACTER PROGRESSION

## 22. Classless skill system

There are no permanent character classes.

Every character can eventually learn every skill.

A player can combine mining, industry, battleship command, planetary warfare and exploration without creating another character.

Characters develop through a real-time skill training system.

## 23. Training mechanics

- Five levels per skill.
- Skill points.
- Configurable skill complexity.
- Prerequisites.
- Persistent training queue.
- Offline training.
- Training completion estimates.
- Reusable skill plans.
- Corporation skill plans.
- Unallocated skill point rewards.
- No mandatory repetitive experience grinding.
- No skill loss on ordinary ship destruction.

Training progression must use authoritative timestamps.

The server must calculate elapsed training even when a player is offline.

The system must handle queue changes, interrupted training and server restarts correctly.

## 24. Skill categories

Include:

- Spaceship command.
- Gunnery.
- Missiles.
- Drones.
- Engineering.
- Shields.
- Armour.
- Navigation.
- Targeting.
- Electronic warfare.
- Mining.
- Resource processing.
- Industry.
- Science.
- Blueprint engineering.
- Exploration.
- Trade.
- Logistics.
- Corporation management.
- Fleet command.
- Station engineering.
- Planetary industry.
- Planetary command.
- Diplomacy.
- Colonisation.

Future skills must be addable without rewriting the progression system.

## 25. Ship mastery

Mastery certificates must be role-specific.

A battleship may have separate mastery plans for:

- Long-range sniping.
- Close-range assault.
- Missile combat.
- Fleet support.
- Heavy defence.

Do not require unrelated skills merely to increase a general mastery rating.

A mining ship should have mining-focused mastery. An exploration vessel should have exploration-focused mastery.

## 26. Starting characters

Allow players to choose:

- Character name.
- Background.
- Starting faction.
- Appearance where supported.
- Introductory career preference.

The starting preference determines introductory missions and starting equipment, not permanent restrictions.

Players must remain free to change their profession and train into other factions' technology.

---

# PART SIX — SHIPS AND FITTING

## 27. Initial ship classes

Combat:

- Frigates.
- Destroyers.
- Cruisers.
- Battlecruisers.
- Battleships.

Specialised:

- Mining ships.
- Mining barges.
- Mining support ships.
- Industrial transports.
- Freighters.
- Logistics ships.
- Exploration ships.
- Electronic warfare ships.
- Troop transports.

Capital warships, carriers and dreadnoughts are reserved for later development.

## 28. Proposed ship scale

- Frigate: Approximately 80 metres.
- Destroyer: Approximately 160 metres.
- Cruiser: Approximately 350 metres.
- Battlecruiser: Approximately 650 metres.
- Battleship: Approximately 1,000 metres.

Specialised ships should be scaled according to purpose.

These dimensions are provisional.

Ship size must be represented visually and reflected in combat performance and manoeuvrability.

## 29. Ship fitting

Ships have configurable fitting capacity.

Support:

- Weapon hardpoints.
- Utility slots.
- Defensive equipment.
- Engineering equipment.
- Propulsion equipment.
- Electronic equipment.
- Drone bays.
- Cargo capacity.
- Power requirements.
- Computing requirements.
- Heat limits.
- Mass limits.

Fitting should involve meaningful trade-offs.

A ship fitted for extreme damage may have weaker defences.

A mining ship fitted for maximum extraction may sacrifice mobility or protection.

A transport fitted with reinforced armour may carry less cargo or move more slowly.

## 30. Physical equipment representation

Where appropriate, fitted equipment should be visible on the ship model.

Examples:

- Railgun turrets.
- Missile launchers.
- Mining lasers.
- Engine assemblies.
- Sensor arrays.
- Cargo containers.
- Repair equipment.

Ship models must contain appropriately named attachment points.

The graphical equipment configuration must be derived from the actual fitted equipment rather than being purely decorative.

---

# PART SEVEN — MINING AND RESOURCE EXTRACTION

## 31. Mining experience

Mining should be a satisfying profession rather than simply waiting for a timer.

Players should be able to choose between relaxed mining and more active, efficient mining techniques.

Mining workflow:

1. Obtain information about a mining location.
2. Travel to the asteroid belt.
3. Survey available asteroids.
4. Identify valuable deposits.
5. Position the ship within operating range.
6. Activate mining equipment.
7. Manage cargo capacity.
8. Respond to environmental hazards or enemies.
9. Compress, transport or transfer extracted resources.
10. Refine or sell the materials.

## 32. Asteroid resources

Asteroids should vary by:

- Size.
- Composition.
- Resource quality.
- Remaining material.
- Density.
- Extraction difficulty.
- Location.
- Environmental conditions.

Mining must reduce the available resource quantity.

Asteroid belts may regenerate through configurable universe simulation rules.

Rare deposits may require exploration scanning.

## 33. Mining equipment

Support:

- Mining lasers.
- Industrial strip miners.
- Mining drones.
- Survey scanners.
- Ice harvesters.
- Gas extraction equipment.
- Compression equipment.
- Fleet support modules.

Mining beams should visibly connect ships to the resource being extracted.

Asteroids should show appropriate extraction effects.

Cargo holds should fill according to actual resource volumes.

## 34. Active mining opportunities

Optional active mining techniques may include:

- Selecting richer mineral veins.
- Adjusting extraction settings.
- Maintaining optimal distance.
- Monitoring resource composition.
- Managing heat.
- Coordinating mining fleets.

Active techniques may improve efficiency, but ordinary mining should remain accessible to players who prefer a more relaxed activity.

Avoid mandatory repetitive minigames.

## 35. Mining fleets

Support cooperative fleets containing:

- Mining ships.
- Industrial support ships.
- Compression ships.
- Haulers.
- Combat escorts.
- Survey ships.

Fleet support equipment may improve extraction efficiency, operational range, compression or logistics.

Bonuses should require appropriate equipment, skills and positioning.

## 36. Resource processing

Raw resources may be processed into:

- Minerals.
- Metals.
- Alloys.
- Chemicals.
- Fuel components.
- Advanced manufacturing materials.

Processing efficiency depends on:

- Character skills.
- Facility capabilities.
- Equipment.
- Research.
- Resource characteristics.

Waste and refining losses must be predictable and displayed clearly.

---

# PART EIGHT — INDUSTRY AND MANUFACTURING

## 37. Industrial gameplay

Industry must be a major profession.

Most ordinary ships, modules, weapons and industrial equipment should eventually be produced by players.

Manufacturing must create genuine demand for miners, haulers, traders and researchers.

Industrialists should be able to specialise in particular production chains.

## 38. Manufacturing workflow

1. Acquire a blueprint.
2. Review required materials.
3. Obtain materials through mining, purchasing or contracts.
4. Transport materials to a suitable facility.
5. Select a manufacturing job.
6. Calculate costs and completion time.
7. Start production.
8. Collect completed items.
9. Fit, use, sell or contract the items.

The interface should display:

- Material requirements.
- Available inventory.
- Missing materials.
- Estimated material cost.
- Manufacturing fees.
- Production time.
- Estimated market value.
- Estimated profit.
- Blueprint efficiency.
- Required skills.

Clearly distinguish estimates from guaranteed outcomes.

## 39. Production chains

Support interconnected production stages.

Example:

Ore → Refined minerals → Advanced alloys → Armour components → Ship hull → Completed spaceship.

Another example:

Planetary chemicals → Processed fuel → Fuel cells → Station power systems.

Another example:

Planetary metals → Vehicle components → Tanks → Corporate military deployment.

Production recipes must be data-driven.

The game should support additional industries without requiring hardcoded crafting logic for every item.

## 40. Manufacturing facilities

Facilities may include:

- NPC factories.
- Player station factories.
- Planetary factories.
- Specialised shipyards.
- Research laboratories.
- Advanced industrial complexes.

Facilities may provide different production efficiencies, capacity and service fees.

Station owners may establish commercial manufacturing services for other players.

## 41. Job persistence

Manufacturing and research continue while players are offline.

Use timestamp-based processing.

Materials must be committed securely when starting a job.

Prevent item duplication, double completion and invalid manufacturing transactions.

Players must be able to inspect active, completed and cancelled jobs.

---

# PART NINE — BLUEPRINTS AND PLAYER ENGINEERING

## 42. Standard blueprint system

Support:

- Reusable blueprint originals.
- Limited-run blueprint copies.
- Material efficiency research.
- Time efficiency research.
- Blueprint copying.
- Advanced blueprints.
- Experimental blueprints.
- Discovered ancient technology.

Each blueprint contains:

- Unique identifier.
- Item or design identifier.
- Required materials.
- Required skills.
- Required facilities.
- Manufacturing time.
- Research information.
- Remaining runs where applicable.
- Design revision.

## 43. Player-designed blueprints

This is a major distinguishing feature of Fractured Dominion.

Players will eventually be able to develop proprietary ship designs.

Research should unlock additional engineering options.

Players may combine compatible:

- Hull sections.
- Engines.
- Armour configurations.
- Shield systems.
- Weapon mounting arrangements.
- Reactor systems.
- Cargo modules.
- Sensor arrays.
- Drone bays.
- Electronic warfare equipment.

## 44. Engineering constraints

Custom designs must obey:

- Structural limits.
- Power budgets.
- Computing budgets.
- Mass limits.
- Heat limits.
- Technology requirements.
- Component compatibility.
- Manufacturing complexity.

No player should be able to design an unrestricted ship with maximum damage, speed, defence and cargo simultaneously.

More specialised designs should gain advantages in particular roles while accepting disadvantages elsewhere.

## 45. Prototype testing

Provide an engineering laboratory or simulation environment where players can:

- Assemble a design.
- Inspect predicted performance.
- Test equipment compatibility.
- Compare designs.
- Estimate manufacturing costs.
- Manufacture prototypes.
- Register approved designs.

Production variants must have stable design identifiers.

Changing a blueprint creates a new revision rather than silently modifying ships already manufactured.

## 46. Blueprint ownership

Players and corporations may:

- Register proprietary designs.
- Retain manufacturing rights.
- Sell limited blueprint copies.
- Licence manufacturing.
- Collect in-game royalties.
- Produce exclusive corporate ships.
- Sell designs through contracts.

Ships should retain metadata such as:

- Original designer.
- Manufacturer.
- Production date.
- Serial number.
- Blueprint revision.

The intention is to allow players to establish recognised manufacturing companies within the universe.

## 47. Visual customisation

Separate cosmetic customisation from engineering performance.

Players may customise:

- Primary colour.
- Secondary colour.
- Armour finish.
- Corporation insignia.
- Ship name.
- Registration number.
- Fleet markings.
- Approved patterns.

Customisation should preserve the game's gritty artistic direction.

Use shared texture masks and material parameters rather than duplicating complete ship assets for every paint scheme.

---

# PART TEN — ECONOMY AND MARKETS

## 48. Economic philosophy

The economy must be persistent, regional and driven predominantly by player activity.

Items should not appear everywhere automatically.

Location matters.

A station in a major industrial system may offer cheap ships and equipment.

An isolated frontier station may charge substantially more for the same items.

This creates opportunities for traders and logistics specialists.

## 49. Market system

Support:

- Immediate purchases.
- Immediate sales.
- Buy orders.
- Sell orders.
- Station markets.
- Regional market searches.
- Order duration.
- Order quantities.
- Partial fulfilment.
- Broker fees.
- Transaction taxes.
- Market history.
- Volume history.
- Price graphs.

A purchase at another station must not automatically teleport the item to the player's current location.

Items remain at their physical inventory location until transported.

## 50. Market interaction

The market interface should provide:

- Search.
- Categories.
- Item descriptions.
- Available quantities.
- Lowest sell prices.
- Highest buy prices.
- Station location.
- Travel distance.
- Historical prices.
- Volume traded.
- Associated fees.

Players should be able to compare locations and identify trading opportunities.

Corporation market analysts should be able to monitor supply requirements.

## 51. Market example

A miner extracts 10,000 units of ore.

The miner can:

- Sell immediately to an existing buy order.
- Create a sell order.
- Transport the ore to another region.
- Refine it into minerals.
- Sell minerals.
- Manufacture equipment.
- Fulfil a player contract.

An industrialist purchases the minerals and manufactures a frigate.

A combat pilot purchases the frigate.

The frigate is destroyed in a battle.

Demand is created for another frigate, producing further demand for minerals and manufacturing.

This economic cycle must be a fundamental part of the universe.

## 52. NPC economic activity

NPC corporations should provide early market stability.

NPC economic roles may include:

- Resource purchasing.
- Basic equipment sales.
- Industrial production.
- Trade convoys.
- Mission contracts.
- Military supply demand.

NPC supply must not permanently eliminate profitable player industry.

Use configurable economic parameters.

As player participation grows, NPC market intervention may be reduced or redirected.

## 53. Currency management

The economy must contain both currency sources and currency sinks.

Currency sources may include:

- Mission rewards.
- NPC bounty payments.
- Government contracts.
- Selected NPC purchases.
- Exploration rewards.

Currency sinks may include:

- Market fees.
- Manufacturing fees.
- Research fees.
- NPC services.
- Insurance premiums.
- Station maintenance.
- Government taxation.

Player-to-player payments transfer currency rather than creating new currency.

Monitor inflation, money supply, resource availability and economic concentration.

All financial transactions must be validated server-side and recorded.

Use fixed-precision monetary values, not floating-point currency calculations.

## 54. Player contracts

Support:

- Item exchanges.
- Courier contracts.
- Manufacturing contracts.
- Corporate supply contracts.
- Mercenary contracts.
- Exploration information contracts.
- Blueprint licensing.
- Military equipment contracts.

Courier contracts may use collateral and delivery deadlines.

Contracts must clearly describe obligations, rewards and failure conditions.

---

# PART ELEVEN — LOGISTICS

## 55. Physical transportation

Logistics must be strategically important.

Players transport:

- Ore.
- Minerals.
- Ships.
- Weapons.
- Ammunition.
- Fuel.
- Industrial equipment.
- Planetary vehicles.
- Military reinforcements.
- Station components.

Transport capacity is limited by cargo volume, mass or specialised cargo requirements.

## 56. Logistics gameplay

Players may:

- Accept courier contracts.
- Operate commercial trade routes.
- Transport corporate assets.
- Resupply fleets.
- Supply planetary settlements.
- Establish fuel depots.
- Move manufacturing materials.
- Run blockades.

Transporting valuable goods through hostile space should offer increased risk and potential reward.

## 57. Military supply

Planetary armies and stations should require selected ongoing supplies.

Supply requirements may include:

- Fuel.
- Ammunition.
- Replacement equipment.
- Repair materials.

Supply mechanics should create meaningful logistics gameplay without requiring players to perform excessive administrative micromanagement.

Blockades may reduce a corporation's ability to maintain a prolonged military campaign.

---

# PART TWELVE — MISSIONS AND NPC ACTIVITY

## 58. NPC corporations

NPC corporations have their own:

- Headquarters.
- Stations.
- Personnel.
- Mission agents.
- Industrial objectives.
- Economic interests.
- Political relationships.
- Reputation systems.

NPC organisations should feel like participants in the universe rather than simple mission menus.

## 59. Mission categories

Combat:

- Pirate elimination.
- Convoy interception.
- Installation defence.
- Fleet engagements.
- Search and destroy.

Mining:

- Resource extraction.
- Rare mineral recovery.
- Survey assignments.

Logistics:

- Cargo delivery.
- Military resupply.
- Courier missions.
- Emergency deliveries.

Exploration:

- Scan unknown signals.
- Investigate derelicts.
- Recover scientific data.
- Discover new locations.

Industry:

- Manufacture equipment.
- Deliver components.
- Research assignments.

Planetary:

- Settlement defence.
- Military assault.
- Convoy protection.
- Infrastructure capture.

## 60. Mission progression

Provide difficulty tiers.

Higher reputation and capabilities may unlock more complex assignments.

Do not require a rigid character level.

Mission difficulty should reflect relevant skills, ship capability and expected opposition.

Missions should clearly display:

- Objectives.
- Location.
- Expected risks.
- Recommended ship capability.
- Rewards.
- Failure conditions.

## 61. Dynamic missions

Where possible, missions should arise from universe conditions.

Examples:

- A station lacking fuel requests emergency shipments.
- Pirate activity creates escort contracts.
- A planetary war creates military production demand.
- A newly detected signal creates exploration assignments.
- A damaged industrial installation creates repair missions.

Use controlled procedural generation combined with authored content.

## 62. NPC behaviour

NPC ships should have identifiable roles.

They may:

- Patrol.
- Mine.
- Trade.
- Escort.
- Haul.
- Investigate.
- Retreat.
- Call for reinforcements.
- Defend structures.

NPC activity should contribute to the impression of a living universe.

Background simulation may simplify distant NPC activity to reduce server processing costs.

---

# PART THIRTEEN — EXPLORATION AND WORMHOLES

## 63. Exploration gameplay

Exploration involves locating hidden or unknown phenomena.

Players use:

- Ship sensors.
- Survey equipment.
- Scanning probes.
- Signal analysis.
- Archaeological equipment.
- Hacking tools.

Discoveries may include:

- Hidden mining deposits.
- Derelict stations.
- Shipwrecks.
- Ancient ruins.
- Scientific anomalies.
- Unknown planetary locations.
- Lost blueprints.
- Rare resources.
- Temporary wormholes.

## 64. Scanning

Scanning should involve interpreting signal strength, estimated location and uncertainty.

More advanced equipment and skills improve scanning performance.

Players may deploy probes and adjust search patterns to narrow down a signature.

The interface should be visually clear and rewarding.

Avoid copying an existing game's scanning interface exactly.

## 65. Wormholes

Wormholes create temporary connections between systems.

They may have:

- Remaining lifetime.
- Mass allowance.
- Destination characteristics.
- Environmental effects.
- Stability indicators.

Some wormholes lead into permanently unregulated systems.

Others may connect distant known regions.

Connections may collapse after sufficient mass passes through or their lifetime expires.

Players should be able to investigate stability before committing to travel.

## 66. Wormhole habitation

Corporations may establish:

- Stations.
- Industrial operations.
- Mining facilities.
- Research facilities.
- Planetary settlements.

Logistics is more difficult because connections change.

Exploration pilots become essential for discovering safe routes.

Wormhole residents may develop substantial economic and military advantages at increased risk.

## 67. Discovery ownership

Players may record and share exploration data.

Support:

- Private bookmarks.
- Corporation bookmarks.
- Temporary navigation information.
- Exploration contracts.
- Survey data sales.

The universe should preserve a sense of genuine discovery.

Procedural generation must remain deterministic where persistent ownership depends on it.

---

# PART FOURTEEN — CORPORATIONS AND POLITICS

## 68. Player corporations

Players can create organisations with their own identity and objectives.

Corporation features:

- Name.
- Insignia.
- Description.
- Membership.
- Applications.
- Leadership.
- Roles.
- Permissions.
- Divisions.
- Corporation wallets.
- Shared inventories.
- Corporate contracts.
- Skill plans.
- Facilities.
- Stations.
- Planetary territories.

## 69. Corporate management

Support configurable permissions.

Possible roles:

- Chief executive.
- Director.
- Treasurer.
- Industrial director.
- Fleet commander.
- Recruitment officer.
- Logistics officer.
- Research director.
- Planetary governor.
- Station manager.

Corporation members must not automatically receive unrestricted access to valuable assets.

Provide transaction and administrative audit logs.

## 70. Alliances and diplomacy

Corporations may form alliances.

Support:

- Friendly relationships.
- Neutral relationships.
- Hostile relationships.
- Non-aggression agreements.
- Trade agreements.
- Military alliances.
- Access agreements.
- War declarations.

Political relationships should influence station access, identification and territorial interactions.

## 71. Sovereignty

Corporations and alliances may claim eligible territory.

Ownership may provide:

- Resource rights.
- Tax revenue.
- Infrastructure control.
- Station access control.
- Planetary development rights.
- Strategic military advantages.

Ownership must create responsibilities and vulnerabilities.

Defensive mechanics must consider time zones and reasonable player availability.

Avoid forcing corporations to defend valuable infrastructure continuously, 24 hours a day.

---

# PART FIFTEEN — PLAYER-BUILT STATIONS

## 72. Station construction

Players may construct stations in eligible locations.

Construction should require:

- An appropriate blueprint.
- Materials.
- Industrial components.
- Construction capability.
- Transportation.
- Time.
- Suitable location.

Stations are modular rather than universally identical.

## 73. Station modules

Support:

- Command centres.
- Docking bays.
- Warehouses.
- Shipyards.
- Refineries.
- Factories.
- Research laboratories.
- Market centres.
- Reactors.
- Fuel storage.
- Shield generators.
- Defence batteries.
- Sensor arrays.
- Repair facilities.
- Military barracks.
- Planetary deployment facilities.

## 74. Station specialisation

A corporation may establish:

- Industrial manufacturing station.
- Regional trade hub.
- Military fortress.
- Scientific laboratory.
- Mining processing station.
- Frontier outpost.
- Logistics depot.

Stations should have finite construction capacity, power and maintenance requirements.

## 75. Station economics

Owners may configure:

- Docking access.
- Manufacturing fees.
- Refining fees.
- Market fees.
- Storage charges.
- Repair fees.
- Corporate access privileges.

A successful station could become a valuable commercial enterprise.

## 76. Station vulnerability

Stations may be damaged, disabled, captured or destroyed according to applicable security and ownership rules.

Provide reasonable warning and reinforcement mechanics.

Players should understand the risks before storing valuable equipment in vulnerable structures.

Define asset recovery policies before releasing unrestricted station warfare.

---

# PART SIXTEEN — PLANETARY INDUSTRY

## 77. Planetary interaction

Planets are not merely decorative background objects.

Eligible planets may contain:

- Resource deposits.
- Settlements.
- Industrial infrastructure.
- Military installations.
- Strategic territories.
- Environmental hazards.
- Spaceports.

Players can inspect planets using an orbital planetary management view.

## 78. Planetary resources

Resource availability depends on:

- Planet type.
- Atmosphere.
- Temperature.
- Geological composition.
- Existing development.
- Environmental conditions.

Resources may include:

- Metals.
- Industrial minerals.
- Water.
- Chemicals.
- Fuel ingredients.
- Biological materials.
- Advanced manufacturing materials.

## 79. Planetary facilities

Construct and manage:

- Extractors.
- Mines.
- Factories.
- Refineries.
- Power stations.
- Storage facilities.
- Transport networks.
- Settlements.
- Spaceports.
- Defensive installations.

Planetary industrial gameplay must remain accessible without requiring constant attention.

Production progresses while the player is offline.

## 80. Planetary supply chains

Resources are extracted and transported to facilities.

Processed materials can be:

- Used locally.
- Stored.
- Sold.
- Transported into orbit.
- Used for military manufacturing.

Space transportation connects planetary industry with the regional economy.

## 81. Planetary ownership

Planets may be divided into strategic territories.

Different corporations can control different regions.

Control may provide:

- Resource access.
- Industrial capacity.
- Tax revenue.
- Strategic locations.
- Spaceport access.

Complete planetary ownership may require control of key locations and sufficient territorial influence.

Ownership must be persistent and connected to the rest of the universe.

---

# PART SEVENTEEN — PLANETARY WARFARE

## 82. Ground combat philosophy

Planetary warfare is a fully playable 3D real-time strategy game within Fractured Dominion.

It should not be an abstract progress bar or a passive simulation.

Players command military units and cooperate with other players.

The style should combine accessible RTS controls with realistic military-industrial presentation.

## 83. Planetary military units

Include:

- Infantry.
- Heavy infantry.
- Reconnaissance units.
- Light tanks.
- Heavy tanks.
- Mechanised infantry.
- Mechanised walkers.
- Artillery.
- Missile artillery.
- Fighters.
- Bombers.
- Transport aircraft.
- Anti-air units.
- Engineering units.
- Logistics vehicles.

Additional unit types may be introduced later.

## 84. Ground controls

Provide:

- Click selection.
- Drag-box selection.
- Group selection.
- Movement orders.
- Attack orders.
- Attack-move.
- Hold position.
- Patrol.
- Defend.
- Formation orders.
- Retreat.
- Control groups.
- Tactical map.
- Camera movement and zoom.
- Reinforcement management.

Controls must be familiar to experienced RTS players.

## 85. Cooperative military command

Multiple players can participate in one planetary campaign.

Example:

- Player A commands armoured formations.
- Player B commands artillery.
- Player C commands aircraft.
- Player D commands infantry.
- Player E manages logistics.
- Player F provides orbital support.

Players should be able to specialise without being forced to manage every unit type.

A single-player commander may control multiple divisions when appropriate.

## 86. Ground combat mechanics

Support:

- Terrain.
- Line of sight.
- Fog of war.
- Armour.
- Weapon range.
- Defensive cover.
- Movement speed.
- Artillery support.
- Air superiority.
- Anti-air defence.
- Repair.
- Reinforcements.
- Supply requirements.

Different unit types must counter one another.

No unit should be universally effective in every situation.

## 87. Planetary military production

Ground units should originate from the industrial economy.

Players manufacture:

- Tanks.
- Aircraft.
- Artillery.
- Infantry equipment.
- Ammunition.
- Fuel.
- Military components.

Equipment may be transported between planets and stations.

Destroyed military equipment creates new industrial demand.

Battlefield reinforcement must be linked to available equipment and transportation.

## 88. Planetary conquest

Battles may determine ownership of:

- Mines.
- Factories.
- Spaceports.
- Settlements.
- Command installations.
- Defensive installations.
- Strategic regions.

Victory should depend on configurable objectives rather than exclusively destroying every opposing unit.

Captured territory becomes part of the persistent universe.

## 89. Orbital support

Space pilots may contribute to planetary battles by:

- Delivering reinforcements.
- Transporting equipment.
- Intercepting supply vessels.
- Establishing blockades.
- Providing reconnaissance.
- Attacking eligible orbital installations.
- Supporting controlled orbital bombardment.

Planetary defences may include:

- Surface-to-orbit weapons.
- Planetary shields.
- Orbital defence platforms.

Orbital bombardment must be limited and counterable so that ground players remain strategically important.

## 90. Battlefield persistence

The planetary battle simulation may run as a separate instance.

Its results must update the persistent universe.

Surviving units, ownership, infrastructure damage and resource consumption must be recorded.

Prevent duplication of units and military equipment across battle instances.

---

# PART EIGHTEEN — FACTIONS AND ARTISTIC IDENTITY

## 91. General visual requirements

The game must look realistic, dark, gritty and industrial.

Visual design must communicate engineering purpose.

Do not create generic primitive shapes and describe them as finished spaceships.

A simple rectangular box with an engine attached is acceptable only as an explicitly labelled programming placeholder.

It is not acceptable as a completed faction ship.

## 92. Terran Colonial Directorate

Military-industrial faction.

Inspired by the atmosphere of the Colonial Marines from Aliens without reproducing protected franchise designs.

Characteristics:

- Long rectangular but structurally varied hulls.
- Layered armour.
- Industrial mechanical details.
- Exposed engines.
- Visible weapon turrets.
- Military identification numbers.
- Weathered gunmetal.
- Olive green plating.
- Restricted hazard yellow markings.

Gameplay tendencies:

- Armour.
- Railguns.
- Conventional weapons.
- Missiles.
- Military logistics.
- Planetary assault.

Ships:

Sentinel, Enforcer, Longbow, Ironclad, Dreadguard, Excavator, Atlas, Lifeline and Pathfinder.

## 93. Aurelian Federation

Advanced technological faction.

Characteristics:

- Precision-engineered angular hulls.
- Integrated propulsion.
- Segmented titanium armour.
- Graphite and muted blue markings.
- Restrained energy illumination.
- Advanced sensor assemblies.

Gameplay tendencies:

- Shields.
- Lasers.
- Electronic warfare.
- Sensors.
- Scientific exploration.

Ships:

Spectre, Pulsar, Aurora, Equinox, Ascendant, Prospector, Meridian, Aegis and Horizon.

## 94. Varkon Imperium

Authoritarian military faction.

Characteristics:

- Heavy brutalist hulls.
- Thick armour.
- Aggressive wedge-like silhouettes.
- Oversized weapons.
- Black steel.
- Muted crimson markings.
- Recessed industrial details.

Gameplay tendencies:

- Heavy armour.
- Plasma weapons.
- Torpedoes.
- Siege warfare.
- Heavy military units.

Ships:

Reaper, Ravager, Punisher, Tyrant, Obliterator, Drudge, Colossus, Custodian and Stalker.

## 95. Outer Systems Coalition

Independent frontier faction.

Characteristics:

- Modular construction.
- Exposed structural frameworks.
- External cargo containers.
- Industrial machinery.
- Visible repairs.
- Weathered steel.
- Rust-orange and industrial yellow markings.
- Functional asymmetry.

Gameplay tendencies:

- Drones.
- Resource extraction.
- Logistics.
- Exploration.
- Modular construction.

Ships:

Nomad, Outrider, Marauder, Pioneer, Behemoth, Harvester, Wayfarer, Mechanic and Trailblazer.

## 96. Faction balance

Faction identity provides tendencies, not permanent profession restrictions.

Every player can train into every faction's technology.

All factions should have meaningful advantages and disadvantages.

No faction should dominate every gameplay category.

---

# PART NINETEEN — PROFESSIONAL SHIP ASSET PRODUCTION

## 97. Asset development process

Do not begin final modelling from an undefined concept.

For every ship:

1. Establish its role.
2. Establish faction identity.
3. Create or obtain suitable visual references.
4. Design its silhouette.
5. Establish approximate dimensions.
6. Create front, side, top and rear reference views.
7. Build a low-detail structural model.
8. Review proportions.
9. Develop detailed geometry.
10. Create materials and textures.
11. Add functional attachment points.
12. Optimise geometry.
13. Render the finished asset.
14. Export to Godot.
15. Validate in the inspection hangar.
16. Obtain creative approval.

## 98. Ship silhouette requirements

Every ship must have an identifiable silhouette.

Do not simply create the same hull at different scales.

A frigate should not look like a scaled-down battleship.

A mining vessel should visibly contain extraction equipment and resource storage.

A logistics ship should contain appropriate support equipment.

A battleship should communicate heavy weapon capacity and structural mass.

## 99. Geometry requirements

Use appropriate combinations of:

- Bevelled structural geometry.
- Tapered hull sections.
- Layered armour.
- Recessed surfaces.
- Structural ribs.
- Engine housings.
- Weapon mounts.
- Maintenance panels.
- Sensor structures.
- Exhaust vents.
- Access hatches.
- Mechanical connections.
- Antennas.
- Navigation lights.

Details must appear structurally integrated.

Do not scatter random cubes across a hull merely to simulate complexity.

## 100. Material requirements

Use physically based rendering.

Provide:

- Base colour.
- Metallic properties.
- Roughness.
- Normal maps.
- Emissive maps where required.

Use weathering appropriate to material and location.

Include restrained:

- Paint wear.
- Scratches.
- Heat staining.
- Mechanical grime.
- Surface variation.
- Industrial identification markings.

Do not apply one uniform noisy texture across the entire ship.

## 101. Lighting

Preview ships under:

- Neutral studio lighting.
- Directional sunlight.
- Dark space lighting.
- Industrial hangar lighting.

Ships must remain visually readable.

Dark atmosphere must not make important geometry invisible.

Use believable light sources, restrained emissive effects and effective shadows.

## 102. Third-party assets

Use free assets when appropriate.

Sources may include:

- Sketchfab.
- Free3D.
- AmbientCG.
- Poly Haven.
- OpenGameArt.
- Fab.
- itch.io.
- Vinish.
- 3dassets.dev.

Verify every individual asset licence.

Prefer CC0 or CC BY.

Maintain attribution and modification records.

Never incorporate an asset simply because it is downloadable.

Avoid recognisable copyrighted franchise models.

## 103. Blender automation

Use Blender Python automation where it improves productivity.

Automation may generate:

- Structural components.
- Engine assemblies.
- Armour panels.
- Weapon mounts.
- Surface details.
- UV layouts.
- Material assignments.
- Export files.
- Preview renders.

Procedural generation must not become an excuse for poor artistic quality.

Use authored base shapes and curated modular components.

## 104. Asset deliverables

Each finished ship should have:

- Editable BLEND source.
- GLB or glTF game asset.
- Optimised geometry.
- UV mapping.
- PBR materials.
- Weapon sockets.
- Turret pivots.
- Engine sockets.
- Thruster sockets.
- Collision proxies.
- Levels of detail.
- Customisable material regions.
- Preview renders.
- Asset metadata.
- Licence records where applicable.

## 105. Performance targets

Provisional close-view triangle budgets:

- Frigate: 15,000–30,000.
- Destroyer: 25,000–45,000.
- Cruiser: 40,000–65,000.
- Battlecruiser: 50,000–90,000.
- Battleship: 75,000–150,000.
- Industrial ships: 20,000–60,000.

Provide lower-detail representations for distant ships.

Use benchmarking to establish appropriate real performance targets.

Triangle counts alone do not determine visual quality.

## 106. Asset approval gate

Before creating an entire fleet, complete one representative ship.

First ship: Terran Colonial Directorate Sentinel frigate.

The developer must provide:

- Front view.
- Rear view.
- Side view.
- Top view.
- Three-quarter perspective.
- In-engine screenshot.
- Material preview.
- Triangle count.
- Export validation.

Do not automatically proceed to all remaining ships until the creative director has approved the artistic quality.

A functioning placeholder and an approved production asset are different development stages.

---

# PART TWENTY — USER INTERFACE AND IMMERSION

## 107. Interface philosophy

Use a professional science-fiction interface.

It should be readable, responsive and functional.

Avoid excessive visual clutter.

Use:

- Dark neutral panels.
- Restrained faction colours.
- Clear typography.
- Consistent spacing.
- Accurate icons.
- Contextual information.
- Resizable and movable windows where appropriate.

Do not recreate EVE's interface exactly.

## 108. Main space HUD

Display relevant information:

- Ship velocity.
- Thrust.
- Shield status.
- Armour status.
- Hull integrity.
- Reactor or capacitor status.
- Heat.
- Selected target.
- Target distance.
- Fitted weapons.
- Equipment status.
- Navigation information.
- Local overview.
- Fleet status.
- Mission objectives.
- Cargo capacity.

The interface should remain usable during combat.

Provide configurable HUD elements.

## 109. Station interaction

When docking, transition to a believable hangar or station interface.

The player's ship should be visible where practical.

Station services may include:

- Market.
- Inventory.
- Ship fitting.
- Repairs.
- Industry.
- Research.
- Mission agents.
- Corporation offices.
- Contracts.
- Insurance.
- Medical or character services.

Walking around station interiors is not required for the initial release.

Prioritise useful services and visual atmosphere before developing extensive character movement.

## 110. Industry interfaces

Industry interfaces should clearly communicate:

- Recipes.
- Materials.
- Jobs.
- Costs.
- Completion times.
- Estimated profitability.
- Missing components.

Provide convenient purchasing and inventory integration without automatically transporting goods.

## 111. Audio

Use realistic industrial sound design.

Include:

- Engine hum.
- Thruster effects.
- Weapon effects.
- Mechanical docking sounds.
- Hangar ambience.
- Radio communications.
- Warning systems.
- Scanner effects.

Space audio may be presented as a stylised ship-generated representation for gameplay readability.

Music should be atmospheric and restrained.

Avoid constant dramatic music during ordinary activities.

---

# PART TWENTY-ONE — MULTIPLAYER AND PERSISTENCE

## 112. Persistent universe

The long-term goal is one persistent multiplayer universe.

Do not hardcode a small maximum universe size.

Start with a local authoritative simulation and small private multiplayer environment.

The game must eventually preserve:

- Characters.
- Skills.
- Ships.
- Equipment.
- Inventories.
- Locations.
- Wallets.
- Markets.
- Contracts.
- Manufacturing jobs.
- Corporations.
- Stations.
- Planets.
- Territorial ownership.

## 113. Authoritative server

Clients render graphics and submit commands.

The server validates and controls:

- Combat.
- Movement authority.
- Inventory changes.
- Market transactions.
- Skill training.
- Manufacturing.
- Ownership.
- Mission rewards.
- Corporation permissions.

Do not trust clients with authoritative economic or combat outcomes.

## 114. Simulation architecture

Separate:

- Spaceflight simulation.
- Combat simulation.
- Character services.
- Economy.
- Industry.
- Missions.
- Corporations.
- Exploration.
- Stations.
- Planetary industry.
- Planetary battles.
- Persistence.
- Networking.
- Client rendering.

Keep boundaries clear without prematurely implementing dozens of independent network services.

A modular monolith is appropriate initially.

## 115. Networking

Support appropriate:

- State replication.
- Client prediction.
- Interpolation.
- Server reconciliation.
- Interest management.
- Configurable simulation frequency.
- Reliable transactions.
- Connection recovery.

Avoid sending every entity in the universe to every connected player.

Replicate relevant local and strategic information.

## 116. Scaling

Initially run on a local PC.

Later deploy onto an affordable Linux VPS.

Provisional starting specifications:

- 4 vCPUs.
- 8 GB RAM.
- Approximately 75 GB NVMe storage.
- PostgreSQL.
- Ubuntu Server.

Initial hosting budget approximately £10 per month.

These specifications are targets, not proven capacity figures.

Eventually support independently deployable:

- Solar systems.
- Busy combat regions.
- Planetary battles.
- Shared persistent services.

Use real load testing before making player capacity claims.

## 117. Offline simulation efficiency

Use timestamp-based systems for:

- Skill training.
- Manufacturing.
- Research.
- Planetary extraction.
- Scheduled maintenance.

Inactive systems may use simplified simulation.

Do not run unnecessary full-detail physics or NPC decision-making where no players can observe or interact with it.

Persistent outcomes must remain correct.

## 118. Security and data integrity

Implement:

- Secure authentication.
- Password hashing.
- Permission validation.
- Transactional inventory changes.
- Atomic economic transactions.
- Audit logs.
- Database migrations.
- Backups.
- Recovery procedures.
- Rate limiting.
- Server-side validation.

Test for duplication, invalid transactions and unauthorised access.

---

# PART TWENTY-TWO — ONBOARDING AND PLAYER EXPERIENCE

## 119. New-player experience

A new player should enter a believable introductory system.

Provide a basic starter ship and guided interaction.

Teach:

1. Camera controls.
2. Direct flight.
3. Tactical commands.
4. Targeting.
5. Docking.
6. Inventory.
7. Mining.
8. Selling.
9. Ship fitting.
10. Skill training.
11. Missions.
12. Basic combat.

Tutorials should explain why these activities matter.

Avoid overwhelming the player with every possible feature at once.

## 120. Career introductions

Provide optional introductory programmes:

- Combat.
- Mining.
- Industry.
- Exploration.
- Logistics.
- Trade.
- Planetary operations.

Players may complete all programmes.

Career programmes do not establish permanent classes.

## 121. Player freedom

Players should be capable of setting personal goals.

Possible goals:

- Purchase a first cruiser.
- Build a first ship.
- Discover a wormhole.
- Establish a corporation.
- Create a profitable trade route.
- Build a station.
- Manufacture proprietary ships.
- Conquer a planetary territory.
- Establish an industrial empire.

The game should provide tools and information without prescribing a single correct way to play.

---

# PART TWENTY-THREE — EXAMPLE GAMEPLAY EXPERIENCES

## 122. New mining pilot

A new player receives a basic mining vessel.

They undock and manually fly away from the station.

They switch to tactical navigation and warp to an asteroid belt.

They survey nearby asteroids and identify useful resources.

They move into mining range and activate extraction equipment.

Mining beams visibly interact with the asteroid.

After filling the cargo hold, the player returns to the station.

They compare local market prices and decide whether to sell immediately or create an order.

They use the proceeds to purchase better equipment and begin training mining skills.

## 123. Combat pilot

A player accepts a pirate elimination mission.

They fit weapons, defensive equipment and propulsion modules.

They travel to the encounter location.

They use tactical mode to identify enemy ships.

They switch to direct flight to evade attacks and improve positioning.

They prioritise a hostile propulsion-disruption ship.

They manage weapon range, energy and defensive systems.

After destroying the pirates, they recover salvage and return for payment.

## 124. Industrialist

A player researches a frigate blueprint.

They compare manufacturing costs across regional markets.

They purchase minerals and transport them to a factory.

They begin production.

While offline, the manufacturing job progresses.

When completed, the player lists the frigates for sale.

Their corporation later establishes its own manufacturing station.

## 125. Explorer

A player detects an unknown signature.

They deploy scanning probes and determine its location.

The signature is a temporary wormhole.

They inspect its stability, enter and discover an unexplored system.

They identify a hidden industrial resource deposit and an ancient installation.

They recover research data and record navigation information.

They sell selected survey information to an industrial corporation.

## 126. Corporate planetary invasion

A corporation identifies an enemy-controlled planet containing valuable industrial resources.

Industrial members manufacture tanks, aircraft and support vehicles.

Logistics members transport equipment to a forward station.

Combat fleets establish orbital access.

Ground commanders deploy military divisions.

Several players coordinate infantry, armour, artillery and air support.

The orbital fleet protects incoming reinforcement transports.

The corporation captures an industrial region and spaceport.

Persistent ownership changes.

New extraction facilities generate resources for future production.

Every participating profession contributes to the outcome.

## 127. Player ship designer

A scientist discovers an advanced propulsion technology.

A corporation acquires the research.

Its engineering department develops a new interceptor design.

The design sacrifices armour for acceleration and agility.

A prototype is manufactured and tested.

The design is registered.

The corporation produces a limited production run.

Other players recognise the ship by its distinctive appearance and manufacturer.

The corporation sells manufacturing licences to approved partners.

---

# PART TWENTY-FOUR — DEVELOPMENT PROCESS

## 128. Project documentation

Maintain permanent project documentation.

Required files:

- README.md
- AGENTS.md
- CHANGELOG.md
- docs/GAME_DESIGN_DOCUMENT.md
- docs/TECHNICAL_ARCHITECTURE.md
- docs/ROADMAP.md
- docs/DEVELOPMENT_PROGRESS.md
- docs/GAMEPLAY_BALANCE.md
- docs/ECONOMY_DESIGN.md
- docs/NETWORK_ARCHITECTURE.md
- docs/art/SHIP_DESIGN_BIBLE.md
- docs/art/ASSET_REGISTER.md
- docs/art/ASSET_PIPELINE.md
- docs/DECISION_LOG.md

The AGENTS.md file must instruct future coding sessions to consult the relevant design documentation before changing gameplay systems.

Record approved decisions and distinguish them from proposed mechanics.

Do not silently remove previously agreed features.

## 129. Development stages

### Version 0.1 — Spaceflight foundation

- Main menu.
- Character creation.
- Save and load.
- One solar system.
- One station.
- One planet.
- One asteroid belt.
- Flyable frigate.
- Direct flight.
- Tactical commands.
- Camera controls.
- Target selection.
- Warp.
- Docking.
- Basic HUD.

### Version 0.2 — Mining and inventory

- Mining equipment.
- Resource extraction.
- Asteroid depletion.
- Cargo capacity.
- Inventory.
- Refining.
- Basic station trading.

### Version 0.3 — Combat

- Weapons.
- Turret tracking.
- Shield, armour and hull.
- NPC enemies.
- Basic combat AI.
- Ship fitting.
- Wrecks.
- Salvaging.

### Version 0.4 — Economy and industry

- Markets.
- Buy and sell orders.
- Wallets.
- Manufacturing.
- Standard blueprints.
- Research.
- Production persistence.

### Version 0.5 — Character progression and NPC organisations

- Offline skill training.
- Training queue.
- Skills.
- NPC factions.
- NPC corporations.
- Mission agents.
- Reputation.

### Version 0.6 — Exploration

- Scanning.
- Hidden locations.
- Derelicts.
- Wormholes.
- Scientific discoveries.

### Version 0.7 — Player corporations and stations

- Membership.
- Corporate wallets.
- Permissions.
- Modular stations.
- Station services.

### Version 0.8 — Planetary industry

- Planetary territories.
- Extraction.
- Factories.
- Resource transportation.
- Infrastructure.

### Version 0.9 — Planetary warfare

- RTS controls.
- Ground vehicles.
- Aircraft.
- Military AI.
- Territorial objectives.
- Persistent battle outcomes.

### Version 0.10 — Advanced engineering

- Modular ship design.
- Custom blueprints.
- Experimental research.
- Prototype testing.
- Licensing.

### Version 0.11 — Expanded multiplayer

- Persistent shared universe.
- PvP.
- Cooperative missions.
- Player markets.
- Corporate warfare.
- Load testing.

### Version 0.12 — Combined warfare

- Alliances.
- Sovereignty.
- Orbital support.
- Planetary invasions.
- Persistent campaigns.

### Version 1.0 — Initial public release

Release only when the established gameplay systems are sufficiently stable, understandable and tested.

Networking foundations and local multiplayer tests must begin much earlier than version 0.11.

These stages are development milestones, not fixed delivery dates.

## 130. Development quality standards

Every implemented system must have:

- Defined purpose.
- Documented behaviour.
- Data-driven configuration where practical.
- Appropriate automated tests.
- Error handling.
- Persistence where applicable.
- Clear user interaction.
- Integration with related systems.

Do not introduce nonfunctional buttons and represent them as finished features.

Clearly mark development placeholders.

Do not fabricate build results or claim tests have passed without running them.

## 131. First playable vertical slice

The first complete gameplay demonstration should allow a player to:

1. Start the game.
2. Create or load a character.
3. Enter a station.
4. Inspect their spaceship.
5. Undock.
6. Manually pilot the ship.
7. Switch to tactical controls.
8. Warp to an asteroid belt.
9. Survey an asteroid.
10. Extract resources.
11. Return to the station.
12. Dock.
13. Sell resources.
14. Receive currency.
15. Save progress.
16. Restart the game and retain their progress.

Once this works, expand the slice to include:

- Purchasing equipment.
- Ship fitting.
- A pirate combat encounter.
- Salvaging.
- Skill training.
- Manufacturing a replacement ship.

A functioning end-to-end gameplay loop is more important than a large collection of incomplete systems.

---

# PART TWENTY-FIVE — IMMEDIATE INSTRUCTIONS TO CODEX

## 132. Existing project assessment

Inspect the existing Fractured Dominion workspace.

Determine:

- Current source code.
- Current game engine project.
- Installed development tools.
- Existing ship models.
- Existing gameplay mechanics.
- Build status.
- Test status.
- Documentation status.

Do not delete functioning existing systems without a clear technical reason.

Back up or commit significant existing work before major changes.

## 133. Establish the permanent creative specification

Save this complete document as:

`docs/GAME_DESIGN_DOCUMENT.md`

Integrate the previously established ship design bible and server architecture documentation.

Ensure future development sessions consult these documents.

Create a concise project instruction file that references the detailed documents.

## 134. Review existing spaceship assets

Assess the current ship designs.

If a model is a primitive box with an engine, classify it as a programming placeholder.

Do not treat it as an approved production asset.

Retain useful placeholder assets for testing.

Develop a separate production-quality Sentinel frigate using the established faction aesthetic.

Use visual references, Blender modelling, modular components and realistic materials.

If the required artistic quality cannot be achieved through procedural generation alone, use suitable licensed models or authored geometry and modify them appropriately.

## 135. Immediate gameplay priority

Develop enjoyable direct and tactical spaceflight.

Do not postpone meaningful ship control until after dozens of menus and economic systems have been created.

Implement and test:

- Smooth manual flight.
- Camera behaviour.
- Acceleration.
- Inertia.
- Tactical approach commands.
- Orbit commands.
- Stopping and braking.
- Ship manoeuvrability.
- Target interaction.

Demonstrate that frigate movement feels responsive and believable.

Then establish docking, mining and selling.

## 136. Creative approval

The project owner is the creative director.

Major artistic changes, permanent gameplay restrictions, monetisation decisions and departures from this design document require discussion.

Use reasonable temporary technical defaults during implementation.

Record those defaults so they can be reviewed.

## 137. Reporting

At the end of every significant development session, report:

- What was implemented.
- What was tested.
- What genuinely works.
- What remains a placeholder.
- What failed.
- Known bugs.
- Screenshots or preview renders where relevant.
- Files created or modified.
- Build and test results.
- Decisions requiring creative approval.
- Recommended next milestone.

## Final instruction

Fractured Dominion is an ambitious long-term game development project.

Do not attempt to build the entire MMO at once.

Build functional, attractive, interconnected gameplay systems incrementally.

The player should feel they are participating in a believable science-fiction civilisation, not navigating a collection of disconnected menus.

The game must have its own identity.

The immediate priority is to establish excellent spaceship control, a believable visual environment and a complete mining and trading gameplay loop, supported by architecture capable of future expansion.

Begin actual implementation after reviewing the existing project.

Do not stop at documentation.