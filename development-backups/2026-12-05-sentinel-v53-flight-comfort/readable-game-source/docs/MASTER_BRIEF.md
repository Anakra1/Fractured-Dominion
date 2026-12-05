# FRACTURED DOMINION
## Master Game Development Brief

### 1. Project objective

Develop an original, fully 3D, persistent science-fiction sandbox PC game called Fractured Dominion.

The game takes conceptual inspiration from:

- EVE Online — economy, industry, skill progression and corporations.
- Supreme Commander — large-scale ground warfare.
- Command & Conquer — strategic military combat.
- Planetary Annihilation — planetary conquest.
- Elite Dangerous — exploration and space environments.

Do not copy proprietary source code, assets, ship designs, faction names, lore or interfaces. Develop an original intellectual property.

The long-term objective is a persistent multiplayer universe with an interconnected player economy, space warfare, planetary warfare, industry, exploration and corporate territorial ownership.

### 2. Development environment

Use:

- Godot 4 .NET.
- C#.
- Native 3D graphics.
- SQLite for local persistent storage.
- PostgreSQL for future multiplayer persistence.
- ASP.NET Core where appropriate for server services.
- Blender-compatible 3D assets.
- Git version control.
- Windows 10/11 as the initial target platform.

Inspect the local development environment before starting. Identify installed SDKs, game engines and development tools. Do not overwrite unrelated projects.

### 3. Fundamental design principles

- No character classes.
- No permanent career restrictions.
- All characters can eventually learn every skill.
- Real-time offline skill training.
- Player-driven economy.
- Meaningful equipment and ship destruction.
- Persistent corporate and individual ownership.
- Interconnected space and planetary gameplay.
- Player innovation through research and engineering.
- Avoid pay-to-win mechanics.
- Data-driven content.
- Modular and expandable architecture.
- Server-authoritative simulation.

### 4. Universe

Implement support for:

- Solar systems.
- Stars.
- Planets.
- Moons.
- Asteroid belts.
- Ice belts.
- Gas clouds.
- Stargates.
- NPC stations.
- Player-built stations.
- High-security regions.
- Low-security regions.
- Lawless regions.
- Wormhole systems.
- Unexplored space.
- Ancient ruins.
- Abandoned installations.
- Procedurally generated exploration locations.

Long-term initial universe targets:

- 30 solar systems.
- Four major original NPC factions.
- 12 NPC corporations.
- Approximately 100 planets.
- Approximately 20 NPC stations.

These are expandable content targets, not hardcoded limits.

### 5. Spaceships

Initial ship classes:

- Frigates.
- Destroyers.
- Cruisers.
- Battlecruisers.
- Battleships.
- Mining frigates.
- Mining barges.
- Advanced mining vessels.
- Mining command ships.
- Industrial haulers.
- Blockade runners.
- Freighters.
- Logistics ships.
- Exploration ships.
- Electronic warfare ships.

Capital ships are reserved for later development.

Implement modular ship fitting with:

- Weapon hardpoints.
- Equipment slots.
- Power requirements.
- Computing requirements.
- Reactor capacity.
- Capacitor.
- Shields.
- Armour.
- Hull integrity.
- Engines.
- Cargo holds.
- Drone bays.
- Sensors.
- Electronic warfare equipment.
- Damage resistances.
- Propulsion systems.

Support different combat roles including sniping, brawling, tackling, fleet support, logistics and electronic warfare.

### 6. Combat

Implement:

- PvE combat.
- PvP combat.
- NPC pirates.
- NPC military fleets.
- Target locking.
- Turret weapons.
- Railguns.
- Lasers.
- Plasma weapons.
- Projectile weapons.
- Missiles.
- Torpedoes.
- Combat drones.
- Electronic warfare.
- Shield and armour repair.
- Fleet formations.
- Fleet command bonuses.
- Ship destruction.
- Wrecks.
- Looting.
- Salvaging.
- Security status and criminal consequences.

Combat calculations must be separated from rendering.

