using FracturedDominion.Core;
using FracturedDominion.Networking;
using FracturedDominion.Persistence;
using FracturedDominion.Server;
using Xunit;

public class MultiplayerFoundationTests
{
    private static Content Content=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static GameCredentials Account(string name)=>new(name,"local-test-password");
    [Fact] public void DockedTransferIsAtomicOwnedUniqueAndSurvivesHostRecreation()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            var world=new GameAuthority(Content,new GameAccountStore(path));world.Register(Account("sender"));world.Register(Account("receiver"));var a=world.Login(Account("sender"));var b=world.Login(Account("receiver"));
            var owned=world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).State;var item=owned.Ship!.Hangar.First();
            var request=new GameRequest(1,GameAction.TransferItem,Recipient:b.ActorId,ItemId:item.Id);
            Assert.True(world.Submit(a.Token,request).Accepted);Assert.False(world.Submit(a.Token,request).Accepted);Assert.False(world.Submit(a.Token,request with {Sequence=2}).Accepted);
            Assert.DoesNotContain(world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).State.Ship!.Hangar,x=>x.Id==item.Id);
            Assert.Single(world.Snapshot(b.Token).Ships.Single(x=>x.Id==b.ActorId).State.Ship!.Hangar,x=>x.Id==item.Id);
            var fitted=owned.Ship.Fitted.Values.OfType<ModuleInstance>().First();Assert.False(world.Submit(a.Token,new(3,GameAction.TransferItem,Recipient:b.ActorId,ItemId:fitted.Id)).Accepted);
            world.Submit(b.Token,new(1,GameAction.Command,new(CommandKind.Undock)));Assert.False(world.Submit(a.Token,new(4,GameAction.TransferItem,Recipient:b.ActorId,ItemId:owned.Ship.Hangar.Last().Id)).Accepted);
            world.Logout(a.Token);world.Logout(b.Token);world=new GameAuthority(Content,new GameAccountStore(path));a=world.Login(Account("sender"));b=world.Login(Account("receiver"));
            Assert.Single(world.Snapshot(b.Token).Ships.Single(x=>x.Id==b.ActorId).State.Ship!.Hangar,x=>x.Id==item.Id);Assert.DoesNotContain(world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).State.Ship!.Hangar,x=>x.Id==item.Id);
            world.Logout(a.Token);world.Logout(b.Token);
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public async Task RealHostRestartRetainsPilotsAndBothClientsObserveDockAndJumpLocation()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            string identity;System.Numerics.Vector3 savedPosition;
            await using(var host=GameServer.Build(Content,path,0))
            {
                await host.StartAsync();var address=new Uri(host.Urls.Single());using var a=await GameTransport.LoginAsync(address,Account("restart_a"),true);using var b=await GameTransport.LoginAsync(address,Account("restart_b"),true);identity=a.Session.ActorId;
                await a.SendAsync(new(0,GameAction.Command,new(CommandKind.Undock)));await b.SendAsync(new(0,GameAction.Command,new(CommandKind.Undock)));
                var departureDeadline=DateTime.UtcNow.AddSeconds(90);
                while((await a.SnapshotAsync()).Ships.Any(x=>!x.State.Docked&&x.StationPhase!=StationFlightPhase.FreeFlight)&&DateTime.UtcNow<departureDeadline){await b.SnapshotAsync();await Task.Delay(50);}
                Assert.True((await a.SendAsync(new(0,GameAction.Command,new(CommandKind.Dock,"station")))).Accepted);
                var until=DateTime.UtcNow.AddSeconds(90);GameSnapshot state;
                do{await Task.Delay(50);await a.SnapshotAsync();state=await b.SnapshotAsync();}while(!state.Ships.Single(x=>x.Id==identity).State.Docked&&DateTime.UtcNow<until);
                Assert.True(state.Ships.Single(x=>x.Id==identity).State.Docked);
                await a.SendAsync(new(0,GameAction.Command,new(CommandKind.Undock)));
                departureDeadline=DateTime.UtcNow.AddSeconds(90);
                while((await a.SnapshotAsync()).Ships.Single(x=>x.Id==identity).StationPhase!=StationFlightPhase.FreeFlight&&DateTime.UtcNow<departureDeadline){await b.SnapshotAsync();await Task.Delay(50);}
                await a.SendAsync(new(0,GameAction.Command,new(CommandKind.Jump,"belt")));
                until=DateTime.UtcNow.AddSeconds(9);
                do{await Task.Delay(50);state=await b.SnapshotAsync();}while(state.Ships.Single(x=>x.Id==identity).JumpPhase!=JumpPhase.Idle&&DateTime.UtcNow<until);
                savedPosition=state.Ships.Single(x=>x.Id==identity).State.Position;Assert.InRange(System.Numerics.Vector3.Distance(savedPosition,Content.Locations.First(x=>x.Id=="belt").Position),0,30);
                await host.StopAsync();
            }
            await using(var restarted=GameServer.Build(Content,path,0))
            {
                await restarted.StartAsync();using var client=await GameTransport.LoginAsync(new Uri(restarted.Urls.Single()),Account("restart_a"));var state=await client.SnapshotAsync();Assert.Equal(identity,state.SelfId);Assert.Equal(savedPosition,state.Ships.Single().State.Position);await client.LogoutAsync();await restarted.StopAsync();
            }
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
}
