using System.Text.Json;

namespace FracturedDominion.Core;

public sealed record SkillRequirement(string SkillId,int Level);
public sealed record SkillModifier(string Stat,double PerLevel,bool Percentage);
public sealed record SkillCategory(string Id,string Name);
public sealed record SkillDefinition(string Id,string Name,string CategoryId,int Rank,int MaxLevel,SkillRequirement[] Prerequisites,string Description,string BonusText,SkillModifier[] Modifiers,bool Available,int Version,string? Faction,string Icon,string[] EquipmentCategories,string[] ShipClasses);
public sealed record SkillCatalog(int Version,SkillCategory[] Categories,SkillDefinition[] Skills)
{
    private static readonly Lazy<SkillCatalog> bundled=new(()=>Load(new StreamReader(typeof(SkillCatalog).Assembly.GetManifestResourceStream("FracturedDominion.Core.Data.skills.json")??throw new InvalidDataException("Missing skills catalogue.")).ReadToEnd()));
    public static SkillCatalog Default=>bundled.Value;
    public SkillDefinition Find(string id)=>Skills.FirstOrDefault(x=>x.Id==id)??throw new ArgumentException("Unknown skill: "+id);
    public static SkillCatalog Load(string json)
    {
        var result=JsonSerializer.Deserialize<SkillCatalog>(json)??throw new InvalidDataException("Missing skills.");result.Validate();return result;
    }
    public void Validate()
    {
        if(Version!=1||Categories.Length==0||Skills.Length==0||Categories.Select(x=>x.Id).Distinct().Count()!=Categories.Length||Skills.Select(x=>x.Id).Distinct().Count()!=Skills.Length)throw new InvalidDataException("Invalid or duplicate skill identifiers.");
        foreach(var skill in Skills)
        {
            if(string.IsNullOrWhiteSpace(skill.Id)||string.IsNullOrWhiteSpace(skill.Name)||!Categories.Any(x=>x.Id==skill.CategoryId)||skill.Rank is <1 or >20||skill.MaxLevel!=5||skill.Version<1||skill.Prerequisites.Any(x=>x.Level is <1 or >5||!Skills.Any(s=>s.Id==x.SkillId))||skill.Modifiers.Any(x=>!double.IsFinite(x.PerLevel)))throw new InvalidDataException("Invalid skill definition: "+skill.Id);
        }
        var visiting=new HashSet<string>();var complete=new HashSet<string>();
        void Visit(string id){if(complete.Contains(id))return;if(!visiting.Add(id))throw new InvalidDataException("Cyclic skill prerequisites: "+id);foreach(var p in Find(id).Prerequisites)Visit(p.SkillId);visiting.Remove(id);complete.Add(id);}
        foreach(var skill in Skills)Visit(skill.Id);
    }
    public static readonly long[] BaseSeconds=[0,300,1800,10800,64800,259200];
    public long DurationTicks(string id,int level){if(level is <1 or >5)throw new ArgumentOutOfRangeException(nameof(level));return checked(BaseSeconds[level]*Find(id).Rank*TimeSpan.TicksPerSecond);}
}
public sealed class SkillProgress {public int Level {get;set;} public long ProgressTicks {get;set;}}
public sealed record TrainingEntry(Guid Id,string SkillId,int Level);
public sealed record SkillCompletion(Guid EntryId,string SkillId,int Level,DateTimeOffset CompletedUtc);
public sealed class SkillBook
{
    public int Version {get;set;}=1;
    public Dictionary<string,SkillProgress> Skills {get;set;}=new();
    public List<TrainingEntry> Queue {get;set;}=new();
    public List<SkillCompletion> History {get;set;}=new();
    public DateTimeOffset? LastProcessedUtc {get;set;}
    public bool Paused {get;set;}
    public string BlockedReason {get;set;}="";
}
public enum SkillAction { Add, Remove, Move, Pause, Resume }
public sealed record SkillRequest(SkillAction Action,string? SkillId=null,int Level=1,bool IncludePrerequisites=false,Guid EntryId=default,int MoveBy=0);

