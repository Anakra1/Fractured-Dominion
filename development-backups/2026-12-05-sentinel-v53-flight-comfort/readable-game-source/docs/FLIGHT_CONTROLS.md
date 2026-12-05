4 December 2026 flight comfort: F10 adds saved mouse/orbit/zoom sensitivity, invert pitch, camera response/height, optional acceleration motion and velocity/stopping feedback. External camera changes blend; mouse steering rate is consistent across offline physics and online send intervals. Existing remapping and ship limits remain. See [flight comfort](FLIGHT_COMFORT_2026-12-04.md) for evidence and limits. Earlier entries below describe historical milestones.

# Flight and targeting — prototype 0.1.6

v0.2.1: **Belt-Test.cmd** starts a separate saved playtest pilot and jumps inside Cinder Reach. After arrival it uses close manual flight. PANELS +/- collapses peripheral windows, preserving circular HUD and target card; Enter restores chat. Nearby survey selects real rocks; **M** mines the selected ore rock and slot 1 toggles the fitted miner. Surface distance determines mining range. Default rear three-quarter camera is closer; C still cycles modes and existing zoom/orbit inputs remain. Viewport expands with the window. See IMMERSION_PASS.md for scope and mining controls.

Double-click **Flight-Test.cmd** for an isolated, already-undocked test pilot. This uses `saves/flight-playtest.db`; it does not replace the normal pilot database. Each launch starts a fresh flight-test character. Use **Launch.cmd** for the usual create/continue flow and normal autosaved progression.

## Camera and directional-control correction — 3 December 2026

Offline and online clients now share `FlightCamera`. Chase is centred behind the ship and follows translation immediately while damping changes in its offset. External chase, orbit, tactical and combat views use a level horizon independent of hull roll; the ship-mounted view deliberately follows hull attitude. Vertical-pointing poses use a projected fallback up vector rather than a degenerate look direction. The fallback is retained independently of camera look orientation so repeated vertical updates do not drift.

In external views, A/D and R/F request movement along the visible camera right/up axes, and pitch/yaw steering follows those screen axes. The requests are converted into ship-local input before the existing authoritative thrust/rotation limits are applied. W/S remain ship forward/reverse, and Q/E remain ship roll. Mounted view retains the original ship-local controls. These are reversible handling defaults for playtesting, not a claim of final flight feel.

C cycles chase/orbit/mounted in manual mode and chase/orbit in tactical mode. RMB steers in manual chase/mounted/combat views; in manual orbit it rotates the camera, with arrow keys available to steer. Tactical RMB selects/rotates orbit view. Orbit can now look below the ship as well as above it. Tactical empty-space clicks use a horizontal plane at the ship's present altitude, rather than forcibly returning to global Y=0.

The optional pirate combat camera clears inherited roll and frames the two ships within the available space between side panels and above the instruments. Large separations necessarily make both ships small. This does not add camera collision avoidance; station geometry can still obstruct a view. Obstacle-aware cameras, a target-relative close combat view and final handling tuning remain future work.

Verification: all 131 existing Core/network/persistence tests passed (`builds/test-results/camera-fix.trx`). The complete Godot smoke passed, including camera regression checks, held-input/remapping/isolation checks and the jump/mining/docking/sale/reload loop (`builds/camera-fix/smoke.log`). Camera checks cover upright, sideways, inverted and vertical ship poses; each screen movement/steering axis; unchanged forward/reverse/roll; mode transitions; immediate translation following; and combat framing inside the unobscured rectangle. These are automated pose/input checks, not a native-keyboard usability study.

The two-client regression initially passed movement/locking/reciprocal damage but failed its obsolete 10-second docking deadline. The R04 internal station route takes roughly 31 seconds. The harness now allows 60 seconds for docking and 120 seconds overall per client; gameplay speed and docking code are unchanged. The rerun passed in both GPU clients: movement, lock/range, reciprocal fire and shields, internal docking, unique item transfer, reconnect and jump arrival inside the belt. Logs: `builds/camera-fix/multiplayer.log` and `.cache/multiplayer-tests/f103871e/`.

A real Forward+ GPU run rendered six views during scripted steering, roll and mode changes. See `builds/camera-fix/render.log`, `render-review.json` and the PNGs in that folder. External camera right-vector Y was zero within floating-point tolerance while the hull rolled; mounted view correctly retained roll. `--camera-review` repeats that isolated pirate-test review without changing the normal pilot save.

## Manual flight

Undocking starts manual third-person flight. These are the default physical-key bindings; **F10** or the HUD **Controls** button opens saved remapping.

