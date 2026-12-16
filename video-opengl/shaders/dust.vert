out vec4 col;
// A seed represents a grain, not a position in a camera-relative volume.
// Reconstruct the source at launch so old grains are left behind during turns.
vec4 buriedAt(float age){
    float k=clamp(10.*age,0.,11.999);
    int index=50+int(k);
    return mix(u[index],u[index+1],fract(k));
}
vec3 spine(float birth,float d){
    if(S==51){
        float turn=(birth-.125*d-272.)*.49;
        return vec3(19.*cos(turn),-7.25,-26.+11.*sin(turn));
    }
    float x=(birth-203.4)*10.-d;
    float rise=6.*smoothstep(244.5,246.95,birth)-5.*smoothstep(247.2,253.,birth);
    return vec3(x,1.55+rise*exp(-.075*d)+1.08*cos(.22*x)-.091*d,3.*sin(.096*x));
}
vec3 displacedSand(vec2 seed,float a,float b,float c,float e,inout float alpha){
    float age=1.1*fract(T/1.1+e);
    float power=hash(seed+73.);
    float drift=hash(seed+86.);
    float speed,vertical;
    vec2 origin,dir;
    float y;
    if(S<=36){
        // The upward displacement at a fixed patch of sand launches grains.
        vec4 now=buriedAt(age);
        float angle=2.*PI*a;
        vec2 radial=vec2(cos(angle),sin(angle))*sqrt(-log(max(.0001,b)));
        origin=now.xz+vec2(-1.6,0.)+vec2(2.6,1.95)*radial;
        y=moundProfile(origin,now);
        float lift=max(0.,(y-moundProfile(origin,buriedAt(age+.07)))/.07);
        float activity=smoothstep(.04,1.6,lift);
        dir=normalize((origin-now.xz)*vec2(.48,1.)+.65*vec2(c-.5,drift-.5));
        speed=1.2+power*3.1+lift*.5;
        vertical=(1.+3.7*drift+min(lift,4.)) * activity;
        alpha*=activity*.46*smoothstep(147.7,148.,T-age);
    }else if(S==37){
        // The crown breaks first. Progress down the curved lip with local delays.
        float angle=(a-.5)*3.42;
        vec2 rim=vec2(sin(angle),cos(angle));
        origin=vec2(rim.x*(4.75+.68*c),-6.+1.45*(b-.5)+.78);
        // Solve lipY + 12*b == surface*(1-b) and invert the eased rise.
        float surface=moundProfile(origin,vec4(0.,0.,-6.,9.36));
        float lipY=-4.9+rim.y*5.15;
        float contact=sat((surface-lipY)/(12.+surface));
        float onset=200.65+1.8*(.5-sin(asin(1.-2.*contact)/3.));
        float launch=onset+.17*power+.08*(1.-rim.y)+.04*(1.+sin(angle*11.));
        age=T-launch;
        if(age<0. || age>1.55){alpha=0.;return vec3(0.);}
        y=lipY+12.*smoothstep(200.65,202.45,launch);
        dir=normalize(vec2(rim.x+1.5*(e-.45),1.75*b-.58));
        speed=1.1+5.9*c+.9*rim.x;
        vertical=3.5+(7.9+3.1*rim.y)*drift+1.9*sin(angle*8.)-1.42*rim.x;
        alpha*=.61*(.74+.26*sin(angle*15.+c))*(1.-smoothstep(.88,1.52,age));
    }else{
        float birth=T-age;
        float d=8.*a*a;
        vec3 center=spine(birth,d);
        vec2 forwardAtBirth=normalize(center.xz-spine(birth,d+.12).xz);
        float signSide=c<.5?-1.:1.;
        vec2 side=vec2(-forwardAtBirth.y,forwardAtBirth.x)*signSide;
        // Solve for the intersection of this segment and the local dune on each side.
        float width=4.08,dy=0.;
        for(int k=0;k<3;k++){
            dy=ground(center.xz+side*width)-center.y;
            width=mix(width,sqrt(max(0.,sq(4.08)-dy*dy)),.78);
        }
        origin=center.xz+side*(width+.08+.34*drift);
        y=ground(origin);
        float contact=1.-smoothstep(3.12,4.18,abs(y-center.y));
        float change=ground(origin+.84*forwardAtBirth)-y;
        float force=clamp(.65+.16*(y-center.y)+.43*change+.26*noise(origin*.6),.24,1.15);
        dir=normalize(side*(.54+b)+forwardAtBirth*(power-.44)*1.6);
        speed=1.9+5.8*power;
        vertical=(2.6+8.8*b*b)*sqrt(force);
        alpha*=contact*(1.-smoothstep(2.,8.,d))*(.4+.55*force);
        alpha*=S==51?.40:smoothstep(203.4,203.75,birth);
    }
    vec2 p=origin+dir*speed*age+vec2(.72,.18)*age*age;
    float altitude=y+.06+age*(vertical-10.6*age);
    alpha*=smoothstep(0.,.065,age)*smoothstep(0.,.25,altitude-ground(p));
    if(S!=37)alpha*=1.-smoothstep(.82,1.09,age);
    return vec3(p.x,altitude,p.y);
}
void main(){
float id=float(gl_VertexID);vec2 h=vec2(mod(id,331.),floor(id/331.));
float a=hash(h+12.),b=hash(h+21.),c=hash(h+47.),e=hash(h+15.);
float t=clockT,l=fract(e+t*(.49+.32*a));
if(S==49)l=e;
vec3 w;
float size=1.+c*c*3.,opacity=sin(PI*l)*.54;
Look pal=look();float nt=night();
vec3 clr=mix(pal.sun,vec3(.25,1.34,2.1),nt);
if(id>=34500.){
    int j=(gl_VertexID-34500)/4096;
    vec4 r=u[14+j], pulse=u[64+j];
    vec2 seed=vec2(mod(id-34500.,4096.),pulse.z);
    float theta=hash(seed+9.)*2.*PI;
    vec2 radial=vec2(cos(theta),sin(theta));
    float energy=hash(seed+33.);
    float age=.68*fract(hash(seed+17.)+pulse.x/.68);
    float launch=pulse.x-age;
    float radius=.08+pulse.y*max(0.,launch);
    vec2 source=r.xy+radial*radius;
    float vz=(1.35+(2.2+nt*2.35)*energy)*min(1.38,pulse.w);
    vec2 q=source+(radial*(.43+.64*energy)+vec2(.65,.12))*age;
    float base=ground(source);
    if(S>=27 && S<=37)base+=moundProfile(source,buriedAt(age))-moundHeight(source);
    float y=base+.035+age*(vz-10.6*age);
    w=vec3(q.x,y,q.y);
    opacity=.65*sat(r.w)*smoothstep(.0,.09,launch)*smoothstep(0.,.04,age)
            *smoothstep(.0,.14,y-ground(q))*(1.-smoothstep(.54,.677,age));
    // The collapsing crown carries a wave of light, but no second dust burst.
    if(S==37)opacity*=smoothstep(4.,8.,length(source-mound.xz));
    size=(1.+3.*hash(seed+54.))*(1.+nt*.27);
}else if(S==17 && id<17500.){
    // Wind rips sand from successive rib roots as the camera clears the jaw.
    float rib=floor(17.*a);
    float side=b<.5?-1.:1.;
    vec2 root=vec2(-2.85*rib,1.6*sin(.41*rib)+side*(7.1-.145*rib));
    float age=T-(91.91+.108*rib+.61*e);
    vec2 q=root+vec2(c-.5,hash(h+33.)-.5)*2.5;
    float launch=ground(q);
    q+=vec2(4.+6.*c,1.7+side*2.*e)*age;
    float height=launch+age*(2.5+7.5*hash(h+53.)-7.*age);
    w=vec3(q.x,height,q.y);
    opacity=.59*smoothstep(0.,.1,age)*(1.-smoothstep(.74,1.36,age))*smoothstep(0.,.25,height-ground(q));
    size*=1.8;
}else if(id<17500.&&(S>=27&&S<=28||S>=30&&S<=48||S==51)){
    opacity=.53*(.85+MID);
    w=displacedSand(h,a,b,c,e,opacity);
    size*=S==51?1.18:1.55;
}else{
    // Wind transports grains across the terrain in world coordinates. Wrapping
    // occurs at the outer edges of a fading patch, never along a dune crest.
    float width = id<21000. ? 39. : 111.;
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
