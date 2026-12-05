# Development roadmap — current priority

v0.2.1 checkpoint: local multiplayer checklist has extended two-window evidence, atomic docked equipment handoff and HTTP host-restart coverage. Inside-belt selection/mining/survey now works offline. Review the playtest/camera/lighting, then author one approved Sentinel and station surfaces; do not mistake the new station blockout for final art. Keep improving flight/combat and spatial scale before expanding breadth. Shared online resources and commerce still need authority/location transactions. See IMMERSION_PASS.md and MULTIPLAYER_VALIDATION.md.

The authoritative staged scope is [master design §129](GAME_DESIGN_DOCUMENT.md). Versions describe milestones, not delivery dates. The older [root roadmap](../ROADMAP.md) preserves historical milestones; this note clarifies immediate order after the design review.

1. **Spaceflight foundation:** functional in v0.1.5 with shared manual/tactical dynamics, acceleration/inertia/braking, three camera views, compact HUD and saved keyboard profiles. Playtest/tune handling and camera comfort next; collision/avoidance and mass/cargo handling remain ahead.
2. **Complete playable slice:** undock, manually fly, switch tactical control, interplanetary travel, select/survey/mine, dock, sell and restart with progress retained. Integrate the requested compact HUD and believable presentation.
3. **One art approval:** authored Sentinel proportions/silhouette and materials, required views, actual Godot render and optimisation. Owner approval gates all further fleet art production.
4. **Inventory and early authority:** general item/location transactions, refining and a small private multi-client gameplay host with validated ownership and recovery checks.
5. **Expand incrementally:** combat/NPCs/salvage; regional economy/industry; offline skills and NPC organisations; exploration; player corporations/stations; planetary industry; playable cooperative RTS; advanced engineering/licensing; expanded multiplayer; combined warfare.

Existing fitting, damage, capacitor, autosaving and chat remain supported. Networking foundations start early, not at v0.11. Do not use fleet asset counts, menu counts or helper tests as evidence that broader gameplay milestones are complete.

Local authority checkpoint v0.2.0: authenticated host-owned shared flight/PvP now passes a two-Godot-window movement/fire test. Next authority work is integrating station inventory/economy/fitting and chat into that host, then measured latency/prediction/interest management. The local combat slice does not complete the final multiplayer universe milestone.
