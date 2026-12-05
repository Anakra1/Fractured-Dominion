# Economy design

The master design §§31–57 defines a regional, player-driven economy connected to logistics, ship losses, research, construction and territorial warfare. These are intended systems, not current implementation claims.

Current slice v0.1.9: one local ferrite deposit, fitted extraction, cargo capacity, a docked fixed-price NPC buy/sell market for ferrite and 12 module types, station-owned module identities and integer-credit SQLite ledger updates. Docking services connect market, fitting and inventory; flight inventory is inspection only. There is no player market order book, refining, manufacturing, general inventory transfer or shared player economy yet. See [station market/inventory](STATION_MARKET_INVENTORY.md).

Items must retain a physical inventory location. A remote purchase does not transport the item. Player trades transfer existing currency; NPC rewards/purchases and service fees create distinct sources/sinks. Use fixed-precision monetary representation and atomic, authoritative reservation/settlement with unique command outcomes.

Manufacturing commits inputs once, settles jobs from authoritative timestamps, prevents duplicate completion and preserves immutable design revisions. Custom ship engineering must obey structural, mass, power, CPU, heat, technology and compatibility limits; cosmetic paint is separate. Industry supplies fleets, stations and actual planetary military units through transportation rather than disconnected crafting menus.

Specific taxes, insurance, fees, NPC intervention, resource regeneration and production timings remain proposed balance decisions. Complete the immediate flight/mining/trading experience and ownership contracts before introducing broad economic UI.
