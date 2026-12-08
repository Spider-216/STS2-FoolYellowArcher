shader_type canvas_item;
render_mode unshaded;
uniform float art_size;
uniform float phase;
varying vec4 original_tint;
float gauss(vec2 p,vec2 center,vec2 spread){vec2 d=(p-center)/spread;return exp(-dot(d,d));}
void vertex(){
    original_tint=COLOR;
    float q=6.283185307179586*phase/6.;
    float breathe=sin(2.*q),sway=sin(q),cloth=sin(2.*q+.7);
    float fixed_weight=1.-smoothstep(.64,.82,UV.y),head=1.-smoothstep(.23,.34,UV.y);
    float chest=gauss(UV,vec2(.51,.47),vec2(.36,.27));
    float scarf=gauss(UV,vec2(.48,.36),vec2(.28,.09));
    float cape=gauss(UV,vec2(.23,.49),vec2(.13,.20));
    vec2 p=UV;
    p.x+=fixed_weight*(sway*.006+chest*(UV.x-.5)*breathe*.012);
    p.y-=fixed_weight*(.0065*breathe+chest*.0025*breathe);
    p.x+=head*(.29-UV.y)*sin(q+.3)*.026;
    p.y+=head*(UV.x-.52)*sin(q+.3)*.016;
    p.x+=fixed_weight*(scarf*.004*cloth+cape*.009*sin(q+.8));
    p.y+=fixed_weight*(scarf*.002*cos(2.*q+.7)+cape*.003*sin(q+1.4));
    VERTEX=p*art_size;
}
vec4 eyelid(sampler2D tex,vec4 c,vec2 uv,vec2 center,vec2 radius,float blink){
    vec2 d=(uv-center)/radius;
    float ellipse=1.-smoothstep(.94,1.03,length(d));
    float gap=1.-blink;
    float cover=smoothstep(gap-.04,gap+.04,abs(d.y))*ellipse*step(.001,blink);
    vec4 skin=texture(tex,vec2(center.x-radius.x*1.65,uv.y));
    c.rgb=mix(c.rgb,skin.rgb,cover);
    float line=(1.-smoothstep(.025,.065,abs(d.y)))*(1.-smoothstep(.70,.90,abs(d.x)))*smoothstep(.82,1.,blink);
    c.rgb=mix(c.rgb,vec3(.24,.22,.10),line);
    return c;
}
void fragment(){
    float d=min(abs(phase-1.5),abs(phase-4.5));
    float blink=d<.13?.5+.5*cos(3.141592653589793*d/.13):0.;
    vec4 c=texture(TEXTURE,UV);
    c=eyelid(TEXTURE,c,UV,vec2(656./1254.,171./1254.),vec2(38./1254.,40./1254.),blink);
    c=eyelid(TEXTURE,c,UV,vec2(795./1254.,138./1254.),vec2(20./1254.,39./1254.),blink);
    float fire=.5+.3*sin(phase*8.)+.2*sin(phase*13.);
    float facing=smoothstep(.25,.85,UV.x);
    c.rgb*=vec3(.88,.92,.78)+fire*facing*vec3(.015,.032,.0);
    COLOR=c*original_tint;
}
