# Character skills — 28 November 2026

Source: the complete sections 1–8 of **Code A PC Game**, chat `6b09ef2a-a4b0-83ed-98a5-82df4b52713c`. The original retrieved text and table cells are preserved in `SKILL_CHAT_SOURCE.json`; the readable full copy is `SKILL_TRAINING_SECTIONS_1_TO_8.txt`. Section 9/the later handover was not substituted for these instructions.

## Use in the game

Open **Character Skills [K]** during normal play or the online combat test. Search all 362 skills, choose one of 25 categories, inspect the exact rank, bonus and requirements, select a level, then train it. **Add prerequisites + train** adds missing prerequisite levels first. No data pads are required in this version; prerequisites still apply. All skills have levels I–V and no permanent faction/class restrictions.

The queue accepts up to 100 individual levels, with move, remove, pause and resume controls. Only its first eligible level trains. Partial training stays with the character and skill when switching or removing entries. An invalid order pauses with an explanation. The dependency explorer links to the actual catalogue and the calculator shows individual level times and remaining time, including partial progress, without prerequisites. Optional future training-speed bonuses are not active.

**Skills-Test.cmd** opens an isolated, persistent pilot using `saves/skills-playtest.db`; normal pilots and online accounts remain in their existing databases. Engineering I was queued in the live game and completed after 300 real seconds at **19:44:57 UTC, 28 November 2026**. Its persisted completion record remains in that test pilot. The earned level was subsequently loaded by a separate Godot process and rendered in `builds/skills-preview.png`; no accelerated clock or awarded level was used for this live check.

## Timing and authority

Individual level durations are rank × [300, 1,800, 10,800, 64,800, 259,200] seconds. Elapsed UTC time, not flight ticks or frame rate, advances training. Online requests contain actions and stable queue IDs, never timestamps, claimed progress or another character's ID. The authenticated gameplay host checks prerequisites, commits state and catches up after logout/restart/downtime. Presentation clients cannot advance training, including during their first snapshot construction. Protocol is now 5; both clients and host must run the updated build. Other players do not receive the private skill book.

Offline prototype saves use local UTC because they have no remote authority; PC clock tamper resistance applies to the hosted game. No offline mining was introduced.

Completed skills affect the existing reactor/CPU/fitting budgets, hull/shields/capacitor, propulsion/steering, weapon damage/cycles/energy/projectile range, targeting range, mining yield/cycles/energy, cargo capacity and applicable jump costs/range. Fractional mining yield persists without creating fractional inventory items. Existing prototype modules keep their existing access rules; explicit configured skill requirements are enforced when fitting and activating equipment. Unspecified numerical bonuses were not invented.

## Remaining design work

All 362 entries, ranks, prerequisites and published bonus/unlock descriptions are retained, including future professions. Training a future-profession skill does not itself implement planetary warfare, manufacturing, research jobs, drones, corporations or other absent gameplay. Their data and modifiers are available for the corresponding systems.

Section 7 specifies five **role-specific ship mastery** bands, but supplies no per-ship prerequisite lists. Those certificates have not been awarded or fabricated. The window's mastered count means individual skills at V; it is not a ship mastery certificate. The forthcoming handover can supply the specific ship-role requirements. Four faction specialisations likewise contain qualitative descriptions rather than numerical bonus values; their descriptions and training remain intact.

## Verification

Automated checks compare every source skill row with the compiled catalogue; train all 362 skills through V using a controlled test clock; exercise exact timing, queue ordering, prerequisite planning, 100-entry atomic limits, retained partial progress, downtime/restart, old-save migration, equipment requirements, HTTP commands, ownership/privacy/replay rejection and client-clock isolation. Test clocks are confined to tests, not the playable training timer.

Full results: `builds/design_review/skills-full-regression.log`; actual two-Godot-client regression: `builds/design_review/skills-multiplayer-regression.log`; GPU render proof: `builds/design_review/skills-preview.log`. Asset production remains stopped.
