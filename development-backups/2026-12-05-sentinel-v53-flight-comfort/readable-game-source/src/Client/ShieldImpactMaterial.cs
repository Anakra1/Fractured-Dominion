using Godot;

// A short, localised impact on the shield surface; never an opaque blue sphere.
public static class ShieldImpactMaterial
{
    public static ShaderMaterial Create()=>new() {Shader=new Shader {Code=@"
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_back, shadows_disabled;
uniform float impact = 0.0;
uniform float idle = 0.0;
uniform vec3 impact_direction = vec3(0.0,0.0,1.0);
varying vec3 surface_direction;
void vertex(){ surface_direction=normalize(VERTEX); }
void fragment(){
 float rim=pow(1.0-clamp(dot(normalize(NORMAL),normalize(VIEW)),0.0,1.0),3.0);
 float patch=pow(max(0.0,dot(normalize(surface_direction),impact_direction)),18.0);
 ALBEDO=vec3(0.18,0.52,0.85);
 ALPHA=clamp(idle*rim*0.12+impact*(patch*0.32+rim*0.14),0.0,0.36);
}"}};
}
