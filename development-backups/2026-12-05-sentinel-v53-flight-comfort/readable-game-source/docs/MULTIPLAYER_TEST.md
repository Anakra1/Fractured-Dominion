# Two-player local multiplayer — prototype 0.2.1

**Current addition:** both pilots can dock at Aster and use TRANSFER EQUIPMENT to send one owned, unequipped hangar module. Choose the recipient and item; the host moves its unique identity and commits both saves together. Fitted/in-space/repeated transfers are rejected. Online market, mining and fitting remain unavailable. If a v0.2.0 host is running, close it normally using Stop-GameHost.cmd, then run Two-Players.cmd; protocol 2 rejects stale geometry hosts. Shared environment and inside-belt jump arrival are now enabled, with closer camera and PANELS +/-.

Verification now passes **100 tests**, full offline integration and the extended two-GPU-client test including docking, handoff, reconnect and belt arrival. See [checklist evidence and exact limits](MULTIPLAYER_VALIDATION.md). The original v0.2.0 instructions and verification history below remain useful; the previous read-only inventory statement excludes this new explicit docked handoff.

## Start two separate logins

1. Double-click **Two-Players.cmd** in the project folder. It builds the game, starts/reuses the local gameplay host and opens two login windows.
2. In the first window, create a test account such as **PilotOne** with a test password of at least eight characters. In the second, create a different account such as **PilotTwo**. Create each account once; use **Log In** on later visits. Account names are case-insensitive and accept 3–24 letters, numbers, underscores or hyphens. One account cannot occupy both windows simultaneously.
3. Click **Undock** in both windows. Both pilots are in **Vesper / Aster Frontier**, near Aster Anchorage, with separate Sentinel ships. Window titles identify their pilots; Alt+Tab switches between them.
4. Select the other pilot in the overview or click its ship. Press **T** or **Lock Selection**, wait for the lock, then **2** to fire the starter pulse laser. Select **Focus Selection** to frame the other ship more easily. Both windows see movement, lock-gated weapon effects and damage. Cyan identifies selection; green identifies your lock. Changing selection preserves your firing target.
5. Use existing manual W/S, A/D, R/F, Q/E, RMB steering, arrows, Space brake, Shift fitted boost, B assistance, C camera and V manual/tactical controls. Tactical Approach/Orbit/Stop and empty-space movement submit commands to the host. F10 remaps controls. Module keys use the installed slots; the mining slot is inactive in this combat test.
6. Dock for safety or, when disabled, click **Test Recovery / Repair**. Recovery is free in this test and returns the ship to its berth with full condition. Docked ships cannot be locked for combat. Recovery cannot heal a live undocked ship during a fight.
7. **Log Out** saves and releases that account immediately. **Stop-GameHost.cmd** gracefully stops the project host after saving every pilot. For a visible host console, use **Start-GameHost.cmd**; Ctrl+C also shuts it down normally. The main game menu's **Online / Two-Player Test** opens the online login screen while the host is running.

The host is restricted to **this PC** at `127.0.0.1:5188`. No internet hosting, router or firewall changes are needed. This first test does not connect another computer. Online test accounts are separate from existing offline pilots. Account passwords are salted PBKDF2-SHA256 hashes; clients retain session tokens only in memory and do not save passwords. Use test credentials; public account recovery, TLS deployment, moderation and production account security are later work.

## What is shared and saved

The host advances the existing Core flight/combat simulation at 30 ticks/second. Clients send controls and commands, poll snapshots at about 20 Hz, and interpolate rendered ships. Clients do not upload positions, hit results, health, capacitor or trusted save snapshots. Sensor acquisition time/range, fitted weapon range/cycles/energy, damage layers, shields, docking and target availability are validated by the host.

Every command derives ownership from its authenticated session. Increasing input sequence numbers reject repeated/stale commands, and requests are rate-limited. Invalid thrust, self-locks, docked/jumping/disabled targets and unsupported offline-only commands are rejected. Dead navigation targets trigger braking instead of crashing the host. Shift boost is host-owned and clears with its input lease; held movement expires after 0.4 seconds without fresh input. A silent connection expires after 20 seconds, saves and leaves the shared world. Explicit logout currently removes a ship immediately; anti-combat-logout rules are not final.

Each account's host-owned pilot state, module identities, position/orientation and condition persist in `saves/multiplayer/accounts.db`, distinct from `saves/dominion.db`. The host saves accepted non-flight commands, every five seconds of simulation and on logout/normal shutdown. Rejoining starts at rest with modules and locks off. A forced host kill can lose the latest periodic interval. Other pilots receive visible ship/combat state; their snapshots omit private hangar contents, wallet and cargo. Test recovery does not grant another starter pack.

The online scene reuses the Sentinel visual, defence/capacitor HUD, module controls, inventory inspection, target brackets and combat feedback/audio. Top-centre target information shows the opponent's condition; own condition remains in the ship HUD. Connection loss displays a waiting message and freezes the last received state; clients never continue local authoritative combat while disconnected.

## Deliberate test scope

This is the first shared flight/PvP slice. Online station market/refitting, mining/economy, shared NPCs and integrated online chat are not enabled in this scene. Those existing features remain available through normal offline play and the separate loopback chat host. The online inventory is read-only; ships use the starter fitting. Jump commands use the existing host travel phases, but the online scene does not yet reproduce the full offline tunnel presentation.

No client prediction/reconciliation, transport compression, visibility-based interest management, latency simulation, collision/obstruction, weapon tracking accuracy, law/security response, wrecks/loot, account recovery or permanent ship loss is claimed. All connected pilots currently belong to one test system. The 16-session development cap is a guard, not a benchmark or final universe limit. Existing ship/environment art remains development art.

## Verification

`tools/Test.ps1` runs 94 tests and the complete offline Godot integration loop. Six multiplayer tests cover authenticated ownership, replay/self/docked-target rejection, server movement and reciprocal damage, separate password accounts, duplicate sessions, detached/private snapshots, host-owned reload, two actual HTTP clients, anonymous/browser rejection, stale-input/boost release, timeout cleanup, navigation target loss, damage through all layers, disable/recovery and jump lock loss.

`tools/Test-Multiplayer.ps1` additionally starts an isolated host on port 5189 and **two actual GPU-rendered Godot processes**. Each creates a separate disposable account, undocks, moves, observes the other moving, locks, fires and verifies replicated damage in both directions. Both clients capture images and log their own PASS, then log out and exit cleanly. Test data stays under `.cache/multiplayer-tests/<run>`; normal accounts/saves are preserved. Launcher logs: `builds/design_review/multiplayer-two-window.log`. Core/offline log: `builds/design_review/multiplayer-integration.log`.

Reviewed captures: [login](../assets/previews/multiplayer/login.png), [first pilot](../assets/previews/multiplayer/alpha.png), [second pilot](../assets/previews/multiplayer/beta.png). This verifies the local two-player foundation, not internet performance or large-server capacity.
