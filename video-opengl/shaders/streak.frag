in vec2 local;
flat in float alpha;
out vec4 frag;
void main(){
    frag=vec4(vec3(1.21,.77,.48)+flash()*.35,alpha*sat(1.-dot(local,local)));
}
