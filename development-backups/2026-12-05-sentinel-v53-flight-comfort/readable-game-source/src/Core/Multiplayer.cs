using System.Numerics;
using System.Text.Json;

namespace FracturedDominion.Core;

public static class GameWire
{
    public const int Protocol=8;
    public static JsonSerializerOptions Json {get;}=new(JsonSerializerDefaults.Web){IncludeFields=true};
}
public record GameCredentials(string UserName,string Password,int Protocol=GameWire.Protocol);
public record GameSession(string Token,string ActorId,string Name);
public enum GameAction { Flight, Command, Mode, Assist, Recover, TransferItem, SkillTraining }
public record GameRequest(long Sequence,GameAction Action,Command? Command=null,FlightInput? Input=null,FlightControlMode Mode=FlightControlMode.Manual,bool Assist=true,bool Boost=false,string? Recipient=null,Guid? ItemId=null,SkillRequest? Skill=null);
public record GameAck(long Sequence,bool Accepted,string Status);
public record GameSnapshot(long Tick,string SelfId,ShipReplica[] Ships,PirateSnapshot[]? Pirates=null);
public record ShipReplica(string Id,CharacterState State,Vector3 Velocity,Vector3 AngularVelocity,FlightControlMode ControlMode,bool Assist,string Mode,string Status,string? Locked,string? Locking,float LockProgress,Dictionary<string,float> Active,long WeaponPulse,string WeaponSlot,Vector3 Impact,float WeaponDamage,long DamagePulse,DamageFeedback Damage,JumpPhase JumpPhase,StationFlightPhase StationPhase=StationFlightPhase.FreeFlight,float RouteProgress=0,float RouteRemaining=0,string? DockingBay=null,Vector3 StationWaypoint=default);

public sealed partial class Simulation
{
    private Func<string,Location?>? sharedTarget;
    private Func<string,float,Vector3,float>? sharedDamage;
    private bool trainingEnabled=true;
    public void ConfigureSharedCombat(Func<string,Location?> targetLookup,Func<string,float,Vector3,float> damage)
    {sharedTarget=targetLookup;sharedDamage=damage;trainingEnabled=false;localPirate=null;}
    private bool CombatTarget(string? id)=>id!=null&&(id=="drone"?trainingEnabled&&TrainingTargetHealth>0:id==PirateController.Id&&localPirate!=null?localPirate.Alive:sharedDamage!=null&&sharedTarget?.Invoke(id)!=null);
    public ShipReplica CaptureReplica(string id)
    {
        var state=JsonSerializer.Deserialize<CharacterState>(JsonSerializer.Serialize(State,GameWire.Json),GameWire.Json)!;
        return new(id,state,Velocity,AngularVelocity,ControlMode,FlightAssist,Mode,Status,LockedTargetId,LockingTargetId,LockProgress,activeModules.ToDictionary(x=>x,ModuleCycleProgress),WeaponPulse,LastWeaponSlot,LastWeaponImpact,LastWeaponDamage,DamagePulse,LastDamage,DrivePhase,StationPhase,StationRouteProgress,StationRouteRemaining,DockingBayId,Destination);
    }
    // Presentation replica only: the gameplay host never accepts these snapshots from a client.
    public void ApplyReplica(ShipReplica replica)
    {
        skillReplica=true;
        State=replica.State;InitialiseFlight();Velocity=replica.Velocity;AngularVelocity=replica.AngularVelocity;ControlMode=replica.ControlMode;FlightAssist=replica.Assist;Mode=replica.Mode;Status=replica.Status;
        stationPhase=replica.StationPhase;replicaRouteProgress=replica.RouteProgress;replicaRouteRemaining=replica.RouteRemaining;DockingBayId=replica.DockingBay;Destination=replica.StationWaypoint;
        LockedTargetId=replica.Locked;LockingTargetId=replica.Locking;lockElapsed=replica.LockProgress*Content.Targeting.LockSeconds;
        activeModules.Clear();moduleClocks.Clear();foreach(var item in replica.Active){activeModules.Add(item.Key);moduleClocks[item.Key]=item.Value*Installed(item.Key)!.CycleSeconds;}
        WeaponPulse=replica.WeaponPulse;LastWeaponSlot=replica.WeaponSlot;LastWeaponImpact=replica.Impact;LastWeaponDamage=replica.WeaponDamage;DamagePulse=replica.DamagePulse;LastDamage=replica.Damage;DrivePhase=replica.JumpPhase;
    }
}
