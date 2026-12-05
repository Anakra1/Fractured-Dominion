# Multiplayer validation — 28 November 2026

The user-requested foundation checklist was checked using disposable accounts, not normal pilots. GPU clients were named test_alpha_9892b1ce and test_beta_9892b1ce; these stand in for Anakra and Vanion.

| Requested test | Evidence and result |
| --- | --- |
| Fly toward the other pilot | Two actual Godot processes observe each other's changing position: PASS. |
| Lock and display distance | Both clients acquire the other authenticated pilot, verify distance and fire against that lock: PASS. |
| Fire in both directions | Both clients receive reciprocal damage events: PASS. |
| Agree on shields | Both combat logs report both pilots at 150 shields at the combat checkpoint: PASS. |
| Destroy a ship | Authority tests damage all layers to zero hull, disable the pilot and validate recovery: PASS. **No final explosion, wreck, loot or permanent loss, and no two-window visual destruction claim.** |
| Dock one character | Both clients observe docking during the GPU test: PASS. |
| Disconnect/reconnect | Each GPU client logs out, authenticates again and retains identity, docking state and owned item count: PASS. |
| Restart host | Automated real HTTP host shutdown/recreation retains identities and position: PASS. Not a manual two-window host-restart demonstration. |
| Jump location | Both GPU clients jump inside the same belt and observe both positions within 40 units of centre: PASS. |
| Exchange items without duplication | Alpha transfers one exact unequipped module ID to beta while docked. Counts become 7 and 9; both survive reconnect. Unit tests cover replay/new-sequence repeats, fitted/in-space rejection, unique ownership and reload: PASS. |

`tools/Test-Multiplayer.ps1` starts an isolated host on 5189 and two GPU clients, then waits for both final PASS logs. Run reviewed: `.cache/multiplayer-tests/9892b1ce`; wrapper log `builds/design_review/immersion-two-window.log`. Combat and belt captures are retained in `assets/previews/immersion`. Test clients log out and exit normally; host test data is separate.

`tools/Test.ps1` passed **100 tests**, built without warnings/errors and passed the complete offline Godot integration, including flight, locking, opponent return fire, combat feedback, station market/inventory, fitting, chat, jump/mining/return/docking/sale/autosave reload. Latest log `builds/design_review/immersion-final-integration.log`.

## Item ownership implementation

Protocol 2 adds a docked equipment handoff. Open TRANSFER EQUIPMENT, choose another docked pilot and one owned hangar item. Fitted equipment cannot be sent. Session ownership and host state determine sender/recipient; clients do not submit trusted replacement inventories. The same GUID moves between inventories; no replacement item is minted. Both pilot states commit in one SQLite transaction, with in-memory rollback if persistence fails. Stale/replayed requests or requests for an already transferred item cannot grant it twice.

This is a local authoritative test, not proof of public deployment, high latency behaviour, adversarial load, crash durability beyond SQLite guarantees, MMO capacity or a complete trading system. Ore, credits, remote transfers, escrow and market orders are outside this handoff.
