// Shared by WebGL and Godot. Coordinates refer to the neutral 311x309 crop.
vec2 deform_head(vec2 p,vec3 pose){
 float nx=(p.x-155.5)/145.0,ny=(p.y-125.0)/185.0;
 float depth=92.0*sqrt(max(0.0,1.0-nx*nx))*sqrt(max(0.0,1.0-ny*ny));
 float neck=1.0-smoothstep(190.0,300.0,p.y);
 float yaw=pose.x*.01745329252,pitch=pose.y*.01745329252;
 return p+neck*vec2((p.x-155.5)*(cos(yaw)-1.0)+depth*sin(yaw),depth*sin(pitch));
}
vec4 lid_eye(vec4 color,vec2 p,vec4 eye,float amount){
 if(amount<.0001)return color;
 vec2 q=(p-eye.xy)/eye.zw;
 float area=1.0-smoothstep(1.0,1.12,dot(q,q));
 float upper=-1.1+1.26*amount+.12*q.x*q.x;
 float lower=1.1-.94*amount+.12*q.x*q.x;
 float feather=.055;
 float cover=max(1.0-smoothstep(upper-feather,upper+feather,q.y),smoothstep(lower-feather,lower+feather,q.y));
 cover*=area*smoothstep(0.0,.12,amount);
 vec2 skin=vec2(eye.x-eye.z-12.0+(p.x-eye.x)*.12,p.y);
 vec3 pigment=sample_head(skin).rgb*.7+sample_head(vec2(min(p.x,250.0),eye.y-eye.w-9.0)).rgb*.3;
 color.rgb=mix(color.rgb,pigment,cover);
 float crease=exp(-pow((q.y-upper)/.045,2.0))*(1.0-smoothstep(.85,1.06,abs(q.x)))*smoothstep(.15,.9,amount);
 color.rgb=mix(color.rgb,vec3(.25,.23,.075),crease*.85);
 return color;
}
vec4 rig_color(vec2 p,vec3 pose){
 vec4 c=sample_head(p);
 c=lid_eye(c,p,vec4(157.0,106.0,32.0,31.0),pose.z);
 c=lid_eye(c,p,vec4(290.0,103.0,12.0,30.0),pose.z);
 if(c.a<.015)c=vec4(0.0);
 return c;
}
