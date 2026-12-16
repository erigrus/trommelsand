layout(location=0) uniform vec4 u[78];
#define T u[0].x
#define S int(u[0].y)
#define P u[0].z
#define DT u[0].w
#define eye u[1].xyz
#define lens u[1].w
#define forward u[2].xyz
#define right u[3].xyz
#define up u[4].xyz
#define K u[5].x
#define SN u[5].y
#define HAT u[5].z
#define WIND u[5].w
#define MID u[6].x
#define HI u[6].y
#define NOTE u[6].z
#define BEAT u[6].w
#define feet u[7].xyz
#define mound u[8].xyz
#define aim u[9].xyz
#define head u[10].xyz
#define light u[11].xyz
#define extent u[11].w
#define clockT u[12].y
#define res u[63].xy
#define PI 3.14159265
#define sat(x) clamp(x,0.,1.)
float sq(float x){return x*x;}
float hash(vec2 p){
vec3 a=fract(vec3(p.xyx)*vec3(.1031,.103,.0973));
a+=dot(a,a.yzx+33.33);return fract((a.x+a.y)*a.z);}
float noise(vec2 p){
vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+1.),f.x),f.y);}
float fbm(vec2 p){
float v=0.,a=.53;for(int j=0;j<5;j++){v+=noise(p)*a;p=mat2(1.74,1.05,-1.05,1.74)*p+13.;a*=.5;}return v;}
// Signed seconds to arrival or since release. Both the ink and the grains
// sample the same wind front in fixed lettering coordinates.
float titleFlight(vec2 mark){
    float lane=smoothstep(.10,.90,mark.x);
    float eddy=noise(mark*vec2(12.,9.))-.5;
    float ripple=noise(mark*vec2(54.,28.))-.5;
    float arrive=11.08+1.33*lane+.38*eddy+.17*ripple;
    float lift=14.31+1.28*lane+.42*eddy-.21*ripple;
    return min(T-arrive,0.)+max(T-lift,0.);
}
float ridge(float x){return 1.-sqrt(.501-.5*cos(x+.64*(1.-cos(x))));}
float dunes(vec2 p){
float w=sin(.063*p.x+.045*p.y)+.41*sin(.159*p.x-.079*p.y);
float f=.155*p.y+.055*p.x+1.6*w+.22*sin(.35*p.x+.13*p.y);
float g=.11*p.y-.117*p.x+.87*sin(.097*p.y+.04*p.x);
return 8.*ridge(f)+4.8*ridge(g)+1.2*ridge(f*2.15-g+.34*w)+1.3*sin(.048*p.x+.034*p.y)-5.9;}
bool crest(){return S==1||S>=2&&S<=8||S==10||S==11||S==51||S==57;}
float moundProfile(vec2 p,vec4 source){
    vec2 q=p-source.xz;
    float wake=smoothstep(-1.,8.,q.x);
    q.y+=wake*.93*sin(q.x*.29);
    vec2 r=q/vec2(mix(5.3,13.,wake),mix(3.05,3.8,wake));
    float shoulder=dot(r,r);
    float relief=.045*cos(1.43*q.y+.74*q.x)+.051*sin(1.07*q.x)*wake;
    return source.w*exp(-shoulder)*(.95+relief);
}
float moundHeight(vec2 p){return moundProfile(p,u[8]);}
float ground(vec2 p){
float h=dunes(p);
if(crest()){
// Match Ridge and Path in Stage.cs. Only the near ridge bends, leaving distant dunes in place.
float center=1.48*sin(.176*p.x)+.52*sin(.361*p.x)+.22*sin(.63*p.x);
float lateral=p.y-center;
float z=abs(lateral),k=smoothstep(3.,31.,z);
float crown=.47*sin(.252*p.x+1.24)+.13*sin(.51*p.x);
float base=crown-z*(lateral>0.?.33:.53)+smoothstep(.0,7.,z)*.49*sin(.59*p.x+.38*p.y)+.045*sin(p.x*1.6)*min(1.,z);
if(S==11)base-=p.x*.4;
if(S==51){base-=z*.29;h-=3.;}
h=mix(base,h-5.,k);}
if(S>=12&&S<=19)h=mix(.3*sin(.54*p.x)*smoothstep(0.,7.,abs(p.y)),h,smoothstep(8.,29.,abs(p.y)));
if(S>=20&&S<=37)h*=smoothstep(23.,68.,length(p*vec2(.52,1)));
// The buried wake gets its own finite-source shadow in lit.frag.
if(S>=27&&S<=37&&u[9].w<.5)h+=moundHeight(p);
if(S>=38&&S<=48)h=mix(-.46+sin(p.x*.62)*.24,h,smoothstep(10.,34.,abs(p.y))*.65);
if(S==55||S==56){
float d=length(p),hole=1.-smoothstep(310.25,313.65,T);
h*=smoothstep(6.,31.,d);
h+=hole*(-10.*exp(-.33*d)+1.54*exp(-.032*sq(d-6.))+.09*sin(3.*d+T*2.)*exp(-.084*d)*(1.-smoothstep(307.5,309.5,T)));}
return h;}
vec2 rings(vec2 p){
vec2 a=vec2(0);
for(int i=0;i<int(u[13].x);i++){
vec4 r=u[14+i];float x=(length(r.xy-p)-r.z)/(.077+.035*r.z+.07*r.w);
float b=r.w*exp(-.46*x*x);
a+=vec2(b*(.091+.014*r.z),b);}
return a;}
// Snap each cascade to the light's texel grid so small camera moves do not
// slide the shadow samples across the dunes.
vec3 shadowPos(vec3 w,bool farField){
    float size=farField?245.:extent;
    vec3 b=normalize(cross(light,vec3(0,1,0)));
    mat3 view=transpose(mat3(b,cross(b,light),-light));
    vec3 center=view*(farField?vec3(eye.x,0.,eye.z)+forward*48.:aim);
    float texel=2.*size/u[63].w;
    center.xy=round(center.xy/texel)*texel;
    return (view*w-center)*vec3(1.,1.,.44)/size;
}
vec3 worldRay(vec2 uv){
    vec2 shift=(uv-.5)*vec2(1.777778,1.);
    return normalize(forward+2.*(right*shift.x+up*shift.y)/lens);
}
vec4 project(vec3 w){
if(u[9].w>.5)return vec4(shadowPos(w,u[9].w>1.5),1);
vec3 d=w-eye;float z=dot(d,forward);
return vec4(vec2(dot(d,right)*.5625,dot(d,up))*lens,z-.08,z);}
float night(){return smoothstep(257.55,258.7,T)*(1.-smoothstep(302.2,313.,T));}
float storm(){return smoothstep(232.2,236.7,T)*(1.-smoothstep(257.52,257.95,T));}
float flash(){return storm()*pow(max(u[45].y,max(SN,NOTE*.59)),1.6)*(.58+.42*sin(16.*T));}
struct Look{vec3 top,fog,sun,sand,shade;float density;};
vec3 rgb(int c){return vec3((c>>16)&255,(c>>8)&255,c&255)/255.;}
Look palette(int a,int b,int c,int d,int e,float f){return Look(rgb(a),rgb(b),rgb(c),rgb(d),rgb(e),f);}
vec3 tint(vec3 a,vec3 b,float f){return sqrt(mix(a*a,b*b,f));}
Look blend(Look a,Look b,float f){return Look(tint(a.top,b.top,f),tint(a.fog,b.fog,f),tint(a.sun,b.sun,f),tint(a.sand,b.sand,f),tint(a.shade,b.shade,f),mix(a.density,b.density,f));}
Look look(){
Look cold=palette(0x111730,0xc88472,0xffd5a5,0x596385,0x0d1026,.018);
Look gold=palette(0x992d21,0xffb354,0xfff3c0,0xf6a039,0x531823,.012);
Look day=palette(0x9b6244,0xffdfa0,0xfffbdc,0xffb34d,0x752d28,.009);
Look noon=palette(0xb6b8ad,0xffeed1,0xfffef4,0xe0ae74,0x793d2b,.018);
Look dim=palette(0x56434a,0xd19a6c,0xffc97e,0xae6946,0x341e29,.026);
Look red=palette(0x60162a,0xff7730,0xffe499,0xfe6d23,0x400d21,.012);
Look dust=palette(0x411325,0xbc4d24,0xffbd64,0xd16b34,0x300f1c,.022);
Look blue=palette(0x030619,0x4768a1,0xc4faff,0x4f87b6,0x070c24,.009);
Look dawn=palette(0x687ea0,0xffd5b3,0xffefc6,0xffc49c,0x3e354e,.012);
if(T<17.4)return blend(palette(0x060925,0x575285,0xcebbbd,0x454577,0x080c22,.015),cold,sat(T/16.+.09*HI));
if(T<65.)return blend(gold,day,smoothstep(23.,48.,T));
if(T<111.)return blend(day,dim,.74*smoothstep(65.,75.,T)*(1.-smoothstep(91.82,92.35,T)));
if(T<170.4)return blend(noon,dim,smoothstep(146.,155.,T));
if(T<232.)return blend(dim,red,smoothstep(170.5,177.,T));
if(T<258.7)return blend(blend(red,dust,smoothstep(232.,236.6,T)),blue,night());
return blend(blue,dawn,smoothstep(302.1,314.6,T));}
// Shared world-space sandstorm. The front reaches the moving worm at 236.36 s.
float stormFront(){return 329.6-13.*(T-236.36);}
vec3 windAxis(){return vec3(-1.,.023,0.);}
