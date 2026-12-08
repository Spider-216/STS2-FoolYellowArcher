using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;

namespace FoolYellowArcher;

// Continuous independent head/neck surface anchored to the actual native collar.
// The original skeleton, mesh deformation, draw order, track and particles continue.
public partial class NativeSelectSkin : Node
{
    public ImageTexture HeadTexture => HeadOnlySkin.GetTexture("left_3q");
    public ShaderMaterial CollarFillMaterial {get;private set;}=null!;
    public SelectionHeadJoin JoinedHead {get;private set;}=null!;
    public Node2D Source {get;private set;}=null!;
    public List<Node2D> SlotOverrides {get;}=[];
    readonly List<(CanvasItem node,bool visible)> _eyeGlows=[];
    public ShaderMaterial HeadMaterial {get;private set;}=null!;
    public Vector3 HandTint=>new(.48f,.45f,.39f);
    public float AttachTrackTime {get;private set;}
    public float TrackTimeAfterAttach {get;private set;}
    public static void Attach(Node2D original)
    {
        if(original.HasNode("NaifrogNativeSelect"))return;
        var skin=new NativeSelectSkin{Name="NaifrogNativeSelect"};original.AddChild(skin);
        try{skin.Build(original);}catch{skin.Free();throw;}
    }
    Node2D Override(string slot,ShaderMaterial material)
    {
        var node=ClassDB.Instantiate("SpineSlotNode").As<Node2D>();
        node.Name="NaifrogSelectSlot_"+slot;node.Set("slot_name",slot);
        Source.AddChild(node);SlotOverrides.Add(node);
        node.Call("set_normal_material",material);return node;
    }
    void Build(Node2D source)
    {
        Source=source;
        var sprite=new MegaSprite(source);
        AttachTrackTime=sprite.GetAnimationState()!.GetCurrent(0)!.GetTrackTime();
        var hidden=new ShaderMaterial{Shader=new Shader{Code="shader_type canvas_item; void fragment(){COLOR=vec4(0.);}"}};
        var insertion=Override("head",hidden);
        foreach(var slot in new[]{"bell_1","bell_2"})Override(slot,hidden);
        CollarFillMaterial=CreateCollarFill();Override("shawl",CollarFillMaterial);
        JoinedHead=new SelectionHeadJoin{Name="NaifrogSelectionJoin",CollarFill=CollarFillMaterial};source.AddChild(JoinedHead);
        JoinedHead.Build(source,insertion,HeadTexture);HeadMaterial=JoinedHead.Material;
        var hands=new ShaderMaterial{Shader=new Shader{Code="shader_type canvas_item;\n"+HandColor.Common+@"
uniform vec3 hand_tint;uniform int hand_profile;varying vec4 slot_color;
void vertex(){slot_color=COLOR;}
void fragment(){
    vec4 c=texture(TEXTURE,UV);vec2 p=UV*vec2(5188.,1686.);
    float region=hand_profile==1?step(p.x,942.)*step(p.y,1213.):step(p.x,1710.)*step(p.y,445.);
    c.rgb*=mix(vec3(1.),hand_tint,region*cream_mask(c.rgb));
    COLOR=c*slot_color;
}"}};
        hands.SetShaderParameter("hand_tint",HandTint);
        foreach(var slot in new[]{"l_arm","r_sleeve"}){
            var material=(ShaderMaterial)hands.Duplicate();
            material.SetShaderParameter("hand_profile",slot=="l_arm"?1:2);
            Override(slot,material);
        }
        foreach(var child in source.GetChildren())
            if(child is CanvasItem visual&&child.GetClass()=="SpineBoneNode"&&child.Get("bone_name").AsString() is "eye1" or "eye2"){
                _eyeGlows.Add((visual,visual.Visible));visual.Hide();
            }
        TrackTimeAfterAttach=sprite.GetAnimationState()!.GetCurrent(0)!.GetTrackTime();
    }
    ShaderMaterial CreateCollarFill()
    {
        var material=new ShaderMaterial{Shader=new Shader{Code=@"
shader_type canvas_item;
uniform sampler2D neutral_head:filter_linear,repeat_disable;
uniform vec3 head_inv_x;uniform vec3 head_inv_y;
uniform vec2 opening[18];uniform float right_edge[19];uniform bool fill_enabled=true;
varying vec2 source_point;varying vec4 slot_color;
void vertex(){source_point=VERTEX;slot_color=COLOR;}
void fragment(){
    vec4 cloth=texture(TEXTURE,UV);
    vec2 p=UV*vec2(5188.,1686.)-vec2(3613.,350.);
    bool inside=false;float distance_to_edge=10000.;
    for(int i=0;i<18;i++){
        vec2 a=opening[i],b=opening[(i+1)%18],ab=b-a;
        float t=clamp(dot(p-a,ab)/dot(ab,ab),0.,1.);
        distance_to_edge=min(distance_to_edge,length(p-(a+t*ab)));
        if((a.y>p.y)!=(b.y>p.y)){
            if(p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
        }
    }
    float mask=smoothstep(-1.2,1.2,(inside?1.:-1.)*distance_to_edge);
    vec3 native=vec3(source_point,1.);
    vec2 head_pixel=vec2(dot(head_inv_x,native),dot(head_inv_y,native));
    float sy=clamp(head_pixel.y,100.,280.);
    float row=(sy-100.)/10.;int ri=min(int(floor(row)),17);
    float sx=mix(right_edge[ri],right_edge[ri+1],row-float(ri));
    vec2 skin_uv=vec2(sx,sy)/vec2(311.,309.);
    vec3 skin=texture(neutral_head,skin_uv).rgb;
    float shade=mix(1.,.76,smoothstep(.67,1.,sy/309.));
    shade*=mix(.98,1.,smoothstep(0.,4.,distance_to_edge));
    if(fill_enabled)cloth.rgb=mix(cloth.rgb,skin*shade,mask);
    COLOR=cloth*slot_color;
}"}};
        material.SetShaderParameter("neutral_head",HeadTexture);
        material.SetShaderParameter("right_edge",new float[]{251,257,260,263,265,266,268,267,266,267,268,270,274,273,279,286,287,295,290});
        material.SetShaderParameter("opening",new Vector2[]{
            new(295,-8),new(438,-8),new(556,12),new(586,40),new(577,83),new(565,125),
            new(549,170),new(525,215),new(493,251),new(451,280),new(410,302),new(372,292),
            new(325,273),new(290,242),new(267,199),new(254,152),new(250,103),new(259,52)});
        return material;
    }
    public override void _ExitTree()
    {
        if(IsInstanceValid(JoinedHead))JoinedHead.QueueFree();
        foreach(var node in SlotOverrides)if(IsInstanceValid(node))node.QueueFree();SlotOverrides.Clear();
        foreach(var (node,visible) in _eyeGlows)if(IsInstanceValid(node))node.Visible=visible;
        _eyeGlows.Clear();
    }
}
