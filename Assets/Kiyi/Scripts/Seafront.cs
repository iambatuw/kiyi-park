using UnityEngine;
using static Kiyi.Geo;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Kiyi
{
    public static class Seafront
    {
        static readonly Color Iron=C("21445C",.34f), Cream=C("FFF3D1"), Red=C("EE4C49"), Teal=C("00B4A5"),
            Wood=C("C57343"), Rope=C("FFF2DE"), Sun=C("FFBF31"), Navy=C("193553"), Blue=C("3B8DBB");
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);

        public static void Palm(Geo g, float h, int seed)
        {
            Vector3 p=V(.47f,h,0);
            g.Cone(zero,p,.235f,.106f,C("9F6149"),9);
            for (int j=0;j<7;j++)
            {
                float t=.21f+.10f*j;
                g.Cone(p*t,p*(t+.027f),.245f-.119f*t,.22f-.12f*t,C("D6905D"),7);
            }
            g.Ball(p,V(.65f,.92f,.65f),C("6C8436"));
            for(int k=0;k<12;k++)
            {
                float a=2*PI*k/12+seed;
                Vector3 dir=V(Cos(a),0,Sin(a)), cross=Cross(up,dir);
                float height=(k%3)*.66f, l=Clamp(h*.54f,2.05f,3.65f)*(1-(k%3)*.11f);
                Color leaf=C(k%3==0?"169765":k%3==1?"6AC13B":"A8D53D");
                Vector3 Center(float t) => p+dir*(l*t)+up*((.94f+height*t)*Sin(t*2.4f)-t*t*1.45f+height*t*.63f);
                for(int b=0;b<5;b++)
                {
                    float t=b*.2f;
                    var m=Center(t); var n=Center(t+.2f);
                    float w=.39f*Sin((.08f+t)*PI), w2=b==4?0:.39f*Sin((.28f+t)*PI);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Vector3 s=cross*side-down*(-.38f)+dir*.52f;
                        var o=m+w*s; var q=n+w2*s;
                        if(b!=4)
                        {
                            g.Quad(m,o,q,n,leaf);
                            g.Quad(n,q,o,m,leaf);
                        }
                        else {g.Tri(m,o,n,leaf); g.Tri(n,o,m,leaf);}
                    }
                }
            }
            for (int i=-1;i<=1;i++) g.Ball(p+V(.19f*i,-.34f,.18f),V(.28f,.34f,.3f),C("A16731"),6,4);
        }

        public static void Tree(Geo g, float h, int i)
        {
            g.Cone(zero,up*h*.76f,.21f,.107f,C("845442"),7);
            for(int k=0;k<4;k++)
            {
                float a=i+2.06f*k;
                var p=V(Cos(a)*.79f,.68f*h+.23f*(k%3),Sin(a)*.79f);
                if(k==3) p=up*h*.94f;
                g.Rod(up*(.34f*h),p,.086f,Wood,5);
                g.Ball(p,V(2.3f,2.4f,2.2f)*(h/4.6f),C(k==3?"BADC51":k==2?"65B844":k==1?"4DA754":"8ACE38"),7,5);
            }
        }

        public static void Bench(Geo g)
        {
            for(int i=-1;i<=1;i+=2)
            {
                g.Box(i*.74f,.24f,0,.11f,.48f,.58f,Iron);
                g.Box(i*.74f,.68f,-.25f,.07f,.58f,.08f,Iron);
            }
            for(int i=0;i<4;i++) g.Box(0,.48f,-.235f+.156f*i,1.97f,.065f,.136f,Wood);
            for(int i=0;i<2;i++) g.Box(0,.72f+.18f*i,-.19f,1.97f,.15f,.06f,Wood);
        }

        public static void LightPole(Geo g, int i)
        {
            g.Rod(zero,up*.53f,.15f,Iron,8);
            g.Cone(up*.45f,up*5.3f,.1f,.059f,Iron);
            g.Rod(up*5.3f,V(0,5.74f,1.07f),.062f,Iron);
            g.Box(0,5.73f,1.36f,.42f,.14f,.98f,Iron);
            g.Box(0,5.65f,1.36f,.37f,.057f,.86f,Cream);
            if(i%2==0)
            {
                g.Rod(up*4.55f,V(.94f,4.55f,0),.031f,Iron,6);
                g.Box(.51f,3.76f,0,.78f,1.53f,.032f,i%4==0?Red:Teal);
                g.Rod(V(.51f,3.98f,-.028f),V(.51f,3.98f,.028f),.253f,Sun,14);
                for(int b=0;b<3;b++) g.Box(.51f,3.34f+b*.129f,0,.59f,.048f,.067f,Cream);
            }
        }

        public static void Canopy(Geo g, Color color)
        {
            g.Rod(zero,up*2.62f,.044f,Wood);
            for(int i=0;i<12;i++)
            {
                float a=i*PI/6,b=(i+1)*PI/6;
                var u=V(Cos(a)*1.65f,2.11f,Sin(a)*1.65f);
                var v=V(Cos(b)*1.65f,2.11f,Sin(b)*1.65f);
                Color cloth=i%2==0?Cream:color;
                g.Tri(up*2.69f,v,u,cloth);
                g.Tri(up*2.69f,u,v,cloth);
                g.Quad(v,u,u-up*.16f,v-up*.16f,cloth);
            }
            g.Rod(up*.7f,up*.79f,.71f,Cream,14);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(k,.26f,0,.42f,.46f,.42f,Wood);
                g.Box(k,.51f,0,.49f,.09f,.49f,color);
            }
        }

        public static void FishStall(Geo g,Color canvas,bool tallCrates)
        {
            foreach(float x in new[]{-1.11f,1.11f})
            {
                g.Rod(V(x,0,-.56f),V(x,2.48f,-.56f),.037f,Iron,6);
                g.Rod(V(x,0,.58f),V(x,2.13f,.58f),.037f,Iron,6);
                g.Box(x/2,.43f,0,1.08f,.76f,.84f,Wood);
                for(int slat=0;slat<3;slat++)
                    g.Box(x/2,.25f+slat*.21f,.433f,1.055f,.032f,.027f,Iron);
            }
            g.Box(0,.86f,0,2.24f,.12f,.99f,Cream);
            for(int i=0;i<9;i++)
            {
                float a=-1.22f+i*.271f,b=a+.271f;
                Color cloth=i%3==1?Cream:canvas;
                var rearLeft=V(a,2.53f,-.66f);var frontLeft=V(a,2.1f,.83f);
                var rearRight=V(b,2.53f,-.66f);var frontRight=V(b,2.1f,.83f);
                g.Quad(rearLeft,frontLeft,frontRight,rearRight,cloth);
                g.Quad(rearRight,frontRight,frontLeft,rearLeft,cloth);
                g.Quad(V(a,1.92f,.83f),V(b,1.92f,.83f),V(b,2.1f,.83f),V(a,2.1f,.83f),cloth);
            }

            g.Box(-.43f,1.42f,.64f,1.17f,.33f,.055f,Iron);
            g.Tri(V(-.85f,1.42f,.671f),V(-1.01f,1.56f,.671f),V(-1.01f,1.28f,.671f),Cream);
            g.Tri(V(-.91f,1.42f,.673f),V(-.21f,1.42f,.673f),V(-.57f,1.54f,.673f),Cream);
            g.Tri(V(-.91f,1.42f,.673f),V(-.57f,1.30f,.673f),V(-.21f,1.42f,.673f),Cream);
            g.Ball(V(-.34f,1.44f,.679f),V(.03f,.03f,.018f),Iron,6,4);

            for(int tray=0;tray<3;tray++)
            {
                float x=(tray-1)*.69f,z=tray%2==0?.06f:-.10f;
                g.Box(x,.96f,z,.62f,tallCrates&&tray==2?.18f:.11f,.54f,tray==0?Blue:Wood);
                float surface=tallCrates&&tray==2?1.058f:1.023f;
                g.Panel(x,surface,z,.56f,.47f,C("DAEAEB"));
                for(int fish=0;fish<4;fish++)
                {
                    float fx=x+(fish-1.5f)*.112f,fz=z+(fish%2)*.083f-.031f;
                    g.Ball(V(fx,surface+.018f,fz),V(.078f,.048f,.27f-fish*.018f),
                           fish%2==0?C("758D9B",.36f):C("B8C5B6",.22f),8,4);
                    g.Tri(V(fx,surface+.026f,fz-.09f),V(fx+.043f,surface+.026f,fz-.177f),
                          V(fx-.043f,surface+.026f,fz-.184f),Blue);
                }
            }
        }

        static void Sailboat(Geo g, float s, Color accent)
        {
            Vector3 P(float x,float y,float z)=>V(x,y,z)*s;
            for(int k=-1;k<=1;k+=2)
            {
                var a=P(k*1.26f,.92f,1.83f); var b=P(k*1.26f,.92f,-3.64f);
                g.Quad(a,b,P(k*.87f,-.2f,-3.4f),P(k*.87f,-.2f,1.83f),Cream);
                g.Tri(a,P(0,1.05f,4.58f),P(k*.87f,-.2f,1.83f),Cream);
                g.Tri(P(k*.87f,-.2f,1.83f),P(0,1.05f,4.58f),P(0,-.2f,4),Cream);
                g.Tri(a,b,P(0,.92f,-3.64f),Cream);
                g.Tri(P(0,.92f,-3.64f),P(0,1.05f,4.58f),a,Cream);
                g.Rod(a,b,.093f*s,accent);
                g.Rod(a,P(0,1.05f,4.58f),.093f*s,accent);
            }
            g.Box(P(0,.59f,-3.48f),P(2.32f,.7f,.23f),Cream);
            g.Box(P(0,1.18f,-1.1f),P(1.83f,.55f,2.43f),Navy);
            g.Box(P(0,1.5f,-1.1f),P(1.96f,.12f,2.6f),Cream);
            g.Rod(P(0,.7f,0),P(0,9,0),s*.073f,Iron);
            g.Tri(P(0,1.95f,-.09f),P(0,8.8f,-.09f),P(-.63f,1.95f,-3.6f),Cream);
            g.Tri(P(0,2,.12f),P(0,8,.12f),P(.64f,1.08f,4.2f),accent);
            g.Tri(P(0,9,0),P(0,8.43f,0),P(.15f,8.77f,-1.65f),Red);
        }

        public static (Transform Boat,Transform Wake) Ferry(Geo g,Transform root,Material paint)
        {
            var hull=new[]{V(0,1.18f,6.9f),V(-1.61f,1.06f,5.45f),V(-2.42f,.92f,2.35f),
                V(-2.5f,.88f,-3.58f),V(-2.08f,.88f,-5.88f),V(-1.43f,.88f,-6.45f),
                V(1.43f,.88f,-6.45f),V(2.08f,.88f,-5.88f),V(2.5f,.88f,-3.58f),
                V(2.42f,.92f,2.35f),V(1.61f,1.06f,5.45f)};
            var deck=up*.88f;
            for(int i=0;i<hull.Length;i++)
            {
                var a=hull[i];var b=hull[(i+1)%hull.Length];
                var lowA=V(a.x*.78f,-.43f,a.z*.9f);var lowB=V(b.x*.78f,-.43f,b.z*.9f);
                var beltA=Vector3.Lerp(lowA,a,.44f);var beltB=Vector3.Lerp(lowB,b,.44f);
                g.Quad(lowB,lowA,beltA,beltB,Navy);
                g.Quad(beltB,beltA,a,b,Cream);
                g.Tri(deck,b,a,Wood);
            }

            g.Box(0,1.72f,-.98f,3.83f,1.64f,6.82f,Cream);
            g.Box(0,2.61f,-.93f,4.45f,.15f,7.35f,Teal);
            g.Box(0,3.27f,1.64f,2.79f,1.18f,2.29f,Cream);
            g.Box(0,3.93f,1.68f,3.19f,.16f,2.77f,Navy);
            g.Box(0,3.36f,2.797f,2.37f,.61f,.045f,Iron);
            for(int i=-1;i<=1;i++)
                g.Box(i*.819f,3.37f,2.828f,.731f,.5f,.05f,Blue);
            g.Cone(V(0,2.68f,-2.16f),V(0,4.22f,-2.31f),.53f,.45f,Teal,14);
            g.Cone(V(0,4.06f,-2.29f),V(0,4.25f,-2.31f),.46f,.461f,Iron,14);
            g.Rod(V(0,3.98f,1.47f),V(0,5.06f,1.47f),.053f,Iron,8);
            g.Rod(V(-.64f,4.69f,1.47f),V(.64f,4.69f,1.47f),.025f,Iron,6);
            for(int side=-1;side<=1;side+=2)
            {
                for(int window=0;window<6;window++)
                    g.Box(side*1.932f,1.99f,-3.66f+window*1.02f,.048f,.56f,.75f,Blue);
                for(int i=0;i<5;i++)
                {
                    float z=-4+i*1.2f;
                    g.Rod(V(side*2.11f,2.69f,z),V(side*2.11f,3.09f,z),.029f,Cream,6);
                    if(i<4)g.Rod(V(side*2.11f,3.09f,z),V(side*2.11f,3.09f,z+1.2f),.026f,Cream,6);
                }
                for(int i=0;i<12;i++)
                {
                    Vector3 Ring(float a)=>V(side*2.02f,1.61f+.29f*Cos(a),-2.58f+.29f*Sin(a));
                    g.Rod(Ring(i*PI/6),Ring((i+1)*PI/6),.065f,i%3==0?Cream:Red,6);
                }
            }
            var boat=g.Bake(root,"Körfez vapuru",paint).transform;
            for(int side=-1;side<=1;side+=2)
            {
                var near=V(side*.51f,.025f,-6.1f);
                var far=V(side*3.82f,.025f,-16.1f);
                var end=far+V(side*.85f,0,-1.4f);
                if(side<0)g.Tri(near,far,end,Cream);
                else g.Tri(near,end,far,Cream);
            }
            var wake=g.Bake(root,"Vapur izi",paint,false).transform;
            return (boat,wake);
        }

        public static void Harbor(Geo g, Transform root, Material mat, Material water)
        {
            g.Panel(0,-.92f,0,580,580,Teal);
            g.Bake(root,"Körfez",water,false);
            for(int i=-11;i<=11;i++)
            {
                g.At(i*6,.16f,-69.9f);
                g.Rod(zero,up*1.05f,.155f,Iron);
                g.Rod(up*.95f,up*1.09f,.179f,Cream);
                if(i<11)
                {
                    g.Rod(up*.78f,V(3,.42f,0),.042f,Rope); g.Rod(V(3,.42f,0),V(6,.78f,0),.042f,Rope);
                }
            }
            for(int i=0;i<3;i++)
            {
                g.At(-47+i*41,-.04f,-82);
                for(int j=-12;j<=12;j++) g.Box(0,0,j*.91f,3.6f,.27f,.9f,j%2==0?Wood:C("DD9962"));
                for(int j=-2;j<=2;j++)
                    for(int k=-1;k<=1;k+=2)
                    {
                        Vector3 p=V(k*1.8f,-1.28f,j*5.3f);
                        g.Rod(p,p+up*2.1f,.21f,Iron);
                        g.Rod(p+up*2,p+up*2.19f,.22f,Cream);
                    }
            }
            g.Bake(root,"İskeleler",mat);
            for(int i=0;i<14;i++)
            {
                g.At(-68+10*i,-.93f,-98-7*Sin(i*12),i*39);
                Sailboat(g,.61f+.15f*(i%4),i%3==0?Red:i%3==1?Sun:Teal);
            }
            for(int i=0;i<3;i++) for(int k=-1;k<=1;k+=2)
            {
                g.At(-47+i*41+k*5.6f,-.98f,-79-4*k,12*k);
                Sailboat(g,.87f+(.14f*i),i==1?Teal:k==1?Sun:Red);
            }
            g.Bake(root,"Yelkenliler",mat,true,true);
            g.At(59,-1,-87);
            g.Ball(zero,V(17,5,16),C("657887"));
            g.Ball(up*1.1f,V(13,3.1f,13),C("91B94D"));
            for(int i=0;i<5;i++)
                g.Cone(up*(2.3f+i*2.36f),up*(4.66f+i*2.36f),2.42f-i*.18f,2.24f-i*.18f,i%2==1?Red:Cream,16);
            g.Rod(up*14,up*14.5f,2.21f,Iron,16);
            g.Rod(up*14.5f,up*16.9f,1.16f,Sun,12);
            g.Cone(up*16.9f,up*18.7f,1.87f,0,Red,16);
            for(int i=0;i<8;i++)
            {
                var p=V(Cos(PI*i/4)*1.19f,14.5f,Sin(PI*i/4)*1.19f);
                g.Rod(p,p+up*2.5f,.084f,Iron);
            }
            g.Bake(root,"Deniz feneri",mat);
            var rnd=new System.Random(36);
            for(int i=0;i<44;i++)
            {
                float a=i*PI*2/44;
                g.At(Cos(a)*158,-6,Sin(a)*149);
                float s=rnd.Next(32,66);
                g.Ball(zero,V(s*1.67f,s*(i%4==0?.94f:.66f),s*1.45f),C(i%3==0?"579695":i%3==1?"509CAD":"4C95AB"),9,6);
            }
            for(int i=0;i<30;i++)
            {
                float a=i*PI*2/30;
                g.At(Cos(a)*116,rnd.Next(26,51),Sin(a)*116,i*17);
                for(int j=0;j<4;j++) g.Ball(V(j*5-8,j==1?2:0,j),V(14, j==1?11:5,8),C("FFFCED"),9,6);
            }
            g.Bake(root,"Adalar ve bulutlar",mat,false);
        }
    }
}
