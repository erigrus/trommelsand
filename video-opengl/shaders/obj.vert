layout(location=0) in vec4 pos;
out vec3 world;
flat out float material;
void main(){material=pos.w;world=pos.xyz;gl_Position=project(world);}
