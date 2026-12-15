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
vec2 q=r.xy+vec2(sin(a*6.283),cos(a*6.283))*(r.z-b*b*(.08+r.z*.16));
w=vec3(q.x,ground(q)+(.12+c*c*(.41+nt*3.4))*sin(PI*b)*r.w,q.y);
opacity*=sat(r.w)*(.9+.52*nt);size*=1.+nt*.39;
}else if(id<33000.&&(S>=27&&S<=28||S>=30&&S<=48||S==51)){
vec3 from=S<=36?mound:S==51?vec3(u[13].z,0.,u[13].w):head;
if(S==37)from.y=0.;
float signZ=c<.5?1.:-1.;
w=from+vec3((S<=36?1.:-1.)*(a*a*14.-1.)+l*(S<=36?4.:-5.),0.,signZ*(S<=36?b*3.:3.+b*1.8+l*4.));
float loft=S==37?16.*smoothstep(200.64,201.,T):S<=36?u[8].w:5.7;
if(S==37){w.x=(a-.5)*15.;w.z=-6.+(c-.5)*8.;}
if(S==51){opacity*=.23;size*=.72;}
if(S==37)opacity*=1.-.81*smoothstep(201.65,203.3,T);
w.y=ground(w.xz)+loft*(.16+.84*b)*sin(l*PI)*(1.-a*.46);
opacity*=.85+MID;size*=1.7;
}else if(id<39000.||S==11){
vec2 q=mix(eye.xz,aim.xz,.76)+(vec2(a,b)-.5)*max(18.,extent*1.6);
if(crest())q.y=(S==11?l*5.:l*.96)*c;
if(S==11){q.x=feet.x-2.7-a*10.+l*4.9;size*=1.83;opacity*=.63+BEAT*1.35;}
if(S==17||S==14||S==13){q.y*=.32;size*=1.8;opacity*=2.;}
q.x+=3.8*l;
w=vec3(q.x,ground(q)+.028+sin(l*PI)*c*c*(.34+WIND)*(S==11?2.+BEAT:1.),q.y);
opacity*=.8*WIND;
}else{
float depth=1.+b*b*(S==29||S==30?4.:29.);
float k=S==29||S==30?166.:clockT;
float u0=fract(a+k*(.04+storm()*.47+c*.023));
float v=fract(e+k*(.011+.012*c)+.013*sin(k*.6+a*8.));
if(S==30)v-=sq(min(DT,2.))*(.8+c);
w=eye+depth*(forward+((u0-.5)*right*3.75+(v-.5)*up*2.12)/lens);
size*=S==29||S==30?1.+7.*pow(c,12.):.72;
opacity=(S==29||S==30?.39:.092+storm()*.43+nt*.17)*b;
}
gl_Position=project(w);
gl_PointSize=clamp(size*res.y/1080.*(1.5/(.57+.041*gl_Position.w)),1.,45.);
col=vec4(clr,opacity*(S==49?0.:1.));}
