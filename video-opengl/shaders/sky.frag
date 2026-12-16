in vec2 uv;
out vec4 frag;

// Project the world-space direction, correcting the disc shape for wide lenses.
vec2 discCoords(vec2 film, vec4 body){
    float z=dot(forward,body.xyz);
    if(z<.2) return vec2(100.);
    vec2 center=vec2(dot(body.xyz,right),dot(body.xyz,up))/z;
    return (film-center)/tan(body.w);
}
vec3 moon(vec2 film,vec4 body,vec3 sky){
    vec2 k=discCoords(film,body);
    vec2 vertical=normalize(vec2(right.y,up.y)+vec2(0.,.00001));
    k=vec2(dot(k,vec2(vertical.y,-vertical.x)),dot(k,vertical));
    float a=length(k);
    if(a>6.)return sky;
    float h=sqrt(sat(1.-a*a));
    float d=sat(dot(vec3(k,h),vec3(-.72,.49,.43)));
    float tex=fbm(k*4.)+.24*fbm(k*21.);
    vec3 face=mix(sky*1.2+vec3(.012,.035,.06),vec3(.88,1.,1.13),smoothstep(.0,.54,d)*(.76+.31*tex));
    return mix(sky,face,1.-smoothstep(.993,1.007,a))+vec3(.12,.29,.46)*(.23*exp(-a)+.6*exp(-abs(a-1.)*11.));
}

void main(){
    vec3 v=worldRay(uv);
    Look l=look();
    float b=night(),s=storm(),h=max(0.,v.y);
    vec2 skyUV=vec2(atan(v.x,-v.z),v.y);
    float n=fbm(skyUV*vec2(3.3,25.)-vec2(clockT*.041,0));
    float thin=fbm(skyUV*vec2(6.,63.)+vec2(-.063*clockT,n));
    vec3 c=mix(l.top,l.fog,exp(-h*(b>.5?6.:3.65)));
    c+=(thin-.49)*.094+(n-.45)*.15;
    vec2 film=(uv-.5)*vec2(3.555556,2.)/lens;
    float r=tan(u[46].w);
    float e=length(discCoords(film,u[46]))*r;
    float disc=(1.-smoothstep(r-.0015,r+.0015,e))*(1.-b)*(1.-s)*smoothstep(17.37,17.55,T)*(1.-smoothstep(313.,314.,T));
    if(S>=20&&S<=27||S==49)disc=0.;
    float obsc=smoothstep(.35,.76,n*.62+thin*.38);
    c+=l.sun*exp(-3.1*e)*(.18+.21*disc)*(1.-b);
    c=mix(c,l.sun*1.15,disc*(1.-.53*obsc));
    if(b>0.){
        vec2 stars=skyUV*430.;
        float f=hash(floor(stars));
        c+=b*smoothstep(.994,1.,f)*exp(-17.*dot(fract(stars)-.5,fract(stars)-.5))*vec3(.6,.81,1.);
        c=mix(c,moon(film,u[47],moon(film,u[48],c)),b);
    }
    if(s>0.){
        float bolt=abs(v.x*.52+v.z*.61-.39*sin(floor(T*5.)*62.)+.17*(fbm(vec2(v.y*14.,floor(T*5.)))-.5));
        c+=vec3(1.,.76,.49)*flash()*(1.4*exp(-bolt*185.)+exp(-bolt*13.));
    }
    // Alpha stores the inverse visible solar disc for the lens pass.
    float solar=disc*(1.-.53*obsc);
    // Both mountain layers are opaque, including where they cross the solar disc.
    for(int i=0;i<2;++i){
        float mtn=fbm(skyUV.xx*vec2(5.,1.)+6.9+float(i)*7.94);
        float line=.007+(.138-.057*float(i))*mtn*mtn;
        float aa=clamp(fwidth(line-v.y)*.65,.0003,.002);
        vec3 rock=mix(l.fog,l.shade,.137+.103*float(i)-.061*(1.-smoothstep(0.,.05,v.y)));
        float clearSky=smoothstep(line-aa,line+aa,v.y);
        c=mix(rock,c,clearSky);
        solar*=clearSky;
    }
    frag=vec4(c,1.-solar);
}
