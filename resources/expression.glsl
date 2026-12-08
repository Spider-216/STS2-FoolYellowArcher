// Local eye/mouth shading only. Geometry, silhouette, alpha and neck are unchanged.
uniform vec4 expression_pose;
vec4 focus_eye(vec4 c,vec2 p,vec4 eye,float innerSign){
 vec2 q=(p-eye.xy)/eye.zw;float amount=expression_pose.y;
 float line=-.92+amount*(.76+.42*innerSign*q.x);
 float area=1.-smoothstep(.95,1.08,dot(q,q));
 float cover=(1.-smoothstep(line-.055,line+.055,q.y))*area*amount;
 vec3 skin=sample_head(vec2(eye.x-eye.z-12.+q.x*3.,p.y)).rgb;
 c.rgb=mix(c.rgb,skin,cover);
 float crease=exp(-pow((q.y-line)/.045,2.))*(1.-smoothstep(.76,1.,abs(q.x)))*amount*.45;
 c.rgb=mix(c.rgb,vec3(.29,.23,.10),crease);
 return c;
}
vec4 rig_color(vec2 p,vec3 pose){
 vec4 c=neutral_rig_color(p,vec3(pose.xy,max(pose.z,expression_pose.x)));
 if(dot(abs(expression_pose),vec4(1.))<.0001)return c;
 c=focus_eye(c,p,vec4(157.,106.,32.,31.),1.);
 c=focus_eye(c,p,vec4(290.,103.,12.,30.),-1.);
 // Remove the neutral mouth with a nearby clean painted pigment patch.
 vec2 m=p-vec2(245.,152.);vec2 area=m/vec2(38.,24.);
 float mask=1.-smoothstep(.76,1.,dot(area,area));
 vec3 skin=sample_head(vec2(p.x,136.+m.y*.12)).rgb;
 c.rgb=mix(c.rgb,skin,mask);
 float opening=expression_pose.w,curve=expression_pose.z;
 float nx=m.x/(25.-6.*opening);
 float center=curve*7.*(1.-min(1.,nx*nx));
 float ny=(m.y-center)/(2.1+12.*opening);
 float shape=1.-smoothstep(.88,1.08,nx*nx+ny*ny);
 vec3 ink=sample_head(vec2(250.,153.)).rgb;
 c.rgb=mix(c.rgb,ink,shape*mask);
 // A muted warm lower-mouth accent stays inside the opening.
 float tongue=(1.-smoothstep(.76,1.,pow(m.x/11.,2.)+pow((m.y-center-6.*opening)/4.,2.)))*smoothstep(.4,.8,opening);
 c.rgb=mix(c.rgb,vec3(.49,.30,.16),tongue*shape*mask*.6);
 return c;
}
