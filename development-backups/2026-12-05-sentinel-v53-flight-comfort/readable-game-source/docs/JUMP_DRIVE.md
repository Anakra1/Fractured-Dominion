# Expanded system and jump drive — v0.1.2

Update for v0.1.3: charging now consumes 40 capacitor immediately, and active fitted modules turn off on jump initiation. Cancelling does not refund the charge cost. Content definitions are now schema v3 and equipment/condition rules are in SHIP_FITTING.md; the phase/range behaviour described below remains current.

The user's requested longer-distance travel replaces the original short warp traversal. Aster Anchorage remains at the origin, preserving docked pilot saves. The belt is approximately 39,357 km away, Nacre IV approximately 41,037 km and Vesper approximately 114,018 km. Their coordinates are 100 times the original values; the planet radius is now 900 km and the star radius 6,000 km. These are gameplay presentation scales, not an astrophysical model.

## Travel rules

Select a location in the overview, undock and press J or W, or click Jump Drive. The legacy Warp command routes into the same state machine. Jump requires a known target, an undocked ship, a ready drive, more than 1,500 km of distance from the target surface and at most 200,000 km from its centre. Nearby targets use Approach, Orbit or Dock. Surface-relative proximity keeps the large star's arrival region classified as local space.

Phases: 2.4 seconds charging; 3 seconds committed transit; 0.8 seconds arrival; then a four-second cooldown. Stop cancels charging without moving the ship. All replacement flight commands are rejected during a jump; committed transit/arrival cannot be cancelled. Repeated jump requests cannot restart the timer or redirect a committed jump.

The ship stays at its departure coordinates during charge/transit. At the end of transit the simulation commits the arrival coordinate once. Arrival is at a target-relative stand-off radius: object radius plus a clearance between 14 and 500 km. Belt arrival is 45 km from its centre, within mining range. The ship arrives undocked; station docking is a separate local order. No inventory or currency is changed by jumping.

Local click-move orders are limited to 1,500 km from the current position. Approach, Orbit and Dock require the ship to be within 1,500 km of the target surface. Remote docking cannot carry a ship across the system. Repeated local flight remains physically possible, but the 38 km/s sublight speed makes the drive the intended travel method for widely separated destinations.

## Ownership of simulation and graphics

Core Simulation owns validation, charge/transit/arrival timers, position commit and cooldown. Tick processing carries leftover time across phase boundaries; different tick sizes produce equivalent arrival and cooldown outcomes. Content schema 2 defines all jump settings in system.json. Timing/range values are validated at content load.

JumpDriveVisuals reads the authoritative phase and normalised progress. It reuses 12 native torus meshes and a 180-instance streak field. Charging contracts rings around the ship; transit surrounds the camera with moving cyan/violet tunnel rings and light streaks; arrival expands shock rings with a fading blue tint. Camera position aligns behind the ship and FOV widens smoothly in transit. Celestial objects and background stars are hidden in the tunnel and restored on arrival. HUD shows drive phase, remaining seconds, cooldown and progress independently of chat/system-notice logging.

No assets or shaders from other games are used. No external image generation or Blender dependency is needed for these procedural placeholder effects. Camera far range and the following starfield have been extended for the enlarged single system.

## Save behaviour

Character schema stays at version 1 with an additive JumpCooldownRemaining field, defaulting to zero in older saves. Existing characters keep identity, cargo, credits, docking state and saved coordinates; world locations move according to the new content file. Cooldown counts down while playing, including while docked, and its remaining duration is saved. It does not count down while the game is closed.

Jump phases are session state. Reloading before the arrival commit restores the ship stopped at departure with any saved recharge duration. Reloading after the commit restores it at arrival. A ship is never saved at a fabricated intermediate void coordinate. Pausing at the menu/reloading does not grant a completed jump. Full interrupted-transit recovery across a future authoritative server restart will require persisted travel intents.

## Verification and remaining work

30 xUnit tests pass. New tests cover expanded distances, remote local-order rejection, docked/nearby/out-of-range jump rejection, charging cancellation, committed jump command locks, phase timing, cooldown, stand-off arrival, large-star local manoeuvres, item preservation, legacy alias, varying tick sizes and SQLite reload during transit. Godot smoke observes all three phases, jumps out to mine and back to sell, reloads the wallet, and preserves chat/input checks.

Graphical captures: builds/jump-preview.png during transit, builds/jump-arrival.png during arrival, and builds/preview.png after arrival. Use --preview-jump, --preview-arrival or --preview after the engine's `--` separator to regenerate the corresponding isolated-pilot preview.

Known limitations: built-in frigate drive with no fuel/fitting costs, no interdiction, no intersystem destinations, no collision/path obstruction checks and no server-hosted jump authority yet. Effects are original prototype geometry. Next development remains general inventory/refining and authoritative multiplayer movement; those systems should consume the same jump command boundary.
