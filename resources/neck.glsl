// Head is driven by the original head bone. Its neck root follows the torso.
vec2 joined_head(vec2 p){
 vec2 head=deform_head(p,rigPose);
 vec3 v=vec3(p+vec2(0.0,32.0*smoothstep(195.0,300.0,p.y)),1.0);vec2 neck=vec2(dot(joinX,v),dot(joinY,v));
 return mix(head,neck,smoothstep(165.0,285.0,p.y));
}
// Project a fragment on the actual animated shawl back onto the head surface.
vec2 head_source(vec2 target){
 vec2 p=target;
 for(int i=0;i<5;i++){
  vec2 f=joined_head(p),x=(joined_head(p+vec2(.5,0.0))-f)*2.0,y=(joined_head(p+vec2(0.0,.5))-f)*2.0;
  float det=x.x*y.y-x.y*y.x;
  if(abs(det)<.03)break;
  vec2 e=f-target;
  if(dot(e,e)<.0025)break;
  vec2 step=vec2(y.y*e.x-y.x*e.y,-x.y*e.x+x.x*e.y)/det;
  p-=clamp(step,vec2(-65.0),vec2(65.0));
 }
 return p;
}
// The original shawl painting has a flat dark opening and a textured front lip.
// Remove only opening pixels occupied by the neck; every foreground fold stays.
float inner_opening(vec4 cloth,vec2 atlasUV){
 vec4 r=atlasUV.x<.6?vec4(157.0,340.0,156.0,78.0):vec4(441.0,778.0,167.0,79.0);
 vec2 p=vec2(1.0-(atlasUV.y*1032.0-r.y)/r.z,(atlasUV.x*570.0-r.x)/r.w);
 float edge=atlasUV.x<.6?profile_shawl(p.x):profile_shawl_b(p.x);
 return edge<.001?0.0:1.0-smoothstep(edge-.006,edge+.006,p.y);
}
float neck_alpha(vec2 target){
 vec2 p=head_source(target);
 if(p.x<0.0||p.x>311.0||p.y<0.0||p.y>309.0)return 0.0;
 if(length(joined_head(p)-target)>1.0)return 0.0;
 return sample_head(p).a;
}
