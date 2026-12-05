using System.Numerics;

namespace FracturedDominion.Core;

public record OreDefinition(string Id,string Name,int SellPrice,string Colour);
public record AsteroidNode(string Id,string OreId,Vector3 Position,float Radius,int Reserve);
public static class AsteroidField
{
    public static readonly OreDefinition[] Ores=[new("ferrite","Ferros",24,"847b6d"),new("copper","Copper",18,"ac7953"),new("tin","Tin",36,"8faba9")];
    public static IReadOnlyList<AsteroidNode> Create(Content content)
    {
        var centre=content.Locations.First(x=>x.Id=="belt").Position;var nodes=new List<AsteroidNode>();
        var starts=new[]{new Vector3(44,-8,-38),new Vector3(-48,12,-28),new Vector3(0,-12,60)};
        for(var i=0;i<3;i++)nodes.Add(new("rock_"+i.ToString("000"),Ores[i].Id,centre+starts[i],18+i*3,80));
        var random=new Random(812);
        for(var i=3;i<240;i++)
        {
            var angle=random.NextDouble()*Math.Tau;var radius=100+Math.Sqrt(random.NextDouble())*950;
            var pos=new Vector3((float)(Math.Cos(angle)*radius),(float)((random.NextDouble()-.5)*260),(float)(Math.Sin(angle)*radius));
            nodes.Add(new("rock_"+i.ToString("000"),Ores[i%3].Id,centre+pos,(float)(7+random.NextDouble()*25+(i%29==0?32:0)),80+i%5*20));
        }
        return nodes;
    }
}
public sealed partial class Simulation
{
    public IReadOnlyList<AsteroidNode> Asteroids {get;private set;}=[];
    private string miningTarget="rock_000";
    public string MiningTargetId=>miningTarget;
    public int CargoUsed=>State.Ore+State.CargoOres.Values.Sum();
    public string CargoSummary=>string.Join(" · ",AsteroidField.Ores.Where(x=>CargoAmount(x.Id)>0).Select(x=>$"{x.Name} × {CargoAmount(x.Id)}"));
    public int CargoAmount(string id)=>id=="ferrite"?State.Ore:State.CargoOres.GetValueOrDefault(id);
    public static bool IsOre(string id)=>AsteroidField.Ores.Any(x=>x.Id==id);
    private void AddCargo(string id,int amount){if(id=="ferrite")State.Ore+=amount;else State.CargoOres[id]=CargoAmount(id)+amount;}
    public int Remaining(AsteroidNode node)=>Math.Min(State.AsteroidRemaining.GetValueOrDefault(node.Id,node.Reserve),node.OreId=="ferrite"?State.BeltOre:int.MaxValue);
    public bool KnownTarget(string id)=>Content.Locations.Any(x=>x.Id==id)||Asteroids.Any(x=>x.Id==id)||sharedTarget?.Invoke(id)!=null;
    private AsteroidNode? MiningNode(string? id,float range)
    {
        if(id=="belt")return Asteroids.Where(x=>x.OreId=="ferrite"&&Remaining(x)>0&&Vector3.Distance(State.Position,x.Position)-x.Radius<=range).OrderBy(x=>Vector3.DistanceSquared(State.Position,x.Position)).FirstOrDefault();
        return Asteroids.FirstOrDefault(x=>x.Id==id);
    }
    private bool SellCargo()
    {
        if(!State.Docked||CargoUsed==0)return ShipReject("Dock with ore in your hold to sell.");
        var value=AsteroidField.Ores.Sum(x=>checked((long)CargoAmount(x.Id)*(x.Id=="ferrite"?Content.OrePrice:x.SellPrice)));
        State.Credits=checked(State.Credits+value);State.Ore=0;State.CargoOres.Clear();State.Revision++;Status=$"Ore sold for {value:N0} credits.";return true;
    }
}
