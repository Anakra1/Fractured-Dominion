# Spatial correctness and station navigation — 4 December 2026

This is the first correctness sprint from Captain Spidy's independent report.
It does not complete the later interface, audio, progression, NPC or artwork work.

## Evidence reviewed and baseline

Reviewed the two original MP4 recordings and timestamped telemetry/input logs from
Command Centre session 78c265a0423d85df. Extracted fitting, hangar flight, belt
selection/mining and combat frames into builds/correctness-review. Original
recordings remain untouched. A recoverable source/document/save/settings baseline
is builds/correctness-review/before-correctness-sprint.zip. Existing unrelated
working changes were preserved.

## Causes and changes

Both imported ships and the station already used 0.15 world units per authored
metre. However, speed/range labels called each world unit a kilometre. WorldUnits
now defines that existing conversion once: one world unit is 6.666... metres,
velocities are world units per second, and displayed values are metres/metres per
second or kilometres where appropriate. An 80 m Sentinel remains 12 world units;
38 world units/s is 253.3 m/s, not 38 km/s. Raw save coordinates, asset dimensions,
module ranges, combat balance and inter-location jump timings are unchanged.
The conversion is shared by offline/online ships, station and traffic.

Belt survey subtracted asteroid radius; overview did not. Simulation.DistanceTo
now provides one readout: asteroid surface distance, mobile-contact centre
distance, celestial surface distance, and a station's local berth/approach.
Station readouts explicitly identify their reference. A docked character displays
0 m to its own berth. The station's centre remains its world origin; it is no
longer presented as the docked ship's local distance. Station selection markers
also use the local reference point.

Undock previously teleported from berth to the approach point. It now requests
clearance, holds position while the ship turns towards the exit, flies to the
threshold and external approach, stops, then releases manual flight. Distinct
Docked, DepartureClearance, Departing, FreeFlight, Approaching and Docking phases
control input and appear in the HUD, navigation hint, waypoint and telemetry.
Stop cancels a controlled route. An interrupted departure inside the bay can be
requested again. Manual flight/mode changes and jump commands cannot override
an active station route. Jump/legacy Warp also reject a free ship inside the
hangar safety envelope, including after reload. Rejection consumes no jump energy.

Station jump arrival is now a holding point 600 world units (4 km) beyond the
external approach, rather than that approach itself. Request docking to follow
approach, threshold and internal berth. Docking stops active modules; departure
also clears locks/modules. A conservative port-relative harbour envelope limits
sublight speed to 24 world units/s (160 m/s), including boost/assist-off use.
Ship acceleration/braking and the same authority-owned movement integrator remain.

Existing save schema and coordinate ownership remain compatible. A reload stops
an interrupted route rather than silently continuing it; request clearance again.
Online snapshots carry station phase, waypoint and progress from the host.
Gameplay wire protocol is 8: restart the gameplay host and clients together.
This is an additive movement-state change, not a distributed-server redesign.

## Validation

- Nine focused tests cover unit conversion, local berth/asteroid measurements,
  no departure teleport, threshold crossing, station input locks, jump interlock,
  cancellation/reload, boosted harbour speed and replicated station progress.
- Existing subsystem tests wait through actual departure rather than assuming
  an instantaneous undock. Flight dynamics tests use clear-space fixtures.
- Full game client smoke covers controls/cameras, targeting, opponent combat,
  feedback, fitting, station services, market, inventory, chat, mining, travel,
  automatic saves and reload.
- --station-navigation-review uses a dedicated review database and normal game
  simulation. It captures docked berth, clearance, departure, clear exit, external
  jump arrival, approach, internal docking and saved reload in the real renderer.
  Its output is builds/correctness-review/navigation-review.json and named PNGs.
  No character save is replaced by this review.
- All 143 automated tests pass, including the real HTTP multiplayer host/restart checks. Nine spatial checks also pass against the final reference-point code.
- Two real GPU client windows passed movement, locking/reciprocal damage, managed departures, docking, identity-preserving item transfer, reconnect and belt arrival. Evidence is in .cache/multiplayer-tests/60ebe6c2 and two-window-regression.log.
- The GPU station review completed in 140.12 simulation seconds, with eight captured stages and a successful saved-berth reload. Final results are recorded in full-tests-verified.log/TRX and
  client-smoke.log. Any failed intermediate runs are retained for traceability.

## Explicit remaining work

This is a functional navigation pass, not finished docking theatre. Clearance
voice, machinery/engine-start audio, doors, optional cinematic camera/skip timing,
traffic scheduling and physical collision avoidance are still future work.
The harbour is a conservative port-relative safety envelope, not a triangle-level
collision model. Fast entry is braked; it is not a collision/avoidance solution.

No final station art, ship replacement or new fleet assets were produced. The
existing white/flat hangar surfaces and lighting remain visually provisional.
The full station is behind the normal departure camera after exit; a cinematic
whole-station reveal is not implemented.

Coordinates remain single-precision and the test system remains spatially
compressed. The audit found reduced precision at large coordinates; a proper
sector/floating-origin and astronomical-coordinate solution needs a separate
reviewed architecture change. We did not silently rescale/migrate the universe.
The current route keeps adequate tolerance for its large station coordinates.
Later performance claims must be based on dedicated measurements without capture
or simultaneous test workloads.
