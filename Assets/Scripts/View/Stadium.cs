using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Turfquake
{
    // Static architecture is combined at construction time. No objects per seat,
    // yard marker or stadium lamp. All dimensions are in simulation yards.
    public sealed class Stadium
    {
        readonly Transform parent;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Material> finishes=new List<Material>();
        readonly Vector4[] spots=new Vector4[14];
        public readonly List<Vector3> lamps=new List<Vector3>();
        public readonly Material grass, stadium, sky;
        public int arena;
        static readonly string[] daylight={"B06F79","5365BE","E49459","8343BB","EC7648","8BB4E2","FD7F91","7F4876"};
        static readonly string[] heavens={"12173A","0A1949","30435C","140A3D","371835","4665A7","341446","080A1D"};
        static readonly string[] tint={"FFF9F4","DCF0FF","F7FFDF","FDE6FF","FFEFDF","DEF3FF","FFF0E8","E6E6FF"};

        public Stadium(Transform parent)
        {
            this.parent=parent;
            grass=Finish("Turf");
            grass.mainTexture=Resources.Load<Texture2D>("Field");
            grass.SetTexture("_Noise",Resources.Load<Texture2D>("Fibers"));
            grass.SetTexture("_Badge",Resources.Load<Texture2D>("Bolt"));
            var field=new Structure();
            field.Quad(new Vector3(-38,0,-27),new Vector3(38,0,-27),new Vector3(38,0,127),new Vector3(-38,0,127),Color.white);
            Add("Pitch",field,grass);
            sky=Finish("Dusk");
            var dome=new Structure();
            dome.Box(new Vector3(0,48,50),new Vector3(285,150,360),Color.white);
            Add("Skybox",dome,sky);
            stadium=Finish("Arena");
            stadium.mainTexture=Resources.Load<Texture2D>("Crowd");
            stadium.SetTexture("_Print",Resources.Load<Texture2D>("Print"));
            var b=new Structure();
            BuildBowl(b);
            Add("Arena",b,stadium);
        }

        public void Theme(Match game)
        {
            arena=game.settings.arena;
            var home=Swatch.RGB(game.teams[0].primary);
            var away=Swatch.RGB(game.teams[1].primary);
            sky.SetColor("_Horizon",Swatch.RGB(daylight[arena]));
            sky.SetColor("_Sky",Swatch.RGB(heavens[arena]));
            stadium.SetColor("_Horizon",Swatch.RGB(daylight[arena]));
            stadium.SetColor("_ThemeA",home);
            stadium.SetColor("_ThemeB",away);
            stadium.SetVector("_Club",new Vector4(game.settings.home,game.settings.away,0,0));
            grass.SetColor("_Light",Swatch.RGB(tint[arena]));
            grass.SetColor("_Home",home);
            grass.SetColor("_Away",away);
        }

        public void Update(Match game, AthleteView[] players, bool show)
        {
            for(int i=0;i<14;i++)
            {
                Vector3 center=players[i].Spot;
                float high=players[i].bone[0].position.y;
                spots[i]=new Vector4(center.x,center.z,1-Clamp01(high-1.27f),0);
            }
            grass.SetVectorArray("_Spots",spots);
            grass.SetVector("_Lines",new Vector4(game.spot,game.marker,show?1:0,0));
        }

        Material Finish(string name)
        {
            var m=new Material(Resources.Load<Shader>("Shaders/"+name));
            finishes.Add(m);
            return m;
        }

        void Add(string name,Structure shape, Material material)
        {
            Transform child=new GameObject(name).transform;
            child.SetParent(parent,false);
            var m=shape.Bake(name);
            meshes.Add(m);
            child.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            MeshRenderer r=child.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
        }

        void BuildBowl(Structure b)
        {
            var navy=Swatch.RGB("0A132E"); var steel=Swatch.RGB("283554"); var light=Swatch.RGB("EBF9FF");
            var bright=Swatch.RGB("FFE144"); var orange=Swatch.RGB("FF5126");
            for(int s=-1;s<=1;s+=2)
            {
                float z=s>0?109:-9;
                Vector3 foot=new Vector3(0,.02f,z);
                b.Post(foot,foot+Vector3.up*3.4f,.147f,bright,12);
                b.Post(foot,foot+Vector3.up*2.35f,.33f,Color.white,12,3,s>0?1:0);
                b.Post(foot+new Vector3(-3.35f,3.4f,0),foot+new Vector3(3.35f,3.4f,0),.124f,bright,12);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 corner=foot+new Vector3(sign*3.26f,3.4f,0);
                    b.Post(corner,corner+Vector3.up*8.7f,.092f,bright,10);
                    b.Box(corner+new Vector3(.29f,8.61f,0),new Vector3(.7f,.145f,.027f),orange);
                    b.Box(new Vector3(sign*18.62f,.38f,s>0?100:0),new Vector3(.26f,.76f,.26f),orange);
                    b.Box(new Vector3(sign*18.62f,.38f,s>0?109: -9),new Vector3(.26f,.76f,.26f),orange);
                }
                // Sideline equipment and distance boards.
                for(int y=10;y<100;y+=10)
                {
                    b.Box(new Vector3(s*20.1f,.26f,y),new Vector3(.36f,.51f,.77f),orange);
                    b.Box(new Vector3(s*20.1f,.42f,y),new Vector3(.37f,.078f,.79f),navy);
                }
                for(int k=0;k<5;k++)
                {
                    float length=20+k*15;
                    b.Box(new Vector3(s*23.5f,.5f,length),new Vector3(.8f,.17f,6),steel);
                    b.Box(new Vector3(s*23.86f,.88f,length),new Vector3(.12f,.71f,6),navy);
                    for(int i=0;i<2;i++)
                    {
                        b.Box(new Vector3(s*23.64f,.26f,length+(i-.5f)*4),new Vector3(.45f,.55f,.19f),navy);
                        b.Box(new Vector3(s*23.5f,.45f,length+4+i),new Vector3(.72f,.89f,.85f),i==0 ? orange:navy);
                        b.Box(new Vector3(s*23.5f,.92f,length+4+i),new Vector3(.74f,.15f,.88f),light);
                    }
                }
            }
            var boundary=new List<Vector3>();
            // A racetrack bowl with rounded corners, straight sidelines and three tiers.
            for(int side=0;side<4;side++)
            {
                float angle=side*PI*.5f;
                var center=new Vector3(side<2?16:-16,0,side==0 || side==3?104:-4);
                for(int j=0;j<=4;j++)
                {
                    float a=angle+j*PI/8;
                    boundary.Add(center+new Vector3(Sin(a),0,Cos(a))*12);
                }
            }
            Vector3 mid=new Vector3(0,0,50);
            for(int j=0;j<boundary.Count;j++)
            {
                var p=boundary[j]; var q=boundary[(j+1)%boundary.Count];
                int theme=(p.x+q.x)<0?0:1;
                int pieces=Max(1,RoundToInt(Vector3.Distance(p,q)/9));
                for(int section=0;section<pieces;section++)
                {
                    Vector3 a=Vector3.Lerp(p,q,(float)section/pieces);
                    Vector3 d=Vector3.Lerp(p,q,(float)(section+1)/pieces);
                    Vector3 At(Vector3 v,float h,float depth)
                    {
                        Vector3 n=new Vector3(Clamp(v.x/16,-1,1),0,Clamp((v.z-50)/54,-1,1));
                        if (Abs(v.x)>27.98f) n.z=0; else if(v.z>=115.98f || v.z<=-15.98f)n.x=0;
                        else n=(v-new Vector3(Sign(v.x)*16,0,50+Sign(v.z-50)*54)).normalized;
                        return v+n*depth+Vector3.up*h;
                    }
                    void Stripe(float y0,float y1,float d0,float d1,Color color,int kind=0,float tile=1)
                    {
                        b.Quad(At(a,y0,d0),At(d,y0,d0),At(d,y1,d1),At(a,y1,d1),color,kind,theme,tile);
                    }
                    Stripe(-.2f,2,-.3f,-.3f,navy);
                    Stripe(.28f,1.65f,-.36f,-.36f,Color.white,2);
                    Stripe(1.9f,2,-.41f,-.41f,light);
                    Stripe(2,3,0,.1f,steel);
                    Stripe(3,10,.1f,9,Color.white,1,.35f);
                    Stripe(10,10.8f,9,7.3f,navy);
                    Stripe(10.8f,11.95f,7.3f,7.3f,Color.white,2);
                    Stripe(11.95f,12.2f,7.3f,8.4f,light);
                    Stripe(12.2f,18.6f,8.4f,17.9f,Swatch.RGB("93A1CB"),1,.28f);
                    Stripe(18.6f,19.3f,17.9f,15,navy);
                    Stripe(19.3f,19.68f,15,15,Color.white,3);
                    Stripe(19.68f,25.9f,15,24,Swatch.RGB("8392BE"),1,.26f);
                    Stripe(25.9f,27.4f,24,19.1f,navy);
                    Stripe(27.4f,27.72f,19.1f,16.4f,theme==0 ? light : new Color(.72f,.89f,1));
                    Stripe(27.72f,28.54f,16.4f,16.4f,steel);
                    for(int layer=0;layer<3;layer++)
                    {
                        float y0=new[]{3,12.2f,19.7f}[layer],y1=new[]{10,18.6f,25.9f}[layer];
                        float d0=new[]{0,8.25f,14.91f}[layer],d1=new[]{8.85f,17.75f,23.9f}[layer];
                        b.Post(At(a,y0,d0),At(a,y1,d1),.24f,steel,4);
                    }
                    if(section%4==0) b.Post(At(a,20,16),At(a,27.85f,18),.087f,navy,5);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                var p=new Vector3(0,14.6f,side>0?121:-21);
                b.Box(p,new Vector3(25,12,.8f),navy);
                b.Box(p+Vector3.up*6.14f,new Vector3(26,.34f,1.6f),light);
                for(int k=-1;k<=1;k+=2)
                {
                    var anchor=p+new Vector3(6*k,0,-side*.45f);
                    b.Banner(anchor,new Vector3(side,0,0),11.7f,11.2f,Color.white,4,k>0 ? 1 : 0);
                }
                for(int i=0;i<6;i++)
                {
                    var point=new Vector3(41*side,27.8f,-7+i*23);
                    var direction=Vector3.Cross((mid-point).normalized,Vector3.up).normalized;
                    b.Post(point-Vector3.up*10,point,.31f,navy);
                    b.Banner(point,direction,13.7f,5.2f,navy);
                    b.Banner(point+(mid-point).normalized*.21f,direction,13,4.7f,light,6);
                    lamps.Add(point);
                }
                for(int i=-1;i<=1;i+=2)
                {
                    var point=new Vector3(23*i,24,side==1?128:-28);
                    var direction=Vector3.Cross((mid-point).normalized,Vector3.up).normalized;
                    b.Post(point-Vector3.up*14,point,.3f,navy);
                    b.Banner(point,direction,14,5.4f,navy);
                    b.Banner(point+(mid-point).normalized*.34f,direction,13.5f,5,light,6);
                    lamps.Add(point);
                }
            }
        }
        public void Release()
        {
            foreach(var m in meshes) Object.Destroy(m);
            foreach(var m in finishes) Object.Destroy(m);
        }
    }

    public sealed class Structure
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>(), kind = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();

        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,int type=0,int side=0,float tiles=1)
        {
            int n=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            uv.Add(Vector2.zero);uv.Add(new Vector2(tiles,0));uv.Add(new Vector2(tiles,1));uv.Add(Vector2.up);
            for(int i=0;i<4;i++) { colors.Add(color);kind.Add(new Vector2(type,side)); }
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            indices.Add(n+2);indices.Add(n+3);indices.Add(n);
        }
        public void Banner(Vector3 p,Vector3 right,float width,float height,Color color,int type=0,int side=0)
        {
            Vector3 x=right*(width*.5f),y=Vector3.up*(height*.5f);
            Quad(p-x-y,p+x-y,p+x+y,p-x+y,color,type,side);
        }
        public void Box(Vector3 p, Vector3 size,Color color)
        {
            Vector3 x=Vector3.right*size.x*.5f,y=Vector3.up*size.y*.5f,z=Vector3.forward*size.z*.5f;
            for(int sign=-1;sign<=1;sign+=2)
            {
                Vector3 q=p+x*sign;
                Quad(q-y-z,q-y+z,q+y+z,q+y-z,color*.78f);
                q=p+y*sign;Quad(q-x-z,q+x-z,q+x+z,q-x+z,color);
                q=p+z*sign;Quad(q-y-x,q-y+x,q+y+x,q+y-x,color*.89f);
            }
        }
        public void Post(Vector3 start,Vector3 end,float radius,Color color,int n=7,int type=0,int side=0)
        {
            Vector3 axis=(end-start).normalized;
            Vector3 basis=Vector3.Cross(axis,Abs(axis.y)>.96f ? Vector3.forward : Vector3.up).normalized*radius;
            for(int i=0;i<n;i++)
            {
                Vector3 a=Quaternion.AngleAxis(i*360f/n,axis)*basis, b=Quaternion.AngleAxis((i+1)*360f/n,axis)*basis;
                Quad(start+a,start+b,end+b,end+a,color*(.87f+.13f*Sin(i*2*PI/n)),type,side);
            }
        }
        public Mesh Bake(string name)
        {
            var m=new Mesh {name=name,indexFormat=vertices.Count>65535 ? IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(vertices);m.SetColors(colors);m.SetUVs(0,uv);m.SetUVs(1,kind);m.SetTriangles(indices,0);
            m.RecalculateBounds();
            return m;
        }
    }
}
