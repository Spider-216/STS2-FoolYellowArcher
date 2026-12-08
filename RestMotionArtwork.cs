using System;
using Godot;
namespace FoolYellowArcher;

// Direct migration of the approved v0.20 continuous mesh; every instance owns its phase.
public partial class RestMotionArtwork : Node
{
    public const int Columns=40,Rows=48;
    public const double Period=6;
    static ImageTexture? _texture;
    static Shader? _shader;
    Sprite2D _source=null!;
    Material? _previous;
    ShaderMaterial? _mask;
    bool _built;
    double _elapsed;
    public MeshInstance2D Artwork {get;private set;}=null!;
    public ShaderMaterial MotionMaterial {get;private set;}=null!;
    public Sprite2D Source=>_source;
    public float ArtSize {get;private set;}
    public double Phase {get;private set;}
    public double? TimeOverride {get;set;}
    public Vector2 FootAnchor=>Artwork.Position+new Vector2(615.5f/1254,1246f/1254)*ArtSize;
    public static void Attach(Sprite2D source)
    {
        if(source.HasNode("NaifrogRestMotion"))return;
        if(_texture==null){
            using var image=new Image();
            if(image.LoadPngFromBuffer(HeadOnlySkin.Embedded("rest-character.png"))!=Error.Ok)throw new Exception("Cannot decode approved v0.20 rest artwork");
            _texture=ImageTexture.CreateFromImage(image);
        }
        _shader??=new Shader{Code=System.Text.Encoding.UTF8.GetString(HeadOnlySkin.Embedded("rest-motion.gdshader"))};
        var art=new RestMotionArtwork{Name="NaifrogRestMotion"};
        source.AddChild(art);
        try{art.Build(source);}catch{art.Free();throw;}
    }
    void Build(Sprite2D source)
    {
        _source=source;_previous=source.Material;
        var drawing=source.GetRect();
        // Calibrated from the real game's 1280x720 drawing height to the approved 140px canvas.
        ArtSize=drawing.Size.Y*(140f/127.04883f);
        var mesh=new ArrayMesh();var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        var vertices=new Vector3[(Columns+1)*(Rows+1)];var uv=new Vector2[vertices.Length];var ix=new int[Columns*Rows*6];int k=0;
        for(int y=0;y<=Rows;y++)for(int x=0;x<=Columns;x++){
            int i=y*(Columns+1)+x;uv[i]=new Vector2(x/(float)Columns,y/(float)Rows);vertices[i]=new Vector3(uv[i].X*ArtSize,uv[i].Y*ArtSize,0);
            if(x<Columns&&y<Rows){ix[k++]=i;ix[k++]=i+1;ix[k++]=i+Columns+1;ix[k++]=i+1;ix[k++]=i+Columns+2;ix[k++]=i+Columns+1;}
        }
        arrays[(int)Mesh.ArrayType.Vertex]=vertices;arrays[(int)Mesh.ArrayType.TexUV]=uv;arrays[(int)Mesh.ArrayType.Index]=ix;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        MotionMaterial=new ShaderMaterial{Shader=_shader};MotionMaterial.SetShaderParameter("art_size",ArtSize);MotionMaterial.SetShaderParameter("phase",0f);
        Artwork=new MeshInstance2D{Name="NaifrogRestCharacter",Mesh=mesh,Texture=_texture,Material=MotionMaterial,UseParentMaterial=false,TextureFilter=CanvasItem.TextureFilterEnum.Linear,
            Position=new Vector2(drawing.GetCenter().X-615.5f/1254*ArtSize,drawing.End.Y-1246f/1254*ArtSize)};
        source.AddChild(Artwork);
        _mask=new ShaderMaterial{Shader=new Shader{Code="shader_type canvas_item; void fragment(){COLOR=vec4(0.0);}"}};
        source.Material=_mask;_built=true;
    }
    public override void _Process(double delta)
    {
        if(!_built||!IsInstanceValid(Artwork)||!Artwork.IsVisibleInTree())return;
        if(TimeOverride is {} manual)Phase=((manual%Period)+Period)%Period;
        else{_elapsed=(_elapsed+delta)%Period;Phase=_elapsed;}
        MotionMaterial.SetShaderParameter("phase",(float)Phase);
    }
    // CPU equivalent enables actual runtime-to-preview numeric validation without reading GPU vertices.
    public static Vector2 Deform(Vector2 uv,double seconds)
    {
        double u=uv.X,v=uv.Y,q=Math.Tau*seconds/6,breathe=Math.Sin(2*q),sway=Math.Sin(q),cloth=Math.Sin(2*q+.7);
        static double Smooth(double a,double b,double x){x=Math.Clamp((x-a)/(b-a),0,1);return x*x*(3-2*x);}
        static double G(double x,double y,double cx,double cy,double sx,double sy)=>Math.Exp(-((x-cx)*(x-cx)/(sx*sx)+(y-cy)*(y-cy)/(sy*sy)));
        double fixedWeight=1-Smooth(.64,.82,v),head=1-Smooth(.23,.34,v),chest=G(u,v,.51,.47,.36,.27),scarf=G(u,v,.48,.36,.28,.09),cape=G(u,v,.23,.49,.13,.20);
        double x=u+fixedWeight*(sway*.006+chest*(u-.5)*breathe*.012),y=v-fixedWeight*(.0065*breathe+chest*.0025*breathe);
        x+=head*(.29-v)*Math.Sin(q+.3)*.026;y+=head*(u-.52)*Math.Sin(q+.3)*.016;
        x+=fixedWeight*(scarf*.004*cloth+cape*.009*Math.Sin(q+.8));y+=fixedWeight*(scarf*.002*Math.Cos(2*q+.7)+cape*.003*Math.Sin(q+1.4));
        return new Vector2((float)x,(float)y);
    }
    public override void _ExitTree()
    {
        _built=false;
        if(IsInstanceValid(_source)&&_source.Material==_mask)_source.Material=_previous;
        if(IsInstanceValid(Artwork))Artwork.QueueFree();
    }
}
