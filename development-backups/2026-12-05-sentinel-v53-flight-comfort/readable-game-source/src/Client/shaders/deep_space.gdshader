shader_type sky;
uniform vec3 sun_direction = vec3(-0.6,0.0,-0.8);
uniform sampler2D nebula_art : source_color, filter_linear_mipmap, repeat_disable;
uniform float art_exposure = 0.85;
// A painting occupies bounded directional windows, never a stretched panorama.
// Each patch fades to zero before its boundary, so every rotation/pole is continuous.
vec3 art_patch(vec3 ray,vec3 centre,float turn){
    vec3 right=normalize(cross(vec3(0.0,1.0,0.0),centre));vec3 up=cross(centre,right);
    float facing=dot(ray,centre);vec2 p=vec2(dot(ray,right),dot(ray,up))/max(facing,0.05);
    p=mat2(vec2(cos(turn),sin(turn)),vec2(-sin(turn),cos(turn)))*p;
    vec2 uv=p/vec2(3.5,2.1)+0.5;
    vec2 edge=smoothstep(vec2(0.0),vec2(0.16),uv)*smoothstep(vec2(0.0),vec2(0.16),1.0-uv);
    return textureLod(nebula_art,clamp(uv,vec2(0.0),vec2(1.0)),0.0).rgb*edge.x*edge.y*smoothstep(0.12,0.4,facing);
}
float hash3(vec3 p){return fract(sin(dot(p,vec3(127.1,311.7,74.7)))*43758.5453);}
float noise3(vec3 p){vec3 i=floor(p);vec3 f=fract(p);f=f*f*(3.0-2.0*f);return mix(mix(mix(hash3(i),hash3(i+vec3(1,0,0)),f.x),mix(hash3(i+vec3(0,1,0)),hash3(i+vec3(1,1,0)),f.x),f.y),mix(mix(hash3(i+vec3(0,0,1)),hash3(i+vec3(1,0,1)),f.x),mix(hash3(i+vec3(0,1,1)),hash3(i+vec3(1,1,1)),f.x),f.y),f.z);}
float fbm(vec3 p){return noise3(p)*0.55+noise3(p*2.03)*0.27+noise3(p*4.1)*0.13+noise3(p*8.2)*0.05;}
float stars(vec2 uv,vec2 scale,float seed){vec2 cell=floor(uv*scale);vec2 p=fract(uv*scale);float h=hash3(vec3(cell,seed));vec2 centre=vec2(hash3(vec3(cell,seed+1.0)),hash3(vec3(cell,seed+2.0)))*0.6+0.2;float r=length(p-centre);return step(0.994,h)*exp(-r*r*110.0)*(1.5+pow(h,60.0)*8.0);}
void sky(){
    vec3 ray=normalize(EYEDIR);vec2 uv=vec2(atan(ray.x,ray.z)/6.2831853+0.5,asin(ray.y)/3.14159265+0.5);
    float cloud=pow(max(fbm(ray*3.7+vec3(3.1,9.4,0.3))-0.34,0.0),2.2);
    vec3 colour=vec3(0.0014,0.0025,0.005);
    colour+=art_exposure*(art_patch(ray,normalize(vec3(-0.6,0.12,-0.8)),0.2)+art_patch(ray,normalize(vec3(0.8,0.25,0.6)),2.3)*0.62+art_patch(ray,normalize(vec3(-0.1,-0.65,0.7)),-0.6)*0.4);
    vec2 p=(uv-vec2(0.73,0.57))*vec2(2.0,6.0);float r=length(p);float arms=0.5+0.5*cos(atan(p.y,p.x)*2.0-log(max(r,0.012))*7.0);
    colour+=vec3(0.17,0.16,0.14)*exp(-r*36.0)+vec3(0.055,0.064,0.08)*exp(-r*13.0)*arms;
    float dots=stars(uv,vec2(1100.0,550.0),7.0)+stars(uv,vec2(2300.0,1150.0),29.0)*0.45;
    colour+=dots*mix(vec3(0.72,0.82,1.0),vec3(1.0,0.87,0.69),noise3(ray*800.0));
    float sun=max(dot(ray,normalize(sun_direction)),0.0);colour+=vec3(1.0,0.83,0.59)*pow(sun,160.0)*0.35;
    colour+=vec3(10.0,8.5,6.3)*smoothstep(0.999982,0.999997,sun);COLOR=colour;
}
