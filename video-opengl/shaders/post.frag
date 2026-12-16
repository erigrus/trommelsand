layout(binding=0) uniform sampler2D image;
layout(binding=2) uniform sampler2D title;
layout(binding=6) uniform sampler2D volume;
in vec2 uv;
out vec4 frag;
void main(){
vec2 p=vec2(uv.x,1.-uv.y),q=(p-.5)*vec2(1.77778,1.);
float grain=hash(gl_FragCoord.xy+floor(T*25.)*vec2(3.21,1.43));
float n=night(),s=storm();
vec2 co=p;
if(S>=20&&S<=26)co.y+=.0032*(noise(p*vec2(82.,21.)+vec2(T*2.,-3.*T))-.5)*exp(-9.*abs(q.y))*(MID+.42);
// Each LOD 1 texel integrates four full-resolution scene samples.
vec3 c=textureLod(image,co,1.).rgb;
vec3 glow=textureLod(image,co,4.).rgb*.45+textureLod(image,co,6.).rgb*.32+textureLod(image,co,7.).rgb*.23;
c+=max(glow-.53,vec3(0))*.16+glow*.045;
c=mix(c,glow,.066+s*.17);
if(S>=43 && S<=48){
    vec4 dust=texture(volume,p);
    c=dust.rgb+dust.a*c;
}
c=(c-.4)*1.063+.4;
c*=1.-.235*dot(q,q);
if(T>10.45&&T<16.3){
    vec2 mark=vec2(uv.x,(uv.y-.068)*3.);
    float ink=textureLod(title,mark,0.).r*step(0.,mark.y)*step(mark.y,.64);
    float settle=1.-smoothstep(.0,.32,abs(titleFlight(mark)));
    c=mix(c,vec3(1.,.877,.646),ink*settle);
}
if(S==57){vec2 r=vec2(uv.x,(uv.y-.236)*3.+.81);
float txt=textureLod(title,r,0.).r*step(.64,r.y)*smoothstep(315.,316.73,T);
c=mix(c,vec3(.071,.058,.094),txt);}
c+=(grain-.5)*.043;
c*=smoothstep(.0,1.82,T);
if(T>=282.80&&T<283.64)c=vec3(0);
c*=1.-smoothstep(319.,321.32,T);
frag=vec4(c,.5);}
