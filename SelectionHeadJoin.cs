using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;

namespace FoolYellowArcher;

// One continuous surface: the complete crown follows the head bone, while the
// neck edge follows the native animated contact vertices at the scarf opening.
public partial class SelectionHeadJoin : Node
{
    record Influence(string Bone,float X,float Y,float Weight,int Deform);
    record Contact(int A,int B,float T);
    Influence[][] _influences=[];
    Contact[] _contacts=[];
    readonly Dictionary<string,MegaBone> _bones=[];
    MegaSprite _sprite=null!;
    MegaSkeleton _skeleton=null!;
    GodotObject _slot=null!;
    Transform2D _crownLocal;
    Node2D _source=null!;
    bool _built;
    public MeshInstance2D Surface {get;private set;}=null!;
    public ShaderMaterial Material {get;private set;}=null!;
    public ShaderMaterial? CollarFill {get;set;}
    public Vector2[] CollarPoints {get;private set;}=[];
    public Transform2D CrownTransform {get;private set;}
    public int NativeDeformCount {get;private set;}
    public const int Columns=32,Rows=40;
    public void Build(Node2D source,Node2D insertion,ImageTexture texture)
    {
        _source=source;_sprite=new MegaSprite(source);_skeleton=_sprite.GetSkeleton()!;
        _slot=_skeleton.BoundObject.Call("find_slot","head").AsGodotObject();
        using var doc=JsonDocument.Parse(HeadOnlySkin.Embedded("selection-join.json"));var cfg=doc.RootElement;
        _influences=cfg.GetProperty("vertices").EnumerateArray().Select(v=>v.EnumerateArray().Select(x=>new Influence(x.GetProperty("bone").GetString()!,x.GetProperty("x").GetSingle(),x.GetProperty("y").GetSingle(),x.GetProperty("weight").GetSingle(),x.GetProperty("deform").GetInt32())).ToArray()).ToArray();
        _contacts=cfg.GetProperty("collar").EnumerateArray().Select(x=>new Contact(x.GetProperty("a").GetInt32(),x.GetProperty("b").GetInt32(),x.GetProperty("t").GetSingle())).ToArray();
        foreach(var name in _influences.SelectMany(x=>x).Select(x=>x.Bone).Append("head").Distinct())_bones.Add(name,_skeleton.FindBone(name)??throw new Exception("Missing selection bone "+name));
        var matrix=cfg.GetProperty("crown_head_local").EnumerateArray().Select(x=>x.GetSingle()).ToArray();
        _crownLocal=new Transform2D(new Vector2(matrix[0],matrix[1]),new Vector2(matrix[2],matrix[3]),new Vector2(matrix[4],matrix[5]));
        Material=new ShaderMaterial{Shader=new Shader{Code=@"
shader_type canvas_item;
uniform sampler2D neutral_head:filter_linear,repeat_disable;
uniform vec3 crown_x;uniform vec3 crown_y;
uniform vec2 collar_points[33];
uniform float debug_mode=0.;
varying vec4 tint;
void vertex(){
    tint=COLOR;
    vec3 p=vec3(VERTEX,1.);
    vec2 crown=vec2(dot(crown_x,p),dot(crown_y,p));
    float k=clamp(UV.x,0.,1.)*32.;int i=min(int(floor(k)),31);
    vec2 base=mix(collar_points[i],collar_points[i+1],k-float(i));
    vec3 cut_pixel=vec3(VERTEX.x,190.,1.);
    vec2 cut=vec2(dot(crown_x,cut_pixel),dot(crown_y,cut_pixel));
    VERTEX=VERTEX.y<=190.?crown:mix(cut,base,(VERTEX.y-190.)/119.);
}
void fragment(){
    vec2 sample_uv=UV;
    float lower=smoothstep(.74,.98,UV.y);
    sample_uv.y=mix(UV.y,min(UV.y,.935),lower);
    sample_uv.x=mix(UV.x,clamp(UV.x,.04,.96),lower);
    vec4 c=texture(neutral_head,sample_uv);
    c.rgb*=mix(1.,.76,smoothstep(.67,1.,UV.y));
    c.a*=1.-smoothstep(.9975,1.,UV.y);
    if(debug_mode>.5)c.a=0.;
    COLOR=c*tint;
}"}};
        Material.SetShaderParameter("neutral_head",texture);
        var vtx=new Vector3[(Columns+1)*(Rows+1)];var uv=new Vector2[vtx.Length];var triangles=new int[Columns*Rows*6];int n=0;
        for(int y=0;y<=Rows;y++)for(int x=0;x<=Columns;x++){
            int i=y*(Columns+1)+x;uv[i]=new Vector2(x/(float)Columns,y/(float)Rows);vtx[i]=new Vector3(uv[i].X*311,uv[i].Y*309,0);
            if(x<Columns&&y<Rows){triangles[n++]=i;triangles[n++]=i+1;triangles[n++]=i+Columns+1;triangles[n++]=i+1;triangles[n++]=i+Columns+2;triangles[n++]=i+Columns+1;}
        }
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);arrays[(int)Mesh.ArrayType.Vertex]=vtx;arrays[(int)Mesh.ArrayType.TexUV]=uv;arrays[(int)Mesh.ArrayType.Index]=triangles;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        Surface=new MeshInstance2D{Name="NaifrogJoinedHeadNeck",Mesh=mesh,Texture=texture,Material=Material,TextureFilter=CanvasItem.TextureFilterEnum.Linear};insertion.AddChild(Surface);
        _built=true;UpdateSurface();
    }
    Transform2D BoneMatrix(MegaBone bone)
    {
        float R(string key)=>bone.BoundObject.Call(key).AsSingle();
        try{return new Transform2D(new Vector2(R("get_a"),R("get_c")),new Vector2(R("get_b"),R("get_d")),new Vector2(R("get_world_x"),R("get_world_y")));}
        finally{GC.KeepAlive(bone);GC.KeepAlive(_skeleton);GC.KeepAlive(_sprite);}
    }
    void UpdateSurface()
    {
        var matrices=_bones.ToDictionary(x=>x.Key,x=>BoneMatrix(x.Value));
        var deform=_slot.Call("get_deform").AsGodotArray();NativeDeformCount=deform.Count;
        var world=new Vector2[_influences.Length];
        for(int i=0;i<world.Length;i++)foreach(var influence in _influences[i]){
            float x=influence.X,y=influence.Y;
            if(deform.Count>influence.Deform+1){x+=deform[influence.Deform].AsSingle();y+=deform[influence.Deform+1].AsSingle();}
            world[i]+=(matrices[influence.Bone]*new Vector2(x,y))*influence.Weight;
        }
        CollarPoints=_contacts.Select(c=>world[c.A].Lerp(world[c.B],c.T)).ToArray();
        CrownTransform=matrices["head"]*_crownLocal;
        Material.SetShaderParameter("crown_x",new Vector3(CrownTransform.X.X,CrownTransform.Y.X,CrownTransform.Origin.X));
        Material.SetShaderParameter("crown_y",new Vector3(CrownTransform.X.Y,CrownTransform.Y.Y,CrownTransform.Origin.Y));
        Material.SetShaderParameter("collar_points",CollarPoints);
        if(CollarFill!=null){
            var inv=CrownTransform.AffineInverse();
            CollarFill.SetShaderParameter("head_inv_x",new Vector3(inv.X.X,inv.Y.X,inv.Origin.X));
            CollarFill.SetShaderParameter("head_inv_y",new Vector3(inv.X.Y,inv.Y.Y,inv.Origin.Y));
        }
        Surface.GlobalTransform=_source.GlobalTransform;
        GC.KeepAlive(_slot);GC.KeepAlive(_skeleton);GC.KeepAlive(_sprite);
    }
    public Vector2 SurfacePoint(Vector2 pixel)
    {
        float k=Math.Clamp(pixel.X/311,0,1)*32;int i=Math.Min((int)Math.Floor(k),31);
        var edge=CollarPoints[i].Lerp(CollarPoints[i+1],k-i);
        if(pixel.Y<=190)return CrownTransform*pixel;
        float t=Math.Clamp((pixel.Y-190)/119,0,1);
        return (CrownTransform*new Vector2(pixel.X,190)).Lerp(edge,t);
    }
    public override void _Process(double delta){if(_built&&_source.IsVisibleInTree())UpdateSurface();}
    public override void _ExitTree(){if(IsInstanceValid(Surface))Surface.QueueFree();}
}
