// Film-space effects. All coordinates here use the upright scene texture.
layout(binding=0) uniform sampler2D image;
layout(binding=3) uniform sampler2D sceneDepth;
const vec2 aspect=vec2(1.777778,1.);
const mat2 golden=mat2(-.737369,.675490,-.675490,-.737369);
float luminance(vec3 c){return dot(c,vec3(.2126,.7152,.0722));}

// project() writes z_clip = z_eye - .08, followed by the GL viewport transform.
float distanceZ(vec2 p){
    ivec2 size=textureSize(sceneDepth,0);
    float z=texelFetch(sceneDepth,clamp(ivec2(p*vec2(size)),ivec2(0),size-1),0).r;
    return .04/max(1.-z,.00001);
}
vec3 viewPoint(vec2 p,float z){return vec3((p-.5)*aspect*2./lens,-1.)*z;}
vec2 depthCenter(vec2 p){return (floor(p*2.*res)+.5)/(2.*res);}
vec3 viewOffset(vec2 p,vec3 center){
    vec2 sampleUV=depthCenter(p);
    return viewPoint(sampleUV,distanceZ(sampleUV))-center;
}

// Reconstruct the local tangent using the nearer surface on either side of an edge.
// Finite reach prevents mountains and silhouettes from casting screen-wide shadows.
float ambientVisibility(vec2 p,float z){
    if(z>85.)return 1.;
    p=depthCenter(p);
    vec2 dx=vec2(1./res.x,0.),dy=vec2(0.,1./res.y);
    vec3 c=viewPoint(p,z);
    vec3 a=viewOffset(p+dx,c),b=-viewOffset(p-dx,c);
    vec3 d=viewOffset(p+dy,c),e=-viewOffset(p-dy,c);
    vec3 normal=normalize(cross(abs(a.z)<abs(b.z)?a:b,abs(d.z)<abs(e.z)?d:e));
    float reach=clamp(.065*z,.17,1.35);
    float radius=min(.052,.5*reach*lens/z);
    float occ=0.;
    vec2 dir=vec2(.8,.6);
    for(int k=0;k<12;k++){
        float f=(float(k)+.75)/12.;
        vec2 tap=p+dir*(radius*(.07+.93*f*f))/aspect;
        vec3 delta=viewOffset(tap,c);
        float dist=max(.00001,length(delta));
        occ+=max(0.,dot(normal,delta)/dist-.115)*(1.-smoothstep(.15,.98,dist/reach));
        dir=golden*dir;
    }
    return 1.-min(.34,occ*.112)*(1.-smoothstep(48.,85.,z));
}

vec2 refractHeat(vec2 p,float z){
    float hot=smoothstep(29.,56.,T)*(1.-smoothstep(146.,166.,T));
    if(hot<=0.||z<6.)return p;
    vec3 ray=worldRay(p);
    float grazing=1.-smoothstep(.018,.19,abs(ray.y+.029));
    float strength=hot*grazing*smoothstep(6.,43.,z)*(1.-smoothstep(6.,19.,eye.y));
    if(strength<.001)return p;
    vec2 field=vec2(atan(ray.x,-ray.z),ray.y)*vec2(53.,156.);
    float a=noise(field-vec2(1.63,3.8)*T);
    float b=noise(field*2.15+vec2(-2.3,5.9)*T+1.6*a);
    vec2 sampleUV=p+strength*vec2(.00067*(b-.5),.0041*(a-.5)+.0019*(b-.5));
    // Keep silhouettes of nearby figures intact.
    return mix(p,sampleUV,smoothstep(5.,15.,distanceZ(sampleUV)));
}

vec3 focusAt(vec2 p,float z){
    vec3 center=textureLod(image,p,1.).rgb;
    bool portrait=S==24||S==29||S==31||S==33||(S==38&&T<205.48)||S==41||S==47;
    if(!portrait)return center;
    float focus=distance(aim,eye);
    float defocus=abs(1.-focus/z);
    float radius=smoothstep(.15,.97,defocus)*(S==24?6.5:4.2)*res.y/1080.;
    if(radius<.35)return center;
    // Disc gather with a depth test so the cloak and the thumper do not
    // bleed across the background. The in-focus band keeps its full detail.
    vec3 sum=center;
    float total=1.;
    vec2 direction=vec2(1.,0.);
    for(int i=0;i<16;++i){
        float r=radius*sqrt((float(i)+.5)/16.);
        vec2 tap=p+direction*r/res;
        float other=distanceZ(tap);
        float w=smoothstep(.08,.31,abs(1.-focus/other));
        if((other-focus)*(z-focus)<0.)w=0.;
        sum+=textureLod(image,tap,1.+.14*radius).rgb*w;
        total+=w;
        direction=golden*direction;
    }
    return sum/total;
}

// Draw the thin optical reflection only when direct sunlight enters the lens.
// Geometry and opaque mountain layers erase the sun mask before downsampling.
vec3 anamorphic(vec2 p){
    if(!(S==4||S==5||S==15||S==37||S==38||S==41))return vec3(0);
    vec3 sun=u[46].xyz;
    float depth=dot(sun,forward);
    if(depth<.2)return vec3(0);
    vec2 center=.5+vec2(dot(sun,right),dot(sun,up))*.5*lens/(depth*aspect);
    vec2 edge=min(center,1.-center);
    float onScreen=smoothstep(.0,.11,min(edge.x,edge.y));
    float visibility=1.-textureLod(image,center,5.8).a;
    float source=smoothstep(.12,.79,visibility)*onScreen;
    vec2 delta=abs(p-center);
    float streak=(.72*exp(-delta.y*410.)+.28*exp(-delta.y*79.))*exp(-delta.x*5.);
    return vec3(.145,.097,.045)*source*streak;
}

vec3 grade(vec3 c){
    // The existing palettes are display-referred. Shape the shoulder at
    // the end, while highlights still have floating-point headroom.
    float blue=night(),dust=storm();
    float dawn=1.-smoothstep(16.6,18.3,T)+smoothstep(303.,314.6,T);
    float noon=smoothstep(94.,112.,T)*(1.-smoothstep(145.,162.,T));
    float red=smoothstep(170.,178.,T)*(1.-smoothstep(231.,237.,T));
    c*=vec3(1.015,.995,1.018)+noon*vec3(.006,-.027,-.022)
       +blue*vec3(.025,.079,.016)+red*vec3(-.012,.025,.062)+dust*vec3(.012,.036,.083);
    float l=luminance(c);
    float saturation=.995-.024*noon-.025*red+.045*blue+.03*dawn;
    c=mix(vec3(l),c,saturation);
    c=(c-.36)*(1.082+.034*dust)+.36;
    float lows=(1.-smoothstep(.085,.45,l));
    vec3 tintLow=vec3(.015,.023,.042)+dawn*vec3(.009,.004,.014)
                +red*vec3(.003,.005,.021)+blue*vec3(.008,.010,.009);
    c+=tintLow*lows;
    c+=vec3(.043,.002,-.006)*smoothstep(.44,.86,l)*(1.-blue);
    c=max(c,vec3(.009,.012,.021));
    // Keep warm dunes warm even when red reaches the shoulder before green.
    float brightest=max(max(c.r,c.g),c.b);
    vec3 high=max(c-.79,vec3(0));
    vec3 soft=min(c,vec3(.79))+.21*(1.-exp(-high/.21));
    vec3 huePreserved=c*(max(max(soft.r,soft.g),soft.b)/brightest);
    return mix(soft,huePreserved,.47*(1.-blue));
}
