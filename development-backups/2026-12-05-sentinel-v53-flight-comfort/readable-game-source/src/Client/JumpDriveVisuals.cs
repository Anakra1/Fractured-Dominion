using Godot;
using FracturedDominion.Core;

// Presentation only: the simulation controls all phase transitions and arrival coordinates.
public partial class JumpDriveVisuals : Node3D
{
    private readonly MeshInstance3D[] rings = new MeshInstance3D[12];
    private readonly Vector3[] streakSeeds = new Vector3[180];
    private MultiMesh streaks = null!;
    private MultiMeshInstance3D streakNode = null!;
    private ColorRect tint = null!;
    private double elapsed;
    public void Initialise(CanvasLayer canvas)
    {
        for (int i = 0; i < rings.Length; i++)
        {
            var material = new StandardMaterial3D {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(i % 3 == 0 ? "7772ed" : "38b7cd"),
                EmissionEnabled = true, Emission = new Color("2686b5"), EmissionEnergyMultiplier = 1.3f,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled
            };
            rings[i] = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 19.6f, OuterRadius = 20, Rings = 72, RingSegments = 8 }, MaterialOverride = material, RotationDegrees = new Vector3(90, 0, 0) };
            AddChild(rings[i]);
        }
        streaks = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new Vector3(.18f, .18f, 10) }, InstanceCount = streakSeeds.Length };
        streakNode = new MultiMeshInstance3D { Multimesh = streaks, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("a8edff"), EmissionEnabled = true, Emission = new Color("63c5fb"), EmissionEnergyMultiplier = 1.8f } }; AddChild(streakNode);
        var random = new RandomNumberGenerator { Seed = 7536 };
        for (int i = 0; i < streakSeeds.Length; i++) streakSeeds[i] = new Vector3(random.RandfRange(0, Mathf.Tau), random.RandfRange(27, 135), random.RandfRange(0, 800));
        tint = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore, Color = new Color(.08f, .42f, .8f, 0) };
        canvas.AddChild(tint); tint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Visible = false;
    }
    public void Update(Simulation? simulation, Vector3 shipPosition, double delta)
    {
        elapsed += delta;
        if (simulation == null || !simulation.IsJumping)
        { Visible = false; tint.Color = new Color(.08f, .42f, .8f, 0); return; }
        Visible = true; GlobalPosition = shipPosition;
        var deltaPosition = new Vector3(simulation.Destination.X, simulation.Destination.Y, simulation.Destination.Z) - shipPosition;
        // Retain the departure direction after the simulation commits the arrival position.
        if (deltaPosition.LengthSquared() > 1) LookAt(shipPosition + deltaPosition.Normalized(), Vector3.Up);
        var progress = simulation.JumpProgress;
        var transit = simulation.DrivePhase == JumpPhase.Transit;
        var arrival = simulation.DrivePhase == JumpPhase.Arrival;
        streakNode.Visible = transit;
        for (int i = 0; i < rings.Length; i++)
        {
            var ring = rings[i]; ring.Visible = transit || i < (arrival ? 3 : 4);
            var scale = transit ? 2.8f + i * .3f : arrival ? 1 + progress * (5 + i * 2) : 1.8f - progress * .9f + i * .22f;
            ring.Scale = new Vector3(scale, scale, scale);
            ring.Position = new Vector3(0, 0, transit ? 110 - Mathf.PosMod(i * 58 - (float)elapsed * 240, 696) : arrival ? -8 - i * 12 : -12 - i * 13);
            ring.Rotation = new Vector3(Mathf.Pi / 2 + .04f * Mathf.Sin((float)elapsed + i), 0, 0);
            var material = (StandardMaterial3D)ring.MaterialOverride;
            var color = material.AlbedoColor; color.A = arrival ? .65f * (1 - progress) : transit ? .28f : .22f + progress * .5f; material.AlbedoColor = color;
        }
        if (transit)
        {
            for (int i = 0; i < streakSeeds.Length; i++)
            {
                var seed = streakSeeds[i]; var z = 110 - Mathf.PosMod(seed.Z - (float)elapsed * 480, 900);
                var transform = new Transform3D(Basis.Identity.Scaled(new Vector3(1, 1, 1.2f + seed.Y / 35)), new Vector3(Mathf.Cos(seed.X) * seed.Y, Mathf.Sin(seed.X) * seed.Y, z));
                streaks.SetInstanceTransform(i, transform);
            }
        }
        tint.Color = new Color(.08f, .42f, .8f, arrival ? .12f * (1 - progress) : transit ? .055f : .025f * progress);
    }
}
