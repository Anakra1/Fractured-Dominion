using System.Numerics;

namespace FracturedDominion.Core;

public sealed record PirateSettings
{
    public bool Enabled {get;init;}
    public float DetectionRange {get;init;}=800;
    public float WeaponRange {get;init;}=650;
    public float Damage {get;init;}=16;
    public float FireSeconds {get;init;}=1.8f;
    public float Speed {get;init;}=30;
    public float BurstSpeed {get;init;}=46;
    public float Acceleration {get;init;}=18;
    public float LeashRange {get;init;}=2200;
    public float Shield {get;init;}=80;
    public float Armour {get;init;}=90;
    public float Hull {get;init;}=150;
    public void Validate()
    {
        if(!new[]{DetectionRange,WeaponRange,Damage,FireSeconds,Speed,BurstSpeed,Acceleration,LeashRange,Shield,Armour,Hull}.All(x=>float.IsFinite(x)&&x>0)||BurstSpeed<Speed||DetectionRange<WeaponRange||LeashRange<DetectionRange)throw new InvalidDataException("Invalid pirate settings.");
    }
}
public sealed record PirateTarget(string Id,Vector3 Position,Vector3 Velocity,float GunRange,bool Operational);
public sealed record PirateSnapshot(string Id,string Name,Vector3 Position,Vector3 Velocity,Vector3 Forward,float Shield,float Armour,float Hull,float MaxShield,float MaxArmour,float MaxHull,float Capacitor,string Behaviour,string? Target,long WeaponPulse,Vector3 ShotEnd,long DamagePulse)
{
    public bool Alive=>Hull>0;
}

// Pure deterministic AI. The offline simulation or one gameplay authority owns it.
public sealed class PirateController
{
    public const string Id="pirate";
    public const string Name="Marauder Pirate";
    private readonly PirateSettings settings;
    private readonly Vector3 home,exclusionCentre;
    private readonly float exclusionRadius;
    private Vector3 position,velocity,forward=Vector3.UnitX,shotEnd;
    private float shield,armour,hull,capacitor=160;
    private double time,fireClock,lastHit=-100,burstUntil,nextBurst;
    private double pendingTime;
    private long steps;
    private long weaponPulse,damagePulse;
    private string? targetId;
    private string behaviour="PATROLLING";
    public bool Alive=>hull>0;
    public Vector3 Position=>position;
    public PirateController(PirateSettings configuration,Vector3 origin,Vector3 stationCentre=default,float stationRadius=0)
    {
        configuration.Validate();settings=configuration;home=position=origin;exclusionCentre=stationCentre;exclusionRadius=stationRadius;
        shield=settings.Shield;armour=settings.Armour;hull=settings.Hull;
    }
    public PirateSnapshot Capture()=>new(Id,Name,position,velocity,forward,shield,armour,hull,settings.Shield,settings.Armour,settings.Hull,capacitor,behaviour,targetId,weaponPulse,shotEnd,damagePulse);
    public Location Location()=>new(Id,Name,"Hostile pirate",position.X,position.Y,position.Z,7);
    public float TakeDamage(float amount,Vector3 attackerPosition,string attacker)
    {
        if(!float.IsFinite(amount)||amount<0)throw new ArgumentOutOfRangeException(nameof(amount));
        if(!Alive||amount==0)return 0;
        var before=shield+armour+hull;var remaining=amount;
        var absorbed=Math.Min(shield,remaining);shield-=absorbed;remaining-=absorbed;absorbed=Math.Min(armour,remaining);armour-=absorbed;remaining-=absorbed;hull=Math.Max(0,hull-remaining);
        lastHit=time;damagePulse++;
        if(Vector3.Distance(attackerPosition,home)<=settings.LeashRange)targetId=attacker;
        if(!Alive){behaviour="DESTROYED";targetId=null;velocity=Vector3.Zero;}
        return before-shield-armour-hull;
    }
    public void Tick(double seconds,IReadOnlyList<PirateTarget> targets,Action<string,float,Vector3> damage)
    {
        if(!double.IsFinite(seconds)||seconds<0||seconds>1)throw new ArgumentOutOfRangeException(nameof(seconds));
        pendingTime+=seconds;
        while(pendingTime+1e-9>=1.0/60)
        {pendingTime=Math.Max(0,pendingTime-1.0/60);Step(1f/60,targets,damage);}
    }
    private void Step(float dt,IReadOnlyList<PirateTarget> targets,Action<string,float,Vector3> damage)
    {
        if(!Alive)return;time=++steps/60.0;capacitor=Math.Min(160,capacitor+7*dt);
        if(time-lastHit>4)shield=Math.Min(settings.Shield,shield+dt);
        bool Eligible(PirateTarget t)=>t.Operational&&Vector3.Distance(t.Position,home)<=settings.LeashRange&&Vector3.Distance(t.Position,position)<=settings.DetectionRange*1.6f;
        var target=targets.FirstOrDefault(x=>x.Id==targetId&&Eligible(x));
        if(target==null)
        {
            target=targets.Where(x=>Eligible(x)&&Vector3.Distance(x.Position,position)<=settings.DetectionRange).OrderBy(x=>Vector3.DistanceSquared(x.Position,position)).FirstOrDefault();
            if(target!=null){targetId=target.Id;fireClock=settings.FireSeconds;}
            else {targetId=null;fireClock=0;}
        }
        Vector3 desired;
        if(target==null)
        {
            behaviour=Vector3.Distance(position,home)>100?"RETURNING TO PATROL":"PATROLLING";
            var patrol=home+new Vector3(MathF.Cos((float)time*.16f)*60,MathF.Sin((float)time*.23f)*22,MathF.Sin((float)time*.16f)*60);
            desired=Limit((patrol-position)*.4f,settings.Speed*.6f);if(desired.LengthSquared()>.01f)forward=TurnTowards(forward,Vector3.Normalize(desired),1.8f*dt);
        }
        else
        {
            var relative=position-target.Position;var distance=relative.Length();var outward=distance>.01f?relative/distance:Vector3.UnitX;
            // Keep the hull's aim continuous and prevent firing backwards while
            // turning. The same deterministic rule runs on the shared authority.
            forward=TurnTowards(forward,-outward,1.8f*dt);
            var canOutrange=target.GunRange>0&&target.GunRange+55<settings.WeaponRange-20;
            var attackRun=time%11<2.4;
            var ideal=attackRun?settings.WeaponRange*.66f:canOutrange?Math.Min(settings.WeaponRange-35,target.GunRange+55):settings.WeaponRange*.79f;
            var threatened=distance<target.GunRange+20||time-lastHit<1.5;
            if(threatened&&time>=nextBurst&&capacitor>=18){burstUntil=time+1.3;nextBurst=time+7;capacitor-=18;}
            var speed=time<burstUntil?settings.BurstSpeed:settings.Speed;
            var lateral=Vector3.Cross(outward,Vector3.UnitY);if(lateral.LengthSquared()<.001f)lateral=Vector3.UnitZ;else lateral=Vector3.Normalize(lateral);
            var weave=(float)Math.Sin(time*.85);
            var error=ideal-distance;
            var radial=Math.Abs(error)<12?0:Math.Clamp(error*.45f,-speed*.8f,speed*.8f);
            desired=outward*radial+lateral*weave*speed*.55f+Vector3.UnitY*(float)Math.Sin(time*1.2)*speed*.23f+target.Velocity*.22f;
            desired=Limit(desired,speed);
            behaviour=distance>settings.WeaponRange?"CLOSING":radial>4?"BREAKING AWAY":attackRun?"ATTACK RUN":canOutrange?"KITING / STRAFING":"EVASIVE WEAVE";
            fireClock=Math.Min(settings.FireSeconds,fireClock+dt);
            if(distance<=settings.WeaponRange&&Vector3.Dot(forward,-outward)>=.42f&&fireClock+1e-6>=settings.FireSeconds&&capacitor>=10)
            {
                fireClock=0;capacitor-=10;shotEnd=target.Position;weaponPulse++;damage(target.Id,settings.Damage,position);
            }
        }
        velocity=MoveTowards(velocity,desired,settings.Acceleration*dt);position+=velocity*dt;
        var stationOffset=position-exclusionCentre;
        if(exclusionRadius>0&&stationOffset.Length()<exclusionRadius)
        {
            var normal=stationOffset.LengthSquared()>.001f?Vector3.Normalize(stationOffset):Vector3.UnitX;
            position=exclusionCentre+normal*exclusionRadius;if(Vector3.Dot(velocity,normal)<0)velocity-=normal*Vector3.Dot(velocity,normal);
        }
    }
    private static Vector3 Limit(Vector3 v,float max)=>v.LengthSquared()>max*max?Vector3.Normalize(v)*max:v;
    private static Vector3 TurnTowards(Vector3 current,Vector3 desired,float radians)
    {
        var angle=MathF.Acos(Math.Clamp(Vector3.Dot(current,desired),-1,1));
        if(angle<=radians)return desired;
        var axis=Vector3.Cross(current,desired);
        if(axis.LengthSquared()<.00001f)axis=Vector3.Cross(current,Math.Abs(current.Y)<.9f?Vector3.UnitY:Vector3.UnitZ);
        return Vector3.Normalize(Vector3.Transform(current,Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis),radians)));
    }
    private static Vector3 MoveTowards(Vector3 current,Vector3 target,float step){var delta=target-current;return delta.LengthSquared()<=step*step?target:current+Vector3.Normalize(delta)*step;}
}

