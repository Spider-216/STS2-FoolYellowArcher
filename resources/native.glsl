// Original live 2D head-bone affine motion; painted front/back on original attachment frames.
uniform vec3 hurt_x;uniform vec3 hurt_y;uniform vec3 hurt_inv_x;uniform vec3 hurt_inv_y;uniform float hurt_back;uniform float hurt_pass;uniform vec2 hurt_pivot;uniform vec4 hurt_crown;uniform vec2 hurt_neck_cut;
vec2 hurt_vertex(vec2 joined){
 if(hurt_pass!=2.0)return joined;
 return vec2(dot(hurt_x,vec3(joined,1.)),dot(hurt_y,vec3(joined,1.)));
}
float hurt_alpha(vec2 source){
 if(hurt_pass==1.0)return smoothstep(hurt_neck_cut.x,hurt_neck_cut.y,source.y)*(1.-smoothstep(35.,50.,abs(source.x-hurt_pivot.x)));
 if(hurt_pass==2.0){vec2 q=(source-hurt_crown.xy)/hurt_crown.zw;return 1.-smoothstep(.97,1.03,dot(q,q));}
 return 1.;
}
vec4 turn_color(vec2 source){
 vec4 c=rig_color(source,rigPose);
 if(hurt_back>.5)c.rgb=sample_head(vec2(70.+source.x*.15,50.+source.y*.55)).rgb;
 return c;
}

// The scarf opening must follow the pixels actually drawn, including the squeezed frame.
float contact_alpha(vec2 target){
 if(hurt_pass==0.0)return neck_alpha(target);
 vec2 p=head_source(target);
 float neck=0.;
 if(p.x>=0.&&p.x<=311.&&p.y>=0.&&p.y<=309.&&length(joined_head(p)-target)<1.)
  neck=sample_head(p).a*smoothstep(hurt_neck_cut.x,hurt_neck_cut.y,p.y)*(1.-smoothstep(35.,50.,abs(p.x-hurt_pivot.x)));
 float head=0.;
 {
  vec2 q=vec2(dot(hurt_inv_x,vec3(target,1.)),dot(hurt_inv_y,vec3(target,1.)));
  vec2 h=head_source(q);
  if(h.x>=0.&&h.x<=311.&&h.y>=0.&&h.y<=309.&&length(joined_head(h)-q)<1.){
   vec2 n=(h-hurt_crown.xy)/hurt_crown.zw;
   head=sample_head(h).a*(1.-smoothstep(.97,1.03,dot(n,n)));
  }
 }
 return max(neck,head);
}
