namespace FracturedDominion.Core;

public sealed record MarketOffer(string Id, long BuyPrice, long SellPrice);

public sealed partial class Simulation
{
    public string MarketName(MarketOffer offer) => IsOre(offer.Id) ? AsteroidField.Ores.First(x=>x.Id==offer.Id).Name+" Ore" : Equipment.Module(offer.Id).Name;
    public int MarketOwned(string id) => IsOre(id) ? CargoAmount(id) : Ship.Hangar.Count(x => x.DefinitionId == id);
    public bool TradeAtStation(string id, int quantity, bool buy)
    {
        if (!State.Docked) return ShipReject("Dock at Aster Anchorage to trade.");
        var offer=Content.Market.FirstOrDefault(x=>x.Id==id);
        if(offer==null||quantity<1||quantity>1000)return ShipReject("Choose a market item and a quantity from 1 to 1,000.");
        long total,nextCredits;
        try
        {
            total=checked((buy?offer.BuyPrice:offer.SellPrice)*quantity);
            if(buy&&State.Credits<total)return ShipReject("Insufficient credits for this purchase.");
            nextCredits=checked(State.Credits+(buy?-total:total));
        }
        catch(OverflowException){return ShipReject("Trade exceeds supported credit limits.");}
        if(!buy&&MarketOwned(id)<quantity)return ShipReject(IsOre(id)?"Not enough ore in ship cargo.":"Not enough unequipped modules in the station hangar. Remove fitted equipment before selling it.");
        if(buy&&IsOre(id)&&quantity>CargoCapacity-CargoUsed)return ShipReject("Not enough room in ship cargo.");
        // Validate everything before transferring currency or items. Fitted identities are never sale candidates.
        if(IsOre(id))AddCargo(id,buy?quantity:-quantity);
        else if(buy)
        {
            var purchased=Enumerable.Range(0,quantity).Select(_=>new ModuleInstance(Guid.NewGuid(),id)).ToArray();
            Ship.Hangar.AddRange(purchased);
        }
        else
        {
            var sold=Ship.Hangar.Where(x=>x.DefinitionId==id).Take(quantity).Select(x=>x.Id).ToHashSet();
            Ship.Hangar.RemoveAll(x=>sold.Contains(x.Id));
        }
        State.Credits=nextCredits;State.Revision++;
        Status=$"{(buy?"Bought":"Sold")} {quantity} × {MarketName(offer)} for {total:N0} CR. {(IsOre(id)?"Ship cargo updated.":"Station hangar updated.")}";
        return true;
    }
}
