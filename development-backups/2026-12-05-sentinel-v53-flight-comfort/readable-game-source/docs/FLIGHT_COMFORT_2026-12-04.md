# Flight handling and camera comfort — 4 December 2026

This pass follows the spatial/docking correctness sprint. It improves control
consistency, camera transitions and player feedback while keeping the current
ship performance, combat balance, artwork and saved characters.

## Controls

F10 / Controls now includes independent ship-mouse, orbit-camera and wheel/zoom
sensitivity, inverted mouse pitch, camera response, chase camera height,
acceleration camera motion (0 disables it), and a velocity/braking display toggle.
Changes apply immediately and save atomically to settings/flight-comfort.json.
Reset Flight Feel restores only these preferences; Reset Key Bindings restores
the separate existing key profiles. Isolated Command Centre sessions save these
preferences inside their own playtest directory.

Mouse movement was consumed once per physics update offline, but once per
network send online. Multiplying raw per-sample pixels by a fixed gain made
turning depend on sampling frequency and could saturate more readily online.
The shared conversion now uses pixels/second: equal hand movement produces equal
requested steering at 20, 30, 60 and 120 Hz. The default preserves the old 60 Hz
gain. Ship angular acceleration/speed limits still run in the authority; no mouse
setting grants extra thrust, free boost or extra turning capacity.

Keyboard thrust, camera-relative external steering, ship-relative mounted
controls, assist-off inertia, braking, module/energy costs and station control
interlocks remain supported. The velocity marker shows actual motion, including
sideways or backwards drift. The linear stopping-distance estimate uses current
speed and the same maximum braking acceleration as Space; it excludes turning,
collision avoidance and pilot reaction time. It is not a collision warning.

## Camera

External chase/orbit/control-mode/combat changes retain the camera's current
position and blend its offset and sight direction. Translation follows the ship
immediately so speed does not make the camera fall behind. External views remain
level when the hull rolls or points vertically. Near-opposite target bearings
have a stable interpolation fallback. Acceleration motion is bounded, subtle and
optional. First-person entry/exit and jump teleports retain immediate position
changes; blending through the hull would be unsuitable without camera collisions.

A rendering bug also reset first-person field of view towards 58 degrees after
the first-person view had applied magnification. The main render pass now retains
the selected mounted FOV outside jump effects.

The camera constructs its basis from a direction vector instead of calling
LookAt on a point one unit from a large world coordinate. Godot's approximate
origin/target comparison rejected that short offset at distant locations during
the first check. The correction is covered by a large-coordinate regression.
It is not a replacement for future sector/floating-origin architecture.

## Evidence

- FlightComfortChecks exercises save/reload, bounds, slider persistence, reset,
  inverted pitch and 20–120 Hz mouse consistency in the actual Godot client.
- FlightCameraChecks covers rolled/vertical poses, screen axes, horizon,
  translation, target framing, blended mode changes, 30/120 Hz position damping,
  opposite target bearings and large-coordinate direction construction.
- The Core braking test compares displayed stopping distance with actual brake
  travel and checks that the estimate returns to zero at rest.
- All 144 tests pass. The two real GPU multiplayer clients also passed movement, reciprocal combat, docking, unique item transfer, reconnect and belt arrival (.cache/multiplayer-tests/beb42f26). Complete client smoke and six-view GPU
  rendering results are in builds/flight-comfort. Intermediate failed logs remain
  for traceability; final results are recorded separately.
- controls-preview.png is the reviewed live renderer image of F10 settings.
  render-review.json and six named PNGs show scripted real flight, roll,
  orbit/mounted/tactical/target tracking and return to chase. This is automated
  visual verification, not a subjective native-mouse usability study.

## Limits / remaining work

No new final ship/station art, class/mass/cargo rebalance, physical camera or ship
collision avoidance, station reveal cinematic, controller/HOTAS support, custom
cockpit interior or network prediction was introduced. The online send cadence
and network latency remain; normalising mouse rate does not remove latency.
The effect of settings on comfort should be judged in player sessions. Captures
and simultaneous tests are not performance benchmarks. The wider UI redesign,
combat/audio improvements and progression playtests remain separate stages.


## Approved live operator session

Session bb6ce02a5eefa019 completed through the approved game-only bridge.
The unattended first encounter ended in defeat; after restarting, the operator
locked, approached and defeated the pirate in 152.7 seconds with 15 shots and
161.7 hull remaining. This included an energy-management mistake: prolonged
boost depleted capacitor and firing had to be reactivated after recovery.
A clearer module-off / energy-recovery indication deserves a future usability pass.

After combat, simultaneous Q/R/D input changed roll, position and velocity;
speed reached 90.46 m/s, then Space brought it to zero. A rolled chase screenshot,
external camera changes, first-person entry and wheel zoom were captured.
F10 steering sensitivity was changed to 1.55, remained visible after closing and
reopening, and Reset Flight Feel restored defaults on disk. The game log contains
no ERROR, Exception or FAILED entries. Control was released and the game left open.

Evidence: G:/Codex/FracturedDominion-CommandCentre/playtests/bb6ce02a5eefa019.
The second recording contains 145 frames over 146 seconds, with no audio.
Remote command timing and single-event mouse sampling limit subjective mouse-feel
assessment; this session does not replace a human continuous-mouse playtest.
