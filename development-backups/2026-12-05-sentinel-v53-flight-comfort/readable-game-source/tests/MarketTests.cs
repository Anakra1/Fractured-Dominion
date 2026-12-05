using System.Text.Json;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using Xunit;

public class MarketTests
{
    private static Content Content=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static Simulation New()=>new(Content,new CharacterState());
    private static string Snapshot(Simulation sim)=>JsonSerializer.Serialize(sim.State);
    [Fact] public void BoughtModulesHaveUniqueOwnedIdentitiesAndRoundTripHasSpread()
    {
        var sim=New();var prior=sim.Ship.Hangar.Select(x=>x.Id).ToHashSet();
        Assert.True(sim.TradeAtStation("pulse-laser",2,true));Assert.Equal(500,sim.State.Credits);
        var bought=sim.Ship.Hangar.Where(x=>!prior.Contains(x.Id)).ToArray();Assert.Equal(2,bought.Length);Assert.Equal(2,bought.Select(x=>x.Id).Distinct().Count());Assert.All(bought,x=>Assert.Equal("pulse-laser",x.DefinitionId));
        Assert.True(sim.TradeAtStation("pulse-laser",2,false));Assert.Equal(750,sim.State.Credits);
    }
    [Fact] public void OreTradingHonoursCapacityAndExistingSalePrice()
    {
        var sim=New();Assert.True(sim.TradeAtStation("ferrite",30,true));Assert.Equal(30,sim.State.Ore);Assert.Equal(100,sim.State.Credits);
        var before=Snapshot(sim);Assert.False(sim.TradeAtStation("ferrite",1,true));Assert.Equal(before,Snapshot(sim));
        Assert.True(sim.TradeAtStation("ferrite",30,false));Assert.Equal(0,sim.State.Ore);Assert.Equal(820,sim.State.Credits);
        sim.State.Ore=2;Assert.True(sim.Execute(new(CommandKind.Sell)));Assert.Equal(868,sim.State.Credits);
    }
    [Fact] public void FittedItemsCannotBeSoldAndFailedBatchDoesNotPartiallySell()
    {
        var sim=New();sim.Ship.Hangar.Clear();var fitted=sim.Ship.Fitted["high2"]!;var before=Snapshot(sim);
        Assert.False(sim.TradeAtStation("pulse-laser",1,false));Assert.Equal(before,Snapshot(sim));Assert.Equal(fitted,sim.Ship.Fitted["high2"]);
        Assert.True(sim.RemoveModule("high2"));before=Snapshot(sim);Assert.False(sim.TradeAtStation("pulse-laser",2,false));Assert.Equal(before,Snapshot(sim));
        Assert.True(sim.TradeAtStation("pulse-laser",1,false));Assert.Empty(sim.Ship.Hangar);
    }
    [Fact] public void InvalidQuantityItemFundsAndFlightAreRejectedWithoutMutation()
    {
        var sim=New();var before=Snapshot(sim);
        foreach(var qty in new[]{0,-1,1001,int.MaxValue}){Assert.False(sim.TradeAtStation("ferrite",qty,true));Assert.Equal(before,Snapshot(sim));}
        Assert.False(sim.TradeAtStation("unknown",1,true));Assert.False(sim.TradeAtStation("railgun",2,true));Assert.Equal(before,Snapshot(sim));
        TestFlight.Undock(sim);before=Snapshot(sim);Assert.False(sim.TradeAtStation("ferrite",1,true));Assert.False(sim.TradeAtStation("pulse-laser",1,false));Assert.Equal(before,Snapshot(sim));
    }
    [Fact] public void CreditOverflowAndPriceMultiplicationOverflowAreAtomic()
    {
        var sim=New();sim.State.Credits=long.MaxValue;sim.State.Ore=2;var before=Snapshot(sim);
        Assert.False(sim.TradeAtStation("ferrite",1,false));Assert.Equal(before,Snapshot(sim));
        var content=Content with {Market=[new("pulse-laser",long.MaxValue,1)]};sim=new Simulation(content,new CharacterState {Credits=long.MaxValue});before=Snapshot(sim);
        Assert.False(sim.TradeAtStation("pulse-laser",2,true));Assert.Equal(before,Snapshot(sim));
    }
    [Fact] public void PurchasedModuleCanBeInstalledAndSellingSparesPreservesFitIdentity()
    {
        var sim=New();var prior=sim.Ship.Hangar.Select(x=>x.Id).ToHashSet();Assert.True(sim.TradeAtStation("shield-extender",1,true));
        var item=sim.Ship.Hangar.Single(x=>!prior.Contains(x.Id));Assert.True(sim.FitModule("shield",item.Id));
        var spareCount=sim.MarketOwned("shield-extender");Assert.True(sim.TradeAtStation("shield-extender",spareCount,false));
        Assert.Equal(item.Id,sim.Ship.Fitted["shield"]!.Id);Assert.Equal(0,sim.MarketOwned("shield-extender"));
    }
    [Fact] public void WalletCargoAndPurchasedIdentityPersistTogether()
    {
        var sim=New();sim.TradeAtStation("ferrite",3,true);sim.TradeAtStation("pulse-laser",1,true);var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            var store=new SaveStore(path);store.Save(sim.State);var restored=new Simulation(Content,store.Load()!);
            Assert.Equal(660,restored.State.Credits);Assert.Equal(3,restored.State.Ore);Assert.Equal(sim.Ship.Hangar,restored.Ship.Hangar);
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public void CatalogRejectsDuplicatesUnknownItemsInvalidSpreadAndOreSaleMismatch()
    {
        foreach(var offers in new MarketOffer[][]{[new("ferrite",30,24),new("ferrite",30,24)],[new("unknown",10,5)],[new("pulse-laser",10,20)],[new("pulse-laser",0,0)],[new("ferrite",30,25)]})
            Assert.Throws<InvalidDataException>(()=>Content.Load(JsonSerializer.Serialize(Content with {Market=offers})));
    }
}
