shader_type spatial;
uniform vec4 ore_colour : source_color=vec4(0.4,0.36,0.3,1.0);
varying vec3 p;
float h(vec3 v){return fract(sin(dot(v,vec3(127.1,311.7,74.7)))*43758.5453);}
float n(vec3 v){vec3 i=floor(v);vec3 f=fract(v);f=f*f*(3.0-2.0*f);return mix(mix(mix(h(i),h(i+vec3(1,0,0)),f.x),mix(h(i+vec3(0,1,0)),h(i+vec3(1,1,0)),f.x),f.y),mix(mix(h(i+vec3(0,0,1)),h(i+vec3(1,0,1)),f.x),mix(h(i+vec3(0,1,1)),h(i+vec3(1,1,1)),f.x),f.y),f.z);}
void vertex(){p=VERTEX;}
void fragment(){float grain=n(p*55.0);float strata=n(p*4.0+vec3(n(p*13.0)*0.7));float vein=smoothstep(0.56,0.73,strata);ALBEDO=mix(vec3(0.13,0.14,0.15)*(0.7+grain*0.6),ore_colour.rgb*(0.55+grain*0.6),vein*0.8);ROUGHNESS=0.94-vein*0.3;METALLIC=0.05+vein*0.35;SPECULAR=0.35;}
