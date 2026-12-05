using System.Net;
using System.Net.Http.Json;
using System.Numerics;
using FracturedDominion.Core;
using FracturedDominion.Networking;
using FracturedDominion.Persistence;
using FracturedDominion.Server;
using Xunit;

public class MultiplayerTests
{
    private sealed class Clock : TimeProvider
    {public DateTimeOffset Now=DateTimeOffset.Parse("2026-11-28T12:00:00Z");public override DateTimeOffset GetUtcNow()=>Now;}
    private static Content Content=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static GameCredentials Credentials(string user)=>new(user,"test-password-only");
    private static void Advance(GameAuthority world,int ticks){for(var i=0;i<ticks;i++)world.Advance();}
    [Fact] public void HostOwnsMovementLocksDamageAndRejectsReplaySelfOrDockedTargets()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            var accounts=new GameAccountStore(path);var world=new GameAuthority(Content,accounts);
            world.Register(Credentials("alpha"));world.Register(Credentials("beta"));var a=world.Login(Credentials("alpha"));var b=world.Login(Credentials("beta"));long seq=0;
            GameAck Send(Command command)=>world.Submit(a.Token,new(++seq,GameAction.Command,command));
            Assert.False(Send(new(CommandKind.LockTarget,b.ActorId)).Accepted);
            Assert.True(Send(new(CommandKind.Undock)).Accepted);Assert.True(world.Submit(b.Token,new(1,GameAction.Command,new(CommandKind.Undock))).Accepted);Advance(world,2400);
            Assert.False(Send(new(CommandKind.LockTarget,a.ActorId)).Accepted);
            Assert.False(Send(new(CommandKind.ToggleModule,"high2",ActionTarget:b.ActorId)).Accepted);
            Assert.True(Send(new(CommandKind.LockTarget,b.ActorId)).Accepted);Advance(world,37);
            Assert.Equal(b.ActorId,world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Locked);
            Assert.True(Send(new(CommandKind.ToggleModule,"high2",ActionTarget:b.ActorId)).Accepted);var last=seq;
            Assert.False(world.Submit(a.Token,new(last,GameAction.Command,new(CommandKind.ToggleModule,"high2",ActionTarget:b.ActorId))).Accepted);
            Advance(world,30);var state=world.Snapshot(b.Token);var self=state.Ships.Single(x=>x.Id==b.ActorId);
            Assert.InRange(self.State.Ship!.Shield,174,174.1f);Assert.Equal(1,self.DamagePulse);Assert.Equal(26,self.Damage.Total);
            Assert.Equal(1,state.Ships.Single(x=>x.Id==a.ActorId).WeaponPulse);
            Assert.True(world.Submit(b.Token,new(2,GameAction.Command,new(CommandKind.LockTarget,a.ActorId))).Accepted);Advance(world,37);
            Assert.True(world.Submit(b.Token,new(3,GameAction.Command,new(CommandKind.ToggleModule,"high2",ActionTarget:a.ActorId))).Accepted);Advance(world,30);
            Assert.True(world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).State.Ship!.Shield<200);
            var before=world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).State.Position;
            Assert.True(world.Submit(a.Token,new(++seq,GameAction.Flight,Input:new(new Vector3(0,0,-1),Vector3.Zero))).Accepted);Advance(world,10);
            Assert.NotEqual(before,world.Snapshot(b.Token).Ships.Single(x=>x.Id==a.ActorId).State.Position);
            Assert.False(world.Submit(a.Token,new(++seq,GameAction.Command,new(CommandKind.TrainingHit))).Accepted);
            Assert.False(world.Submit(a.Token,new(++seq,GameAction.Recover)).Accepted);
            world.Logout(b.Token);Advance(world,1);Assert.Null(world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Locked);
            Assert.Single(world.Snapshot(a.Token).Ships);world.Logout(a.Token);
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public void AccountAuthenticationDuplicateSessionsAndHostOwnedPersistence()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            var world=new GameAuthority(Content,new GameAccountStore(path));world.Register(Credentials("pilot"));
            Assert.Throws<ArgumentException>(()=>world.Register(Credentials("PILOT")));
            Assert.Throws<UnauthorizedAccessException>(()=>world.Login(new("pilot","wrong-password")));
            var login=world.Login(Credentials("PILOT"));Assert.Throws<InvalidOperationException>(()=>world.Login(Credentials("pilot")));
            var original=world.Snapshot(login.Token).Ships.Single().State;
            // Snapshots are detached copies, so editing one cannot grant credits/health on the host.
            original.Credits=long.MaxValue;Assert.Equal(1000,world.Snapshot(login.Token).Ships.Single().State.Credits);
            world.Submit(login.Token,new(1,GameAction.Command,new(CommandKind.Undock)));Advance(world,2400);world.Submit(login.Token,new(2,GameAction.Flight,Input:new(new Vector3(0,0,-1),Vector3.Zero)));Advance(world,8);
            var pose=world.Snapshot(login.Token).Ships.Single().State.Position;world.Logout(login.Token);
            Assert.Throws<UnauthorizedAccessException>(()=>world.Snapshot(login.Token));
            var restarted=new GameAuthority(Content,new GameAccountStore(path));var again=restarted.Login(Credentials("pilot"));
            Assert.Equal(login.ActorId,again.ActorId);var restored=restarted.Snapshot(again.Token).Ships.Single();Assert.Equal(pose,restored.State.Position);Assert.Equal(Vector3.Zero,restored.Velocity);
            restarted.Logout(again.Token);
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public async Task TwoAuthenticatedHttpClientsSeeSameWorldAndExchangeFire()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            await using var host=GameServer.Build(Content,path,0);await host.StartAsync();var address=new Uri(host.Urls.Single());
            using var a=await GameTransport.LoginAsync(address,Credentials("http_alpha"),true);using var b=await GameTransport.LoginAsync(address,Credentials("http_beta"),true);
            Assert.True((await a.SendAsync(new(0,GameAction.Command,new(CommandKind.Undock)))).Accepted);Assert.True((await b.SendAsync(new(0,GameAction.Command,new(CommandKind.Undock)))).Accepted);
            var departureDeadline=DateTime.UtcNow.AddSeconds(100);
            while((await a.SnapshotAsync()).Ships.Any(x=>x.StationPhase!=StationFlightPhase.FreeFlight)&&DateTime.UtcNow<departureDeadline){await b.SnapshotAsync();await Task.Delay(50);}
            Assert.All((await a.SnapshotAsync()).Ships,x=>Assert.Equal(StationFlightPhase.FreeFlight,x.StationPhase));
            Assert.True((await a.SendAsync(new(0,GameAction.Command,new(CommandKind.LockTarget,b.Session.ActorId)))).Accepted);
            Assert.True((await b.SendAsync(new(0,GameAction.Command,new(CommandKind.LockTarget,a.Session.ActorId)))).Accepted);
            var until=DateTime.UtcNow.AddSeconds(4);
            while((await a.SnapshotAsync()).Ships.Any(x=>x.Locked==null)&&DateTime.UtcNow<until)await Task.Delay(50);
            Assert.True((await a.SendAsync(new(0,GameAction.Command,new(CommandKind.ToggleModule,"high2",ActionTarget:b.Session.ActorId)))).Accepted);
            Assert.True((await b.SendAsync(new(0,GameAction.Command,new(CommandKind.ToggleModule,"high2",ActionTarget:a.Session.ActorId)))).Accepted);
            until=DateTime.UtcNow.AddSeconds(4);GameSnapshot snapshot;
            do{await Task.Delay(50);snapshot=await a.SnapshotAsync();}while(snapshot.Ships.Any(x=>x.DamagePulse==0)&&DateTime.UtcNow<until);
            Assert.Equal(2,snapshot.Ships.Length);Assert.All(snapshot.Ships,x=>Assert.True(x.DamagePulse>0));
            Assert.Empty(snapshot.Ships.Single(x=>x.Id==b.Session.ActorId).State.Ship!.Hangar);Assert.NotEmpty((await b.SnapshotAsync()).Ships.Single(x=>x.Id==b.Session.ActorId).State.Ship!.Hangar);
            using var anonymous=new HttpClient {BaseAddress=address};Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync("game/world")).StatusCode);
            anonymous.DefaultRequestHeaders.Add("Origin","https://example.com");Assert.Equal(HttpStatusCode.Forbidden,(await anonymous.GetAsync("game/world")).StatusCode);
            await a.LogoutAsync();Assert.Single((await b.SnapshotAsync()).Ships);await b.LogoutAsync();await host.StopAsync();
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public void DisconnectLeaseClearsThrustAndExpiredPilotsLeaveWithoutBreakingNavigation()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            var clock=new Clock();var world=new GameAuthority(Content,new GameAccountStore(path),clock);
            world.Register(Credentials("lease_a"));world.Register(Credentials("lease_b"));var a=world.Login(Credentials("lease_a"));var b=world.Login(Credentials("lease_b"));
            world.Submit(a.Token,new(1,GameAction.Command,new(CommandKind.Undock)));world.Submit(b.Token,new(1,GameAction.Command,new(CommandKind.Undock)));Advance(world,2400);
            world.Submit(a.Token,new(2,GameAction.Flight,Input:new(new Vector3(0,0,-1),Vector3.Zero),Boost:true));Advance(world,10);Assert.Contains("propulsion",world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Active.Keys);
            var speed=world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Velocity.Length();clock.Now=clock.Now.AddSeconds(1);Advance(world,1);
            Assert.True(world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Velocity.Length()<speed);Assert.DoesNotContain("propulsion",world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Active.Keys);
            world.Submit(a.Token,new(3,GameAction.Command,new(CommandKind.Approach,b.ActorId)));
            clock.Now=clock.Now.AddSeconds(20);Advance(world,1);Assert.Single(world.Snapshot(a.Token).Ships);Assert.Throws<UnauthorizedAccessException>(()=>world.Snapshot(b.Token));
            world.Logout(a.Token);
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public void CombatCrossesAllLayersDisablesThenAllowsHostOwnedTestRecovery()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            var world=new GameAuthority(Content,new GameAccountStore(path));world.Register(Credentials("damage_a"));world.Register(Credentials("damage_b"));var a=world.Login(Credentials("damage_a"));var b=world.Login(Credentials("damage_b"));
            world.Submit(a.Token,new(1,GameAction.Command,new(CommandKind.Undock)));world.Submit(b.Token,new(1,GameAction.Command,new(CommandKind.Undock)));Advance(world,2400);
            world.Submit(a.Token,new(2,GameAction.Command,new(CommandKind.LockTarget,b.ActorId)));Advance(world,37);
            Assert.True(world.Submit(a.Token,new(3,GameAction.Command,new(CommandKind.ToggleModule,"high2",ActionTarget:b.ActorId))).Accepted);
            Advance(world,1000);var dead=world.Snapshot(b.Token).Ships.Single(x=>x.Id==b.ActorId);Assert.Equal(0,dead.State.Ship!.Hull);Assert.Equal("Disabled",dead.Mode);Assert.True(dead.Damage.Hull>0);
            Assert.Null(world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Locked);
            Assert.True(world.Submit(b.Token,new(2,GameAction.Recover)).Accepted);var restored=world.Snapshot(b.Token).Ships.Single(x=>x.Id==b.ActorId);
            Assert.True(restored.State.Docked);Assert.Equal(220,restored.State.Ship!.Hull);Assert.Equal(200,restored.State.Ship.Shield);Assert.Equal(220,restored.State.Ship.Armour);
            Assert.False(world.Submit(a.Token,new(4,GameAction.Command,new(CommandKind.LockTarget,b.ActorId))).Accepted);
            world.Logout(a.Token);world.Logout(b.Token);
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public void InvalidThrustCannotChangeStateAndJumpingTargetBreaksLock()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            var world=new GameAuthority(Content,new GameAccountStore(path));world.Register(Credentials("safe_a"));world.Register(Credentials("safe_b"));var a=world.Login(Credentials("safe_a"));var b=world.Login(Credentials("safe_b"));
            world.Submit(a.Token,new(1,GameAction.Command,new(CommandKind.Undock)));world.Submit(b.Token,new(1,GameAction.Command,new(CommandKind.Undock)));Advance(world,2400);
            Assert.False(world.Submit(a.Token,new(2,GameAction.Flight,Input:new(new Vector3(float.NaN,0,0),Vector3.Zero))).Accepted);Assert.Equal(Vector3.Zero,world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Velocity);
            world.Submit(a.Token,new(3,GameAction.Command,new(CommandKind.LockTarget,b.ActorId)));Advance(world,37);
            Assert.True(world.Submit(b.Token,new(2,GameAction.Command,new(CommandKind.Jump,"belt"))).Accepted);Advance(world,1);Assert.Null(world.Snapshot(a.Token).Ships.Single(x=>x.Id==a.ActorId).Locked);
            world.Logout(a.Token);world.Logout(b.Token);
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
}
