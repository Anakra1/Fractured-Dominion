# Docking, station market and inventory — prototype 0.1.9

Use **Launch.cmd** for normal saved play. Creating or continuing a docked pilot opens **Aster Anchorage / Station Services**. Returning and completing docking opens it again. **View Ship / Close** hides services while staying docked; the HUD **Station Services** button reopens them.

The station menu provides:

- **Station:** wallet, cargo and ship condition summary.
- **Ship Fitting:** the existing fitting screen, including install/remove and paid repair/recharge. Close fitting to return to station services.
- **Market:** choose an item and quantity, review buy/sell totals, then trade. There are 13 fixed-price NPC offers: ferrite plus the 12 existing mining/weapon, shield, armour, drive and capacitor module types.
- **Inventory:** separate ship cargo, fitted gear and owned station hangar equipment, with counts and module tooltips.
- **Undock:** leave the station into manual flight.

Examples: ferrite costs 30 CR to buy and sells for 24 CR per unit; pulse laser 250/125 CR; Miner II 420/210 CR; shield booster 220/110 CR; shield extender 300/150 CR. Prices are data-defined in `src/Client/data/system.json`. Supply is explicitly unlimited prototype NPC stock, not a player order book. Each transaction accepts 1–1,000 units, subject to funds, owned stock and cargo capacity.

Bought modules receive unique owned identities and arrive in **Aster Anchorage's station hangar**. Fit them while docked. Selling modules consumes only unequipped items in that hangar; it cannot sell a fitted module. Remove equipment first if you want to sell it. Ore purchases enter the existing 30-unit ship hold; ore sales consume that cargo. The old X shortcut still sells all cargo at 24 CR/unit, including from the docking menu when a quantity field is not being edited.

**Tab** or the HUD **Inventory** button opens a window in flight. It shows current ore cargo, installed modules and the separate station hangar for inspection. Station equipment stays at the station; this window does not transport or refit it. Tab/Esc/Close closes the window. Tab is remappable through F10; older custom bindings using Tab are preserved and the new inventory action gets a free key.

Opening inventory releases held steering/boost and suppresses flight keyboard shortcuts. Existing movement, autopilot, mining and combat continue: the inventory window does not pause the game. Chat typing does not open inventory. Market trades and fitting changes require docking in both the UI and gameplay rules.

Successful purchases, sales and fittings autosave immediately. Wallet, cargo, fitted identities and hangar ownership share the existing SQLite snapshot transaction with wallet ledger updates. Existing character, ship and SQLite schema versions remain compatible. No new starter items are granted on reload. Saves and commerce are still local prototype authority; shared accounts/economy and replay-safe server transactions remain future work.

This basic inventory has one ferrite cargo stack and station module instances. General cargo items/module transport, station ore storage/transfers, finite NPC stock, regional pricing, player orders, fees, market history and inventory drag-and-drop remain future work.

Verification: 88 tests pass; new market tests cover quantity/funds/flight rejection, cargo limits, unique purchased identities, fitted-item protection, rollback on batch failure/overflow, price validation and SQLite reload. Godot smoke buys/sells, fits a purchased module, checks both inventory views, preserves the ore-sale shortcut, tests typing/input isolation and saved binding migration, and runs the existing full gameplay loop. Actual GPU [station](../assets/previews/station/station-preview.png), [market](../assets/previews/station/market-preview.png), [docked inventory](../assets/previews/station/inventory-preview.png) and [flight inventory](../assets/previews/station/cargo-preview.png) captures were reviewed. Log: `builds/design_review/station-market-integration.log`.

Reproduce isolated captures with the included Godot console engine: `--path src/Client -- --preview-station`, `--preview-market`, `--preview-inventory` or `--preview-cargo`. These use the separate preview database; normal pilot saves are preserved.
