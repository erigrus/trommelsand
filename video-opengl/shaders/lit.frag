layout(binding=1) uniform sampler2DShadow shadowMap;
in vec3 world;
flat in float material;
out vec4 frag;
layout(binding=5) uniform sampler2DShadow farMap;
float coverage(vec3 p){
    vec3 a=abs(p*2.-1.);
    return 1.-smoothstep(.69,.975,max(max(a.x,a.y),a.z));
}
float filteredShadow(sampler2DShadow map,vec3 p,float nl){
    p.z-=(.49+.76*(1.-nl))/u[63].w;
    float v=0.;
    for(int i=0;i<4;i++)v+=texture(map,p+vec3((vec2(i%2,i/2)-.5)*1.24/u[63].w,0.));
    return .25*v;
}
float visible(vec3 w,float nl){
    vec3 close=shadowPos(w,false)*.5+.5;
    float w0=coverage(close);
    if(w0>=1.)return filteredShadow(shadowMap,close,nl);
    vec3 farP=shadowPos(w,true)*.5+.5;
    float shade=mix(1.,filteredShadow(farMap,farP,nl),coverage(farP));
    return mix(shade,filteredShadow(shadowMap,close,nl),w0);
}
float wakeShadow(vec3 w){
    // Trace the upper silhouette toward the sun, widening the penumbra
    // with distance from contact.
    vec3 ray=light/length(light.xz);
    float along=clamp(dot(mound.xz-w.xz,ray.xz),0.,35.);
    if(distance(w.xz+ray.xz*along,mound.xz)>24.)return 1.;
    float blocked=0.;
    for(int i=0;i<16;i++){
        float d=max(.16,along+float(i-8)*1.12);
        vec3 p=w+ray*d;
        float height=moundHeight(p.xz);
        float penumbra=.16+d*.168;
        blocked=max(blocked,smoothstep(-penumbra,penumbra,height-p.y)*smoothstep(.07,.88,height));
    }
    return 1.-.84*blocked;
}
float crack(vec2 p){
vec2 cell=floor(p);float a=4.,b=4.;
for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
vec2 q=cell+vec2(i,j);vec2 d=q+.18+.64*vec2(hash(q),hash(q+8.))-p;
float f=dot(d,d);b=min(b,max(f,a));a=min(f,a);}
return b-a;}
void main(){
vec3 v=world-eye;
float d=length(v);v/=d;
vec3 normal=normalize(cross(dFdx(world),dFdy(world)));
normal*=dot(normal,v)>0.?-1.:1.;
vec2 p=world.xz;
float nt=night(),st=storm();
Look l=look();
vec2 tex=p+world.y*vec2(.52,-.72);
float n=fbm(tex*2.7),g=hash(gl_FragCoord.xy),nd=dot(normal,light);
float shadow=visible(world,sat(nd));
if(S>=27&&S<=37)shadow*=wakeShadow(world);
float rim=pow(sat(1.+dot(normal,v)),3.);
vec3 c;
if(material==0.){
vec2 wave=rings(p);
float rip=sin((p.x*.76+p.y*.43)*40.+4.4*noise(p*1.2)+noise(5.*p)*1.7+(S==30?T*8.+HAT:0.));
float near=exp(-.073*d);
float val=.6*nd+.35*smoothstep(-.05,.41,nd)+.13;
float stripe=sin(tex.x*1.03-tex.y*.71+3.*noise(tex*.36))*noise(tex*.16);
float sunlit=sat(val)*mix(.19,1.,shadow);
c=mix(l.shade,l.sand,sunlit);
c*=.93+.13*n+.055*stripe+.07*rip*near*(1.-smoothstep(.08,.38,length(fwidth(p))))+.07*(noise(p*16.)-.5)*near;
c+=l.sun*.16*rim*sunlit;
if(S<=19){
    // Broad, low streams of windblown sand pass through the ribs and beyond.
    vec2 along=(p-vec2(2.85,.78)*T)*mat2(.96,.27,-.27,.96);
    float stream=fbm(along*vec2(.068,.98)+noise(along*.16)*.75);
    float gust=pow(smoothstep(.35,.91,stream),2.);
    c=mix(c,l.sun, (.024+.11*gust)*min(1.42,WIND)*(.32+.68*rim));
}
if(S>=20&&S<=37&&d<42.){
float m=crack(p*2.2+.22*fbm(p*5.));
c*=1.+(.108*smoothstep(.04,.08,m)-.44*exp(-m*31.)-.067)*(1.-smoothstep(4.,38.,d))*(1.-smoothstep(.15,1.3,world.y));}
if(u[13].y>0.){
float printDepth=0.;
for(int i=0;i<14;i++){
vec4 foot=u[30+i];vec2 k=(p-foot.xz)*vec2(5.3,12.);
float r=dot(k,k);
printDepth+=foot.w*exp(-r*r)*(.31+.14*sin(k.x*15.));}
c*=1.-sat(printDepth*1.5);}
c+=mix(l.sun*.29,vec3(.21,1.08,1.69),nt)*wave.y*(.69+.51*n);
c+=l.sun*step(.9976-.002*HAT,g)*(.2+.78*HAT)*sat(.55+nd)*near;
if(S==55||S==56)c*=.17+.83*smoothstep(-4.,.1,world.y);
}else{
float shade=sat(nd)*shadow;
float spec=pow(sat(dot(normal,normalize(light-v))),21.)*shadow;
float wear=fbm(tex*14.)-.5;
vec3 warm=mix(l.sun,vec3(.65,.39,.2),.49);
c=vec3(.039,.026,.057);
if(material==1.)c+=warm*.06*(shade+n);
if(material==2.)c+=warm*(.06+.11*shade+.13*n);
if(material==3.)c+=mix(vec3(.061,.026,.052),vec3(.46,.129,.054),shade)*(.56+.76*n);
if(material==4.)c+=warm*(.15+.62*shade+.6*spec)+vec3(.24,.043,.005);
if(material==5.)c+=vec3(.15,.16,.17)*(.41+.74*n)+warm*(.28*shade+.86*spec);
if(material==6.||material==7.)c=mix(l.shade*.65,l.sun*(material==6.?.84:1.),.24+.74*shade+.15*wear)*(.77+.42*n);
if(material>=8.&&material<10.){
float grooves=.74+.25*noise(tex*vec2(2.,39.))+.16*wear;
c=mix(l.shade*.47,mix(l.sand,vec3(.43,.29,.26),.55),(.19+.92*shade+spec*.36))*grooves;
if(material==9.)c*=1.24;}
if(material==10.)c=vec3(.22,.047,.03)*(.25+.74*shade);
if(material==11.)c=mix(l.shade*.64,l.sun,.43+.53*shade)*(.64+.46*n);
c+=l.sun*(.08+.33*shadow)*rim*sat(dot(-v,light)+.54);
if(S>=36&&S<=37&&material<6.)c+=l.sun*rim*(.19+.44*sat(normal.y));
c*=1.+wear*.27;}
// Integrate an exponential dust layer between the eye and the surface.
// A long ray along the floor meets more dust than one above the crests.
float startH=max(-6.,eye.y);
float deltaH=(max(-6.,world.y)-startH)/21.;
float column=exp(-startH/21.)*(abs(deltaH)<.001?1.:(1.-exp(-deltaH))/deltaH);
float strata=.82+.29*noise(p*.046+world.y*.014);
float tau=l.density*max(0.,d-2.)*(.42+.70*column)*strata;
float haze=1.-exp(-tau);
float sunward=pow(sat(dot(v,u[46].xyz)),6.)*(1.-nt);
vec3 scatter=tint(l.fog,l.sun,.165*sunward);
scatter=tint(scatter,l.top,.13*smoothstep(12.,60.,world.y));
c=mix(c,scatter,haze);
c+=l.sun*exp(-length(v-u[46].xyz)*3.65)*.068*(1.-nt)*sat(1.+v.y);
c+=l.sun*flash()*(.13+.61*sat(nd));
frag=vec4(c,1);}
