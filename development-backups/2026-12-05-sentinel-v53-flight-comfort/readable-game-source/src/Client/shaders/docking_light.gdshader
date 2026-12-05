shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
// Local stylised light scattering at dusty dock entrances, not fog across space.
void fragment(){
    float end_fade=sin(UV.y*3.14159265);
    float edge=pow(1.0-abs(dot(normalize(NORMAL),normalize(VIEW))),2.0);
    ALBEDO=vec3(0.32,0.54,0.75);
    ALPHA=end_fade*edge*0.035;
}
