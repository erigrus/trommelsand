out vec4 col;
void main(){
float id=float(gl_VertexID);vec2 h=vec2(mod(id,331.),floor(id/331.));
float a=hash(h+12.),b=hash(h+21.),c=hash(h+47.),e=hash(h+15.);
float t=clockT,l=fract(e+t*(.49+.32*a));
if(S==49)l=e;
vec3 w;
float size=1.+c*c*3.,opacity=sin(PI*l)*.54;
Look pal=look();float nt=night();
vec3 clr=mix(pal.sun,vec3(.25,1.34,2.1),nt);
if(id<15500.){
if(u[13].x<.5){gl_Position=vec4(3,3,3,1);return;}
int j=int(mod(id,u[13].x));vec4 r=u[14+j];
float lift=sin(PI*b);
float spread=(.08+r.z*.16)+nt*min(3.,.43*r.z);
float radial=max(0.,r.z-b*b*spread);
vec2 q=r.xy+vec2(sin(a*6.283),cos(a*6.283))*radial;
float launch=smoothstep(.0,1.9,r.z);
float altitude=(.08+c*c*(.36+nt*1.72))*lift*min(1.8,r.w)*launch;
q+=vec2(.73,.14)*altitude*(.35+e);
w=vec3(q.x,ground(q)+altitude,q.y);
opacity*=sat(r.w)*(.73+.22*nt)*launch;
size*=1.+nt*.27;
}else if(id<33000.&&(S>=27&&S<=28||S>=30&&S<=48||S==51)){
vec3 from=S<=36?mound:S==51?vec3(u[13].z,0.,u[13].w):head;
if(S==37)from.y=0.;
float signZ=c<.5?1.:-1.;
w=from+vec3((S<=36?1.:-1.)*(a*a*14.-1.)+l*(S<=36?4.:-5.),0.,signZ*(S<=36?b*3.:3.+b*1.8+l*4.));
float loft=S==37?16.*smoothstep(200.64,201.,T):S<=36?u[8].w:5.7;
if(S<=36){
    // The moving leading slope lifts grains. As its speed approaches zero,
    // height and emission both taper to zero, without hanging in mid-air.
    float motion=u[49].x;
    w.xz=from.xz+vec2(-2.2+6.*a+2.6*l,signZ*(b*2.35+l*.85));
    loft*=motion*.43;
    opacity*=motion*.48;
}
if(S==37){w.x=(a-.5)*15.;w.z=-6.+(c-.5)*8.;}
if(S==51){opacity*=.23;size*=.72;}
if(S==37)opacity*=smoothstep(200.65,201.15,T)*(1.-.81*smoothstep(201.65,203.3,T));
w.y=ground(w.xz)+loft*(.16+.84*b)*sin(l*PI)*(1.-a*.46);
opacity*=.85+MID;size*=1.7;
}else{
    // Wind transports grains across the terrain in world coordinates. Wrapping
    // occurs at the outer edges of a fading patch, never along a dune crest.
    float width = id<36500. ? 39. : 111.;
    vec2 flow=vec2(2.85+.9*a,.78+.31*c);
    vec2 offset=mod(vec2(a,b)*width+t*flow-eye.xz+.5*width,width)-.5*width;
    vec2 q=eye.xz+offset;
    float base=ground(q);
    float height=(.08+.68*c*c)*sin(PI*l);
    w=vec3(q.x,base+.02+height,q.y);
    float fade=1.-smoothstep(.31,.5,length(offset)/width);
    float gust=smoothstep(.22,.74,noise(q*.092-t*vec2(.17,.043)));
    opacity*=fade*(.13+.87*gust)*min(1.25,WIND)*.88;
    if(S==29||S==49||S==51)opacity=0.;
    size*=S<=19?1.32:.78;
}
gl_Position=project(w);
gl_PointSize=clamp(size*res.y/540.*(1.5/(.57+.041*gl_Position.w)),1.,45.);
col=vec4(clr,opacity*(S==49?0.:1.));}
