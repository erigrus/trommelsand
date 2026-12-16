layout(binding=2) uniform sampler2D title;
layout(binding=6) uniform sampler2D volume;
in vec2 uv;
out vec4 frag;
void main(){
vec2 p=vec2(uv.x,1.-uv.y),q=(p-.5)*vec2(1.77778,1.);
float grain=hash(gl_FragCoord.xy+floor(T*25.)*vec2(3.21,1.43));
float s=storm();
vec2 co=refractHeat(p,distanceZ(p));
float z=distanceZ(co);
vec3 c=focusAt(co,z);
float ao=ambientVisibility(co,z);
c*=mix(ao,1.,smoothstep(.65,1.15,luminance(c))*.84);
vec3 nearGlow=textureLod(image,co,3.3).rgb;
vec3 glow=textureLod(image,co,4.7).rgb*.5+textureLod(image,co,6.).rgb*.32+textureLod(image,co,7.).rgb*.18;
float halation=max(0.,luminance(nearGlow)-.69)*.71+max(0.,luminance(glow)-.73)*.29;
c+=vec3(.39,.115,.045)*halation*(1.-smoothstep(.42,.91,luminance(c)))*(1.-night());
c+=max(glow-.57,vec3(0))*.13+glow*.028;
c=mix(c,glow,.034+s*.14);
c+=anamorphic(p);
if(S>=43 && S<=48){
    vec4 dust=texture(volume,p);
    c=dust.rgb+dust.a*c;
}
c=grade(c);
c*=1.-.177*dot(q,q);
if(T>10.45&&T<16.3){
    vec2 mark=vec2(uv.x,(uv.y-.068)*3.);
    float ink=textureLod(title,mark,0.).r*step(0.,mark.y)*step(mark.y,.64);
    float settle=1.-smoothstep(.0,.32,abs(titleFlight(mark)));
    c=mix(c,vec3(1.,.877,.646),ink*settle);
}
if(S==57){vec2 r=vec2(uv.x,(uv.y-.236)*3.+.81);
float txt=textureLod(title,r,0.).r*step(.64,r.y)*smoothstep(315.,316.73,T);
c=mix(c,vec3(.071,.058,.094),txt);}
c+=(grain-.5)*.032;
c*=smoothstep(.0,1.82,T);
if(T>=282.80&&T<283.64)c=vec3(0);
c*=1.-smoothstep(319.,321.32,T);
frag=vec4(c,u[45].w);}
