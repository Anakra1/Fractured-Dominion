using Godot;
using FracturedDominion.Core;

public static class FlightCameraChecks
{
    public static void Run(Node parent)
    {
        var camera=new Camera3D();parent.AddChild(camera);
        try
        {
            void Require(bool condition,string message){if(!condition)throw new InvalidOperationException("Camera regression: "+message);}
            var rig=new FlightCamera();
            foreach(var orientation in new[]{Quaternion.Identity,new Quaternion(Vector3.Back,Mathf.Pi/2),new Quaternion(Vector3.Right,Mathf.Pi/2),new Quaternion(Vector3.Right,-Mathf.Pi/2),new Quaternion(Vector3.Back,Mathf.Pi)})
            foreach(var mode in new[]{0,1,2})
            {
                rig.Reset();var ship=new Transform3D(new Basis(orientation),new Vector3(130,350,90));
                rig.Update(camera,ship,mode,27,.6f,.4f,1.0/60);
                Require(camera.Basis.IsFinite()&&camera.Position.IsFinite(),"nonfinite pose at vertical or rolled orientation");
                if(mode==1)Require(Mathf.Abs(camera.Basis.X.Dot(Vector3.Up))<.0001f,"orbit inherited ship roll");
                if(mode==0)
                {
                    var before=camera.Position;ship.Origin+=new Vector3(3,4,5);rig.Update(camera,ship,mode,27,.6f,.4f,1.0/60);
                    Require((camera.Position-before-new Vector3(3,4,5)).Length()<.001f,"camera fell behind translating ship");
                }
                // Test each screen direction independently, including upside-down ships.
                foreach(var axis in new[]{Vector3.Right,Vector3.Left,Vector3.Up,Vector3.Down})
                {
                    var input=new FlightInput(new(axis.X,axis.Y,0),new(axis.X,axis.Y,0));
                    var mapped=FlightCamera.ViewInput(input,camera.Basis,orientation,mode==2);
                    if(mode==2){Require(mapped==input,"mounted controls changed frame");continue;}
                    var worldThrust=ship.Basis*new Vector3(mapped.Thrust.X,mapped.Thrust.Y,mapped.Thrust.Z);
                    var expected=camera.Basis*axis;
                    Require(worldThrust.Dot(expected)>.999f,"screen direction reversed or lost");
                    var worldRotation=ship.Basis*new Vector3(mapped.Rotation.X,mapped.Rotation.Y,mapped.Rotation.Z);
                    Require(worldRotation.Dot(expected)>.999f,"screen steering axis reversed or lost");
                }
                foreach(var direction in new[]{-1f,1f})
                {
                    var input=new FlightInput(new(0,0,direction),new(0,0,direction));
                    Require(FlightCamera.ViewInput(input,camera.Basis,orientation,mode==2)==input,"forward/reverse or explicit roll stopped being ship-relative");
                }
            }
            var rolled=new Transform3D(new Basis(new Quaternion(Vector3.Back,Mathf.Pi/2)),Vector3.Zero);
            rig.Reset();rig.Update(camera,rolled,2,27,.6f,.4f,.016);
            rig.Update(camera,rolled,1,27,.6f,.4f,.016);
            Require(Mathf.Abs(camera.Basis.X.Y)<.0001f,"mounted-to-tactical transition retained bank");
            rig.Reset();rig.Update(camera,rolled,2,27,.6f,.4f,.016);
            rig.Update(camera,rolled,0,27,.6f,.4f,.016,new Vector3(0,100,0));
            Require(Mathf.Abs(camera.Basis.X.Y)<.0001f,"combat inherited rolled mounted up");
            foreach(var target in new[]{new Vector3(200,0,0),new Vector3(0,200,0),new Vector3(0,0,200)})
            {
                rig.Reset();rig.Update(camera,rolled,0,27,.6f,.4f,.016,target);
                var rect=camera.GetViewport().GetVisibleRect();
                foreach(var point in new[]{Vector3.Zero,target})
                    Require(!camera.IsPositionBehind(point)&&rect.Grow(-8).HasPoint(camera.UnprojectPosition(point)),"combat lost a ship outside viewport");
            }
            var size=camera.GetViewport().GetVisibleRect().Size;
            var safe=new Rect2(size.X*.34f,size.Y*.12f,size.X*.4f,size.Y*.5f);
            rig.Reset();rig.Update(camera,rolled,0,27,.6f,.4f,.016,new Vector3(300,120,0),1.5f,safe);
            foreach(var point in new[]{Vector3.Zero,new Vector3(300,120,0)})
                Require(safe.HasPoint(camera.UnprojectPosition(point)),"combat pair obscured by HUD panels");
            foreach(var target in new[]{new Vector3(550,0,0),new Vector3(0,550,0),new Vector3(0,-550,0),new Vector3(0,0,-550)})
            {
                rig.Reset();rig.Update(camera,Transform3D.Identity,0,27,.6f,.4f,.016,target,1,safe,false);
                Require(camera.Basis.IsFinite()&&camera.Position.IsFinite(),"tracking view failed on a vertical bearing");
                Require(camera.Position.Length()<40,"tracking camera shrank the ship to fit a distant enemy");
                Require(!camera.IsPositionBehind(Vector3.Zero)&&safe.HasPoint(camera.UnprojectPosition(Vector3.Zero)),"tracking view hid the player's ship behind HUD");
            }
            rig.Reset();rig.Update(camera,Transform3D.Identity,0,27,.6f,.4f,.016);
            var beforeTransition=camera.Position;rig.Update(camera,Transform3D.Identity,1,100,1.4f,.4f,1.0/60);
            Require(camera.Position.DistanceTo(beforeTransition)>0&&camera.Position.DistanceTo(beforeTransition)<30,"external mode change snapped instead of blending");
            var results=new List<Vector3>();
            foreach(var rate in new[]{30,120})
            {
                rig.Reset();rig.Update(camera,Transform3D.Identity,0,27,.6f,.4f,.016);
                for(var i=0;i<rate;i++)rig.Update(camera,Transform3D.Identity,1,100,1.4f,.4f,1.0/rate);
                results.Add(camera.Position);
            }
            Require(results[0].DistanceTo(results[1])<.002f,"camera damping depends on render rate");
            var reverse=FlightCamera.BlendDirection(Vector3.Forward,Vector3.Back,.1f);
            Require(reverse.IsFinite()&&reverse.Length()>.999f,"opposite target change produced an invalid bearing");
            rig.Reset();var farShip=new Transform3D(Basis.Identity,new Vector3(1400000,450000,-1800000));rig.Update(camera,farShip,0,27,.6f,.4f,.016);
            Require(camera.Basis.IsFinite()&&(-camera.Basis.Z).Dot((farShip.Origin+Vector3.Forward*5-camera.Position).Normalized())>.99f,"large-coordinate camera direction failed");
            GD.Print("CAMERA CHECKS PASS: rolled/vertical poses; six-axis input; level horizon; translation follow; combat framing; blended modes; 30/120 Hz damping; reversed targets; large-coordinate direction");
        }
        finally{parent.RemoveChild(camera);camera.Free();}
    }
}
