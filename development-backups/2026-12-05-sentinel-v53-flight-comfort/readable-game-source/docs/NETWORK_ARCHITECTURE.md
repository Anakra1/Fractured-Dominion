4 December correctness update: protocol8 adds authority-owned station clearance/departure/approach/docking phase, waypoint and progress. Host and clients must restart together. Save schema, account ownership and raw coordinates are retained. See SPATIAL_CORRECTNESS_2026-12-04.md.

R04 update (29 November): protocol7 and station layout4 replace the station with the owner-requested 200× assembly. Docking/arrival coordinates and expanded system locations are shared by client and authority. Restart local hosts and clients together; account/ownership saves are retained.

# Network architecture

29 November station-layout update: gameplay protocol 6 rejects stale clients/hosts after the enlarged station and internal docking corridors. Docking movement and completion run in shared Core on the authority; clients display positions and docked state. Restart local test host and clients together. Account/ownership data is preserved. See `art/ASTER_ANCHORAGE_R03.md` for layout migration and current internal-docking scope.

Creative baseline: master design §§112–118. Detailed authority/transaction notes remain in [ARCHITECTURE.md](ARCHITECTURE.md); implemented chat contracts are in [CHAT.md](CHAT.md).

Current v0.2.0: the loopback chat host remains on port 5187. A separate gameplay host on port 5188 now authenticates saved local accounts and owns 30 Hz manual/tactical movement, target locking, fitted weapon cycles and PvP damage. Two actual Godot clients render snapshots and exchange fire in the same test system. Online test pilots persist on the host; normal offline saves remain separate. See [multiplayer test guide](MULTIPLAYER_TEST.md).

Implemented boundary: bearer sessions derive actor ownership, monotonically ordered requests prevent replayed actions, input leases release stale thrust/boost, and snapshots never become trusted client uploads. Snapshot copies omit other pilots' private hangar/cargo/wallet. The first scene uses polling/interpolation, one shared system and a development session cap. Next: integrate shared station/economy/NPC/chat features, then measure prediction/reconciliation, interest management and a more efficient transport under latency.

Use transactional inventory/economy changes, command idempotency, scoped permissions, rate limits, migrations, audit records and recovery testing before public deployment. Start with a modular monolith, not dozens of speculative services. Begin private multi-client tests well before the expanded-multiplayer milestone.

Linux/PostgreSQL/VPS hosting and approximately £10/month are future targets from the design document. They are neither a chosen provider nor measured player capacity. No hosting purchase, public endpoint or security change is authorised by this architecture note.
