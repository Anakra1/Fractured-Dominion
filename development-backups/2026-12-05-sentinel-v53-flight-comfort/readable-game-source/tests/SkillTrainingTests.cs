using System.Text.Json;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using FracturedDominion.Networking;
using FracturedDominion.Server;
using Xunit;

public class SkillTrainingTests
{
    [Fact] public void ReplicaCannotAdvanceTrainingEvenOnFirstSnapshotWithWrongLocalClock()
    {
        var hostClock=new Clock();var host=new Simulation(Content,new(),hostClock);host.ChangeTraining(new(SkillAction.Add,"engineering"));var snapshot=host.CaptureReplica("self");
        var wrongClock=new Clock();wrongClock.Add(86400);var client=new Simulation(Content,snapshot.State,wrongClock,presentationReplica:true);client.ApplyReplica(snapshot);client.Tick(0);wrongClock.Add(86400);client.SettleSkills();
        Assert.Equal(0,client.Training.Level("engineering"));Assert.Single(client.Training.State.Queue);Assert.Empty(client.Training.State.History);Assert.False(client.ChangeTraining(new(SkillAction.Add,"science")));Assert.Equal(hostClock.Now,client.Training.State.LastProcessedUtc);
    }
    private sealed class Clock:TimeProvider {public DateTimeOffset Now=new(2026,11,28,12,0,0,TimeSpan.Zero);public override DateTimeOffset GetUtcNow()=>Now;public void Add(double seconds)=>Now=Now.AddSeconds(seconds);}
    private static Content Content=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static string PathFor()=>Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
    [Fact] public void EverySourceRowIsPresentWithExactRankBonusAndAllTwentyFiveCategories()
    {
        var catalogue=SkillCatalog.Default;Assert.Equal(362,catalogue.Skills.Length);Assert.Equal(25,catalogue.Categories.Length);
        using var source=JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"SKILL_CHAT_SOURCE.json")));
        var rows=source.RootElement.GetProperty("tables").EnumerateArray().Where(t=>t.GetProperty("rows")[0][0].GetString()=="Skill").SelectMany(t=>t.GetProperty("rows").EnumerateArray().Skip(1).Select(row=>(Faction:t.GetProperty("section").GetString()=="Faction ship specialisations",Row:row))).ToArray();Assert.Equal(362,rows.Length);
        foreach(var row in rows){var definition=Assert.Single(catalogue.Skills,x=>x.Name==row.Row[0].GetString());Assert.Equal(int.Parse(row.Row[1].GetString()!),definition.Rank);Assert.Equal(row.Faction?row.Row[2].GetString():row.Row.GetArrayLength()>3?row.Row[3].GetString():"",definition.BonusText);Assert.True(definition.Available);Assert.Equal(5,definition.MaxLevel);}catalogue.Validate();
    }
    [Fact] public void ExactLevelOneDurationCompletedBonusesCarryAndBackwardClock()
    {
        var clock=new Clock();var sim=new Simulation(Content,new(),clock);Assert.True(sim.ChangeTraining(new(SkillAction.Add,"engineering",3)));
        clock.Add(299.999);sim.Tick(0);Assert.Equal(0,sim.Training.Level("engineering"));Assert.Equal(70,sim.Stats.PowerCapacity);
        clock.Add(.001);sim.Tick(0);Assert.Equal(1,sim.Training.Level("engineering"));Assert.Equal(73.5,sim.Stats.PowerCapacity,3);Assert.Single(sim.Training.State.History);
        clock.Add(1800+100);sim.Tick(0);Assert.Equal(2,sim.Training.Level("engineering"));Assert.Equal(TimeSpan.FromSeconds(100).Ticks,sim.Training.Progress("engineering").ProgressTicks);
        var anchor=sim.Training.State.LastProcessedUtc;clock.Add(-500);sim.Tick(0);Assert.Equal(anchor,sim.Training.State.LastProcessedUtc);Assert.Equal(2,sim.Training.State.History.Count);
        Assert.Equal(TimeSpan.FromDays(12).Ticks,sim.Training.Catalog.DurationTicks("advanced_engineering",5));
    }
    [Fact] public void PrerequisitesPlanningDuplicatesAndInvalidQueuePause()
    {
        var clock=new Clock();var sim=new Simulation(Content,new(),clock);Assert.False(sim.ChangeTraining(new(SkillAction.Add,"laser_weapon_operation")));Assert.Empty(sim.Training.State.Queue);
        Assert.True(sim.ChangeTraining(new(SkillAction.Add,"laser_weapon_operation",1,true)));Assert.Equal(new[]{"gunnery","gunnery","energy_systems","laser_weapon_operation"},sim.Training.State.Queue.Select(x=>x.SkillId));
        clock.Add(300+1800+300+600);sim.Tick(0);Assert.Equal(1,sim.Training.Level("laser_weapon_operation"));Assert.Empty(sim.Training.State.Queue);Assert.False(sim.ChangeTraining(new(SkillAction.Add,"laser_weapon_operation")));
        sim.ChangeTraining(new(SkillAction.Add,"science",2));var second=sim.Training.State.Queue[1];sim.ChangeTraining(new(SkillAction.Move,EntryId:second.Id,MoveBy:-1));clock.Add(10000);sim.Tick(0);Assert.Contains("sequence",sim.Training.State.BlockedReason);Assert.Equal(0,sim.Training.Level("science"));
        Assert.False(sim.ChangeTraining(new(SkillAction.Add,"missing")));Assert.False(sim.ChangeTraining(new(SkillAction.Add,"science",6)));
    }
    [Fact] public void PauseSwitchAndRemoveRetainPartialTraining()
    {
        var clock=new Clock();var sim=new Simulation(Content,new(),clock);sim.ChangeTraining(new(SkillAction.Add,"engineering"));sim.ChangeTraining(new(SkillAction.Add,"science"));clock.Add(100);sim.Tick(0);
        sim.ChangeTraining(new(SkillAction.Pause));clock.Add(1000);sim.Tick(0);Assert.Equal(TimeSpan.FromSeconds(100).Ticks,sim.Training.Progress("engineering").ProgressTicks);
        sim.ChangeTraining(new(SkillAction.Resume));var science=sim.Training.State.Queue[1];sim.ChangeTraining(new(SkillAction.Move,EntryId:science.Id,MoveBy:-1));clock.Add(300);sim.Tick(0);Assert.Equal(1,sim.Training.Level("science"));
        var engineering=sim.Training.State.Queue[0];sim.ChangeTraining(new(SkillAction.Remove,EntryId:engineering.Id));Assert.Equal(TimeSpan.FromSeconds(100).Ticks,sim.Training.Progress("engineering").ProgressTicks);
        sim.ChangeTraining(new(SkillAction.Add,"engineering"));clock.Add(200);sim.Tick(0);Assert.Equal(1,sim.Training.Level("engineering"));
    }
    [Fact] public void All362SkillsCanActuallyTrainThroughLevelFive()
    {
        var clock=new Clock();var sim=new Simulation(Content,new(),clock);var pending=SkillCatalog.Default.Skills.ToList();
        while(pending.Count>0){var skill=pending.FirstOrDefault(s=>s.Prerequisites.All(p=>sim.Training.Level(p.SkillId)>=p.Level));Assert.NotNull(skill);Assert.True(sim.ChangeTraining(new(SkillAction.Add,skill!.Id,5)),sim.Status);clock.Add(Enumerable.Range(1,5).Sum(l=>SkillCatalog.BaseSeconds[l]*skill.Rank));sim.Tick(0);Assert.Equal(5,sim.Training.Level(skill.Id));pending.Remove(skill);}
        Assert.Equal(362,sim.Training.State.Skills.Count);Assert.Empty(sim.Training.State.Queue);Assert.All(sim.Training.State.Skills,x=>Assert.Equal(5,x.Value.Level));
    }
    [Fact] public void QueueLimitIsAtomicAndDoesNotBankBlockedElapsedTime()
    {
        var clock=new Clock();var sim=new Simulation(Content,new(),clock);for(var i=0;i<100;i++)sim.Training.State.Queue.Add(new(Guid.NewGuid(),"engineering",1));var before=sim.Training.State.Queue.ToArray();Assert.False(sim.ChangeTraining(new(SkillAction.Add,"science")));Assert.Equal(before,sim.Training.State.Queue);Assert.Contains("100",sim.Status);
        var other=new Simulation(Content,new(),clock);other.ChangeTraining(new(SkillAction.Add,"small_turret_operation",1,true));other.ChangeTraining(new(SkillAction.Move,EntryId:other.Training.State.Queue[1].Id,MoveBy:-1));clock.Add(10000);other.Tick(0);Assert.Equal(0,other.Training.Level("gunnery"));other.ChangeTraining(new(SkillAction.Move,EntryId:other.Training.State.Queue[1].Id,MoveBy:-1));clock.Add(300);other.Tick(0);Assert.Equal(1,other.Training.Level("gunnery"));Assert.Equal(0,other.Training.Level("small_turret_operation"));
    }
    [Fact] public void OfflineTrainingOldSaveMigrationAndDestructionPersistence()
    {
        var path=PathFor();try{var clock=new Clock();var store=new SaveStore(path);var sim=new Simulation(Content,new CharacterState {Name="Training Pilot"},clock);sim.ChangeTraining(new(SkillAction.Add,"engineering"));store.Save(sim.State);clock.Add(300);var loaded=new Simulation(Content,store.Load()!,clock);Assert.Equal(1,loaded.Training.Level("engineering"));TestFlight.Undock(loaded);loaded.ApplyDamage(10000);Assert.Equal(1,loaded.Training.Level("engineering"));var legacy=JsonSerializer.Deserialize<CharacterState>("{\"SchemaVersion\":1,\"Name\":\"Legacy\"}")!;Assert.Empty(new Simulation(Content,legacy,clock).Training.State.Skills);}
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public void HostRestartSettlesOfflineTrainingAndKeepsSkillsPrivate()
    {
        var path=PathFor();try{var clock=new Clock();var world=new GameAuthority(Content,new GameAccountStore(path),clock);var credentials=new GameCredentials("skill_a","local-test-password");world.Register(credentials);world.Register(new("skill_b","local-test-password"));var a=world.Login(credentials);var b=world.Login(new("skill_b","local-test-password"));Assert.True(world.Submit(a.Token,new(1,GameAction.SkillTraining,Skill:new(SkillAction.Add,"engineering"))).Accepted);Assert.False(world.Submit(a.Token,new(1,GameAction.SkillTraining,Skill:new(SkillAction.Add,"science"))).Accepted);Assert.Null(world.Snapshot(b.Token).Ships.Single(x=>x.Id==a.ActorId).State.Training);world.Logout(a.Token);world.Logout(b.Token);clock.Add(300);var restarted=new GameAuthority(Content,new GameAccountStore(path),clock);var login=restarted.Login(credentials);Assert.Equal(1,restarted.Snapshot(login.Token).Ships.Single().State.Training!.Skills["engineering"].Level);restarted.Logout(login.Token);Assert.Throws<UnauthorizedAccessException>(()=>restarted.Submit("invalid",new(1,GameAction.SkillTraining,Skill:new(SkillAction.Add,"science"))));}
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public async Task ActualHttpClientCanQueuePauseResumeAndReadServerProgress()
    {
        var path=PathFor();try{await using var host=GameServer.Build(Content,path,0);await host.StartAsync();using var connection=await GameTransport.LoginAsync(new Uri(host.Urls.Single()),new("skill_http","local-test-password"),true);Assert.True((await connection.SendAsync(new(0,GameAction.SkillTraining,Skill:new(SkillAction.Add,"engineering")))).Accepted);Assert.Single((await connection.SnapshotAsync()).Ships.Single().State.Training!.Queue);Assert.True((await connection.SendAsync(new(0,GameAction.SkillTraining,Skill:new(SkillAction.Pause)))).Accepted);Assert.True((await connection.SnapshotAsync()).Ships.Single().State.Training!.Paused);Assert.True((await connection.SendAsync(new(0,GameAction.SkillTraining,Skill:new(SkillAction.Resume)))).Accepted);Assert.False((await connection.SnapshotAsync()).Ships.Single().State.Training!.Paused);Assert.False((await connection.SendAsync(new(0,GameAction.SkillTraining,Skill:new(SkillAction.Add,"unknown")))).Accepted);await connection.LogoutAsync();await host.StopAsync();}
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public void ConfiguredEquipmentRequirementsAreEnforcedBeforeFitting()
    {
        var clock=new Clock();var content=Content;content=content with {Equipment=content.Equipment with {Modules=content.Equipment.Modules.Select(x=>x.Id=="miner-ii"?x with {RequiredSkills=[new("engineering",1)]}:x).ToArray()}};var sim=new Simulation(content,new(),clock);var module=sim.Ship.Hangar.First(x=>x.DefinitionId=="miner-ii");Assert.False(sim.FitModule("high1",module.Id));sim.ChangeTraining(new(SkillAction.Add,"engineering"));clock.Add(300);sim.Tick(0);Assert.True(sim.FitModule("high1",module.Id));
    }
}