public sealed class SkillTraining(SkillCatalog catalog,SkillBook state)
{
    public SkillCatalog Catalog=>catalog;
    public SkillBook State=>state;
    public int Level(string id)=>state.Skills.GetValueOrDefault(id)?.Level??0;
    public SkillProgress Progress(string id)=>state.Skills.GetValueOrDefault(id)??new();
    public double Bonus(string stat)=>state.Skills.Sum(x=>catalog.Find(x.Key).Modifiers.Where(m=>m.Stat==stat).Sum(m=>m.PerLevel)*x.Value.Level);
    public long Points=>state.Skills.Sum(x=>Enumerable.Range(1,x.Value.Level).Sum(l=>catalog.DurationTicks(x.Key,l))/TimeSpan.TicksPerSecond+x.Value.ProgressTicks/TimeSpan.TicksPerSecond);
    public void Validate()
    {
        if(state.Version!=1||state.Skills==null||state.Queue==null||state.History==null||state.Queue.Count>100||state.Queue.Select(x=>x.Id).Distinct().Count()!=state.Queue.Count)throw new InvalidDataException("Invalid saved skill training.");
        foreach(var item in state.Skills)
        {
            var definition=catalog.Find(item.Key);var progress=item.Value;
            if(progress==null||progress.Level<0||progress.Level>definition.MaxLevel||progress.ProgressTicks<0||progress.Level==5&&progress.ProgressTicks!=0||progress.Level<5&&progress.ProgressTicks>=catalog.DurationTicks(item.Key,progress.Level+1))throw new InvalidDataException("Invalid saved skill progress: "+item.Key);
        }
    }
    public string Eligibility(TrainingEntry entry)
    {
        var skill=catalog.Skills.FirstOrDefault(x=>x.Id==entry.SkillId);
        if(skill==null)return "Unknown queued skill: "+entry.SkillId;
        if(!skill.Available)return skill.Name+" is not currently available.";
        if(entry.Level!=Level(entry.SkillId)+1||entry.Level>5)return skill.Name+": train levels in sequence.";
        var missing=skill.Prerequisites.Where(p=>Level(p.SkillId)<p.Level).Select(p=>$"{catalog.Find(p.SkillId).Name} {Roman(p.Level)}").ToArray();
        return missing.Length==0?"":"Requires "+string.Join(", ",missing)+".";
    }
    public bool Settle(DateTimeOffset now)
    {
        if(state.LastProcessedUtc==null){state.LastProcessedUtc=now;return true;}
        if(now<=state.LastProcessedUtc.Value)return false;
        var from=state.LastProcessedUtc.Value;var remaining=(now-from).Ticks;state.LastProcessedUtc=now;
        if(state.Paused||state.Queue.Count==0){state.BlockedReason=state.Paused?"Training paused.":"";return false;}
        var changed=false;
        while(remaining>0&&state.Queue.Count>0)
        {
            var entry=state.Queue[0];state.BlockedReason=Eligibility(entry);if(state.BlockedReason.Length>0)break;
            if(!state.Skills.TryGetValue(entry.SkillId,out var progress))state.Skills[entry.SkillId]=progress=new();
            var needed=catalog.DurationTicks(entry.SkillId,entry.Level)-progress.ProgressTicks;
            var used=Math.Min(remaining,needed);progress.ProgressTicks+=used;remaining-=used;from=from.AddTicks(used);changed|=used>0;
            if(progress.ProgressTicks<catalog.DurationTicks(entry.SkillId,entry.Level))break;
            progress.Level=entry.Level;progress.ProgressTicks=0;state.Queue.RemoveAt(0);
            state.History.Add(new(entry.Id,entry.SkillId,entry.Level,from));if(state.History.Count>100)state.History.RemoveAt(0);
        }
        if(state.Queue.Count==0)state.BlockedReason="";return changed;
    }
    public bool Execute(SkillRequest request,DateTimeOffset now,out string message)
    {
        Settle(now);message="";
        switch(request.Action)
        {
            case SkillAction.Add:
                if(request.SkillId==null||!catalog.Skills.Any(x=>x.Id==request.SkillId)||request.Level is <1 or >5){message="Choose a listed skill and level I–V.";return false;}
                var original=state.Queue.ToList();var projected=state.Skills.ToDictionary(x=>x.Key,x=>x.Value.Level);
                foreach(var queued in original)projected[queued.SkillId]=Math.Max(projected.GetValueOrDefault(queued.SkillId),queued.Level);
                var additions=new List<TrainingEntry>();var error="";
                void Add(string id,int level)
                {
                    var definition=catalog.Find(id);if(!definition.Available){error=definition.Name+" is unavailable.";return;}
                    if(projected.GetValueOrDefault(id)>=level)return;
                    foreach(var prerequisite in definition.Prerequisites)
                    {
                        if(request.IncludePrerequisites)Add(prerequisite.SkillId,prerequisite.Level);
                        else if(projected.GetValueOrDefault(prerequisite.SkillId)<prerequisite.Level)error=$"Requires {catalog.Find(prerequisite.SkillId).Name} {Roman(prerequisite.Level)}. Use Add prerequisites + train.";
                        if(error.Length>0)return;
                    }
                    for(var next=projected.GetValueOrDefault(id)+1;next<=level;next++){additions.Add(new(Guid.NewGuid(),id,next));projected[id]=next;}
                }
                Add(request.SkillId,request.Level);
                if(error.Length>0||original.Count+additions.Count>100||additions.Count==0){message=error.Length>0?error:additions.Count==0?"That level is already trained or queued.":"Queue limit: 100 skill levels. No entries were added.";return false;}
                state.Queue.AddRange(additions);message=$"Queued {catalog.Find(request.SkillId).Name} {Roman(request.Level)} · {additions.Count} level(s).";break;
            case SkillAction.Remove:
                if(state.Queue.RemoveAll(x=>x.Id==request.EntryId)==0){message="That queue entry has already completed or was removed.";return false;}message="Removed queue entry. Partial training retained.";break;
            case SkillAction.Move:
                var index=state.Queue.FindIndex(x=>x.Id==request.EntryId);var destination=index+request.MoveBy;
                if(index<0||request.MoveBy is not (-1 or 1)||destination<0||destination>=state.Queue.Count){message="Choose an adjacent queue position.";return false;}
                (state.Queue[index],state.Queue[destination])=(state.Queue[destination],state.Queue[index]);message="Training order updated. Partial progress retained.";break;
            case SkillAction.Pause:state.Paused=true;message="Training paused. Partial progress retained.";break;
            case SkillAction.Resume:state.Paused=false;message="Training resumed.";break;
            default:message="Unknown skill action.";return false;
        }
        state.BlockedReason=state.Paused?"Training paused.":state.Queue.Count>0?Eligibility(state.Queue[0]):"";return true;
    }
    public long RemainingTicks(TrainingEntry entry)=>Math.Max(0,catalog.DurationTicks(entry.SkillId,entry.Level)-(entry.Level==Level(entry.SkillId)+1?Progress(entry.SkillId).ProgressTicks:0));
    public static string Roman(int level)=>level switch {0=>"0",1=>"I",2=>"II",3=>"III",4=>"IV",5=>"V",_=>"?"};
}

