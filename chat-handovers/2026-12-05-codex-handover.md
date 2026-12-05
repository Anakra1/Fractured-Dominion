# Fractured Dominion — Codex chat handover

Updated 5 December 2026. Conversation summary, not a verbatim export.

## Owner's direction and working preferences

The goal remains a living, expanding online universe: eventual battles involving
500 ships while other players mine, manufacture, run missions and trade in other
systems. Corporations, player-built components/ships, blueprints and planetary
invasion/control remain part of the vision. Do not quietly reduce this scope or
claim the prototype proves MMO capacity. Godot 4 .NET is the current engine;
large-scale networking, simulation and rendering still need measured validation.

The intended look is realistic, dark, gritty military-industrial science fiction,
with the scale and atmosphere of the supplied space-game footage. References
inform original designs; they are not permission to ship franchise assets.
Ships should be prominent and readable, with working engines, articulated guns,
metallic surfaces and layered damage. Stations must feel enormous, inhabited and
capable of internal docking and industry. Mining jumps should place the player
inside an asteroid field, with distinct ore types; current ore names may change.

The owner values working, hands-on demonstrations and honest quality assessment.
Earlier primitive-looking ships and gun models cost excessive iteration time.
Use supplied artwork closely, preserve approved silhouettes, and avoid labelling
placeholders final. Blender Python and existing tools are preferred for quick,
reviewable asset work. Free tools only; no purchases/accounts without approval.
Keep modelling tools separate from runtime and visual assets separate from stats.

Save work on G: by default. Do not move the selected project. Respect other chats'
art work. Keep explanations plain and concise; take authorised work through testing.

## Confirmed recent outcomes

- The owner approved the original Hybrid R01 Sentinel earlier, then requested the
  new SC741 v53 design from the folder on 4 December. V53 is now the active game
  visual at its existing 80 m length, with supplied materials, four LODs, two
  engines and ten articulated turrets. Originals and R01 remain preserved.
  The owner saw it and responded positively. Further art refinement is possible.
- Flight comfort changes include saved F10 sensitivity/camera controls, blended
  external views, roll-independent external camera orientation, normalised mouse
  input and velocity/stopping-distance indicators. First-person view exists;
  a bespoke cockpit interior does not. Camera/ship obstacle avoidance remains
  unfinished. The owner still needs to judge fine continuous-mouse feel.
- Approved remote combat test defeated the pirate: 15 shots, about 162 hull left.
  Combined roll, vertical thrust and strafe responded; Space stopped the ship.
  Prolonged boost depleted energy and the guns required reactivation. Clearer
  module shutdown/energy-recovery feedback is a useful next combat improvement.
- V53 integration passed all 144 game tests, all-ship hangar imports, full client
  smoke and actual GPU flight/combat checks. Automated pirate combat also passed.
  These results do not establish 500-ship capacity or final visual quality.
- Command Centre now starts its local service and saved dedicated tunnel when
  opened. Start / Connect reconnects after Disconnect. Set Up Connection is for
  first setup or changed details. Real readiness is shown instead of the old
  permanently disconnected dashboard message. All 71 relevant checks passed and
  the actual remote connector returned connected. Blender's independent bridge
  remains untouched; credentials are encrypted locally and never belong in notes.

## Existing gameplay and unresolved design work

Manual/tactical flight, selection and target locking, reactive manoeuvring pirates,
layered shields/armour/hull, capacitor/module fitting, in-flight inventory, basic
station market/docking, chat channels and autosaving exist as prototype systems.
Local authoritative two-client multiplayer has been tested, including movement,
combat, docking, transfer, reconnect and travel. This is not a deployed MMO.

Managed docking/departure, harbour limits and hangar jump interlocks exist.
Full physical collision avoidance, astronomical precision/floating-origin work,
large-fleet performance, broader UI refinement and progression playtests remain.
The owner previously requested the complete eight-part character skill design
from another chat, initially trainable to level one; later skill data pads should
unlock skills. Consult the actual skill documents/current code before claiming
which parts are finished; do not invent or substitute a shorter skill list.

Faction direction: TCD olive/gunmetal military; Aurelian angular titanium/graphite
and ceramic with subtle blue; Varkon black steel/crimson brutalism; Outer Systems
weathered modular industry with rust orange/yellow. Existing supplied art and the
master design documents remain authoritative where more detailed.

## Where work is located

- Live game project: G:/Codex/2026-11-27/files-pasted-by-the-user-fractured/outputs/FracturedDominion
- Read game AGENTS.md, docs/GAME_DESIGN_DOCUMENT.md, docs/DEVELOPMENT_PROGRESS.md
  and relevant domain records before changes.
- Latest integration notes: docs/art/SENTINEL_SC741_V53.md; flight notes:
  docs/FLIGHT_COMFORT_2026-12-04.md; docking notes:
  docs/SPATIAL_CORRECTNESS_2026-12-04.md, under the game project.
- Supplied art workspace: G:/Codex/FracturedDominion-CommandCentre/workspace
- New v54 export was noticed at D:/Github/Fractured dominion/Fractured-Dominion/assets/sentinel-v54.glb.
  It belongs to the other chat's ongoing work; it has NOT been integrated by this
  Codex chat. Do not silently replace v53 or alter that file.
- Command Centre code: C:/FracturedDominion/CommandCentre
- Command Centre working files: G:/Codex/FracturedDominion-CommandCentre
- Shared GitHub folder: D:/Github/Fractured dominion/Fractured-Dominion
  Remote: https://github.com/Anakra1/Fractured-Dominion (public).

## Handover policy — important clarification

The owner wants short chat summaries periodically and at session end, preserving
ideas and discussions when moving to another chat. Existing game files are
already on the PC. Do NOT infer requests for full project/model/history uploads.
An oversized archive attempt occurred earlier today and some files were uploaded;
the owner explicitly stopped it. Do not resume it or clean it up automatically.

Current requested task: save this lightweight handover and use this approach
for future continuity. No further game feature has been requested in this turn.

## Later session update — new fighter and pirate integration

The website now displays the Sentinel v54 export; the live viewer and rotation
were verified after deployment. This did not replace the in-game v53 Sentinel.

The owner cancelled the reference-led frig1 reconstruction and instead requested
an original smaller fighter with smooth curves, elegant geometry and no boxlike
hull. Kestrel F-01 was built and rendered in Blender, approved enthusiastically,
and then requested as the pirate ship. Its source is at
G:/Codex/FracturedDominion-Assets/Fighter01/fighter01.blend (generator and renders
beside it). The design is approximately 17.6 m long, with a swept wing silhouette,
flowing fuselage, low canopy, canted fins, twin integrated engines and nose guns;
satin titanium, petrol navy and muted copper are the chosen colours.

Kestrel is now integrated as the pirate visual, retaining existing AI and combat
stats. Three LODs, real muzzle/engine sockets, fitted shield and explosion effects
are verified. All 144 tests, full client smoke and a GPU fight passed. See the
live game project's docs/art/KESTREL_PIRATE_F01.md for details. This was a local
asset integration; no model/project backups were uploaded to GitHub.
