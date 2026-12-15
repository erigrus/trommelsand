// Integrate suspended dust along the world ray, stopping at scene geometry.
// RGB stores in-scattered light and alpha stores remaining transmittance.
layout(binding=3) uniform sampler2D sceneDepth;
in vec2 uv;
out vec4 frag;

float field(vec3 p){
    vec3 i=floor(p),f=fract(p);
    f=f*f*(3.-2.*f);
    vec2 xy=i.xy+vec2(53.,127.)*i.z;
    vec2 v=vec2(0.);
    for(int k=0;k<2;k++){
        vec2 a=xy+vec2(53.,127.)*float(k);
        v[k]=mix(mix(hash(a),hash(a+vec2(1.,0.)),f.x),
                 mix(hash(a+vec2(0.,1.)),hash(a+1.),f.x),f.y);
    }
    return mix(v.x,v.y,f.z);
}
float density(vec3 p){
    vec3 q=p*.086;
    q.x+=1.16*(T-236.36);
    q.y-=.24*(T-236.36);
    float curl=field(q*.63);
    q+=vec3(curl,.65*curl,-curl);
    float n=.60*field(q)+.26*field(q*2.27)+.14*field(q*5.45);
    float ridge=24.*(curl-.5)+15.*(n-.5);
    float front=smoothstep(-9.,11.,p.x-stormFront()+ridge);
    float top=25.+ridge+.24*(p.x-stormFront());
    float inside=front*(1.-smoothstep(top-11.,top+6.,p.y));
    return inside*(.13+1.6*smoothstep(.22,.83,n));
}
void main(){
    vec3 ray=worldRay(uv);
    float z=texture(sceneDepth,uv).r;
    float depth=.04/max(1.-z,.00001)/dot(forward,ray);
    float distanceLimit=min(162.,depth);
    float jitter=hash(gl_FragCoord.xy);
    vec3 radiance=vec3(0.);
    float trans=1.;
    float lightning=flash();
    float horizon=smoothstep(230.85,232.9,T);
    for(int j=0;j<34;j++){
        float f=(float(j)+jitter)/34.;
        float ds=distanceLimit*(.45+1.10*f)/34.;
        vec3 pos=eye+ray*(distanceLimit*f*(.45+.55*f));
        float rho=density(pos);
        if(rho<.003)continue;
        float alpha=1.-exp(-.037*rho*ds*horizon);
        float side=density(pos+vec3(-3.3,4.,-1.6));
        float sunlit=clamp(.65+.57*(rho-side)-.31*side+.012*pos.y,.0,1.);
        vec3 color=mix(vec3(.155,.041,.045),vec3(.894,.413,.18),sunlit);
        color+=vec3(.81,.69,.55)*lightning*(.52+.7*sunlit);
        radiance+=trans*alpha*color;
        trans*=1.-alpha;
        if(trans<.018)break;
    }
    // A discharge behind the rider is occluded by both foreground dust and geometry.
    if(lightning>.04 && ray.z<-.12){
        float travel=(-12.-eye.z)/ray.z;
        vec3 strike=eye+ray*travel;
        float event=floor(T*5.);
        float strikeX=(event/5.-203.4)*10.+13.*sin(event*13.9);
        float offset=fbm(vec2(strike.y*.38,event))-0.46;
        float dist=abs(strike.x-strikeX-4.1*offset+.11*strike.y);
        float arc=exp(-dist*5.2)+.28*exp(-dist*.53);
        float mask=step(travel,depth)*smoothstep(0.,6.,strike.y);
        radiance+=vec3(1.,.79,.52)*lightning*mask*arc*(.49+trans);
    }
    frag=vec4(radiance,trans);
}