### 7. Character skills

Implement a classless skill system inspired by real-time skill training.

Requirements:

- Five levels per skill.
- Skill points.
- Skill complexity multipliers.
- Real-time training.
- Offline progression.
- Persistent training queue.
- Skill prerequisites.
- Training completion estimates.
- Reusable training plans.
- Importable and exportable plans.
- Corporation-created plans.
- Unallocated skill points.
- Role-specific ship mastery.
- No skill loss when ships are destroyed.
- No permanent restrictions on professions or faction technology.

Skill categories:

- Spaceship Command.
- Gunnery.
- Missile Systems.
- Drone Systems.
- Engineering.
- Shields.
- Armour.
- Navigation.
- Targeting.
- Electronic Warfare.
- Mining.
- Resource Processing.
- Industry.
- Science.
- Blueprint Engineering.
- Exploration.
- Trade.
- Logistics.
- Corporation Management.
- Fleet Command.
- Station Engineering.
- Planetary Industry.
- Planetary Command.
- Diplomacy.
- Colonisation.

Use timestamp-based progression for offline training. The system should not need to simulate every second while the character is offline.

All skills, prerequisites, effects and training multipliers must be data-driven.

### 8. Economy and player markets

Develop a persistent economic simulation supporting:

- Buy orders.
- Sell orders.
- Regional markets.
- Local station markets.
- Market history.
- Trading fees.
- Market taxes.
- Player contracts.
- Courier contracts.
- Manufacturing contracts.
- Corporation wallets.
- Individual wallets.
- Transaction histories.
- NPC market participants.
- Supply and demand.
- Item transportation between locations.

Most equipment should eventually be manufactured by players.

NPC supply should support the economy without permanently making player manufacturing irrelevant.

All financial transactions must be validated and atomic.

### 9. Mining and resource extraction

Implement:

- Asteroid mining.
- Ice mining.
- Gas harvesting.
- Mining lasers.
- Mining drones.
- Mining fleet bonuses.
- Ore compression.
- Refining.
- Reprocessing efficiency.
- Resource depletion and regeneration.
- Rare resources.
- Planetary extraction.

Mining should support solo players and cooperative industrial fleets.

### 10. Manufacturing and blueprints

Implement:

- Blueprint originals.
- Limited-run blueprint copies.
- Material efficiency research.
- Manufacturing time research.
- Blueprint copying.
- Manufacturing jobs.
- Research jobs.
- Advanced materials.
- Chemical reactions.
- Ship manufacturing.
- Module manufacturing.
- Ammunition manufacturing.
- Drone manufacturing.
- Ground vehicle manufacturing.
- Station module manufacturing.

Every blueprint must have a unique identity, version and manufacturing requirements.

Design the blueprint architecture from the beginning to accommodate future player-created ship designs.

### 11. Custom blueprint engineering

Later development must support players researching and designing proprietary ships.

Customisation options:

- Hull configurations.
- Weapon hardpoints.
- Armour.
- Shields.
- Reactor output.
- Capacitor.
- Propulsion.
- Cargo capacity.
- Drone capacity.
- Sensors.
- Electronic warfare systems.
- External appearance.
- Corporation markings.

Implement engineering budgets and trade-offs to prevent universally superior designs.

Support:

- Prototype manufacturing.
- Experimental technology.
- Blueprint registration.
- Intellectual property ownership within the game.
- Manufacturing licences.
- Blueprint copy sales.
- Licensing royalties.
- Design revisions.
- Manufacturer identification.
- Individual ship serial numbers.
- Production histories.

A corporation should be capable of becoming a recognised ship manufacturer.

### 12. NPC factions and corporations

Implement:

- Original factions and lore.
- NPC corporations.
- Mission agents.
- Character standings.
- Corporation standings.
- Loyalty rewards.
- Faction warfare.
- Diplomacy.
- Political relationships.
- Hostile and friendly NPC behaviour.

### 13. Player corporations and alliances

Implement:

