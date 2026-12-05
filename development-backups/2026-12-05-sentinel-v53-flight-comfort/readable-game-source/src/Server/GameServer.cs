using FracturedDominion.Core;
using FracturedDominion.Persistence;
using System.Net;
using System.Numerics;
using System.Security.Cryptography;

namespace FracturedDominion.Server;

public static class GameServer
{
    public static WebApplication Build(Content content,string database,int port=5188,string? stopFile=null)
    {
        var builder=WebApplication.CreateSlimBuilder(new WebApplicationOptions {Args=[]});
        builder.Logging.AddFilter("Microsoft.AspNetCore",LogLevel.Warning);
        builder.WebHost.ConfigureKestrel(options=>{options.Listen(IPAddress.Loopback,port);options.Limits.MaxRequestBodySize=4096;});
        builder.Services.ConfigureHttpJsonOptions(options=>options.SerializerOptions.IncludeFields=true);
        builder.Services.AddSingleton(new GameAuthority(content,new GameAccountStore(database)));
        builder.Services.AddSingleton(new GameRunControl(stopFile));
        builder.Services.AddHostedService<GameClock>();var app=builder.Build();
        app.Use(async(context,next)=>
        {
            if(context.Request.Headers.ContainsKey("Origin")){context.Response.StatusCode=403;return;}
            try{await next(context);}
            catch(UnauthorizedAccessException ex){context.Response.StatusCode=401;await context.Response.WriteAsJsonAsync(new {error=ex.Message});}
            catch(ArgumentException ex){context.Response.StatusCode=400;await context.Response.WriteAsJsonAsync(new {error=ex.Message});}
            catch(InvalidOperationException ex){context.Response.StatusCode=409;await context.Response.WriteAsJsonAsync(new {error=ex.Message});}
        });
        static string Token(HttpContext context){var header=context.Request.Headers.Authorization.ToString();if(!header.StartsWith("Bearer ",StringComparison.Ordinal))throw new UnauthorizedAccessException("Log in to the gameplay host.");return header[7..];}
        app.MapGet("/health",()=>new {protocol=GameWire.Protocol,mode="local-gameplay-test",tickRate=30});
        app.MapPost("/game/register",(GameCredentials credentials,GameAuthority world)=>{world.Register(credentials);return Results.Ok(new {registered=true});});
        app.MapPost("/game/login",(GameCredentials credentials,GameAuthority world)=>world.Login(credentials));
        app.MapGet("/game/world",(HttpContext context,GameAuthority world)=>world.Snapshot(Token(context)));
        app.MapPost("/game/input",(GameRequest request,HttpContext context,GameAuthority world)=>world.Submit(Token(context),request));
        app.MapPost("/game/logout",(HttpContext context,GameAuthority world)=>{world.Logout(Token(context));return Results.Ok();});
        return app;
    }
}

