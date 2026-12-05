using Godot;
using FracturedDominion.Core;

// Deliberately basic combat placeholder. No asset-production pipeline is involved.
public partial class PirateVisual : Node3D
{
    private Node3D body=null!;
    private MeshInstance3D beam=null!,flash=null!,shield=null!;
    private long shot,damage;
    private double shotTime,hitTime,deathTime;
    private bool wasAlive=true,initialised;
    private Vector3 endpoint;
    public void Initialise()
    {
        body=new Node3D();AddChild(body);
        var steel=new StandardMaterial3D {AlbedoColor=new Color("454b52"),Metallic=.65f,Roughness=.55f};
        var red=new StandardMaterial3D {AlbedoColor=new Color("713d35"),Metallic=.45f,Roughness=.6f};
        AddMesh(body,new PrismMesh {Size=new Vector3(6,2.4f,12)},Vector3.Zero,steel);
        foreach(var side in new[]{-1,1})
        {
            AddMesh(body,new BoxMesh {Size=new Vector3(2,1.3f,6)},new Vector3(side*3.4f,-.2f,2),red);
            AddMesh(body,new CylinderMesh {TopRadius=.65f,BottomRadius=.8f,Height=3,RadialSegments=10},new Vector3(side*2,0,5),steel).RotationDegrees=new Vector3(90,0,0);
            var glow=new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=new Color("ed8452"),EmissionEnabled=true,Emission=new Color("ed8452"),EmissionEnergyMultiplier=2};
            AddMesh(body,new SphereMesh {Radius=.55f,Height=.7f,RadialSegments=8,Rings=4},new Vector3(side*2,0,6.4f),glow);
        }
        AddMesh(body,new BoxMesh {Size=new Vector3(1.4f,.8f,3)},new Vector3(0,1.3f,-1),red);
        beam=AddMesh(this,new CylinderMesh {TopRadius=.12f,BottomRadius=.12f,Height=1,RadialSegments=6},Vector3.Zero,new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=new Color("ef7850")});beam.Visible=false;
        flash=AddMesh(this,new SphereMesh {Radius=1,Height=2,RadialSegments=12,Rings=6},Vector3.Zero,new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,Transparency=BaseMaterial3D.TransparencyEnum.Alpha,AlbedoColor=new Color(1,.56f,.18f,.8f)});flash.Visible=false;
        shield=AddMesh(this,new SphereMesh {Radius=7,Height=14,RadialSegments=16,Rings=8},Vector3.Zero,new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,Transparency=BaseMaterial3D.TransparencyEnum.Alpha,AlbedoColor=new Color(.35f,.65f,.95f,.14f)});shield.Visible=false;
        Visible=false;
    }
    private static MeshInstance3D AddMesh(Node3D parent,Mesh mesh,Vector3 position,Material material)
    {var node=new MeshInstance3D {Mesh=mesh,Position=position,MaterialOverride=material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};parent.AddChild(node);return node;}
    public void Update(PirateSnapshot? state,double delta,bool localSpace=true,bool hideIncomingBeam=false)
    {
        if(state==null){Visible=false;return;}
        var target=V(state.Position);GlobalPosition=initialised?GlobalPosition.Lerp(target,1-Mathf.Exp(-(float)delta*14)):target;initialised=true;
        if(state.Forward.LengthSquared()>.001f)
        {
            // Orient from the direction itself. At the enlarged station's world
            // coordinates, LookAt compares two large positions approximately
            // and can incorrectly treat a one-unit offset as zero.
            var direction=V(state.Forward).Normalized();
            body.GlobalBasis=Basis.LookingAt(direction,Math.Abs(direction.Dot(Vector3.Up))>.99f?Vector3.Forward:Vector3.Up);
        }
        if(state.WeaponPulse>shot){shotTime=.17;endpoint=V(state.ShotEnd);}shot=state.WeaponPulse;
        if(state.DamagePulse>damage)hitTime=.22;damage=state.DamagePulse;
        if(wasAlive&&!state.Alive)deathTime=.9;wasAlive=state.Alive;
        shotTime=Math.Max(0,shotTime-delta);hitTime=Math.Max(0,hitTime-delta);deathTime=Math.Max(0,deathTime-delta);
        Visible=localSpace&&(state.Alive||deathTime>0);body.Visible=state.Alive;beam.Visible=state.Alive&&shotTime>0&&!hideIncomingBeam;shield.Visible=state.Alive&&hitTime>0;
        if(beam.Visible)
        {
            var from=GlobalPosition;var direction=endpoint-from;beam.GlobalPosition=(from+endpoint)*.5f;
            if(direction.LengthSquared()>.001f){beam.Quaternion=new Quaternion(Vector3.Up,direction.Normalized());beam.Scale=new Vector3(1,direction.Length(),1);}
        }
        flash.Visible=deathTime>0;flash.Scale=Vector3.One*(float)(4+(1-deathTime/.9)*20);
        if(flash.MaterialOverride is StandardMaterial3D glow)glow.AlbedoColor=new Color(1,.56f,.18f,(float)(deathTime/.9)*.8f);
    }
    private static Vector3 V(System.Numerics.Vector3 v)=>new(v.X,v.Y,v.Z);
}
