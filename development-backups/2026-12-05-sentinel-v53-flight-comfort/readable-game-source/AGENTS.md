# Fractured Dominion project instructions

## Read before editing

Read `docs/GAME_DESIGN_DOCUMENT.md` and `docs/DEVELOPMENT_PROGRESS.md` before changing gameplay. The complete user-supplied master design v1.0 is the creative baseline. Later direct user instructions take precedence. Read the relevant domain documents below; distinguish intended features, provisional defaults, implemented behaviour and creative approval.

- Flight, camera and input: master design §§7–12, 119, 131 and 135; `docs/GAMEPLAY_BALANCE.md`.
- Architecture/persistence/networking: `docs/TECHNICAL_ARCHITECTURE.md`, `docs/NETWORK_ARCHITECTURE.md`, `docs/ARCHITECTURE.md` and `docs/CHAT.md`.
- Economy/industry: `docs/ECONOMY_DESIGN.md` and master design §§31–57.
- Fitting/HUD: `docs/SHIP_FITTING.md`, master design §§27–30 and 107–110, and `docs/art/VISUAL_REFERENCES.md`.
- Art: `docs/art/SHIP_DESIGN_BIBLE.md`, `docs/art/VISUAL_REFERENCES.md`, `docs/art/PROGRESS_REPORT.md`, `docs/art/ASSET_REGISTER.md` and `docs/art/ASSET_PIPELINE.md`.
- Scope/priorities: `docs/ROADMAP.md` and `docs/DECISION_LOG.md`. `docs/GAME_DESIGN.md` is historical implementation commentary, not a replacement for the master design.

## Immediate direction

Build enjoyable third-person manual flight and tactical commands on the same movement model: acceleration, inertia, turning, braking, stabilisation, smooth cameras and predictable mode switching. Complete the undock → fly → travel → survey → mine → dock → sell → restart loop. Preserve working fitting, damage, capacitor, chat and automatic saving. Do not prioritise broad fleet generation or more disconnected menus over this foundation.

The v0.1.5 bottom-centre HUD now groups defence, capacitor, thrust/speed and fitted equipment, using original artwork informed by the supplied layout reference. See `docs/FLIGHT_CONTROLS.md` for the current implementation. Preserve the separate remappable manual/tactical profiles, input isolation and existing actions. HUD layout/art remains a prototype rather than a finished configurable interface.

## Art gate

The owner approved TCD_Sentinel_Hybrid_R01 as the first Sentinel on 29 November 2026 and explicitly requested game integration. Preserve that approved source and baseline; later adaptations remain possible. Older Sentinel revisions and the other fleet models remain unapproved development assets. Keep useful placeholders. Subsequent ship work should follow the approved visual direction and include multi-angle/material/in-engine review, triangle counts and export validation. Technical import success is not creative approval. Do not scatter primitives to simulate authored detail or call a generated fleet finished art.

Discuss major artistic changes, permanent gameplay restrictions, monetisation and departures from the master design with the owner. Prepare concrete reviewable work before approval; routine reversible technical work and documented temporary defaults do not require repeated permission requests.

## Engineering and verification

Keep simulation, rendering and gameplay statistics separate. Start with a modular monolith and early local authoritative multiplayer tests; shared gameplay does not exist merely because chat is networked. Never trust client economic/combat results. Use integer monetary values, transactional ownership changes, stable IDs and explicit content/save versions. Offline jobs/skills use authoritative timestamps when implemented.

Continue this G: project in place. Keep configurable caches, dependencies, temporary files, saves and generated assets on G:. Preserve the Documents junction and unrelated projects. If G: is unavailable, ask for an alternative.

Commit/checkpoint significant work before major changes. Run checks appropriate to actual changes (`tools/Test.ps1` for simulation/client integration; asset validators/hangar for model changes). Record what was run, what works, what failed and what remains a placeholder. Do not fabricate results, capacity claims or creative approval. Update progress and decision records without silently removing agreed features.
