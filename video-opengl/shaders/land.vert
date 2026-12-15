out vec3 world;
flat out float material;
void main(){
int g=int(u[63].z);
vec2 p=vec2(gl_VertexID%(g+1),gl_VertexID/(g+1))/float(g)*2.-1.;
float scale=clamp(.17*extent,.86,23.);
vec2 center=mix(eye.xz,aim.xz,.56);
vec2 x=center+scale*sinh(p*asinh(460./scale));
// Far field uses a fixed world grid. Avoid a camera-dependent jump in elevation
// at long range, where the main grid would be very coarse.
if(u[9].w>1.5){
    float spacing=640./float(g);
    x=round((eye.xz+forward.xz*48.)/spacing)*spacing+320.*p;
}
world=vec3(x.x,ground(x)+rings(x).x,x.y);
material=0.;gl_Position=project(world);}