- Corporation creation.
- Membership.
- Applications.
- Roles and permissions.
- Divisions.
- Corporation wallets.
- Shared hangars.
- Corporate assets.
- Corporation taxation.
- Corporation contracts.
- Corporation skill plans.
- Diplomacy.
- Alliances.
- War declarations.
- Station ownership.
- Planetary ownership.
- Territorial sovereignty.

Corporations should support specialised industrial, military, exploration, logistics and scientific organisations.

### 14. Missions

Support multiple mission categories:

- Combat.
- Mining.
- Logistics.
- Courier.
- Exploration.
- Rescue.
- Escort.
- Salvaging.
- Manufacturing.
- Scientific research.
- Faction warfare.
- Planetary assault.
- Planetary defence.
- Blockade running.

Mission definitions and objectives should be configurable through data files or development tools.

### 15. Exploration and wormholes

Implement:

- Probe scanning.
- Hidden signatures.
- Data sites.
- Relic sites.
- Hacking.
- Ancient installations.
- Abandoned stations.
- Derelict ships.
- Rare blueprint discoveries.
- Unknown planetary systems.
- Temporary wormhole connections.
- Wormhole mass limitations.
- Wormhole lifetimes.
- Environmental effects.
- Wormhole-space colonies.
- Wormhole-space player stations.

Allow players to discover valuable locations and sell exploration information through contracts.

### 16. Player-built space stations

Create a modular station construction system.

Station modules:

- Command centres.
- Docking bays.
- Shipyards.
- Research laboratories.
- Manufacturing facilities.
- Refineries.
- Market centres.
- Warehouses.
- Reactors.
- Shield generators.
- Defence batteries.
- Sensor arrays.
- Military barracks.
- Fuel depots.
- Repair facilities.

Station owners should be able to determine access permissions, fees and taxes.

Support industrial stations, trade hubs, military fortresses, scientific installations and frontier outposts.

Include fuel requirements, maintenance, vulnerability mechanics and ownership transfer.

### 17. Planetary industry

Planets should contain:

- Resource deposits.
- Extraction facilities.
- Factories.
- Refineries.
- Power stations.
- Settlements.
- Warehouses.
- Spaceports.
- Military installations.
- Transport networks.
- Defensive structures.

Corporations should be capable of developing planetary infrastructure, transporting resources into orbit and manufacturing military and civilian equipment.

### 18. Planetary warfare

Develop a separate but interconnected 3D real-time strategy gameplay mode.

Ground units:

- Infantry.
- Heavy infantry.
- Light tanks.
- Heavy tanks.
- Artillery.
- Mechanised walkers.
- Fighters.
- Bombers.
- Transport aircraft.
- Anti-air vehicles.
- Engineering units.
- Logistics vehicles.

Gameplay features:

- Unit selection.
- Group commands.
- Movement orders.
- Attack orders.
- Tactical formations.
- Terrain.
- Fog of war.
- Resource and supply management.
- Base construction.
- Defensive structures.
- Territory capture.
- Reinforcements.
- AI-controlled armies.
- Multiplayer cooperative armies.

Allow multiple players to control different divisions during the same planetary battle.

Example:

- Player A commands tanks.
- Player B commands artillery.
- Player C commands fighters and bombers.
- Player D commands infantry.
- Player E commands orbital fleet support.

Planetary ownership must have economic and political consequences.

### 19. Orbital and planetary interaction

Support future interconnected combat between space and ground forces:

- Orbital bombardment.
- Planetary defence batteries.
- Blockades.
- Troop transportation.
- Reinforcement deliveries.
- Supply interception.
- Orbital surveillance.
- Ground-to-space communications.
- Planetary shields.

Space and planetary simulation must share the same persistent ownership and economic systems.

### 20. User interface

Create an original, professional science-fiction interface.

Required future interfaces:

