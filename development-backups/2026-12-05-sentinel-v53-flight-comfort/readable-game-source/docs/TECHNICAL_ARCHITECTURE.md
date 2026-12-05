# Technical architecture — design reconciliation

Read the master design §§7, 8–12 and 112–118 alongside the detailed [existing architecture](ARCHITECTURE.md). That file records the local prototype and future service boundaries; stale statements about native-only ship art are superseded by the current [asset pipeline](art/ASSET_PIPELINE.md).

Current modules: `Core` owns local gameplay rules; `Persistence` owns SQLite storage; `Client` owns Godot rendering/input; `Networking` and `Server` now provide both loopback chat and the separate authenticated local gameplay test. Godot 4.5.2 .NET and C# target Windows PC. This is a modular application, not an implemented distributed MMO.

The local v0.1.5 flight foundation now owns position, orientation, linear/angular velocity, validated manual input and configurable thrust/assistance in `Core/Flight.cs`. Manual and tactical steering feed the same ship-frame force constraints/integration. Client camera state is separate; Godot uses physics updates and interpolated presentation. Mode changes preserve motion and braking settles it progressively. Orientation saves additively; reload starts at rest. v0.2.0 now runs these same movement rules on the gameplay host and replicates player snapshots; production prediction/reconciliation remains ahead. Numerical values remain provisional until playtested; see [flight guide](FLIGHT_CONTROLS.md).

Coordinate design must support sector-local simulation and floating rendering origins. The existing enlarged single-scene prototype is a demonstration, not the final universe representation. Preserve the travel illusion while avoiding system-wide conventional physics and floating-point precision assumptions.

Rendering, visual sockets and component libraries do not define damage, ownership, engineering budgets or manufacturing rights. Use stable content/entity/design-revision identifiers and transactional persistence. Future offline skills, industry and planetary work use timestamp settlement, not continuously simulated absent players.

The owner supplies creative direction and approval. Keep implementation evidence, proposed designs and accepted decisions separate. See [networking](NETWORK_ARCHITECTURE.md), [balance](GAMEPLAY_BALANCE.md) and [decisions](DECISION_LOG.md).

Shared gameplay v0.2.0: Core/Multiplayer.cs defines wire contracts and detached presentation replicas; existing Simulation gains a host-supplied target/damage boundary. Server/GameServer.cs owns authenticated actors and 30 Hz stepping; Persistence/GameAccountStore.cs owns password hashes and pilot state. Networking/GameTransport.cs serialises ordered controls. Client/OnlineGame.cs polls/interpolates snapshots and reuses ship/HUD/audio/inventory assets. No client snapshot is accepted as gameplay authority. See MULTIPLAYER_TEST.md for exact scope and evidence.
