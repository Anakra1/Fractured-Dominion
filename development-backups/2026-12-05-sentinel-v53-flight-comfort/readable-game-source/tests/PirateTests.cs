using System.Numerics;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using FracturedDominion.Server;
using Xunit;

public class PirateTests
{
    [Fact] public void PirateTurnsBeforeFiringAtAContactBehindIt()
    {
        var pirate=new PirateController(new(),Vector3.Zero);var target=Target(new(-400,0,0));var hits=0;
        pirate.Tick(.1,[target],(_,_,_)=>hits++);Assert.Equal(0,hits);
        var before=pirate.Capture().Forward;
        pirate.Tick(1.0/60,[target],(_,_,_)=>hits++);
        Assert.True(Vector3.Dot(before,pirate.Capture().Forward)>=MathF.Cos(1.8f/60+.001f));
        for(int i=0;i<120;i++)pirate.Tick(1.0/60,[target],(_,_,_)=>hits++);
        Assert.True(hits>0);
    }
    [Fact] public void PirateEvasionRespectsAccelerationAndStepPartitioning()
    {
        var a=new PirateController(new(),Vector3.Zero);var b=new PirateController(new(),Vector3.Zero);
        var target=Target(new(-400,0,0));var previous=Vector3.Zero;
        for(int i=0;i<600;i++)
        {
            a.Tick(1.0/60,[target],(_,_,_)=>{});var velocity=a.Capture().Velocity;
            Assert.True((velocity-previous).Length()<=18f/60+.002f);previous=velocity;
        }
        for(int i=0;i<100;i++)b.Tick(.1,[target],(_,_,_)=>{});
        Assert.InRange(Vector3.Distance(a.Position,b.Position),0,.03f);
        Assert.Equal(a.Capture().WeaponPulse,b.Capture().WeaponPulse);
    }
    [Fact] public void TacticalPursuitKeepsAUsefulGunDistanceInsteadOfRamming()
    {
        var c=Content with {Pirate=Content.Pirate with {Speed=1,BurstSpeed=1}};
        var sim=new Simulation(c,new CharacterState());TestFlight.Undock(sim);sim.State.Position=sim.Pirate!.Position-new Vector3(500,0,0);
        Assert.True(sim.Execute(new(CommandKind.Approach,"pirate")));
        for(int i=0;i<600;i++)sim.Tick(.1);
        Assert.Equal("Approach",sim.Mode);
        Assert.InRange(Vector3.Distance(sim.State.Position,sim.Pirate!.Position),sim.PreferredCombatRange-25,sim.PreferredCombatRange+25);
        Assert.True(Vector3.Distance(sim.State.Position,sim.Pirate.Position)>100);
    }
    private static Content Content=>Content.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"system.json")));
    private static PirateTarget Target(Vector3 position,float gun=550,bool operational=true)=>new("pilot",position,Vector3.Zero,gun,operational);
    [Fact] public void PirateFiresWithoutProvocationAsSoonAsAValidShipEntersRange()
    {
        var pirate=new PirateController(new(),Vector3.Zero);var hits=0;
        pirate.Tick(.1,[Target(new(1000,0,0))],(_,_,_)=>hits++);Assert.Equal(0,hits);
        pirate.Tick(.1,[Target(new(400,0,0),operational:false)],(_,_,_)=>hits++);Assert.Equal(0,hits);
        pirate.Tick(.1,[Target(new(400,0,0))],(_,damage,source)=>{Assert.Equal(16,damage);Assert.True(Vector3.Distance(source,new(400,0,0))<=650);hits++;});
        Assert.Equal(1,hits);Assert.Equal("pilot",pirate.Capture().Target);Assert.True(pirate.Capture().Capacitor<160);
    }
    [Fact] public void PirateRetreatsAndChangesStrafeAndVerticalPatternWithoutFiringPastRange()
    {
        var pirate=new PirateController(new(),Vector3.Zero);var target=Target(new(-220,0,0));var modes=new HashSet<string>();var heights=new List<float>();var hits=0;
        for(var i=0;i<720;i++)
        {
            pirate.Tick(1.0/60,[target],(_,_,source)=>{Assert.InRange(Vector3.Distance(source,target.Position),0,650.001);hits++;});var state=pirate.Capture();modes.Add(state.Behaviour);heights.Add(state.Position.Y);
            Assert.True(float.IsFinite(state.Position.X));Assert.True(state.Velocity.Length()<=46.01f);
        }
        Assert.True(Vector3.Distance(pirate.Position,target.Position)>300);Assert.Contains("BREAKING AWAY",modes);Assert.True(modes.Count>=2);Assert.True(heights.Max()-heights.Min()>2);Assert.True(hits>=4);
    }
    [Fact] public void LongerRangedPlayerGunsCauseEvasiveWeavingRatherThanImpossibleOutranging()
    {
        var pirate=new PirateController(new(),Vector3.Zero);var modes=new HashSet<string>();
        for(var i=0;i<600;i++){pirate.Tick(1.0/60,[Target(new(-500,0,0),700)],(_,_,_)=>{});modes.Add(pirate.Capture().Behaviour);}
        Assert.Contains("EVASIVE WEAVE",modes);Assert.DoesNotContain("KITING / STRAFING",modes);Assert.True(pirate.Capture().WeaponPulse>0);
    }
    [Fact] public void PirateDamageTraversesLayersAndDestroyedPiratesCannotShootOrTakeDamageAgain()
    {
        var pirate=new PirateController(new(),Vector3.Zero);Assert.Equal(100,pirate.TakeDamage(100,new(200,0,0),"pilot"));var state=pirate.Capture();Assert.Equal(0,state.Shield);Assert.Equal(70,state.Armour);Assert.Equal(150,state.Hull);
        Assert.Equal(220,pirate.TakeDamage(1000,new(200,0,0),"pilot"));Assert.False(pirate.Alive);var position=pirate.Position;
        pirate.Tick(1,[Target(new(100,0,0))],(_,_,_)=>throw new Exception("Dead pirate fired"));Assert.Equal(position,pirate.Position);Assert.Equal("DESTROYED",pirate.Capture().Behaviour);Assert.Equal(0,pirate.TakeDamage(100,new(100,0,0),"pilot"));
    }
    [Fact] public void PirateDisengagesFromUnavailableTargetsAndDoesNotEnterStationGeometry()
    {
        var pirate=new PirateController(new(),new(200,0,0),Vector3.Zero,180);var player=Target(new(100,0,0));
        for(var i=0;i<600;i++){pirate.Tick(1.0/60,[player],(_,_,_)=>{});Assert.True(pirate.Position.Length()>=179.999);}
        var shots=pirate.Capture().WeaponPulse;pirate.Tick(1,[player with {Operational=false}],(_,_,_)=>throw new Exception("Unavailable target attacked"));Assert.Null(pirate.Capture().Target);Assert.Equal(shots,pirate.Capture().WeaponPulse);
    }
    [Fact] public void OfflinePilotCanChaseDefeatPirateAndRecoverWhenDisabled()
    {
        var sim=new Simulation(Content,new CharacterState());TestFlight.Undock(sim);sim.State.Position=sim.Pirate!.Position-new Vector3(300,0,0);
        Assert.True(sim.Execute(new(CommandKind.LockTarget,"pirate")));for(var i=0;i<14;i++)sim.Tick(.1);
        Assert.True(sim.Execute(new(CommandKind.Approach,"pirate")));Assert.True(sim.Execute(new(CommandKind.ToggleModule,"propulsion")));Assert.True(sim.Execute(new(CommandKind.ToggleModule,"high2",ActionTarget:"pirate")));
        for(var i=0;i<600&&sim.Pirate!.Alive&&sim.Ship.Hull>0;i++)sim.Tick(.1);
        Assert.False(sim.Pirate!.Alive);Assert.True(sim.Ship.Hull>0);Assert.Null(sim.LockedTargetId);Assert.Equal(1000,sim.State.Credits);
        Assert.False(sim.Execute(new(CommandKind.RecoverShip)));sim.ApplyDamage(10000);Assert.True(sim.Execute(new(CommandKind.RecoverShip)));Assert.True(sim.State.Docked);Assert.Equal(sim.Stats.MaxHull,sim.Ship.Hull);
    }
    [Fact] public void InvalidPirateConfigurationAndClockCannotCorruptSimulation()
    {
        Assert.Throws<InvalidDataException>(()=>new PirateController(new(){WeaponRange=float.NaN},Vector3.Zero));
        var pirate=new PirateController(new(),Vector3.Zero);Assert.Throws<ArgumentOutOfRangeException>(()=>pirate.Tick(-1,[],(_,_,_)=>{}));Assert.Throws<ArgumentOutOfRangeException>(()=>pirate.TakeDamage(float.NaN,Vector3.Zero,"pilot"));
    }
    [Fact] public void TwoAuthenticatedPilotsShareOneAuthoritativePirateAndItsDestruction()
    {
        // Keep this combat-authority arena compact, independently of station art expansion.
        var content=Content with {StationDocking=null,Pirate=Content.Pirate with {Speed=3,BurstSpeed=5},Locations=Content.Locations.Select(x=>x.Id=="pirate"?x with {X=2500,Y=0,Z=100}:x.Id=="station"?x with {Radius=2200}:x).ToArray()};
        var path=Path.Combine(AppContext.BaseDirectory,"test-work",Guid.NewGuid()+".db");
        try
        {
            var world=new GameAuthority(content,new GameAccountStore(path));var aCredentials=new GameCredentials("pirate_a","local-test-password");var bCredentials=new GameCredentials("pirate_b","local-test-password");world.Register(aCredentials);world.Register(bCredentials);var a=world.Login(aCredentials);var b=world.Login(bCredentials);
            Assert.True(world.Submit(a.Token,new(1,GameAction.Command,new(CommandKind.Undock))).Accepted);Assert.True(world.Submit(b.Token,new(1,GameAction.Command,new(CommandKind.Undock))).Accepted);
            Assert.False(world.Submit(a.Token,new(2,GameAction.Command,new(CommandKind.ToggleModule,"high2",ActionTarget:"pirate"))).Accepted);
            Assert.True(world.Submit(a.Token,new(3,GameAction.Command,new(CommandKind.LockTarget,"pirate"))).Accepted);
            for(var i=0;i<40;i++)world.Advance();var first=world.Snapshot(a.Token);Assert.Contains(first.Ships,x=>x.State.Ship!.Shield<200);Assert.Equal(first.Pirates!.Single(),world.Snapshot(b.Token).Pirates!.Single());
            var frozen=first.Pirates!.Single();for(var i=0;i<10;i++)Assert.Equal(frozen,world.Snapshot(b.Token).Pirates!.Single());
            Assert.True(world.Submit(a.Token,new(4,GameAction.Command,new(CommandKind.ToggleModule,"high2",ActionTarget:"pirate"))).Accepted);
            for(var i=0;i<500&&world.Snapshot(a.Token).Pirates!.Single().Alive;i++)world.Advance();
            Assert.False(world.Snapshot(a.Token).Pirates!.Single().Alive);Assert.Equal(world.Snapshot(a.Token).Pirates!.Single(),world.Snapshot(b.Token).Pirates!.Single());
            Assert.False(world.Submit(b.Token,new(2,GameAction.Command,new(CommandKind.LockTarget,"pirate"))).Accepted);world.Logout(a.Token);world.Logout(b.Token);
        }
        finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(File.Exists(path))File.Delete(path);}
    }
    [Fact] public void SharedCombatNavigationAndGunRangeUseMovingPirateRatherThanItsSpawn()
    {
        var sim=new Simulation(Content,new CharacterState());
        var live=new Location("pirate","Marauder Pirate","Hostile pirate",4700,90,800,7);
        sim.ConfigureSharedCombat(id=>id=="pirate"?live:null,(_,_,_)=>0);
        Assert.Equal(live.Position,sim.Find("pirate").Position);
        live=live with {X=4900,Y=110};
        Assert.Equal(live.Position,sim.Find("pirate").Position);
        Assert.NotEqual(Content.Locations.Single(x=>x.Id=="pirate").Position,sim.Find("pirate").Position);
    }
}
