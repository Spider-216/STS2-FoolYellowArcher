using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
namespace FoolYellowArcher;

public static class HandColor
{
    static JsonElement Config {get {using var d=JsonDocument.Parse(HeadOnlySkin.Embedded("hand-color.json"));return d.RootElement.Clone();}}
    public static Vector3 Tint {get {var q=Config.GetProperty("rgb_multiplier");return new(q[0].GetSingle(),q[1].GetSingle(),q[2].GetSingle());}}
    // Original pale skin is low-saturation cream; gold cloth and green/blue cloth are excluded.
    public const string Common=@"float rest_left(vec2 p){bool inside=false;if(((329.000>p.y)!=(325.000>p.y))&&p.x<(12.000)*(p.y-329.000)/(-4.000)+145.000)inside=!inside;if(((325.000>p.y)!=(333.000>p.y))&&p.x<(6.000)*(p.y-325.000)/(8.000)+157.000)inside=!inside;if(((333.000>p.y)!=(368.000>p.y))&&p.x<(3.000)*(p.y-333.000)/(35.000)+163.000)inside=!inside;if(((368.000>p.y)!=(378.000>p.y))&&p.x<(-9.000)*(p.y-368.000)/(10.000)+166.000)inside=!inside;if(((378.000>p.y)!=(375.000>p.y))&&p.x<(-16.000)*(p.y-378.000)/(-3.000)+157.000)inside=!inside;if(((375.000>p.y)!=(358.000>p.y))&&p.x<(-6.000)*(p.y-375.000)/(-17.000)+141.000)inside=!inside;if(((358.000>p.y)!=(342.000>p.y))&&p.x<(1.000)*(p.y-358.000)/(-16.000)+135.000)inside=!inside;if(((342.000>p.y)!=(329.000>p.y))&&p.x<(9.000)*(p.y-342.000)/(-13.000)+136.000)inside=!inside;return inside?1.:0.;}float rest_right(vec2 p){bool inside=false;if(((297.000>p.y)!=(293.000>p.y))&&p.x<(16.000)*(p.y-297.000)/(-4.000)+260.000)inside=!inside;if(((293.000>p.y)!=(293.000>p.y))&&p.x<(25.000)*(p.y-293.000)/(0.000+.000001)+276.000)inside=!inside;if(((293.000>p.y)!=(317.000>p.y))&&p.x<(0.000)*(p.y-293.000)/(24.000)+301.000)inside=!inside;if(((317.000>p.y)!=(331.000>p.y))&&p.x<(-7.000)*(p.y-317.000)/(14.000)+301.000)inside=!inside;if(((331.000>p.y)!=(338.000>p.y))&&p.x<(-13.000)*(p.y-331.000)/(7.000)+294.000)inside=!inside;if(((338.000>p.y)!=(333.000>p.y))&&p.x<(-14.000)*(p.y-338.000)/(-5.000)+281.000)inside=!inside;if(((333.000>p.y)!=(322.000>p.y))&&p.x<(-13.000)*(p.y-333.000)/(-11.000)+267.000)inside=!inside;if(((322.000>p.y)!=(310.000>p.y))&&p.x<(-3.000)*(p.y-322.000)/(-12.000)+254.000)inside=!inside;if(((310.000>p.y)!=(297.000>p.y))&&p.x<(9.000)*(p.y-310.000)/(-13.000)+251.000)inside=!inside;return inside?1.:0.;}float cream_mask(vec3 c){float r=max(c.r,.001);return smoothstep(.37,.48,c.b/r)*smoothstep(.88,.92,c.g/r)*(1.-smoothstep(1.05,1.18,c.g/r));}";
    public static List<Node2D> Attach(Node2D source,string profile)
    {
        var result=new List<Node2D>();
        var material=new ShaderMaterial{Shader=new Shader{Code="shader_type canvas_item;\n"+Common+@"
uniform vec3 hand_tint;uniform int hand_profile;varying vec4 original_color;
void vertex(){original_color=COLOR;}
void fragment(){vec4 c=texture(TEXTURE,UV);vec2 p=UV*vec2(5188.,1686.);float amount=1.;if(hand_profile==1)amount=step(p.x,942.)*step(p.y,1213.)*cream_mask(c.rgb);if(hand_profile==2)amount=step(p.x,1710.)*step(p.y,445.)*cream_mask(c.rgb);c.rgb*=mix(vec3(1.),hand_tint,amount);COLOR=c*original_color;}"}};
        material.SetShaderParameter("hand_tint",Tint);
        var slots=profile=="combat"?new[]{"l_hand_a","r_hand"}:new[]{"l_arm","r_sleeve"};
        foreach(var slot in slots){
            var n=ClassDB.Instantiate("SpineSlotNode").As<Node2D>();n.Name="NaifrogHandColor_"+slot;n.Set("slot_name",slot);source.AddChild(n);
            var own=(ShaderMaterial)material.Duplicate();own.SetShaderParameter("hand_profile",profile=="combat"?0:slot=="l_arm"?1:2);n.Call("set_normal_material",own);result.Add(n);
        }
        return result;
    }
}
