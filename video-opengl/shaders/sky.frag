in vec2 uv;
out vec4 frag;
vec3 moon(vec2 q,float r,vec3 sky){
vec2 k=q/r;float a=length(k);
float h=sqrt(sat(1.-a*a));
float d=sat(dot(vec3(k,h),vec3(-.72,.49,.43)));
float tex=fbm(k*4.)+.24*fbm(k*21.);
vec3 face=mix(sky*1.2+vec3(.012,.035,.06),vec3(.88,1.,1.13),smoothstep(.0,.54,d)*(.76+.31*tex));
return mix(sky,face,1.-smoothstep(.986,1.01,a))+vec3(.12,.29,.46)*(.23*exp(-a)+.6*exp(-abs(a-1.)*11.));}
void main(){
vec2 q=(uv-.5)*vec2(1.77778,1);
vec3 v=normalize(forward+2.*(right*q.x+up*q.y)/lens);
Look l=look();
float b=night(),s=storm(),h=max(0.,v.y);
vec2 skyUV=vec2(atan(v.x,-v.z),v.y);
float n=fbm(skyUV*vec2(3.3,25.)-vec2(clockT*.041,0));
float thin=fbm(skyUV*vec2(6.,63.)+vec2(-.063*clockT,n));
vec3 c=mix(l.top,l.fog,exp(-h*(b>.5?6.:3.65)));
c+=(thin-.49)*.094+(n-.45)*.15;
float e=length(q-sun()),r=u[7].w;
float disc=(1.-smoothstep(r-.0015,r+.0015,e))*(1.-b)*(1.-s)*smoothstep(17.37,17.55,T)*(1.-smoothstep(313.,314.,T));
if(S>=20&&S<=27||S==49)disc=0.;
float obsc=smoothstep(.35,.76,n*.62+thin*.38);
c+=l.sun*exp(-4.9*e)*(.18+.21*disc)*(1.-b);
c=mix(c,l.sun*1.15,disc*(1.-.53*obsc));
if(b>0.){
vec2 stars=skyUV*430.;float f=hash(floor(stars));
c+=b*smoothstep(.994,1.,f)*exp(-17.*dot(fract(stars)-.5,fract(stars)-.5))*vec3(.6,.81,1.);
vec2 m=vec2(.223,S==51?.272:.227)+vec2(.025*P,S==49?.032*(1.-P):-.02*P);
if(S==50||S==54)m+=vec2(-.085*cos(.69*DT),.026*sin(DT));
c=mix(c,moon(q-m,.106,moon(q-m-vec2(.193,.085),.043,c)),b);}
float mtn=fbm(skyUV.xx*vec2(5.,1.)+6.9);
float line=.007+.112*pow(mtn,2.);
c=mix(c,mix(l.fog,l.shade,.24),.68*(1.-smoothstep(line-.002,line+.002,v.y)));
if(s>0.){
float cloud=fbm(q*vec2(4.,3.)+vec2(-.72*T,1.7*n));
float edge=smoothstep(.0,.14,s*1.36-uv.y+.78*(cloud-.51));
c=mix(c,mix(l.shade,l.sand,cloud),edge);
float bolt=abs(q.x-.34*sin(floor(T*5.)*62.)+.17*(fbm(vec2(q.y*14.,floor(T*5.)))-.5));
c+=vec3(1.,.76,.49)*flash()*(1.4*exp(-bolt*185.)+exp(-bolt*13.));}
frag=vec4(c,1);}
