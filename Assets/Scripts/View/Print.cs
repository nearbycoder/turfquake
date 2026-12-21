using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Turfquake
{
    public enum Icon { Play,Pause,Star,Bolt,Trophy,Pad,Keys,Phone,Gear,Plus,Check,Next,Prev,Close,Wrench,Go,Shield,Power,Target,Sound,Off,Book,Expand,Back }

    // A tiny screen-space compositor. Atlas coordinates live in Tools/art.mjs.
    // Text, route diagrams, button art and primitives share one dynamic mesh.
    public sealed class Print
    {
        public static readonly Color Ink=Swatch.RGB("070F25"), Milk=Swatch.RGB("FFF7E2"),
            Gold=Swatch.RGB("FFCF26"), Red=Swatch.RGB("FC401D"), Cyan=Swatch.RGB("57DAFF"),
            Navy=Swatch.RGB("102043"), Slate=Swatch.RGB("243B60"), Pale=Swatch.RGB("B0C5DC"),
            Mint=Swatch.RGB("6CF5B3"), Blue=Swatch.RGB("2370FF");
        public static readonly Color[] SeatInk={Gold,Cyan,Swatch.RGB("FF72AA"),Mint};
        public const float W=1600,H=900;
        public float Left, Right, Top, Bottom, SafeL,SafeR,SafeT,SafeB,Scale;
        public float Wide=>Right-Left;
        public float Tall=>Bottom-Top;
        public Vector2 pointer;
        public bool pressed, hover;
        public float opacity=1;
        public readonly Color[] primary=new Color[8], trim=new Color[8], secondary=new Color[8];
        readonly List<Vector3> verts=new List<Vector3>(8192);
        readonly List<Color32> colors=new List<Color32>(8192);
        readonly List<Vector2> uv=new List<Vector2>(8192);
        readonly List<int> faces=new List<int>(16384);
        readonly List<int> photo=new List<int>(6);
        readonly Transform anchor;
        readonly Mesh mesh;
        readonly Camera cam;
        readonly Material poster,print;
        readonly Texture2D cover;
        struct Letter { public float u,v,w,h,x,y,advance,cap; }
        readonly Dictionary<int,Letter> letters=new Dictionary<int,Letter>();
        const float Texel=1f/2048;
        static readonly Vector2 solid=new Vector2(2028*Texel,1-785*Texel);

        public Print(Camera camera)
        {
            cam=camera;
            var resource=Resources.Load<TextAsset>("Type");
            using (var r=new BinaryReader(new MemoryStream(resource.bytes)))
            {
                while (r.BaseStream.Position<r.BaseStream.Length)
                {
                    int key=(int)r.ReadSingle()*65536+(int)r.ReadSingle();
                    letters[key]=new Letter { u=r.ReadSingle(),v=r.ReadSingle(),w=r.ReadSingle(),h=r.ReadSingle(),
                        x=r.ReadSingle(),y=r.ReadSingle(),advance=r.ReadSingle(),cap=r.ReadSingle() };
                }
            }
            for(int i=0;i<8;i++)
            {
                primary[i]=Swatch.RGB(Club.All[i].primary);
                secondary[i]=Swatch.RGB(Club.All[i].secondary);
                trim[i]=Swatch.RGB(Club.All[i].trim);
            }
            Resources.UnloadAsset(resource);
            var shader=Resources.Load<Shader>("Shaders/Ink");
            cover=Resources.Load<Texture2D>("Cover");
            poster=new Material(shader){mainTexture=cover,renderQueue=3999};
            print=new Material(shader){mainTexture=Resources.Load<Texture2D>("Print"),renderQueue=4000};
            var node=new GameObject("Scoreboard & overlays");
            anchor=node.transform;anchor.SetParent(cam.transform,false);
            mesh=new Mesh{name="Print"};
            mesh.MarkDynamic();
            node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=node.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=new[]{poster,print};
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.allowOcclusionWhenDynamic=false;
        }

        public void Begin()
        {
            verts.Clear();uv.Clear();colors.Clear();faces.Clear();photo.Clear();opacity=1;
            float w=cam.pixelWidth,h=cam.pixelHeight;
            Scale=Min(w/W,h/H);
            Left=(W-w/Scale)*.5f; Right=W-Left;
            Top=(H-h/Scale)*.5f; Bottom=H-Top;
            Rect safe=cam.targetTexture!=null ? new Rect(0,0,w,h) : Screen.safeArea;
            SafeL=Left+safe.xMin/Scale;SafeR=Left+safe.xMax/Scale;
            SafeT=Bottom-safe.yMax/Scale;SafeB=Bottom-safe.yMin/Scale;
            pressed=hover=false;
        }
        public void End()
        {
            float unit=Tan(cam.fieldOfView*.5f*Deg2Rad)*1.1f/Tall;
            anchor.localScale=new Vector3(unit,unit,unit);
            anchor.localPosition=new Vector3(-800*unit,450*unit,.55f);
            mesh.Clear(false);
            mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetColors(colors);
            mesh.subMeshCount=2;mesh.SetTriangles(photo,0,false);mesh.SetTriangles(faces,1,false);
            mesh.bounds=new Bounds(new Vector3(800,-450,0),Vector3.one*22000);
        }
        public void Release()
        {
            Object.Destroy(poster);Object.Destroy(print);Object.Destroy(mesh);
            if(anchor) Object.Destroy(anchor.gameObject);
        }
        public Vector2 Local(Vector2 pixel)=>new Vector2(Left+pixel.x/Scale,Bottom-pixel.y/Scale);
        public Vector2 Project(Vector3 p)=>Local(cam.WorldToScreenPoint(p));
        public bool Over(float x,float y,float w,float h)=>pointer.x>=x && pointer.x<x+w && pointer.y>=y && pointer.y<y+h;
        public bool Tap(float x,float y,float w,float h)=>pressed && Over(x,y,w,h);
        public bool Tap(Vector2 center,float radius)=>pressed && (pointer-center).sqrMagnitude<=radius*radius;

        void Vertex(float x,float y,Color c,Vector2 tex)
        {
            c.a*=opacity;
            verts.Add(new Vector3(x,-y,0));uv.Add(tex);colors.Add(c);
        }
        void Pair(int i,bool background=false)
        {
            var f=background ? photo:faces;
            f.Add(i);f.Add(i+1);f.Add(i+2);f.Add(i+2);f.Add(i+3);f.Add(i);
        }
        public void Tile(float x,float y,float w,float h,float u,float v,float sw,float sh,Color col,float slant=0)
        {
            int i=verts.Count;
            Vertex(x+slant,y,col,new Vector2(u*Texel,1-v*Texel));
            Vertex(x+w+slant,y,col,new Vector2((u+sw)*Texel,1-v*Texel));
            Vertex(x+w,y+h,col,new Vector2((u+sw)*Texel,1-(v+sh)*Texel));
            Vertex(x,y+h,col,new Vector2(u*Texel,1-(v+sh)*Texel));
            Pair(i);
        }
        public void Photo(float alpha=1)
        {
            float w=Max(Wide,Tall*cover.width/cover.height),h=w*cover.height/cover.width;
            float x=800-w*.5f,y=Top;
            int i=verts.Count;
            Color c=Color.white.Alpha(alpha);
            Vertex(x,y,c,new Vector2(0,1));Vertex(x+w,y,c,new Vector2(1,1));
            Vertex(x+w,y+h,c,new Vector2(1,0));Vertex(x,y+h,c,new Vector2(0,0));
            Pair(i,true);
        }
        public void Box(float x,float y,float w,float h,Color color,float slant=0)
        {
            int i=verts.Count;
            Vertex(x+slant,y,color,solid);Vertex(x+w+slant,y,color,solid);
            Vertex(x+w,y+h,color,solid);Vertex(x,y+h,color,solid);
            Pair(i);
        }
        public void Gradient(float x,float y,float w,float h,Color a,Color b,bool vertical=false)
        {
            int i=verts.Count;
            Vertex(x,y,a,solid);Vertex(x+w,y,vertical?a:b,solid);
            Vertex(x+w,y+h,b,solid);Vertex(x,y+h,vertical?b:a,solid);
            Pair(i);
        }
        public void Overlay(Color color)=>Box(Left-2,Top-2,Wide+4,Tall+4,color);
        public void Triangle(Vector2 a,Vector2 b,Vector2 c,Color col)
        {
            int i=verts.Count;
            Vertex(a.x,a.y,col,solid);Vertex(b.x,b.y,col,solid);Vertex(c.x,c.y,col,solid);
            faces.Add(i);faces.Add(i+1);faces.Add(i+2);
        }
        public void Line(Vector2 start,Vector2 end,float thickness,Color col)
        {
            Vector2 offset=Vector2.Perpendicular(end-start).normalized*(thickness*.5f);
            int i=verts.Count;
            Vertex(start.x-offset.x,start.y-offset.y,col,solid);Vertex(end.x-offset.x,end.y-offset.y,col,solid);
            Vertex(end.x+offset.x,end.y+offset.y,col,solid);Vertex(start.x+offset.x,start.y+offset.y,col,solid);
            Pair(i);
        }
        public void Circle(float x,float y,float radius,Color color,int steps=32)
        {
            int i=verts.Count;
            Vertex(x,y,color,solid);
            for(int j=0;j<=steps;j++)
            {
                float a=2*PI*j/steps;
                Vertex(x+Cos(a)*radius,y+Sin(a)*radius,color,solid);
                if (j>0) { faces.Add(i);faces.Add(i+j);faces.Add(i+j+1); }
            }
        }
        public void Ring(float x,float y,float rx,float ry,float thickness,Color col,float pct=1)
        {
            int i=verts.Count;
            int count=Clamp((int)(rx*1.25f),24,80);
            for(int j=0;j<=count;j++)
            {
                float a=2*PI*(j*pct/count-.25f);
                Vertex(x+Cos(a)*rx,y+Sin(a)*ry,col,solid);
                Vertex(x+Cos(a)*(rx-thickness),y+Sin(a)*(ry-thickness),col,solid);
                if (j>0)
                {
                    int n=i+j*2;
                    faces.Add(n-2);faces.Add(n-1);faces.Add(n);
                    faces.Add(n);faces.Add(n-1);faces.Add(n+1);
                }
            }
        }
        public void Dots(float x,float y,float w,float h,Color c)=>Tile(x,y,w,h,1026,710,250,80,c);
        public void Logo(float x,float y,float width)=>Tile(x,y,width,width*.5654f,0,0,1024,579,Color.white);
        public void Word(float x,float y,float width)=>Tile(x,y,width,width*.166f,0,588,1000,166,Color.white);
        public void Bolt(float x,float y,float width)=>Tile(x,y,width,width*.65625f,1024,523,256,168,Color.white);
        public void Badge(int id,float x,float y,float width,float alpha=1)=>Tile(x,y,width,width,1024+id%4*256,id/4*256,256,256,Color.white.Alpha(alpha));
        public void Symbol(Icon id,float x,float y,float size,Color col)=>Tile(x,y,size,size,1280+(int)id%12*64,526+(int)id/12*64,64,64,col);

        Letter Get(char ch,int font)
        {
            int key=(font<<16)+(font==2?ch:char.ToUpperInvariant(ch));
            return letters.TryGetValue(key,out var l) ? l : letters[(font<<16)+63];
        }
        public float Width(string text,float cap,int font=0,float track=0)
        {
            float w=0;
            foreach(char ch in text)
            {
                Letter l=Get(ch,font);
                w+=cap*(l.advance/l.cap+track);
            }
            return w;
        }
        public void Text(string text,float x,float y,float cap,Color color,int font=0,float align=0,float max=0,float track=0)
        {
            if (string.IsNullOrEmpty(text)) return;
            float width=Width(text,cap,font,track);
            float stretch=max>0 && width>max ? max/width : 1;
            x-=width*stretch*align;
            foreach (char ch in text)
            {
                Letter l=Get(ch,font);
                float size=cap/l.cap;
                if (ch!=' ') Tile(x+l.x*size*stretch,y+l.y*size,l.w*size*stretch,l.h*size,l.u,l.v,l.w,l.h,color);
                x+=(l.advance*size+track*cap)*stretch;
            }
        }
        public void Shadow(string text,float x,float y,float cap,Color tint,float align=.5f,float max=0)
        {
            Text(text,x+3,y+cap*.067f,cap,Ink,0,align,max);
            Text(text,x,y,cap,tint,0,align,max);
        }
    }
}
