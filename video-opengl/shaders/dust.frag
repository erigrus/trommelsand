in vec4 col;
out vec4 frag;
void main(){vec2 q=gl_PointCoord*2.-1.;frag=vec4(col.rgb,col.a*pow(sat(1.-dot(q,q)),2.));}
