using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Turfquake
{
    public static class Swatch
    {
        public static Color RGB(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex, out Color c);
            return c;
        }
        public static Color Alpha(this Color c, float a) => new Color(c.r,c.g,c.b,a);
        public static Vector3 Field(this V p, float h=0) => new Vector3(p.x,h,p.y);
    }

    // The kit uses one joint per articulated section. UV2 stores a material key,
    // avoiding a draw call per piece of equipment. All 14 rigs share the mesh.
    public sealed class Kit
    {
        public readonly Mesh body, ball;
        public readonly int[] parents;
        public readonly Vector3[] joints;
        public readonly Material material;
        public Kit()
        {
            material=new Material(Resources.Load<Shader>("Shaders/Gear"))
            { mainTexture=Resources.Load<Texture2D>("Kit") };
            body=Load("Athlete",out parents,out joints);
            ball=Load("Spiral",out _,out _);
        }
        static Vector3 Vec(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());

        static Mesh Load(string path, out int[] parents, out Vector3[] pivots)
        {
            var file=Resources.Load<TextAsset>(path);
            using var r=new BinaryReader(new MemoryStream(file.bytes));
            if (r.ReadUInt32()!=0x31305154) throw new InvalidDataException("Unknown uniform kit version");
            int count=r.ReadInt32(),vertices=r.ReadInt32(),indices=r.ReadInt32();
            parents=new int[count];
            pivots=new Vector3[count];
            var bind=new Matrix4x4[count];
            for(int i=0;i<count;i++)
            {
                parents[i]=r.ReadInt32();
                pivots[i]=Vec(r);
                bind[i]=Matrix4x4.Translate(-pivots[i]);
            }
            var pos=new Vector3[vertices]; var n=new Vector3[vertices];
            var uv=new Vector2[vertices]; var key=new Vector2[vertices]; var bone=new BoneWeight[vertices];
            for(int i=0;i<vertices;i++)
            {
                pos[i]=Vec(r); n[i]=Vec(r);
                uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                int type=r.ReadByte(),joint=r.ReadByte();
                float ao=count==1 ? 1 : Mathf.Lerp(.71f,1,Mathf.Clamp01(pos[i].y/.73f));
                if (type==5 && joint!=2) ao*=.97f-.075f*Mathf.Cos((pos[i].y-1.7f)*11);
                key[i]=new Vector2(type,ao);
                bone[i]=new BoneWeight { boneIndex0=joint,weight0=1 };
            }
            var faces=new int[indices];
            for(int i=0;i<indices;i++) faces[i]=r.ReadUInt16();
            var mesh=new Mesh { name=path,vertices=pos,normals=n,uv=uv,uv2=key,triangles=faces };
            if(count>1) { mesh.bindposes=bind; mesh.boneWeights=bone; }
            mesh.RecalculateBounds();
            Resources.UnloadAsset(file);
            return mesh;
        }
        public void Release()
        {
            Object.Destroy(body); Object.Destroy(ball); Object.Destroy(material);
        }
    }
}