- Character sheet.
- Skill catalogue.
- Skill queue.
- Ship fitting.
- Inventory.
- Cargo hold.
- Overview.
- Targeting.
- Solar system map.
- Galaxy map.
- Market.
- Manufacturing.
- Blueprint catalogue.
- Blueprint designer.
- Corporation management.
- Fleet management.
- Mission journal.
- Exploration scanner.
- Station management.
- Planetary industry.
- Planetary warfare.

Support scalable interfaces and configurable controls.

### 21. Software architecture

Separate the game into modules:

- Core simulation.
- Client rendering.
- Persistence.
- Networking.
- Character management.
- Skill system.
- Universe generation.
- Navigation.
- Combat.
- Inventory.
- Economy.
- Industry.
- Blueprints.
- Corporations.
- Factions.
- Missions.
- Exploration.
- Stations.
- Planetary industry.
- Planetary warfare.
- User interface.
- Development tools.

Use stable entity identifiers and versioned data schemas.

Keep gameplay logic independent of Godot scene rendering where practical.

Design the simulation around authoritative commands and validated state changes.

Use automated tests for economic transactions, manufacturing, skill progression, inventory and combat calculations.

### 22. Initial project directory

Create a structure similar to:

```text
FracturedDominion/
    docs/
    src/
        Core/
        Simulation/
        Client/
        Server/
        Persistence/
        Networking/
    tests/
    assets/
        ships/
        planets/
        stations/
        environments/
        ground_units/
        audio/
        ui/
    data/
        ships/
        skills/
        modules/
        resources/
        blueprints/
        factions/
        corporations/
        missions/
        systems/
    tools/
    builds/
    README.md
    CHANGELOG.md
    ROADMAP.md
```

Adapt the structure to Godot and .NET conventions where necessary.

### 23. Development roadmap

- v0.1 — Core 3D spaceflight.
- v0.2 — Mining, inventory and refining.
- v0.3 — Combat, fitting and NPC AI.
- v0.4 — Markets, industry and blueprints.
- v0.5 — Skills, factions, corporations and missions.
- v0.6 — Exploration and wormholes.
- v0.7 — Player-built stations.
- v0.8 — Planetary industry.
- v0.9 — Planetary RTS warfare.
- v0.10 — Custom blueprint engineering.
- v0.11 — Expanded persistent multiplayer.
- v0.12 — Sovereignty and combined warfare.
- v1.0 — Initial public release.

Networking architecture and multiplayer testing must begin earlier than v0.11.

### 24. Immediate development instructions

Begin implementation now.

First:

1. Inspect the local development environment.
2. Create a dedicated Fractured Dominion project directory.
3. Initialise Git.
4. Create the complete Game Design Document.
5. Create the technical architecture document.
6. Create the development roadmap.
7. Create the Godot .NET project.
8. Establish the core C# simulation library.
9. Establish automated testing.
10. Implement the first playable prototype.

The first prototype should contain:

- Main menu.
- New character creation.
- Saved character.
- One solar system.
- One star.
- One planet.
- One space station.
- One asteroid belt.
- One flyable frigate.
- Placeholder 3D models.
- Camera rotation and zoom.
- Ship selection.
- Click-to-move navigation.
- Approach commands.
- Orbit commands.
- Stop commands.
- Basic warp travel.
- Station docking and undocking.
- Target selection.
- Basic HUD.
- Persistent save and load.

Then implement a simple end-to-end gameplay loop:

Undock, travel to an asteroid belt, mine ore, return to the station, dock and sell the ore.

Do not attempt to implement the entire MMO in the first development session.

Prioritise a working, compilable, testable game over excessive initial complexity.

Use original placeholder assets until suitable permanent assets are available.

Maintain documentation and update the changelog as features are implemented.

Do not stop after producing a theoretical plan. Begin creating the project files and implementing the playable prototype using the available local tools.

At the end of each development session, report:

- Features implemented.
- Files created or modified.
- Build status.
- Test results.
- Known bugs.
- Technical decisions.
- Next development milestone.
- Instructions for launching the game.

This is a long-term independent game development project. All architectural decisions should consider future expansion without prematurely overengineering the initial prototype.