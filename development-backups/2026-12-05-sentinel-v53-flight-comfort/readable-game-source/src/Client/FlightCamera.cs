using Godot;
using FracturedDominion.Core;

// Shared offline/online presentation. Camera transforms never alter authoritative ship motion.
public sealed class FlightCamera
{
    private Vector3 previousFocus;
    private Vector3 chaseUp=Vector3.Up;
    private Vector3 combatBearing=Vector3.Forward;
    private bool ready;
    private int previousMode=-1;
    private Vector3 sightDirection=Vector3.Forward;
    public void Reset(){ready=false;chaseUp=Vector3.Up;}
    public static Vector3 OrbitOffset(float yaw,float pitch)=>new(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch));
    public static Vector3 StableUp(Vector3 forward,Vector3 preferred,Vector3 fallback)
    {
        forward=forward.Normalized();
        var up=preferred-forward*preferred.Dot(forward);
        if(up.LengthSquared()<.0025f)up=fallback-forward*fallback.Dot(forward);
        if(up.LengthSquared()<.0001f){var axis=Mathf.Abs(forward.Dot(Vector3.Back))<.9f?Vector3.Back:Vector3.Right;up=axis-forward*axis.Dot(forward);}
        return up.Normalized();
    }
    public static Vector3 BlendDirection(Vector3 from,Vector3 to,float weight)
    {
        if(from.LengthSquared()<.00001f)return to.Normalized();
        from=from.Normalized();to=to.Normalized();
        return from.Dot(to)<-.999f?from.Rotated(StableUp(from,Vector3.Up,Vector3.Right),Mathf.Pi*weight).Normalized():from.Slerp(to,weight).Normalized();
    }
    public void Update(Camera3D camera,Transform3D ship,int mode,float zoom,float yaw,float pitch,double delta,Vector3? enemy=null,float combatZoom=1.5f,Rect2? usable=null,bool wideCombat=true,FlightComfortOptions? options=null,Vector3 acceleration=default)
    {
        options??=new();
        var focus=ship.Origin;var forward=-ship.Basis.Z.Normalized();
        var up=StableUp(forward,Vector3.Up,chaseUp);chaseUp=up;
        Vector3 desired,target;
        if(enemy is {} tracked && !wideCombat)
        {
            var direction=tracked-focus;
            if(direction.LengthSquared()<.001f)direction=forward;
            direction=direction.Normalized();
            combatBearing=ready?BlendDirection(combatBearing,direction,1-Mathf.Exp(-(float)delta*6)):direction;
            var trackUp=StableUp(combatBearing,Vector3.Up,chaseUp);
            var right=combatBearing.Cross(trackUp).Normalized();
            // Preserve a readable ship size. Distant contacts use the target bracket,
            // rather than forcing the camera kilometres away to fit both hulls.
            var distance=Mathf.Clamp(zoom*combatZoom,18,100);
            desired=focus-combatBearing*distance+trackUp*distance*.32f+right*distance*.3f;
            target=focus+combatBearing*distance*.9f+trackUp*distance*.12f;
            // Shift the sightline into the unobscured centre of the playing area.
            if(usable is {} safe)
            {
                var size=camera.GetViewport().GetVisibleRect().Size;
                var centre=safe.GetCenter()/size*2-Vector2.One;
                var tangent=Mathf.Tan(Mathf.DegToRad(camera.Fov)*.5f);
                var sightDistance=(target-desired).Length();
                var shift=-right*centre.X*tangent*size.X/Mathf.Max(1,size.Y)*sightDistance+trackUp*centre.Y*tangent*sightDistance;
                target+=shift;
            }
            up=trackUp;
        }
        else if(enemy is {} enemyPosition)
        {
            target=(focus+enemyPosition)*.5f;
            // Fit the pair inside the narrower viewport dimension, including wide windows.
            var viewport=camera.GetViewport().GetVisibleRect().Size;
            var halfFov=Mathf.DegToRad(camera.Fov)*.5f;
            var area=usable??new Rect2(Vector2.Zero,viewport);
            var vertical=Mathf.Tan(halfFov);
            var horizontal=vertical*viewport.X/Mathf.Max(1,viewport.Y);
            var tangent=Mathf.Min(horizontal*area.Size.X/viewport.X,vertical*area.Size.Y/viewport.Y);
            var framing=Mathf.Max(zoom,((enemyPosition-focus).Length()*.5f+8)/Mathf.Max(.1f,tangent)*Mathf.Max(1,combatZoom));
            var offset=OrbitOffset(yaw,pitch)*framing;
            var look=Basis.LookingAt(-offset,Vector3.Up);
            var centre=area.GetCenter()/viewport*2-Vector2.One;
            // Frame inside the unobscured play area, above instruments and between panels.
            target-=look.X*(centre.X*horizontal*framing)-look.Y*(centre.Y*vertical*framing);
            desired=target+offset;up=Vector3.Up;
        }
        else if(mode==2)
        {
            up=ship.Basis.Y.Normalized();desired=focus+up*1.7f+forward*4;target=desired+forward*20;
        }
        else if(mode==0)
        {
            // Centred chase: rolling the hull does not swing the camera sideways.
            desired=focus-forward*zoom+up*zoom*options.ChaseHeight;target=focus+forward*5;
        }
        else {desired=focus+OrbitOffset(yaw,pitch)*zoom;target=focus;up=Vector3.Up;}
        if(mode!=2&&options.AccelerationMotion>0)
        {var motion=acceleration.Length()>30?acceleration.Normalized()*30:acceleration;desired-=motion*.015f*options.AccelerationMotion;target-=motion*.0075f*options.AccelerationMotion;}
        var alpha=1-Mathf.Exp(-(float)delta*options.CameraResponse);
        // Follow translation immediately; damp only the offset. No high-speed chase lag.
        var snap=!ready||mode==2||previousMode==2||(focus-previousFocus).Length()>500;
        if(snap)camera.Position=desired;
        else camera.Position=(camera.Position+focus-previousFocus).Lerp(desired,alpha);
        previousFocus=focus;ready=true;previousMode=mode;
        var sight=target-camera.Position;
        if(sight.LengthSquared()>.0001f)
        {
            sightDirection=snap?sight.Normalized():BlendDirection(sightDirection,sight,1-Mathf.Exp(-(float)delta*options.CameraResponse*2));
            // Build from direction, avoiding large-world approximate-position
            // comparisons in LookAt(camera.Position + a short unit vector).
            camera.Basis=Basis.LookingAt(sightDirection,StableUp(sightDirection,mode==2&&enemy==null?up:Vector3.Up,camera.Basis.Y));
        }
    }
    public static FlightInput ViewInput(FlightInput input,Basis camera,Quaternion ship,bool mounted)
    {
        if(mounted)return input;
        var inverse=new Basis(ship).Inverse();
        var rotation=input.Rotation;
        // Pitch/yaw follow the visible screen axes; roll remains around the ship's nose.
        var local=inverse*(camera.X*rotation.X+camera.Y*rotation.Y);
        local.Z+=rotation.Z;
        var thrust=inverse*(camera.X*input.Thrust.X+camera.Y*input.Thrust.Y);
        thrust.Z+=input.Thrust.Z;
        return input with {Thrust=new(thrust.X,thrust.Y,thrust.Z),Rotation=new(local.X,local.Y,local.Z)};
    }
}