public sealed partial class Simulation
{
    private PirateController? localPirate;
    private PirateSnapshot? pirateReplica;
    public PirateSnapshot? Pirate=>localPirate?.Capture()??pirateReplica;
    private void InitialisePirate()
    {
        if(Content.Pirate.Enabled)localPirate=new(Content.Pirate,Content.Locations.First(x=>x.Id==PirateController.Id).Position,Find("station").Position,Find("station").Radius+35);
    }
    public static float LongestGunRange(Simulation sim)=>sim.Ship.Fitted.Values.OfType<ModuleInstance>().Select(x=>sim.Equipment.Module(x.DefinitionId)).Where(x=>x.Kind==ModuleKind.Weapon).Select(x=>x.Range).DefaultIfEmpty(0).Max();
    private void TickPirate(double seconds)
    {
        localPirate?.Tick(seconds,[new(State.Id.ToString(),State.Position,Velocity,LongestGunRange(this),!State.Docked&&!IsJumping&&Ship.Hull>0)],(_,amount,source)=>ApplyDamage(amount,source:source));
    }
    public void ApplyPirateReplica(PirateSnapshot? replica){localPirate=null;pirateReplica=replica;}
    private bool EmergencyRecovery()
    {
        if(Ship.Hull>0)return ShipReject("Emergency recovery is available only when disabled.");
        ClearTargetLock();StopModules();ResetMotion();CancelStationRoute();State.Docked=true;State.Position=DockedPosition(State.Position);DrivePhase=JumpPhase.Idle;Mode="Stopped";
        Ship.Shield=Stats.MaxShield;Ship.Armour=Stats.MaxArmour;Ship.Hull=Stats.MaxHull;Ship.Capacitor=Stats.MaxCapacitor;State.Revision++;
        Status="Emergency test recovery complete. Ship returned to Aster Anchorage.";return true;
    }
}
