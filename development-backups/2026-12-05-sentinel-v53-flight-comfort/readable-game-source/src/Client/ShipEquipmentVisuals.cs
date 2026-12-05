using Godot;
using FracturedDominion.Core;

public partial class ShipEquipmentVisuals : Node3D
{
    private Node3D hull = null!, fittings = null!;
    private ShipAssetActor? asset;
    private readonly Dictionary<string, MeshInstance3D> beams = new();
    private MeshInstance3D shield = null!;
    private ShaderMaterial shieldMaterial=null!;
    private long shieldDamagePulse;
    private double shieldImpactRemaining;
    private string signature = "";
    private long lastPulse;
    private long lastEnemyPulse;
    private double enemyShotRemaining;
    private MeshInstance3D enemyBeam = null!;
    public bool EnemyShotVisible => enemyBeam.Visible;
    private double shotRemaining, elapsed;
    public void Initialise(Node3D ship,ShipAssetActor? productionAsset=null)
    {
        asset=productionAsset;
        enemyBeam = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius=.22f, BottomRadius=.22f, Height=1 }, MaterialOverride = new StandardMaterial3D { ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor=new Color("f28062"), EmissionEnabled=true, Emission=new Color("e85c38") }, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off, Visible=false };
        AddChild(enemyBeam);
        hull = ship; fittings = new Node3D(); hull.AddChild(fittings);
        foreach (var slot in new[] { "high1", "high2" })
        {
            var material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("f0c773") };
            var beam = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .1f, BottomRadius = .1f, Height = 1 }, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(beam); beams[slot] = beam;
        }
        shieldMaterial=ShieldImpactMaterial.Create();
        var size=asset!=null?asset.Bounds.Size*asset.Scale:new Vector3(7,4,13);
        var centre=asset!=null?(asset.Bounds.Position+asset.Bounds.Size*.5f)*asset.Scale:Vector3.Zero;
        shield = new MeshInstance3D {Mesh=new SphereMesh {Radius=1,Height=2,RadialSegments=32,Rings=16},Scale=size*.56f+Vector3.One*.25f,Position=centre,MaterialOverride=shieldMaterial,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Visible=false};hull.AddChild(shield);
    }
    private void Part(Mesh mesh, Vector3 position, string color, Vector3? rotation = null)
    {
        var node = new MeshInstance3D { Mesh = mesh, Position = position, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(color), Metallic = .7f, Roughness = .4f } };
        if (rotation != null) node.RotationDegrees = rotation.Value; fittings.AddChild(node);
    }
    private void Rebuild(Simulation simulation)
    {
        foreach (var child in fittings.GetChildren()) { fittings.RemoveChild(child); child.QueueFree(); }
        foreach (var slot in simulation.Equipment.Slots)
        {
            var module = simulation.Installed(slot.Id); if (module == null) continue;
            if(asset!=null)
            {
                if(module.Kind==ModuleKind.Mining)
                {
                    var mount=hull.ToLocal(asset.SocketWorld(slot.Id=="high1"?"HARDPOINT_01":"HARDPOINT_00"));
                    Part(new BoxMesh { Size=new Vector3(1.2f,.7f,1.4f) },mount,"63705d");
                    Part(new CylinderMesh { TopRadius=.23f,BottomRadius=.35f,Height=2 },mount+new Vector3(0,0,-1),"9f8c5a",new Vector3(90,0,0));
                }
                continue;
            }
            var x = slot.Id == "high1" ? -3 : 3;
            if (module.Kind is ModuleKind.Mining or ModuleKind.Weapon)
            {
                Part(new BoxMesh { Size = new Vector3(1.5f, 1, 2) }, new Vector3(x, .8f, -1), "536d83");
                Part(new CylinderMesh { TopRadius = .3f, BottomRadius = .5f, Height = module.Id == "railgun" ? 5 : 3 }, new Vector3(x, 1.2f, -3), module.Kind == ModuleKind.Mining ? "d4b369" : "77c4de", new Vector3(90, 0, 0));
            }
            else if (module.Kind == ModuleKind.Propulsion)
                foreach (var engineX in new[] { -3f, 3f }) Part(new CylinderMesh { TopRadius = .8f, BottomRadius = 1, Height = 4 }, new Vector3(engineX, 0, 3), "5bcadd", new Vector3(90, 0, 0));
            else if (module.Kind == ModuleKind.Armour) Part(new BoxMesh { Size = new Vector3(module.Id == "heavy-armour" ? 6 : 5, .5f, 5) }, new Vector3(0, -.8f, 0), "74828e");
            else if (module.Kind == ModuleKind.Shield) Part(new SphereMesh { Radius = .7f, Height = 1.4f }, new Vector3(0, 1.4f, 1), "62a6d6");
            else Part(new BoxMesh { Size = new Vector3(2, .8f, 2) }, new Vector3(0, -.4f, 3), "c7ae65");
        }
        asset?.SetWeaponHardware(simulation.Equipment.Slots.Any(x=>simulation.Installed(x.Id)?.Kind==ModuleKind.Weapon));
    }
    public void Update(Simulation? simulation, double delta,bool hideIncomingBeam=false)
    {
        elapsed += delta; shotRemaining = Math.Max(0, shotRemaining - delta);
        enemyShotRemaining = Math.Max(0, enemyShotRemaining - delta);
        if (simulation != null && lastEnemyPulse != simulation.TrainingWeaponPulse) { enemyShotRemaining=simulation.TrainingWeaponPulse>lastEnemyPulse?.24:0;lastEnemyPulse=simulation.TrainingWeaponPulse; }
        enemyBeam.Visible = simulation != null && !simulation.State.Docked && !simulation.IsJumping && enemyShotRemaining>0&&!hideIncomingBeam;
        if (enemyBeam.Visible)
        {
            var start=new Vector3(simulation!.TrainingShotStart.X,simulation.TrainingShotStart.Y,simulation.TrainingShotStart.Z);
            var end=new Vector3(simulation.TrainingShotEnd.X,simulation.TrainingShotEnd.Y,simulation.TrainingShotEnd.Z);
            var direction=end-start;
            if(direction.LengthSquared()>.001f)enemyBeam.Transform=new Transform3D(new Basis(new Quaternion(Vector3.Up,direction.Normalized()))*new Basis(Vector3.Right,Vector3.Up*direction.Length(),Vector3.Back),(start+end)/2);
            else enemyBeam.Visible=false;
        }
        if (simulation != null && signature != simulation.FittingSignature) { signature = simulation.FittingSignature; Rebuild(simulation); }
        if (simulation != null && lastPulse != simulation.WeaponPulse) { shotRemaining=simulation.WeaponPulse>lastPulse?.16:0;lastPulse = simulation.WeaponPulse; }
        shieldImpactRemaining=Math.Max(0,shieldImpactRemaining-delta);
        if(simulation!=null&&shieldDamagePulse!=simulation.DamagePulse)
        {
            if(simulation.DamagePulse>shieldDamagePulse&&simulation.LastDamage.Shield>0)
            {
                shieldImpactRemaining=.4;
                if(simulation.LastDamage.Source is {} source)
                {
                    var direction=shield.ToLocal(new Vector3(source.X,source.Y,source.Z));
                    shieldMaterial.SetShaderParameter("impact_direction",direction.LengthSquared()>.001f?direction.Normalized():Vector3.Back);
                }
            }
            shieldDamagePulse=simulation.DamagePulse;
        }
        shield.Visible = simulation != null && !simulation.State.Docked&&!simulation.IsJumping&&simulation.Ship.Hull>0&&(shieldImpactRemaining>0||simulation.IsModuleActive("shield")&&simulation.Ship.Shield>0);
        if (shield.Visible)
        {
            shieldMaterial.SetShaderParameter("impact",(float)(shieldImpactRemaining/.4));
            shieldMaterial.SetShaderParameter("idle",simulation!.IsModuleActive("shield")?.2f:0);
        }
        foreach (var pair in beams)
        {
            var module = simulation?.Installed(pair.Key);
            var mining = module?.Kind == ModuleKind.Mining && simulation!.IsModuleActive(pair.Key);
            var firing = module?.Kind == ModuleKind.Weapon && shotRemaining > 0 && simulation!.LastWeaponSlot == pair.Key;
            var beam = pair.Value; beam.Visible = simulation != null && !simulation.State.Docked && !simulation.IsJumping && (mining || firing);
            if (!beam.Visible) continue;
            var start = asset!=null?asset.SocketWorld(module?.Kind==ModuleKind.Weapon?"MUZZLE_00":"HARDPOINT_01"):hull.GlobalTransform * new Vector3(pair.Key == "high1" ? -3 : 3, 1.2f, -4);
            var position = mining?simulation!.Find(simulation.MiningTargetId).Position:simulation!.LastWeaponImpact; var end = new Vector3(position.X, position.Y, position.Z); var direction = end - start;
            if (direction.LengthSquared() < .01f) { beam.Visible = false; continue; }
            var localLength = new Basis(Vector3.Right, Vector3.Up * direction.Length(), Vector3.Back);
            beam.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, direction.Normalized())) * localLength, (start + end) / 2);
            ((StandardMaterial3D)beam.MaterialOverride).AlbedoColor = new Color(mining ? "edc36b" : "7cdcf4");
        }
    }
}