public sealed class GameAuthority
{
    private sealed class Player(string id,Simulation simulation)
    {
        public string Id=id;
        public Simulation Sim=simulation;
        public DateTimeOffset Seen,InputAt,RateAt;
        public int Requests;
        public bool BoostOwned;
        public long Sequence;
    }
    private readonly object gate=new();
    private readonly Content content;
    private readonly GameAccountStore store;
    private readonly PirateController? pirate;
    private readonly Dictionary<string,Player> sessions=new();
    private readonly Dictionary<string,Player> players=new();
    private long tick;
    private readonly TimeProvider clock;
    private DateTimeOffset Now=>clock.GetUtcNow();
    private DateTimeOffset loginWindow;
    private int loginAttempts;
    public GameAuthority(Content configuration,GameAccountStore accounts,TimeProvider? time=null)
    {
        content=configuration;store=accounts;clock=time??TimeProvider.System;loginWindow=Now;
        if(content.Pirate.Enabled)
        {
            var station=content.Locations.First(x=>x.Id=="station");
            pirate=new(content.Pirate,content.Locations.First(x=>x.Id==PirateController.Id).Position,station.Position,station.Radius+35);
        }
    }
    private void LoginRate()
    {
        if(Now-loginWindow>TimeSpan.FromMinutes(1)){loginWindow=Now;loginAttempts=0;}
        if(++loginAttempts>30)throw new InvalidOperationException("Too many login attempts. Wait one minute.");
    }
    public void Register(GameCredentials credentials)
    {lock(gate){LoginRate();if(credentials.Protocol!=GameWire.Protocol)throw new ArgumentException("Unsupported gameplay protocol.");store.Register(credentials);}}
    public GameSession Login(GameCredentials credentials)
    {
        lock(gate)
        {
            LoginRate();if(credentials.Protocol!=GameWire.Protocol)throw new ArgumentException("Unsupported gameplay protocol.");
            var account=store.Authenticate(credentials);
            if(players.ContainsKey(account.Actor))throw new InvalidOperationException("That pilot is already logged in. Use a different account in the second window.");
            if(players.Count>=16)throw new InvalidOperationException("Local test host is full.");
            var player=new Player(account.Actor,new Simulation(content,account.State,clock)){Seen=Now,InputAt=Now,RateAt=Now};Configure(player);store.Save(player.Id,player.Sim.State);
            var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));sessions.Add(token,player);players.Add(player.Id,player);
            return new(token,player.Id,player.Sim.State.Name);
        }
    }
    private void Configure(Player player)
    {
        player.Sim.ConfigureSharedCombat(id=>
        {
            if(id==PirateController.Id)return pirate?.Alive==true?pirate.Location():null;
            if(id==player.Id||!players.TryGetValue(id,out var other)||other.Sim.State.Docked||other.Sim.IsJumping||other.Sim.Ship.Hull<=0)return null;
            var pos=other.Sim.State.Position;return new Location(id,other.Sim.State.Name,"Player",pos.X,pos.Y,pos.Z,6);
        },(id,amount,source)=>
        {
            if(id==PirateController.Id)return pirate?.TakeDamage(amount,source,player.Id)??0;
            if(players.TryGetValue(id,out var other)&&other.Id!=player.Id&&!other.Sim.State.Docked&&!other.Sim.IsJumping&&other.Sim.Ship.Hull>0)
            {var before=other.Sim.Ship.Shield+other.Sim.Ship.Armour+other.Sim.Ship.Hull;other.Sim.ApplyDamage(amount,source:source);return before-other.Sim.Ship.Shield-other.Sim.Ship.Armour-other.Sim.Ship.Hull;}
            return 0;
        });
    }
    private Player Identify(string token)
    {if(!sessions.TryGetValue(token,out var player))throw new UnauthorizedAccessException("Gameplay session expired. Log in again.");player.Seen=Now;return player;}
    private static void ReleaseBoost(Player player)
    {if(player.BoostOwned&&player.Sim.IsModuleActive("propulsion"))player.Sim.Execute(new(CommandKind.ToggleModule,"propulsion"));player.BoostOwned=false;}
    public GameSnapshot Snapshot(string token)
    {
        lock(gate)
        {
            var self=Identify(token);var ships=players.Values.Select(x=>x.Sim.CaptureReplica(x.Id)).ToArray();
            foreach(var ship in ships.Where(x=>x.Id!=self.Id)){ship.State.Training=null;ship.State.MiningYieldRemainders.Clear();ship.State.Credits=0;ship.State.Ore=0;ship.State.BeltOre=0;ship.State.CargoOres.Clear();ship.State.AsteroidRemaining.Clear();ship.State.Ship!.Hangar.Clear();}
            return new(tick,self.Id,ships,pirate==null?[]:[pirate.Capture()]);
        }
    }
    public GameAck Submit(string token,GameRequest request)
    {
        lock(gate)
        {
            var player=Identify(token);var sim=player.Sim;
            if(request.Sequence<=player.Sequence)return new(request.Sequence,false,"Stale or repeated input rejected.");
            player.Sequence=request.Sequence;
            if(Now-player.RateAt>TimeSpan.FromSeconds(1)){player.RateAt=Now;player.Requests=0;}
            if(++player.Requests>90)return new(request.Sequence,false,"Input rate exceeded.");
            bool accepted;
            switch(request.Action)
            {
                case GameAction.SkillTraining:
                    if(request.Skill==null)return new(request.Sequence,false,"Missing skill action.");
                    accepted=sim.ChangeTraining(request.Skill);break;
                case GameAction.TransferItem:
                    if(!sim.State.Docked||request.Recipient==null||request.Recipient==player.Id||!players.TryGetValue(request.Recipient,out var recipient)||!recipient.Sim.State.Docked)return new(request.Sequence,false,"Both pilots must be docked at Aster Anchorage to hand over equipment.");
                    var item=sim.Ship.Hangar.FirstOrDefault(x=>x.Id==request.ItemId);
                    if(item==null)return new(request.Sequence,false,"Choose an owned, unequipped station item.");
                    if(recipient.Sim.Ship.Hangar.Concat(recipient.Sim.Ship.Fitted.Values.OfType<ModuleInstance>()).Any(x=>x.Id==item.Id))return new(request.Sequence,false,"Item identity conflict. Transfer refused.");
                    var oldRevision=sim.State.Revision;var recipientRevision=recipient.Sim.State.Revision;
                    sim.Ship.Hangar.Remove(item);recipient.Sim.Ship.Hangar.Add(item);sim.State.Revision++;recipient.Sim.State.Revision++;
                    try{store.SavePair(player.Id,sim.State,recipient.Id,recipient.Sim.State);}
                    catch{recipient.Sim.Ship.Hangar.Remove(item);sim.Ship.Hangar.Add(item);sim.State.Revision=oldRevision;recipient.Sim.State.Revision=recipientRevision;throw;}
                    return new(request.Sequence,true,$"Transferred {sim.Equipment.Module(item.DefinitionId).Name} to {recipient.Sim.State.Name}.");
                case GameAction.Flight:
                    accepted=request.Input.HasValue&&sim.SetManualInput(request.Input.Value);
                    if(accepted)
                    {
                        player.InputAt=Now;
                        if(request.Boost&&!sim.IsModuleActive("propulsion"))player.BoostOwned=sim.Execute(new(CommandKind.ToggleModule,"propulsion"));
                    }
                    if(!accepted||!request.Boost)ReleaseBoost(player);
                    break;
                case GameAction.Mode:accepted=sim.SetControlMode(request.Mode);if(accepted)ReleaseBoost(player);break;
                case GameAction.Assist:sim.SetFlightAssist(request.Assist);accepted=true;break;
                case GameAction.Command:
                    if(request.Command==null||request.Command.Kind is not (CommandKind.Undock or CommandKind.Dock or CommandKind.Move or CommandKind.Approach or CommandKind.Orbit or CommandKind.Stop or CommandKind.Jump or CommandKind.LockTarget or CommandKind.UnlockTarget or CommandKind.ToggleModule))return new(request.Sequence,false,"This online test supports shared flight and combat commands.");
                    if(request.Command.Target=="drone"||request.Command.Kind==CommandKind.ToggleModule&&sim.Installed(request.Command.Target??"")?.Kind==ModuleKind.Mining)return new(request.Sequence,false,"Use another player as the combat target in this test.");
                    if(request.Command.Kind==CommandKind.Jump&&!content.Locations.Any(x=>x.Id==request.Command.Target))return new(request.Sequence,false,"Jump to a system destination, not a moving pilot.");
                    accepted=sim.Execute(request.Command);
                    if(accepted&&request.Command.Kind==CommandKind.Undock){var slot=players.Keys.ToList().IndexOf(player.Id);sim.State.Position+=new Vector3(0,0,slot*35);sim.SetControlMode(FlightControlMode.Manual);}
                    break;
                case GameAction.Recover:
                    if(!sim.State.Docked&&sim.Ship.Hull>0)return new(request.Sequence,false,"Test recovery is available when disabled or docked.");
                    var state=sim.State;state.Docked=true;player.Sim=new Simulation(content,state,clock);Configure(player);sim=player.Sim;
                    sim.Ship.Shield=sim.Stats.MaxShield;sim.Ship.Armour=sim.Stats.MaxArmour;sim.Ship.Hull=sim.Stats.MaxHull;sim.Ship.Capacitor=sim.Stats.MaxCapacitor;state.Revision++;accepted=true;break;
                default:return new(request.Sequence,false,"Unknown input action.");
            }
            if(accepted&&request.Action!=GameAction.Flight)store.Save(player.Id,sim.State);
            return new(request.Sequence,accepted,sim.Status);
        }
    }
    public void Advance()
    {
        lock(gate)
        {
            foreach(var item in sessions.Where(x=>Now-x.Value.Seen>TimeSpan.FromSeconds(20)).Select(x=>x.Key).ToArray())Remove(item);
            foreach(var player in players.Values)
            {
                if(Now-player.InputAt>TimeSpan.FromSeconds(.4)){player.Sim.SetManualInput(default);ReleaseBoost(player);}
                player.Sim.Tick(1.0/30);
            }
            pirate?.Tick(1.0/30,players.Values.Select(x=>new PirateTarget(x.Id,x.Sim.State.Position,x.Sim.Velocity,Simulation.LongestGunRange(x.Sim),!x.Sim.State.Docked&&!x.Sim.IsJumping&&x.Sim.Ship.Hull>0)).ToArray(),(id,damage,source)=>
            {
                if(players.TryGetValue(id,out var victim)&&!victim.Sim.State.Docked&&!victim.Sim.IsJumping&&victim.Sim.Ship.Hull>0)victim.Sim.ApplyDamage(damage,source:source);
            });
            if(++tick%150==0)SaveAll();
        }
    }
    private void Remove(string token)
    {
        var player=sessions[token];player.Sim.Execute(new(CommandKind.Stop));player.Sim.SetManualInput(default);store.Save(player.Id,player.Sim.State);players.Remove(player.Id);sessions.Remove(token);
    }
    public void Logout(string token){lock(gate){Identify(token);Remove(token);}}
    public void SaveAll(){lock(gate){foreach(var player in players.Values)store.Save(player.Id,player.Sim.State);}}
}

public sealed record GameRunControl(string? StopFile);
public sealed class GameClock(GameAuthority world,GameRunControl control,IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var timer=new PeriodicTimer(TimeSpan.FromSeconds(1.0/30));
        try
        {
            var ticks=0;
            while(await timer.WaitForNextTickAsync(token))
            {
                world.Advance();
                if(++ticks%30==0&&control.StopFile!=null&&File.Exists(control.StopFile))
                {File.Delete(control.StopFile);lifetime.StopApplication();break;}
            }
        }
        catch(OperationCanceledException) when(token.IsCancellationRequested){}
        finally{world.SaveAll();}
    }
}
