# Target selection and locking — prototype 0.1.7

Start **Flight-Test.cmd** for a fresh, already-undocked practice pilot using its separate save database. Normal play remains **Launch.cmd**.

1. Click **Training Target** in the overview or click the object in space. Cyan corner brackets and a cyan overview row identify the same selected object. Offscreen objects have a labelled direction cue.
2. Press **T** or click **Lock Target**. The top-centre card shows acquisition progress, then **TARGET LOCKED**. A green ring and green overview indicator identify the lock; gold shows acquisition.
3. Press **2** or click the fitted pulse-laser icon. Approach if the weapon reports insufficient range. The target's hull bar reflects actual damage. The training opponent manoeuvres near the station and returns fire after your first hit. Orange shots damage your shields, armour and hull; training stops at one hull point. Use shield booster (starter slot 3), retreat beyond 160 km, dock or jump away.
4. Select another object: its cyan selection changes while the green lock and firing target remain unchanged. Locking a different valid object explicitly replaces the lock and stops weapons.
5. **Release Target Lock** clears the lock and stops weapons. With the locked object selected, T also releases it. Reset Target restores the nearby opponent, clears aggression and releases your lock for another attempt.

There is currently one sensor lock, with provisional content settings of 1.2 seconds acquisition and 750 km range. These use the prototype's compressed navigation units. Weapon ranges remain separate and unchanged. Known world objects can be locked for inspection; only the practice target supports weapon damage. Mining continues to use belt selection without a combat lock.

Lock loss from sensor range, disabled target/ship, docking or jump travel stops weapons. Locks and acquisition are session state; loading starts unlocked with modules off. Invalid lock requests preserve the current valid lock. Selection never silently redirects active weapons.

T is remappable through **F10 / Controls**. An older saved profile that already assigned T to another action keeps that binding and receives an unused lock key. The HUD shows the actual assigned key. Typing in chat does not trigger locking.

Turrets visually aim toward the locked position. Tracking accuracy, firing arcs, obstruction, broader hostile AI, multiplayer combat and multiple simultaneous locks remain future work.

Verification: 76 tests pass; Godot smoke covers acquisition, weapon gating, damage, independent selection/lock, world-to-overview selection, release, typing isolation and binding migration. The v0.1.6 live window test acquired the target, fired (350 → 324 hull), selected the station while retaining the target lock, and released the lock to stop weapons. [Current in-engine opponent preview](../assets/previews/targeting/training-opponent-preview.png).

Training update v0.1.7: Core and Godot checks confirm moving-position selection, return-fire damage, visible shots and reset. Patrol radius 18, angular speed 0.35 rad/s, 24 damage every 2 seconds within 160 km. The bounded patrol never pursues you to the belt. These are provisional training values; shots currently hit instantly without accuracy or obstruction simulation. Combat aggression and opponent damage reset on reload; your ship condition still autosaves.

Feedback update v0.1.8: successful hits flash with a damage readout; incoming hits identify direction and defence layer. Resource warnings appear above the HUD. The AUDIO button controls saved volume/mute and warning sounds. See [combat feedback](COMBAT_FEEDBACK.md).
