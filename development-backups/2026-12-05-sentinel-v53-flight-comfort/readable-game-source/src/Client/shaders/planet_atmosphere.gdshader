shader_type spatial;
render_mode unshaded,blend_add,cull_front,depth_draw_never;
uniform vec3 sun_direction=vec3(-0.6,0.0,-0.8);
varying vec3 world_normal;
void vertex(){world_normal=normalize((MODEL_MATRIX*vec4(NORMAL,0.0)).xyz);}
void fragment(){float rim=pow(1.0-abs(dot(normalize(NORMAL),normalize(VIEW))),3.4);float day=0.12+0.88*smoothstep(-0.35,0.6,dot(normalize(world_normal),sun_direction));ALBEDO=vec3(0.16,0.36,0.65)*rim*day;ALPHA=clamp(rim*day*0.65,0.0,0.7);}
