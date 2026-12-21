using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static Kiyi.Geo;

namespace Kiyi
{
    public sealed partial class Cockpit
    {
        // Trim parts use a front datum, so a switch and its recess can share a location
        // without sharing a visible face. Coordinates are metres relative to the driver's eyes.
        static Vector3 V(float x,float y,float z=0)=>new Vector3(x,y,z);
        readonly Geo g=new Geo();
        readonly Color leather=C("192331",.092f), ink=C("090E19",.105f), rubber=C("121B26",.025f),
            graphite=C("394355",.50f), carbon=C("273343",.22f), steel=C("879FB4",.73f),
            bright=C("D0DAE4",.78f), smoke=C("253343",.51f), wood=C("99512C",.30f),
            screen=C("081024",.33f), white=C("D1EDFF",1), red=C("F53C2A",1), amber=C("FFA221",1),
            saddle=C("89462C",.14f), chestnut=C("552B20",.14f), ivory=C("EBCCA0",.6f);
        readonly Color accent, trim, piping, shell, paint;

        void Pad(Vector3 p,float w,float h,float r,float depth,Color mat,float bevel=.002f)
        {
            const int slices=7;
            const int n=slices*4;
            r=Min(r,Min(w,h)*.499f);
            float lip=Min(r*.76f,Min(depth*.46f,bevel));
            Vector3 Perimeter(int i,float inset,float dz)
            {
                i%=n;
                int k=i/slices;
                float a=(k+(i%slices)/(slices-1f))*PI*.5f;
                return p+V((k==0||k==3?1:-1)*(w*.5f-r)+Cos(a)*(r-inset),
                    (k<2?1:-1)*(h*.5f-r)+Sin(a)*(r-inset),dz);
            }
            for(int i=0;i<n;i++)
            {
                var a=Perimeter(i,lip,0); var b=Perimeter(i+1,lip,0);
                var c=Perimeter(i+1,.29f*lip,.29f*lip);var d=Perimeter(i,.29f*lip,.29f*lip);
                var e=Perimeter(i+1,0,lip);var f=Perimeter(i,0,lip);
                var q=Perimeter(i+1,0,depth);var s=Perimeter(i,0,depth);
                g.Tri(p,b,a,mat);
                g.Quad(a,b,c,d,mat);
                g.Quad(d,c,e,f,mat);
                g.Quad(f,e,q,s,mat);
                g.Tri(p+forward*depth,s,q,mat);
            }
        }

        void Hoop(Vector3 p,float radius,float band,Color mat,float start=0,float range=360,int pieces=56)
        {
            Vector3 Axis(int i)
            {
                float a=(start+range*i/pieces)*Deg2Rad;
                return V(Sin(a),Cos(a));
            }
            Vector3 a=Axis(0);
            for(int i=1;i<=pieces;i++)
            {
                Vector3 b=Axis(i);
                g.Quad(p+a*radius,p+b*radius,p+b*(radius-band),p+a*(radius-band),mat);
                a=b;
            }
        }

        void Circle(Vector3 p,float r,float depth,Color mat,int count=44)
        {
            g.Rod(p+forward*depth,p,r,mat,count);
        }

        void Knob(Vector3 p,float r,Color mat,int teeth=28)
        {
            Circle(p+forward*.014f,r*1.21f,.016f,ink);
            Circle(p+forward*.012f,r*1.135f,.003f,steel);
            Circle(p+forward*.002f,r,.011f,graphite);
            g.Cone(p+forward*.002f,p,r,r*.94f,mat,36);
            for(int i=0;i<teeth;i++)
            {
                float a=i*2*PI/teeth;
                var k=p+V(Sin(a),Cos(a))*(r*.99f);
                g.Rod(k+forward*.002f,k+forward*.011f,r*.047f,mat,5);
            }
            Circle(p+back*.001f,r*.84f,.0017f,leather);
            Hoop(p+back*.0014f,r*.76f,.0008f,graphite);
            g.Box(p+V(0,.64f*r,-.0018f),V(.0019f,r*.32f,.0007f),white);
        }

        void Seam(Vector3 a,Vector3 b,Color tone,float spacing=.009f,float width=.00067f)
        {
            int n=Max(1,RoundToInt(Distance(a,b)/spacing));
            for(int i=0;i<n;i++)g.Rod(Vector3.Lerp(a,b,i/(float)n),Vector3.Lerp(a,b,(i+.62f)/n),width,tone,4);
        }

        void AirVent(Vector3 p,float r,bool turbine)
        {
            Circle(p+forward*.004f,r+.005f,.026f,ink);
            Circle(p+forward*.002f,r+.002f,.003f,graphite);
            g.Cone(p+forward*.002f,p,r+.002f,r,steel,48);
            Circle(p+back*.0003f,r*.925f,.0014f,ink);
            Hoop(p+back*.0006f,r*.871f,.0014f,piping);
            if(turbine)
            {
                for(int i=0;i<10;i++)
                {
                    float a=i*PI*.2f;
                    Vector3 k=V(Sin(a),Cos(a));
                    Vector3 t=V(Cos(a),-Sin(a));
                    var c=p+back*.0011f+k*r*.82f;
                    var d=p+back*.007f+k*r*.25f+t*r*.13f;
                    g.Quad(d,c,c+t*r*.19f,d+t*r*.13f,graphite);
                    g.Rod(c,d,.0011f,steel,5);
                }
                Circle(p+back*.009f,r*.29f,.008f,steel,24);
                Circle(p+back*.0106f,r*.22f,.002f,ink,24);
                g.Box(p+back*.0114f,V(.012f,.0015f,.001f),accent);
            }
            else
            {
                for(int i=-3;i<=3;i++)
                {
                    float y=r*.221f*i;
                    float w=Sqrt(r*r*.74f-y*y)*2;
                    g.Box(p+V(0,y,-.003f),V(w,.004f,.005f),graphite);
                    g.Box(p+V(0,y+.0015f,-.0057f),V(w-.004f,.0009f,.0005f),steel);
                }
                Pad(p+V(-.014f,0,-.009f),.012f,.022f,.003f,.005f,steel);
            }
        }

        void StripVent(Vector3 p,float w,float h)
        {
            Pad(p+forward*.003f,w+.012f,h+.012f,.011f,.025f,graphite);
            Pad(p+forward*.001f,w+.006f,h+.006f,.009f,.009f,steel);
            Pad(p,w,h,.007f,.006f,ink);
            for(int i=-2;i<=2;i++)
                g.Box(p+V(0,h*.18f*i,-.001f),V(w-.009f,.003f,.002f),i==0?steel:graphite);
            Pad(p+V(-w*.21f,0,-.008f),.032f,.009f,.003f,.009f,bright);
        }

        void Bolt(Vector3 p,float r)
        {
            Circle(p,r,.002f,steel,12);
            Circle(p+back*.0005f,r*.6f,.0008f,ink,6);
        }
    }
}