| Input | Action |
| --- | --- |
| W / S | Forward / reverse thrust while held |
| A / D | Lateral thrust left / right |
| R / F | Vertical thrust up / down |
| Q / E | Roll left / right |
| Hold right mouse and move | Pitch/yaw steering in chase or mounted view; pointer is captured until release |
| Arrow keys | Alternate keyboard pitch/yaw |
| Space | Brake linear and angular movement |
| Shift | Activate fitted propulsion boost while held; consumes real capacitor |
| B | Toggle flight assistance |
| C | Cycle chase, orbit and mounted views |
| Wheel | Camera distance |
| V or HUD mode button | Switch manual / tactical control |
| J | Jump drive to selected destination |
| T | Lock selection / cancel acquisition / release selected object's lock |
| U / I / M / X | Undock / fitting / fitted mining / docked ore sale |
| 1–6 | Installed module controls, matching the HUD slots |
| Tab | Open/close inventory; inspect cargo and equipment in flight |
| K | Character skills, prerequisites, calculator and training queue |
| Enter / Esc | Enter chat / leave chat, close an overlay or return to menu |

Forward thrust accelerates gradually; reverse/strafe/vertical thrusters have their own limits. Releasing thrust with assistance on produces a gentle coast-down. With assistance off, uncommanded linear drift and angular motion persist. Space actively brakes. Assist-off does not give unlimited thrust or speed. Holding Shift uses the fitted propulsion module rather than a separate free boost; insufficient energy disables it. An already manually activated propulsion module remains under its own toggle control.

Switching control profiles preserves position, orientation and current momentum. Tactical assistance then steers/brakes progressively. Remapping rejects shared/profile conflicts and reserves Enter/Esc for chat and menus. Mouse gestures remain fixed in this milestone; controller/HOTAS support, sensitivity UI and multi-key chords are future work. Bindings persist in project-local `settings/flight-controls.json`.

Chat typing, fitting, control remapping and loss of window focus clear manual steering/thrust input and release captured mouse/owned Shift boost. Existing momentum continues according to assistance. Autopilot and active modules can continue while you type. No gameplay time is paused by these windows.

## Tactical control and the existing loop

Pirate combat (0.2.2): run Pirate-Test.cmd or the main-menu combat test to use an isolated Sentinel with the standard pulse-laser fit. The pirate attacks immediately within its own range. Select it, T lock, 2 fire; V then A pursues and 5 boosts. The same orders have mouse controls. Armed weapons hold fire without spending energy when the pirate slips out of range, then resume after closing. The test's COMBAT CAMERA / CHASE CAMERA button frames both ships; wheel adjusts its framing and C returns to the normal camera modes. Restart resets only this test encounter. Zero hull enables EMERGENCY TEST RECOVERY. No loot or bounty is awarded.

Live control assessment: mouse-driven selection, lock, pursuit and module activation worked across complete fights. Boost materially changed closing speed and consumed capacitor; approach followed the moving target. The first camera framing put ships under side panels. Later the camera was engulfed by station LOD1/2, which had an 80x import conversion applied twice; the import was corrected and all three detail-level bounds verified. Combat framing now stays on the scene through victory; the corrected full recording shows this. The current combat is still heavily determined by range and automatic weapon cycles: firing arcs, tracking misses, heat, obstacle avoidance and manual aiming are not implemented. This was an operator-driven tactical encounter, not proof of polished manual dogfighting. The native desktop input tool produced logical V/T but physical Pause; real mouse controls were used. Held-input/key-remapping smoke checks passed, but live native-keyboard feel was not assessed in this run.

In tactical mode, A approaches, O orbits, S brakes/stops, D docks and F focuses selection. W remains a legacy jump shortcut in this profile; J works in either profile. Overview buttons issue tactical orders in either profile. Left-click selects objects; empty-space movement orders apply only in tactical mode.

Approach, coordinate movement, orbit and docking use the same ship-frame thrust limits, velocity/orientation state and integration as manual input. The autopilot accelerates, turns and slows before arrival. Stop now takes braking distance. Orbit settles onto its stand-off radius rather than teleporting to a circular track. Jump charging/transit/arrival retains its existing explicit travel state machine.

For mining: select Cinder Reach, J to jump, M after arrival. Select Aster Anchorage, J to return, D to dock and X to sell. Fitting and station repairs remain available through I while docked. Saves remain automatic.

## HUD

The top-centre target card shows acquisition, locked-object range and practice-target hull. Cyan selection brackets match the cyan overview row; green marks the separate locked target. Select Training Target, T to acquire, then 2 to fire. Selecting another object preserves the firing target. See [targeting controls and limits](TARGETING.md).

The bottom-centre instrument cluster contains shield/armour/hull arcs; missing defence segments turn red. The centre shows segmented capacitor storage; the lower portion shows thrust and speed. Hover labelled defence/capacitor readouts for exact current/max values.

