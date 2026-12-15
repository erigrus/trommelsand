// A world-space streak is a projected segment of a grain's flight during the
// shutter interval. Its length and orientation respond to camera foreshortening.
out vec2 local;
flat out float alpha;
void main(){
    int idx=gl_VertexID/6, corner=gl_VertexID%6;
    vec2 cell=vec2(idx%173,idx/173);
    vec3 seed=vec3(hash(cell),hash(cell+14.),hash(cell+31.));
    float size=hash(cell+42.);
    vec3 span=vec3(48.,27.,45.);
    vec3 origin=seed*span+windAxis()*(T-236.36)*(19.+12.*size);
    vec3 rel=mod(origin-eye+.5*span,span)-.5*span;
    vec3 w=eye+rel;
    float fade=1.-smoothstep(.33,.5,max(max(abs(rel.x/span.x),abs(rel.y/span.y)),abs(rel.z/span.z)));
    alpha=fade*smoothstep(-14.,3.,w.x-stormFront())*.80*(.42+size);
    vec4 A=project(w);
    vec4 B=project(w+windAxis()*(.52+1.12*size));
    if(min(A.w,B.w)<.94||alpha<.004){gl_Position=vec4(3,3,3,1);return;}
    vec2 delta=(B.xy/B.w-A.xy/A.w)*res;
    vec2 normal=normalize(vec2(-delta.y,delta.x)+vec2(.0001));
    float end=(corner==1||corner==2||corner==4)?1.:0.;
    float side=(corner==0||corner==1||corner==3)?-1.:1.;
    local=vec2(end*2.-1.,side);
    vec4 projected=mix(A,B,end);
    projected.xy+=normal*side*projected.w*(1.24+size*1.17)/res;
    gl_Position=projected;
}