public sealed partial class Simulation
{
    private TimeProvider skillClock=TimeProvider.System;
    private bool skillReplica;
    private bool MeetsSkillRequirements(SkillRequirement[] requirements,out string reason)
    {
        var missing=requirements.Where(x=>Training.Level(x.SkillId)<x.Level).Select(x=>$"{SkillCatalog.Default.Find(x.SkillId).Name} {SkillTraining.Roman(x.Level)}").ToArray();
        reason=missing.Length>0?"Equipment requires "+string.Join(", ",missing)+".":"";return missing.Length==0;
    }
    public SkillTraining Training=>new(SkillCatalog.Default,State.Training??=new());
    public void SettleSkills(){if(!skillReplica&&Training.Settle(skillClock.GetUtcNow()))State.Revision++;}
    public bool ChangeTraining(SkillRequest request)
    {
        if(skillReplica)return ShipReject("Training changes must be approved by the gameplay host.");
        var accepted=Training.Execute(request,skillClock.GetUtcNow(),out var message);Status=message;if(accepted)State.Revision++;return accepted;
    }
    private float SkillFactor(string stat)=>Math.Max(.05f,1+(float)Training.Bonus(stat));
    public int CargoCapacity=>(int)Math.Floor(Content.CargoCapacity*SkillFactor("applicable_cargo_capacity"));
    private FlightSettings SkilledFlight=>Content.Flight with {Acceleration=Content.Flight.Acceleration*SkillFactor("acceleration"),LateralAcceleration=Content.Flight.LateralAcceleration*SkillFactor("acceleration"),ReverseAcceleration=Content.Flight.ReverseAcceleration*SkillFactor("acceleration"),AngularAcceleration=Content.Flight.AngularAcceleration*SkillFactor("rotational_responsiveness"),AngularSpeed=Content.Flight.AngularSpeed*SkillFactor("rotational_responsiveness")};
    private ModuleDefinition SkilledModule(ModuleDefinition module)=>module with
    {
        CycleSeconds=module.CycleSeconds*(module.Kind==ModuleKind.Weapon?SkillFactor("turret_cycle_time"):module.Kind==ModuleKind.Mining?SkillFactor("extraction_cycle_time"):1),
        EnergyCost=module.EnergyCost*SkillFactor("module_energy_consumption")*(module.Kind==ModuleKind.Weapon?SkillFactor("weapon_energy_consumption"):module.Kind==ModuleKind.Mining?SkillFactor("energy_requirements"):module.Kind==ModuleKind.Shield?SkillFactor("booster_energy_consumption"):1),
        Damage=module.Damage*SkillFactor("turret_damage"),
        Range=module.Range*(module.Kind==ModuleKind.Weapon&&module.Id=="railgun"?SkillFactor("effective_projectile_range"):1),
        ShieldRepair=module.ShieldRepair*SkillFactor("shield_booster_output")
    };
}
