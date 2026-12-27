using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kiyi
{
    // All positions are in metres. One batch per block keeps frustum culling useful.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Geo
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> faces = new List<int>();
        static readonly Dictionary<string, Color> palette = new Dictionary<string, Color>();
        Vector3 offset;
        Quaternion axes = Quaternion.identity;

        public static Color C(string hex, float gloss = .08f)
        {
            if (!palette.TryGetValue(hex, out Color c))
            {
                if (!ColorUtility.TryParseHtmlString(hex[0] == '#' ? hex : "#" + hex, out c))
                    throw new ArgumentException(hex);
                palette.Add(hex, c);
            }
            c.a = gloss;
            return c;
        }

        public void At(Vector3 position, float yaw = 0)
        {
            offset = position;
            axes = Quaternion.Euler(0, yaw, 0);
        }
        public void At(float x = 0, float y = 0, float z = 0, float yaw = 0) => At(new Vector3(x,y,z),yaw);

        void Vertex(Vector3 p, Vector3 n, Color c)
        {
            points.Add(offset + axes * p);
            normals.Add(axes * n);
            colors.Add(c);
            uv.Add(Vector2.zero);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int i = points.Count;
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Vertex(a,n,color); Vertex(b,n,color); Vertex(c,n,color); Vertex(d,n,color);
            faces.Add(i); faces.Add(i+1); faces.Add(i+2);
            faces.Add(i); faces.Add(i+2); faces.Add(i+3);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int i = points.Count;
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Vertex(a,n,color); Vertex(b,n,color); Vertex(c,n,color);
            faces.Add(i); faces.Add(i+1); faces.Add(i+2);
        }

        public void Box(float x,float y,float z,float w,float h,float d,Color color)
            => Box(new Vector3(x,y,z), new Vector3(w,h,d),color);

        public void Box(Vector3 center, Vector3 size, Color color, Quaternion rotation = default)
        {
            if (rotation.x==0 && rotation.y==0 && rotation.z==0 && rotation.w==0) rotation = Quaternion.identity;
            Vector3 r = rotation * Vector3.right * (.5f*size.x);
            Vector3 u = rotation * Vector3.up * (.5f*size.y);
            Vector3 f = rotation * Vector3.forward * (.5f*size.z);
            Face(center+f,r,u,color); Face(center-f,-r,u,color);
            Face(center+r,-f,u,color); Face(center-r,f,u,color);
            Face(center+u,r,-f,color); Face(center-u,r,f,color);
        }

        void Face(Vector3 p, Vector3 right, Vector3 up, Color c)
            => Quad(p-right-up,p+right-up,p+right+up,p-right+up,c);

        public void Rod(Vector3 start,Vector3 end,float radius,Color color,int sides=8)
            => Cone(start,end,radius,radius,color,sides);

        public void Cone(Vector3 start, Vector3 end, float radiusStart, float radiusEnd, Color color, int sides=8)
        {
            Vector3 n=(end-start).normalized;
            Vector3 u=Vector3.Cross(n,Mathf.Abs(n.y)>.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 v=Vector3.Cross(n,u);
            Vector3 p=u;
            for(int i=1; i<=sides; ++i)
            {
                float a=2*Mathf.PI*i/sides;
                Vector3 q=Mathf.Cos(a)*u+Mathf.Sin(a)*v;
                Vector3 lo=start+p*radiusStart, hi=end+p*radiusEnd;
                Vector3 lo2=start+q*radiusStart, hi2=end+q*radiusEnd;
                if(radiusStart>0) Tri(start,lo2,lo,color);
                if(radiusEnd>0) Tri(end,hi,hi2,color);
                if(radiusStart<=0) Tri(lo,hi2,hi,color);
                else if(radiusEnd<=0) Tri(lo,lo2,hi,color);
                else Quad(lo,lo2,hi2,hi,color);
                p=q;
            }
        }

        public void Ball(Vector3 center, Vector3 size, Color color, int segments=8, int rings=5)
        {
            Vector3 Point(int i, int j)
            {
                float a=j*2*Mathf.PI/segments,b=i*Mathf.PI/rings;
                return center+Vector3.Scale(new Vector3(Mathf.Sin(b)*Mathf.Cos(a),Mathf.Cos(b),Mathf.Sin(b)*Mathf.Sin(a)),size)*.5f;
            }
            for(int i=0;i<rings;i++)
                for(int j=0;j<segments;j++)
                {
                    var a=Point(i,j); var b=Point(i,j+1); var c=Point(i+1,j+1); var d=Point(i+1,j);
                    if(i==0) Tri(a,c,d,color);
                    else if(i==rings-1) Tri(a,b,c,color);
                    else Quad(a,b,c,d,color);
                }
        }

        public void Panel(float x,float y,float z,float width,float depth,Color color)
        {
            int i=uv.Count;
            Face(new Vector3(x,y,z),Vector3.right*width*.5f,Vector3.back*depth*.5f,color);
            uv[i]=Vector2.zero; uv[i+1]=Vector2.right; uv[i+2]=Vector2.one; uv[i+3]=Vector2.up;
        }

        public void SmoothQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,
            Vector3 na,Vector3 nb,Vector3 nc,Vector3 nd,Color color)
        {
            int i=points.Count;
            Vertex(a,na,color); Vertex(b,nb,color); Vertex(c,nc,color); Vertex(d,nd,color);
            faces.Add(i);faces.Add(i+1);faces.Add(i+2);
            faces.Add(i);faces.Add(i+2);faces.Add(i+3);
        }

        public void Screen(Vector3 center,float width,float height, float radius=0)
        {
            if(radius>0)
            {
                // Mirror glass has a curved perimeter, with a continuous planar projection.
                Vector2 Point(int j)
                {
                    j%=36;
                    int q=j/9;
                    float a=(q+(j%9)/8f)*Mathf.PI*.5f;
                    return new Vector2((q==1||q==2?-1:1)*(.5f*width-radius)+Mathf.Cos(a)*radius,
                        (q>=2?-1:1)*(.5f*height-radius)+Mathf.Sin(a)*radius);
                }
                for(int j=0;j<36;j++)
                {
                    int k=uv.Count;
                    var a=Point(j); var b=Point(j+1);
                    Tri(center,center+(Vector3)b,center+(Vector3)a,Color.white);
                    uv[k]=Vector2.one*.5f;
                    uv[k+1]=uv[k]+new Vector2(b.x/width,b.y/height);
                    uv[k+2]=uv[k]+new Vector2(a.x/width,a.y/height);
                }
                return;
            }
            int i=uv.Count;
            var w=Vector3.right*width*.5f;
            var h=Vector3.up*height*.5f;
            Quad(center-w-h,center-w+h,center+w+h,center+w-h,Color.white);
            uv[i]=Vector2.zero; uv[i+1]=Vector2.up; uv[i+2]=Vector2.one; uv[i+3]=Vector2.right;
        }

        public void Line(Vector3 a, Vector3 b, float width, Color color)
        {
            var s = Vector3.Cross(Vector3.up,b-a).normalized*width*.5f;
            Quad(a-s,b-s,b+s,a+s,color);
        }

        public GameObject Bake(Transform parent,string label,Material mat,bool shadow=true,bool twoSided=false,bool keepReadableInEditor=false)
        {
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            var mesh=new Mesh {name=label,indexFormat=points.Count>65534 ? IndexFormat.UInt32: IndexFormat.UInt16};
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(0,uv);
            if(twoSided)
            {
                int count=faces.Count;
                for(int i=count-1;i>=0;i--) faces.Add(faces[i]);
            }
            mesh.SetTriangles(faces,0,true);
#if UNITY_EDITOR
            mesh.UploadMeshData(!keepReadableInEditor);
#else
            mesh.UploadMeshData(true);
#endif
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=go.AddComponent<MeshRenderer>();
            mr.sharedMaterial=mat;
            mr.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
            mr.lightProbeUsage=LightProbeUsage.Off;
            mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
            points.Clear(); normals.Clear(); colors.Clear(); faces.Clear(); uv.Clear(); At();
            return go;
        }
    }
}
