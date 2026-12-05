# Sentinel combat playtest - 3 December 2026

## Changes
- Close target tracking, with wide tactical and chase alternatives. Switching manual/tactical preserves close combat zoom.
- Combat starts outside pirate detection range, facing the contact. Information panels initially collapse. Clickable Approach/Lock/Guns controls have readiness states; normal hotkeys remain available.
- Target card reports range/readiness and relative closing/opening speed. Destroyed pirate selection clears.
- Pirate Approach matches target velocity and holds 72% of the shortest fitted gun range; Orbit uses that combat distance. Manual flight remains independent.
- Continuous pirate weave, bounded turning and forward firing cone; deterministic 60 Hz decision stepping.
- Pirate relocated above the enlarged station so its geometry does not obscure the encounter. Restart any already-running gameplay host to load the new content position.
- Brief, directional shield impacts on an ellipsoid fitted around the existing Sentinel, rather than a solid sphere.
- Narrow logical-key fallback for accessibility/desktop input events with an erroneous Pause scan code. Genuine physical keyboard mappings retain priority.

## Evidence
- Native Windows baseline: operator selected/locked/pursued/fired/boosted and defeated the pirate. It exposed station obstruction, distant framing and shield occlusion.
- Refined live session: accepted mode/approach/boost/lock/gun shortcuts; switched to manual, with W press/release events recorded. Victory at 81 seconds elapsed including setup; 13 player shots, 32 pirate shots, player hull 220. The desktop helper stalled midway; that is not evidence of sustained native mouse steering. Held controls, vertical/rolled poses and input isolation have separate automated integration checks.
- The live movie attempt failed to open its relative output path. No successful manual recording is claimed.
- Separate complete automated GPU fight: pirate-complete-test.mp4 (21.7167 seconds, 1440x900, 60 captured frames/s). Starts outside detection, approaches, locks, activates the fitted laser and boost, then defeats the pirate through ordinary combat rules. 13 player shots, 9 pirate shots, 220 hull, 220 armour, 87.64 shield remaining. Player remained on-screen at every logged sample; camera distance 29.40-29.53 units.
- Movie renderer reported 0.98 ms average CPU render and 2.18 ms average GPU render per captured frame. Capture/encoding ran at 45% of real time; this is not a 60 FPS gameplay or fleet-capacity claim.
- All 134 xUnit tests passed, including new turning/firing-arc, acceleration/step-partition and combat-distance tests.
- Full Godot gameplay smoke passed: camera/input/remapping, chat isolation, fitting, damage/repair, targeting, market/inventory, jump, mining, docking, sale and autosave reload.
- Isolated two-client test passed at .cache/multiplayer-tests/4ea53d93: movement, locking/distance, reciprocal fire/shields, docking, unique module transfer, reconnect and belt arrival. Existing user host and normal saves were not used by the test.
- Build: zero warnings/errors. Pirate smoke exits with an ObjectDB cleanup warning, without a combat failure. This warning remains to investigate separately.

## Review boundaries
This remains a one-pirate prototype using the approved in-game Sentinel and a basic enemy model. Ship/station assets were not replaced. Native sustained mouse steering remains a review limitation of the desktop input helper. General physical collision avoidance, player-gun tracking accuracy, projectile travel, loot and production death/insurance are not newly implemented. The current compressed distance labels and temporary weapon statistics remain provisional.

## Try it
Run Pirate-Test.cmd, or choose PIRATE COMBAT TEST. Click Approach, lock once inside 750 km, then enable Guns. Shift boosts in manual flight; 5 toggles the fitted drive; Space brakes; V changes control mode; the encounter camera button cycles tracking/wide/chase. Use 3 for the shield module. Restart uses an isolated pilot save.
