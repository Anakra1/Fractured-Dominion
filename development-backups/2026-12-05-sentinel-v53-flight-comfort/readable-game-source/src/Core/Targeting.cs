using System.Numerics;

namespace FracturedDominion.Core;

public sealed record TargetingSettings
{
    public float Range {get;init;}=750;
    public float LockSeconds {get;init;}=1.2f;
    public void Validate(){if(!float.IsFinite(Range)||Range<=0||!float.IsFinite(LockSeconds)||LockSeconds<=0)throw new InvalidDataException("Invalid targeting settings.");}
}

public sealed partial class Simulation
{
    public string? LockedTargetId {get;private set;}
    public string? LockingTargetId {get;private set;}
    public float LockProgress => LockingTargetId==null?LockedTargetId!=null?1:0:Math.Clamp((float)(lockElapsed/Content.Targeting.LockSeconds),0,1);
    public float LockSecondsRemaining=>LockingTargetId==null?0:Math.Max(0,Content.Targeting.LockSeconds-(float)lockElapsed);
    private double lockElapsed;
    private bool TargetAvailable(string id)=>id=="drone"?trainingEnabled&&TrainingTargetHealth>0:id==PirateController.Id?Pirate?.Alive==true||sharedTarget?.Invoke(id)!=null:KnownTarget(id);
    private bool InSensorRange(string id)
    {
        var body=Find(id);var surface=id=="station"||id=="planet"||id=="star";
        return Math.Max(0,Vector3.Distance(State.Position,body.Position)-(surface?body.Radius:0))<=Content.Targeting.Range*SkillFactor("targeting_range");
    }
    private bool BeginTargetLock(string? id)
    {
        if(State.Docked||IsJumping||Ship.Hull<=0)return ShipReject("Target locking requires an operational ship in local space.");
        if(id==null||!KnownTarget(id))return ShipReject("Select an available object to lock.");
        if(!TargetAvailable(id))return ShipReject("Target is disabled. Reset the practice target before locking again.");
        if(!InSensorRange(id))return ShipReject($"Target outside sensor range ({Content.Targeting.Range:0} km). Approach or jump closer.");
        if(LockedTargetId==id||LockingTargetId==id)return true;
        ClearTargetLock();LockingTargetId=id;lockElapsed=0;Status="Acquiring target: "+Find(id).Name;return true;
    }
    private void ClearTargetLock(string? message=null)
    {
        var hadTarget=LockedTargetId!=null||LockingTargetId!=null;
        LockedTargetId=null;LockingTargetId=null;lockElapsed=0;
        foreach(var slot in activeModules.Where(x=>Installed(x)?.Kind==ModuleKind.Weapon).ToArray())Deactivate(slot);
        if(hadTarget&&message!=null)Status=message;
    }
    private void TickTargeting(double seconds)
    {
        var id=LockingTargetId??LockedTargetId;if(id==null)return;
        if(State.Docked||IsJumping||Ship.Hull<=0){ClearTargetLock("Target lock cleared.");return;}
        if(!TargetAvailable(id)){ClearTargetLock("Target disabled. Lock released.");return;}
        if(!InSensorRange(id)){ClearTargetLock("Target lock lost: outside sensor range. Weapons stopped.");return;}
        if(LockingTargetId==null)return;
        lockElapsed+=seconds;
        if(lockElapsed+1e-7>=Content.Targeting.LockSeconds){LockedTargetId=LockingTargetId;LockingTargetId=null;lockElapsed=0;Status="Target locked: "+Find(LockedTargetId).Name;}
    }
}
