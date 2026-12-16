layout(binding=2) uniform sampler2D title;
out vec4 col;

void main(){
    // Each covered texel has a permanent identity. Grain paths are independent
    // of output resolution, frame order and the two shutter samples.
    ivec2 pixel=ivec2(gl_VertexID%3840,gl_VertexID/3840);
    float coverage=texelFetch(title,pixel,0).r;
    if(coverage<.01){gl_Position=vec4(3,3,3,1);return;}
    vec2 mark=(vec2(pixel)+.5)/vec2(textureSize(title,0));
    float flight=titleFlight(mark);
    vec2 seed=vec2(pixel);
    float a=hash(seed+3.), b=hash(seed+71.), c=hash(seed+45.);
    float age=abs(flight)*(.84+.32*a);
    float spread=1.-exp(-1.3*age);
    float drift=age*spread;
    vec2 pos=vec2(mark.x,.068+mark.y/3.);
    // A broad gust carries the name from left to right. Smaller curls and
    // variations in grain mass separate the leading edge from the fine trail.
    pos.x+=sign(flight)*drift*(.052+.157*b*b);
    float curl=sin(14.*mark.x+6.*mark.y+flight*2.15+1.25*b);
    pos.y+=spread*(.034*curl+.047*(c-.5))+.014*drift*(2.*a-1.)
           -.018*max(flight,0.)*spread;
    float life=flight<0.?3.36:2.44;
    float alpha=smoothstep(.0,.32,abs(flight))*(1.-smoothstep(.19,1.,age/life));
    alpha*=smoothstep(8.04,8.94,T)*(1.-smoothstep(16.76,17.38,T));
    gl_Position=vec4(pos.x*2.-1.,1.-pos.y*2.,0.,1.);
    gl_PointSize=max(1.,(2.1+3.1*c*c)*res.y/1080.);
    col=vec4(mix(vec3(.95,.60,.29),vec3(1.38,1.18,.81),a),coverage*alpha*(.53+.42*b));
}