Six original module icons are grouped into weapons/tools, defence and engineering. Green rings show actual active cycle progress; passive modules have a small passive marker; hover for name, state, fitting cost and energy/cycle details. Empty slots open fitting. The dial key labels and jump hint follow saved remapping. Ship Fitting, Controls, Stop, Engine Boost and the control-mode switch are clickable.

## Persistence, configuration and limits

Position, orientation, equipment, condition, cargo and wallet autosave. Reload restores at rest with no held input or resumed autopilot; old saves default to identity orientation. Assistance/camera choice is currently session state. Core/character/SQLite schema stays compatible through additive orientation fields; content remains schema 3 with optional validated `Flight` settings.

`src/Core/Flight.cs` contains the renderer-independent dynamics and input validation. Godot advances the simulation at physics cadence; 1/120-second bounded integration and interpolated presentation reduce render-rate coupling. This is a local authority, not shared network gameplay.

Current compressed navigation units are still labelled kilometres. The existing 38-unit/s speed and handling constants are provisional test values; do not infer physically correct orbital scales. Full floating origins, collision/avoidance, mass/cargo handling effects, tactical obstacle routing and multiplayer prediction/reconciliation are not implemented. The mounted camera hides the external player hull to avoid clipping; there is no authored cockpit interior. HUD windows are not yet freely draggable/configurable. All ship/station art remains development art.

## Verification

The milestone adds tests for acceleration, braking distance, inertia, angular stabilisation, six-axis movement, orientation persistence, speed/boost behaviour, input validation, tick partitioning, shared tactical/manual thrust limits and real module-cycle reporting. Godot smoke checks held input actions, steering/braking, all camera views, chat/fitting/controls isolation, remap persistence and manual pose autosave/reload before the existing gameplay loop.

Actual GPU renders cover normal flight, damage/capacitor/module state and the controls window. Live native Windows W input was also exercised in the isolated game, visibly accelerating the ship and updating the HUD. This is functional verification; final handling/feel still needs creative-director playtesting and tuning.

Render evidence from this implementation pass: [manual view](../assets/previews/flight/manual-flight-preview.png), [damage/module HUD](../assets/previews/flight/ship-hud-preview.png), [controls window](../assets/previews/flight/flight-controls-preview.png).

Station services v0.1.9 open automatically after docking. I fitting, U undock and X ore sale remain available outside quantity editing. Inventory clears held input and suppresses flight shortcuts while open; existing motion/autopilot/combat continues. See [station guide](STATION_MARKET_INVENTORY.md).


## Combat playtest refinement - 3 December 2026

Pirate-Test starts outside detection range, facing the selected contact. Approach enters combat; lock inside 750 km, then activate the fitted weapon. Clickable Approach/Lock/Guns controls are available. Large information panels start collapsed; PANELS restores them. Interactive play does not activate weapons automatically.

The encounter camera cycles target tracking, wide tactical and chase. Tracking retains a close Sentinel view instead of shrinking both ships to fit engagement distance. The wheel zooms; C returns to ordinary cameras. External steering remains screen-relative; forward/reverse and roll remain ship-relative. The target card reports gun readiness/range and closing/opening speed.

Tactical Approach to the pirate follows its velocity and holds 72% of the shortest fitted gun range. Orbit uses that radius instead of a near-collision orbit. Existing thrust, inertia, boost and capacitor rules still apply. Manual mode retains direct control.

The pirate uses bounded hull turning, a forward firing cone and continuous lateral weaving. Its internal 60 Hz accumulator keeps decisions consistent across input update sizes. It attacks eligible ships without provocation and attempts to outrange shorter guns. The contact has moved above the expanded station, clear of its geometry.

Shield visuals follow the ship proportions and briefly illuminate the hit-facing surface. Boosting adds a faint rim rather than a solid blue sphere. Existing models, module statistics, rewards and ownership are preserved.

A logical-key fallback handles accessibility events that incorrectly report Pause as their physical key. Normal physical layouts retain priority; releases and input isolation clear fallback held state.


## First-person view - 3 December 2026

Press F8 (remappable) or click FIRST PERSON on the ship HUD. Press again to restore the previous external camera, including combat tracking. C still cycles the ordinary camera views. The forward ship-mounted view follows hull pitch/yaw/roll, hides your own hull, adds an aim reticle, and retains instruments, lock and fitted weapons. The wheel adjusts magnification from 40 to 80 degrees. Switching manual/tactical preserves this view and does not cancel momentum or target lock. In tactical mode the view follows the existing autopilot; switch to manual for direct steering. Available offline and in the online client. This is a forward camera/HUD view; a modelled cockpit interior has not been added.
