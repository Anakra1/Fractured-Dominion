shader_type spatial;
render_mode cull_back;
varying vec3 local_point;
float hash3(vec3 p){return fract(sin(dot(p,vec3(127.1,311.7,74.7)))*43758.5453);}
float n(vec3 p){vec3 i=floor(p);vec3 f=fract(p);f=f*f*(3.0-2.0*f);return mix(mix(mix(hash3(i),hash3(i+vec3(1,0,0)),f.x),mix(hash3(i+vec3(0,1,0)),hash3(i+vec3(1,1,0)),f.x),f.y),mix(mix(hash3(i+vec3(0,0,1)),hash3(i+vec3(1,0,1)),f.x),mix(hash3(i+vec3(0,1,1)),hash3(i+vec3(1,1,1)),f.x),f.y),f.z);}
float fbm(vec3 p){return n(p)*0.52+n(p*2.03)*0.26+n(p*4.11)*0.13+n(p*8.21)*0.065+n(p*16.3)*0.025;}
void vertex(){local_point=normalize(VERTEX);}
void fragment(){vec3 p=local_point;float terrain=fbm(p*2.8+vec3(8.0,2.0,13.0));float land=smoothstep(0.47,0.54,terrain);float detail=fbm(p*90.0);vec3 soil=mix(vec3(0.18,0.145,0.095),vec3(0.25,0.26,0.19),detail);vec3 sea=mix(vec3(0.018,0.065,0.12),vec3(0.045,0.15,0.19),smoothstep(0.39,0.5,terrain));vec3 colour=mix(sea,soil,land);float latitude=abs(p.y);float ice=smoothstep(0.77,0.93,latitude+detail*0.12);colour=mix(colour,vec3(0.63,0.69,0.68),ice);vec3 wind=p*vec3(8.0,22.0,8.0)+vec3(fbm(p*7.0)*2.0,0,TIME*0.0006);float clouds=smoothstep(0.53,0.7,fbm(wind))*(0.55+fbm(p*60.0)*0.45);colour=mix(colour,vec3(0.68,0.72,0.72),clouds*0.75);ALBEDO=colour;ROUGHNESS=mix(0.28,0.88,max(land,clouds));METALLIC=0.0;SPECULAR=0.4;}
