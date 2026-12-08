using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
namespace FoolYellowArcher;

public partial class HeadOnlySkin : Node
{
    public Node2D Source { get; private set; }=null!;
    public Sprite2D Head { get; private set; }=null!;
    public List<Node2D> Overrides {get;}=[];
    public List<Node2D> HandOverrides {get;}=[];
    public string Profile {get;private set;}="";
    public string BoneName {get;private set;}="";
    MegaSprite _sprite=null!; MegaSkeleton _skeleton=null!; MegaBone _bone=null!;
    readonly List<(CanvasItem node,bool visible)> _eyeGlows=[];
    Transform2D _local; bool _built;
    ShaderMaterial? _collarMaterial;
    public Transform2D NeckJoin {get;private set;}
    public Transform2D HeadPixelTransform {get;private set;}
    public Node2D? CollarNode {get;private set;} MegaBone? _collarBone;ShaderMaterial? _contact;
    internal static byte[] Embedded(string name){using var s=typeof(HeadOnlySkin).Assembly.GetManifestResourceStream("fool_yellow_archer."+name)??throw new Exception(name);using var m=new MemoryStream();s.CopyTo(m);return m.ToArray();}
    static readonly Dictionary<string,ImageTexture> _textures=[];
    static JsonElement _configuration,_hurtConfiguration,_expressionConfiguration;
    public Vector4 FacePose {get;private set;}
    Vector4 _faceVelocity;
    ShaderMaterial? _crownContact;
    public float HurtFlip=>MathF.Sign(HurtTransform.Determinant());
    public Transform2D HurtTransform {get;private set;}=Transform2D.Identity;
    public bool HurtBack {get;private set;}
    public bool HurtActive {get;private set;}
    public MeshInstance2D CrownSurface {get;private set;}=null!;
    public MeshInstance2D Surface {get;private set;}=null!;
    public Vector3 RigPose {get;private set;}
    public float IdleLockBlend {get;private set;}
    float _idleVelocity;bool _idleReady;
    Vector3 _velocity;
    bool _poseReady;
    public Vector3? PoseOverride {get;set;}
    public static IReadOnlyCollection<string> AvailableViews {get {EnsureTextures();return _textures.Keys;}}
    public static ImageTexture Texture=>GetTexture("right_3q");
    public static ImageTexture GetTexture(string view){EnsureTextures();return _textures.TryGetValue(view,out var t)?t:throw new Exception("Unknown head view: "+view);}
    static void EnsureTextures(){
        if(_textures.Count>0)return;
        using var expressionDoc=JsonDocument.Parse(Embedded("expressions.json"));_expressionConfiguration=expressionDoc.RootElement.Clone();
        using var hurtDoc=JsonDocument.Parse(Embedded("hurt-roll.json"));_hurtConfiguration=hurtDoc.RootElement.Clone();
        using var doc=JsonDocument.Parse(Embedded("head-binding.json"));_configuration=doc.RootElement.Clone();using var im=new Image();
        if(im.LoadPngFromBuffer(Embedded("parts-v1.png"))!=Error.Ok)throw new Exception("Naifrog atlas decode");
        foreach(var view in _configuration.GetProperty("views").EnumerateObject()){
            var a=view.Value.GetProperty("region").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
            using var crop=im.GetRegion(new Rect2I(a[0],a[1],a[2],a[3]));_textures.Add(view.Name,ImageTexture.CreateFromImage(crop));
        }
    }
    static float Smooth(float x){x=Math.Clamp(x,0,1);return x*x*(3-2*x);}
    static float Curve(JsonElement keys,float t){
        int n=keys.GetArrayLength();if(t<=keys[0][0].GetSingle())return keys[0][1].GetSingle();
        float Slope(int j)=>j==0||j==n-1?0:(keys[j+1][1].GetSingle()-keys[j-1][1].GetSingle())/(keys[j+1][0].GetSingle()-keys[j-1][0].GetSingle());
        for(int i=1;i<n;i++)if(t<keys[i][0].GetSingle()){
            var a=keys[i-1];var b=keys[i];float h=b[0].GetSingle()-a[0].GetSingle(),u=(t-a[0].GetSingle())/h,u2=u*u,u3=u2*u;
            return (2*u3-3*u2+1)*a[1].GetSingle()+(u3-2*u2+u)*h*Slope(i-1)+(-2*u3+3*u2)*b[1].GetSingle()+(u3-u2)*h*Slope(i);
        }return keys[n-1][1].GetSingle();
    }
    public static Vector3 SamplePose(string name,float t,float duration){
        EnsureTextures();if(!_configuration.GetProperty("motion").TryGetProperty(name,out var q))return Vector3.Zero;
        if(q.TryGetProperty("loop",out var loop)&&loop.GetBoolean()&&duration>0)t=((t%duration)+duration)%duration;
        float phase=2*MathF.PI*t/Math.Max(duration,.001f),yaw=0,pitch=0,lid=0;
        if(q.TryGetProperty("wave",out var wave)){yaw=wave[0].GetSingle()*MathF.Sin(phase);pitch=wave[1].GetSingle()*MathF.Sin(phase+wave[2].GetSingle());}
        if(q.TryGetProperty("yaw",out var y))yaw+=Curve(y,t);if(q.TryGetProperty("pitch",out var p))pitch+=Curve(p,t);if(q.TryGetProperty("lid",out var l))lid=Curve(l,t);
        if(q.TryGetProperty("blinks",out var blinks))foreach(var key in blinks.EnumerateArray()){
            float c=key.GetSingle(),v=t<c?Smooth((t-c+.075f)/.075f):1-Smooth((t-c-.025f)/.14f);lid=Math.Max(lid,v);
        }
        return new Vector3(yaw,pitch,Math.Clamp(lid,0,1));
    }
    public static Vector4 SampleExpression(string name,float t,float duration){
        EnsureTextures();var profiles=_expressionConfiguration.GetProperty("profiles");var p=profiles.TryGetProperty(name,out var found)?found:profiles.GetProperty("idle_loop");var keys=p.GetProperty("keys");
        float u=duration>0?t/duration:0;if(p.TryGetProperty("loop",out var loop)&&loop.GetBoolean())u=((u%1)+1)%1;else u=Math.Clamp(u,0,1);
        Vector4 Value(JsonElement q)=>new(q[1].GetSingle(),q[2].GetSingle(),q[3].GetSingle(),q[4].GetSingle());
        if(u<=keys[0][0].GetSingle())return Value(keys[0]);
        for(int i=1;i<keys.GetArrayLength();i++)if(u<keys[i][0].GetSingle()){var a=keys[i-1];var b=keys[i];float v=Smooth((u-a[0].GetSingle())/(b[0].GetSingle()-a[0].GetSingle()));return Value(a).Lerp(Value(b),v);}
        return Value(keys[keys.GetArrayLength()-1]);
    }
    public string CurrentView {get;private set;}="right_3q";
    public string? ViewOverride {get;set;}
    void UpdateView(float delta){
        var track=_sprite.GetAnimationState()?.GetCurrent(0);var target=track==null?Vector3.Zero:SamplePose(track.GetAnimationName(),track.GetTrackTime(),track.GetAnimationDuration());
        bool idle=Profile=="combat"&&_configuration.GetProperty("idle_lock").GetProperty("all_combat_animations").GetBoolean();
        float goal=idle?1:0;
        if(!_idleReady){IdleLockBlend=goal;_idleVelocity=0;_idleReady=true;}
        else if(delta>0){float w=30,e=MathF.Exp(-w*delta),x=IdleLockBlend-goal,c=(_idleVelocity+w*x)*delta;IdleLockBlend=goal+(x+c)*e;_idleVelocity=(_idleVelocity-w*c)*e;if(Math.Abs(IdleLockBlend-goal)<.0001f&&Math.Abs(_idleVelocity)<.001f){IdleLockBlend=goal;_idleVelocity=0;}}
        if(PoseOverride is {} manual)target=manual;
        if(!_poseReady||PoseOverride!=null){RigPose=target;_velocity=Vector3.Zero;_poseReady=true;}
        else if(delta>0){
            var current=RigPose;
            for(int i=0;i<3;i++){float w=i==2?48:22,e=MathF.Exp(-w*delta),x=current[i]-target[i],c=(_velocity[i]+w*x)*delta;current[i]=target[i]+(x+c)*e;_velocity[i]=(_velocity[i]-w*c)*e;}
            RigPose=current;
        }
        if(IdleLockBlend==1&&PoseOverride==null){RigPose=new Vector3(0,0,RigPose.Z);_velocity.X=0;_velocity.Y=0;}
        var face=track==null?Vector4.Zero:SampleExpression(track.GetAnimationName(),track.GetTrackTime(),track.GetAnimationDuration());
        if(delta>0){var current=FacePose;for(int i=0;i<4;i++){float w=_expressionConfiguration.GetProperty("damping").GetSingle(),e=MathF.Exp(-w*delta),x=current[i]-face[i],c=(_faceVelocity[i]+w*x)*delta;current[i]=face[i]+(x+c)*e;_faceVelocity[i]=(_faceVelocity[i]-w*c)*e;}FacePose=current;}else FacePose=face;
        foreach(var m in new[]{_contact,_crownContact,_collarMaterial}.OfType<ShaderMaterial>())m.SetShaderParameter("expression_pose",ViewOverride==null?FacePose:Vector4.Zero);
        CurrentView=ViewOverride??"right_3q";Head.Texture=GetTexture(CurrentView);Surface.Texture=Head.Texture;
        _contact!.SetShaderParameter("neutral_image",Head.Texture);
        _contact.SetShaderParameter("rigPose",ViewOverride==null?RigPose:Vector3.Zero);
        _contact.SetShaderParameter("eyelids_enabled",ViewOverride==null||ViewOverride=="right_3q");
        if(_crownContact!=null){_crownContact.SetShaderParameter("neutral_image",Head.Texture);_crownContact.SetShaderParameter("rigPose",ViewOverride==null?RigPose:Vector3.Zero);_crownContact.SetShaderParameter("eyelids_enabled",ViewOverride==null||ViewOverride=="right_3q");CrownSurface.Texture=Head.Texture;}
        if(_collarMaterial!=null){_collarMaterial.SetShaderParameter("neutral_image",Head.Texture);_collarMaterial.SetShaderParameter("rigPose",ViewOverride==null?RigPose:Vector3.Zero);}
    }
    static readonly string[] Methods=["get_a","get_b","get_c","get_d","get_world_x","get_world_y"];
    float Read(string method){try{return _bone.BoundObject.Call(method).AsSingle();}finally{GC.KeepAlive(_bone);GC.KeepAlive(_skeleton);GC.KeepAlive(_sprite);}}
    public Transform2D BoneTransform()=>new(new Vector2(Read("get_a"),Read("get_c")),new Vector2(-Read("get_b"),-Read("get_d")),new Vector2(Read("get_world_x"),Read("get_world_y")));
    public void Build(Node2D source,MegaSprite sprite,string profile)
    {
        Source=source;_sprite=sprite;Profile=profile;_skeleton=sprite.GetSkeleton()??throw new Exception("missing skeleton");
        using var doc=JsonDocument.Parse(Embedded("head-binding.json"));var cfg=doc.RootElement.GetProperty(profile);BoneName=cfg.GetProperty("bone").GetString()!;
        _bone=_skeleton.FindBone(BoneName)??throw new Exception("missing bone "+BoneName);
        foreach(var method in Methods)if(!_bone.BoundObject.HasMethod(method))throw new Exception("Missing bone method "+method);
        var shader=new Shader{Code="shader_type canvas_item; void fragment(){COLOR=vec4(0.0);}"};var material=new ShaderMaterial{Shader=shader};
        var insert=cfg.GetProperty("insert_slot").GetString();Node2D? parent=null;
        foreach(var slot in cfg.GetProperty("hidden_slots").EnumerateArray())
        {
            var node=ClassDB.Instantiate("SpineSlotNode").As<Node2D>();node.Name="YellowHeadSlot_"+slot.GetString();node.Set("slot_name",slot.GetString()!);
            Overrides.Add(node);source.AddChild(node);
            if(!node.HasMethod("set_normal_material"))throw new Exception("Missing slot material API: "+string.Join(",",node.GetMethodList().Select(x=>x["name"].AsString())));
            node.Call("set_normal_material",material);
            if(slot.GetString()==insert)parent=node;
        }
        if(parent==null){
            parent=ClassDB.Instantiate("SpineSlotNode").As<Node2D>();parent.Name="YellowHeadSlot_Insertion";parent.Set("slot_name",insert!);Overrides.Add(parent);source.AddChild(parent);
        }
        Head=new Sprite2D{Name="YellowHeadImage",Texture=Texture,Centered=false,TextureFilter=CanvasItem.TextureFilterEnum.Linear};parent!.AddChild(Head);
        var tex=Texture.GetSize();
        if(profile=="combat"){
            var a=cfg.GetProperty("rect").EnumerateArray().Select(x=>x.GetSingle()).ToArray();
            _local=new Transform2D(new Vector2(a[2]/tex.X,0),new Vector2(0,a[3]/tex.Y),new Vector2(a[0],-a[1]-a[3]));
        } else {
            var a=cfg.GetProperty("setup_world_rect").EnumerateArray().Select(x=>x.GetSingle()).ToArray();
            var desired=new Transform2D(new Vector2(a[2]/tex.X,0),new Vector2(0,a[3]/tex.Y),new Vector2(a[0],-a[1]-a[3]));
            _local=BoneTransform().AffineInverse()*desired;
        }
        if(profile=="combat")_collarBone=_skeleton.FindBone("body_upper")??throw new Exception("Missing collar bone");
        string shared=System.Text.Encoding.UTF8.GetString(Embedded("surface.glsl")).Replace("vec4 rig_color(","vec4 neutral_rig_color(")+"\n"+System.Text.Encoding.UTF8.GetString(Embedded("expression.glsl"));
        string neck=System.Text.Encoding.UTF8.GetString(Embedded("opening.glsl"))+"\n"+System.Text.Encoding.UTF8.GetString(Embedded("neck.glsl"));
        string common=@"uniform vec3 rigPose;uniform vec3 joinX;uniform vec3 joinY;uniform sampler2D neutral_image:filter_linear;
vec4 sample_head(vec2 p){return texture(neutral_image,p/vec2(311.,309.));}
"+shared+"\n"+neck+"\n"+System.Text.Encoding.UTF8.GetString(Embedded("hurt.glsl"));
        _contact=new ShaderMaterial{Shader=new Shader{Code="shader_type canvas_item;\n"+common+@"
uniform bool eyelids_enabled;uniform bool collar_enabled;varying vec2 source_pixel;
void vertex(){source_pixel=VERTEX;if(collar_enabled)VERTEX=hurt_vertex(joined_head(VERTEX));else VERTEX=deform_head(VERTEX,rigPose);}
void fragment(){vec4 c=hurt_pass==2.?turn_color(source_pixel):(eyelids_enabled?rig_color(source_pixel,rigPose):sample_head(source_pixel));if(collar_enabled)c.rgb*=mix(1.,.78,smoothstep(185.,300.,source_pixel.y));c.a*=hurt_alpha(source_pixel);COLOR=c;}"}};
        _contact.SetShaderParameter("collar_enabled",profile=="combat");
        if(profile=="combat"){
            _collarMaterial=new ShaderMaterial{Shader=new Shader{Code="shader_type canvas_item;\n"+common+@"
uniform vec3 head_inv_x;uniform vec3 head_inv_y;varying vec2 targetPixel;varying vec4 cloth_color;
void vertex(){vec3 p=vec3(VERTEX,1.);targetPixel=vec2(dot(head_inv_x,p),dot(head_inv_y,p));cloth_color=COLOR;}
void fragment(){vec4 c=texture(TEXTURE,UV);float aperture=inner_opening(c,UV);if(aperture>.001)c.a*=1.-aperture*contact_alpha(targetPixel);COLOR=c*cloth_color;}"}};
            CollarNode=ClassDB.Instantiate("SpineSlotNode").As<Node2D>();CollarNode.Name="YellowNeckCollar";CollarNode.Set("slot_name","shawl");source.AddChild(CollarNode);CollarNode.Call("set_normal_material",_collarMaterial);
        }
        Head.SelfModulate=Colors.Transparent;
        // Build once. Deformation and eyelids run on the GPU; no per-frame ArrayMesh rebuild.
        const int nx=24,ny=24;var vertices=new Vector3[(nx+1)*(ny+1)];var uvs=new Vector2[vertices.Length];var triangles=new int[nx*ny*6];
        for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){int k=j*(nx+1)+i;vertices[k]=new Vector3(311f*i/nx,309f*j/ny,0);uvs[k]=new Vector2((float)i/nx,(float)j/ny);}
        int index=0;for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){int k=j*(nx+1)+i;foreach(int v in new[]{k,k+1,k+nx+1,k+1,k+nx+2,k+nx+1})triangles[index++]=v;}
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);arrays[(int)Mesh.ArrayType.Vertex]=vertices;arrays[(int)Mesh.ArrayType.TexUV]=uvs;arrays[(int)Mesh.ArrayType.Index]=triangles;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        Surface=new MeshInstance2D{Name="ContinuousHeadRig",Mesh=mesh,Material=_contact,TextureFilter=CanvasItem.TextureFilterEnum.Linear};Head.AddChild(Surface);
        _crownContact=(ShaderMaterial)_contact.Duplicate();
        foreach(var m in new[]{_contact,_crownContact,_collarMaterial}.OfType<ShaderMaterial>()){
            var pivot=_hurtConfiguration.GetProperty("pivot");var crown=_hurtConfiguration.GetProperty("crown");var cut=_hurtConfiguration.GetProperty("neck_cut");
            m.SetShaderParameter("hurt_pivot",new Vector2(pivot[0].GetSingle(),pivot[1].GetSingle()));m.SetShaderParameter("hurt_crown",new Vector4(crown[0].GetSingle(),crown[1].GetSingle(),crown[2].GetSingle(),crown[3].GetSingle()));m.SetShaderParameter("hurt_neck_cut",new Vector2(cut[0].GetSingle(),cut[1].GetSingle()));
        }
        _crownContact.SetShaderParameter("hurt_pass",2f);
        CrownSurface=new MeshInstance2D{Name="HurtMirroredHead",Mesh=mesh,Material=_crownContact,Visible=false,TextureFilter=CanvasItem.TextureFilterEnum.Linear};Head.AddChild(CrownSurface);

        if(profile=="select")foreach(var node in source.GetChildren()){
            if(node is CanvasItem item&&node.GetClass()=="SpineBoneNode"&&node.Get("bone_name").AsString() is "eye1" or "eye2"){
                _eyeGlows.Add((item,item.Visible));item.Visible=false;
            }
        }
        HandOverrides.AddRange(HandColor.Attach(source,profile));
        _built=true;UpdateHead();
    }
    void UpdateHead(float delta=0){
        UpdateView(delta);var nativeBone=BoneTransform();var local=nativeBone*_local;
        if(_collarBone!=null&&_contact!=null){
            float R(string name){try{return _collarBone.BoundObject.Call(name).AsSingle();}finally{GC.KeepAlive(_collarBone);GC.KeepAlive(_skeleton);GC.KeepAlive(_sprite);}}
            var current=new Transform2D(new Vector2(R("get_a"),R("get_c")),new Vector2(-R("get_b"),-R("get_d")),new Vector2(R("get_world_x"),R("get_world_y")));
            if(IdleLockBlend>0){
                var r=_configuration.GetProperty("idle_lock").GetProperty("torso_to_head_pixels");
                var locked=current*new Transform2D(new Vector2(r[0].GetSingle(),-r[1].GetSingle()),new Vector2(r[2].GetSingle(),-r[3].GetSingle()),new Vector2(r[4].GetSingle(),-r[5].GetSingle()));
                local=new Transform2D(local.X.Lerp(locked.X,IdleLockBlend),local.Y.Lerp(locked.Y,IdleLockBlend),local.Origin.Lerp(locked.Origin,IdleLockBlend));
            }
            var setup=new Transform2D(new Vector2(.0650246504f,.9978836542f),new Vector2(.9978836633f,-.0650246274f),new Vector2(43.25513309f,569.21137498f));
            var cfg=_configuration.GetProperty("combat");var rect=cfg.GetProperty("rect");var origin=cfg.GetProperty("head_setup_origin");
            float x=rect[0].GetSingle(),y=rect[1].GetSingle(),w=rect[2].GetSingle(),h=rect[3].GetSingle();
            var rest=new Transform2D(new Vector2(w/311,0),new Vector2(0,-h/309),new Vector2(origin[0].GetSingle()+x,origin[1].GetSingle()+y+h));
            HeadPixelTransform=local;NeckJoin=local.AffineInverse()*current*setup.AffineInverse()*rest;
            void Join(ShaderMaterial mat){mat.SetShaderParameter("joinX",new Vector3(NeckJoin.X.X,NeckJoin.Y.X,NeckJoin.Origin.X));mat.SetShaderParameter("joinY",new Vector3(NeckJoin.X.Y,NeckJoin.Y.Y,NeckJoin.Origin.Y));}
            Join(_contact);Join(_collarMaterial!);Join(_crownContact!);UpdateHurtRoll(delta,current,nativeBone);
            var inv=local.AffineInverse();_collarMaterial!.SetShaderParameter("head_inv_x",new Vector3(inv.X.X,inv.Y.X,inv.Origin.X));_collarMaterial.SetShaderParameter("head_inv_y",new Vector3(inv.X.Y,inv.Y.Y,inv.Origin.Y));

        }
        Head.GlobalTransform=Source.GlobalTransform*local;
    }
    void UpdateHurtRoll(float delta,Transform2D torso,Transform2D nativeBone){
        var track=_sprite.GetAnimationState()?.GetCurrent(0);
        HurtActive=Profile=="combat"&&track!=null&&track.GetAnimationName()==_hurtConfiguration.GetProperty("animation").GetString();
        HurtTransform=HurtActive?HeadPixelTransform.AffineInverse()*nativeBone*_local:Transform2D.Identity;
        HurtBack=false;
        if(HurtActive)foreach(var key in _hurtConfiguration.GetProperty("back_keys").EnumerateArray()){
            if(track!.GetTrackTime()<key[0].GetSingle())break;
            HurtBack=key[1].GetBoolean();
        }
        _contact!.SetShaderParameter("hurt_pass",HurtActive?1f:0f);CrownSurface.Visible=HurtActive;
        foreach(var m in new[]{_crownContact!,_collarMaterial!}){
            var q=HurtTransform;var n=q.AffineInverse();
            m.SetShaderParameter("hurt_x",new Vector3(q.X.X,q.Y.X,q.Origin.X));m.SetShaderParameter("hurt_y",new Vector3(q.X.Y,q.Y.Y,q.Origin.Y));
            m.SetShaderParameter("hurt_inv_x",new Vector3(n.X.X,n.Y.X,n.Origin.X));m.SetShaderParameter("hurt_inv_y",new Vector3(n.X.Y,n.Y.Y,n.Origin.Y));m.SetShaderParameter("hurt_back",HurtBack?1f:0f);
        }
        _collarMaterial!.SetShaderParameter("hurt_pass",HurtActive?1f:0f);
    }

    public override void _Process(double delta){if(_built&&IsInstanceValid(Source)&&Source.IsInsideTree())UpdateHead((float)delta);}
    public override void _ExitTree(){_built=false;foreach(var hand in HandOverrides)if(IsInstanceValid(hand))hand.QueueFree();HandOverrides.Clear();if(CollarNode!=null&&IsInstanceValid(CollarNode))CollarNode.QueueFree();foreach(var (node,visible) in _eyeGlows)if(IsInstanceValid(node))node.Visible=visible;_eyeGlows.Clear();foreach(var n in Overrides)if(IsInstanceValid(n))n.QueueFree();Overrides.Clear();}
}

public partial class RestHead : Node
{
    Sprite2D _source=null!;Material? _previous; ShaderMaterial? _mask;
    public Sprite2D Head {get;private set;}=null!;
    public static void Attach(Sprite2D source){if(source.HasNode("YellowHead"))return;source.AddChild(new RestHead{Name="YellowHead"});}
    public override void _Ready(){
        _source=GetParent<Sprite2D>();_previous=_source.Material;
        // The original crouched body remains a single unchanged texture. Mask only its hood.
        _mask=new ShaderMaterial{Shader=new Shader{Code="shader_type canvas_item;\n"+HandColor.Common+@"
uniform vec3 hand_tint;varying vec4 body_color;void vertex(){body_color=COLOR;}
void fragment(){vec4 c=texture(TEXTURE,UV);vec2 p=UV*vec2(370.,436.);float area=clamp(rest_left(p)+rest_right(p),0.,1.);c.rgb*=mix(vec3(1.),hand_tint,area);c*=body_color;float edge=110.;if(p.x>129.&&p.x<263.)edge=149.;if(p.x>=263.)edge=139.-(p.x-263.)*.7;if(p.x<129.)edge=129.-(129.-p.x)*.5;if(p.x>80.&&p.x<315.&&p.y<edge)c.a=0.;COLOR=c;}"}};
        _mask.SetShaderParameter("hand_tint",HandColor.Tint);_source.Material=_mask;Head=new Sprite2D{Name="YellowHeadImage",Centered=false,Texture=HeadOnlySkin.GetTexture("down"),Position=new Vector2(108-185,4-218),Scale=new Vector2(180f/HeadOnlySkin.Texture.GetWidth(),174f/HeadOnlySkin.Texture.GetHeight()),ShowBehindParent=true,TextureFilter=CanvasItem.TextureFilterEnum.Linear};_source.AddChild(Head);
    }
    public override void _ExitTree(){if(IsInstanceValid(_source)&&_source.Material==_mask)_source.Material=_previous;if(IsInstanceValid(Head))Head.QueueFree();}
}
