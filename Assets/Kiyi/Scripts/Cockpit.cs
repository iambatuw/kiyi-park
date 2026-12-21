using UnityEngine;
using UnityEngine.Rendering.Universal;
using static Kiyi.Geo;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Kiyi
{
    /// <summary>High detail interior in driver-eye coordinates. Local +Z points at the windshield.</summary>
    public sealed class Cockpit : System.IDisposable
    {
        readonly Transform root;
        readonly Transform rim, speedNeedle, tachNeedle;
        readonly Camera mirror;
        readonly Material glass;
        readonly RenderTexture reflection;
        readonly float eye;
        readonly int model;
        readonly Geo g=new Geo();
        readonly Color leather=C("192436"), edge=C("0C1322"), spoke=C("40556C",.33f), metal=C("9CAFBD",.6f),
            face=C("0E1B2C"), digits=C("C9ECFF",1), hot=C("FB5048",1), accent, paint;
        readonly Vector3 binnacle = V(.006f,-.143f,.581f);
        readonly Vector3 display = V(.321f,-.156f,.532f);
        readonly Vector3 mount=V(.27f,.129f,.547f);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        readonly Material finish;

        public Cockpit(Transform parent,Material finish,int model,Color paint)
        {
            this.finish=finish;this.model=model;this.paint=paint;
            eye=model==2?1.276f:model==1?1.155f:1.083f;
            accent=model==2?C("FF5243"):model==1?C("E09451"):C("23DED5");
            root=new GameObject("Sürücü kabini").transform;
            root.SetParent(parent,false);
            BuildInterior();
            rim=Wheel();
            speedNeedle=Needle(-1);
            tachNeedle=Needle(1);

            reflection=new RenderTexture(512,144,16,RenderTextureFormat.ARGB32) {
                name="Dikiz aynası",antiAliasing=1,filterMode=FilterMode.Bilinear};
            reflection.Create();
            glass=new Material(Resources.Load<Shader>("Mirror")){mainTexture=reflection};
            mirror=new GameObject("Arka görüş",typeof(Camera)).GetComponent<Camera>();
            mirror.transform.SetParent(root,false);
            mirror.transform.localPosition=V(0,.02f,-2.08f);
            mirror.transform.localRotation=Quaternion.Euler(5,180,0);
            mirror.depth=-2;
            mirror.nearClipPlane=.12f; mirror.farClipPlane=158;
            mirror.fieldOfView=30; mirror.targetTexture=reflection;
            mirror.allowHDR=false; mirror.allowMSAA=false;
            mirror.GetUniversalAdditionalCameraData().renderShadows=false;
            g.Screen(mount+back*.017f,.273f,.076f);
            g.Bake(root,"Dikiz",glass,false);
            Active=false;
        }

        public bool Active
        {
            get=>root.gameObject.activeSelf;
            set{if(value!=Active) root.gameObject.SetActive(value);}
        }

        void BuildInterior()
        {
            // Bonnet and fender ridges. Sports seat is offset to the left of the centre line.
            for(int i=-8;i<8;i++)
            {
                Vector3 Hood(float u,float z)=>V(.348f+u*.894f,-.244f-.125f*z+.073f*Pow(Abs(u),4),.83f+z*1.54f);
                float u=i/8f,v=(i+1)/8f;
                g.Quad(Hood(u,0),Hood(u,1),Hood(v,1),Hood(v,0),paint);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float x=.348f+.83f*side;
                g.Box(V(x,-.39f,.25f),V(.115f,.48f,1.75f),leather);
                g.Box(V(x-side*.034f,-.166f,.23f),V(.072f,.035f,1.53f),spoke);
                g.Box(V(x-side*.063f,-.195f,.38f),V(.026f,.012f,1.35f),accent);
                g.Box(V(x-side*.056f,-.27f,.18f),V(.03f,.051f,.32f),metal);
                var top=V(x-side*.121f,.283f,.28f);
                var foot=V(x,-.182f,.815f);
                g.Cone(foot,top,.085f,.058f,leather,8);
                g.Cone(foot+back*.009f,top+back*.009f,.077f,.047f,edge,8);
                g.Rod(foot+V(-side*.068f,0,-.04f),top+V(-side*.053f,0,-.02f),.008f,spoke);
                g.Rod(top,V(x-side*.12f,.24f,-.38f),.059f,edge);
                // Body-coloured wing mirror housing.
                var p=V(x+.157f*side,-.112f,.617f);
                g.Rod(foot+back*.19f,p,.031f,leather);
                g.Ball(p,V(.238f,.118f,.112f),paint,12,7);
                g.Ball(p+back*.026f,V(.208f,.091f,.092f),edge,12,7);
                g.Ball(p+back*.038f,V(.194f,.081f,.081f),C("669AB7",.78f),12,6);
            }
            g.Box(.348f,.346f,.1f,1.56f,.108f,1.2f,edge);
            g.Box(V(.348f,.288f,.357f),V(1.42f,.083f,.134f),leather,Quaternion.Euler(9,0,0));
            g.Box(V(.337f,-.412f,.687f),V(1.61f,.40f,.295f),leather);
            g.Box(V(.337f,-.218f,.764f),V(1.622f,.053f,.366f),spoke,Quaternion.Euler(-4,0,0));
            g.Box(V(.337f,-.211f,.66f),V(1.615f,.034f,.232f),leather,Quaternion.Euler(7,0,0));
            g.Box(.327f,-.247f,.537f,1.599f,.019f,.016f,accent);
            g.Box(.327f,-.292f,.528f,1.598f,.071f,.027f,edge);
            for(int j=0;j<5;j++)g.Box(.339f,-.318f+.013f*j,.509f,1.544f,.003f,.022f,spoke);
            g.Box(.327f,-.341f,.528f,1.594f,.006f,.042f,metal);

            g.Box(binnacle+forward*.064f,V(.388f,.139f,.126f),edge);
            g.Box(binnacle,V(.377f,.131f,.017f),face);
            g.Box(binnacle+V(0,.081f,.029f),V(.422f,.02f,.155f),leather,Quaternion.Euler(4,0,0));
            for(int k=-1;k<=1;k+=2)
            {
                var p=binnacle+right*k*.11f;
                g.Rod(p,p+back*.014f,.066f,spoke,32);
                g.Rod(p+back*.014f,p+back*.018f,.062f,face,32);
                for(int j=0;j<=32;j++)
                {
                    float a=(-128+256*j/32f)*Deg2Rad;
                    var d=V(Sin(a),Cos(a),0);
                    g.Rod(p+back*.019f+d*.056f,p+back*.019f+d*(j%4==0?.046f:.052f),
                        j%4==0?.0018f:.001f,j>26?hot:digits,5);
                }
                g.Rod(p+back*.019f,p+back*.023f,.009f,metal,12);
            }
            // Air outlets, speaker grille, stitching and drive-mode switch.
            foreach(float x in new[]{-.326f,.573f,.989f})
            {
                var p=V(x,-.275f,.514f);
                g.Rod(p,p+back*.024f,.054f,metal,16);
                g.Rod(p+back*.024f,p+back*.027f,.048f,edge,16);
                for(int k=-2;k<=2;k++)g.Box(x,p.y+k*.014f,.483f,k%2==0?.064f:.082f,.004f,.008f,spoke);
            }
            for(int k=0;k<25;k++)g.Box(.501f+.022f*k,-.23f,.533f,.012f,.002f,.003f,metal);
            g.Box(display+forward*.034f,V(.233f,.144f,.072f),edge);
            g.Box(display+back*.004f,V(.217f,.126f,.012f),C("132B3C"));
            g.Box(display+V(0,.055f,-.012f),V(.202f,.004f,.003f),accent);
            for(int j=0;j<4;j++)
            {
                var p=V(.236f+.059f*j,-.294f,.462f);
                g.Rod(p,p+back*.019f,.023f,spoke,14);
                g.Rod(p+back*.019f,p+back*.031f,.02f,j==1?hot:leather,14);
            }
            g.Box(mount,V(.292f,.09f,.03f),edge);
            g.Rod(mount+up*.04f,mount+V(0,.193f,.072f),.013f,edge);
            g.Box(mount+V(0,-.046f,0),V(.038f,.006f,.028f),leather);
            g.Bake(root,"Ön panel",finish,false);
        }

        Transform Wheel()
        {
            Color grip=model==1?C("985133",.27f):edge;
            for(int k=0;k<48;k++)
            {
                Vector3 P(int i)
                {
                    float a=i*PI/24;
                    return V(.167f*Sin(a),Max(model==0?-.137f:-.17f,.167f*Cos(a)),0);
                }
                g.Rod(P(k),P(k+1),.0175f,k==0||k==47?accent:grip,10);
                if(k%2==0)g.Rod(P(k)*.904f,P(k+1)*.904f,.0016f,accent,5);
            }
            for(int k=-1;k<=1;k+=2)
            {
                g.Rod(V(.048f*k,-.008f,0),V(.159f*k,.012f,0),.024f,spoke,8);
                g.Box(k*.091f,.002f,-.018f,.064f,.043f,.019f,edge);
                g.Box(k*.09f,-.022f,-.026f,.069f,.004f,.004f,accent);
                for(int j=-1;j<=1;j++)
                    g.Box(k*.091f+j*.017f,.001f,-.029f,.009f,.006f,.003f,metal);
                g.Rod(V(k*.02f,-.035f,0),V(k*.042f,-.131f,0),.009f,spoke);
                g.Box(k*.119f,.046f,.031f,.023f,.083f,.012f,metal);
            }
            g.Rod(forward*.08f,back*.02f,.061f,leather,22);
            g.Rod(back*.02f,back*.033f,.054f,edge,22);
            g.Rod(back*.033f,back*.038f,.031f,metal,22);
            g.Rod(back*.038f,back*.041f,.028f,face,22);
            for(int j=-1;j<=1;j++)
                g.Box(V(j*.011f,0,-.043f),V(.006f,.029f,.003f),accent,Quaternion.Euler(0,0,-20));
            Transform wheel=g.Bake(root,"Direksiyon",finish,false).transform;
            wheel.localPosition=V(0,-.291f,.453f);
            return wheel;
        }

        Transform Needle(int k)
        {
            g.Cone(Vector3.zero,up*.055f,.0034f,.0013f,k==1?hot:digits,6);
            Transform t=g.Bake(root,"İbre",finish,false).transform;
            t.localPosition=binnacle+right*k*.11f+back*.025f;
            return t;
        }

        public void Follow(Driving.Vehicle car,Camera cam,float head,bool reverse)
        {
            Quaternion yaw=Quaternion.Euler(0,car.Yaw,0);
            root.SetPositionAndRotation(new Vector3(car.Position.x,eye,car.Position.y)+yaw*V(-.348f,0,-.316f),yaw);
            cam.transform.SetPositionAndRotation(root.position, yaw*Quaternion.Euler(7,head,0));
            cam.fieldOfView=68+Abs(car.Speed)*.28f;
            rim.localRotation=Quaternion.Euler(21,0,0)*Quaternion.Euler(0,0,-car.Steering*5.9f);
            speedNeedle.localRotation=Quaternion.Euler(0,0,128-256*Clamp01(Abs(car.Speed)*3.6f/60));
            tachNeedle.localRotation=Quaternion.Euler(0,0,128-256*Clamp01(car.Rpm/7000));
            mirror.transform.localRotation=Quaternion.Euler(reverse?17:5,180,0);
            mirror.fieldOfView=reverse?46:30;
        }

        public void Readouts(Camera cam,Dashboard d,Driving.Vehicle car,string gear,string modelName)
        {
            Vector2 Project(Vector3 pos)
            {
                var p=cam.WorldToViewportPoint(root.TransformPoint(pos));
                return new Vector2(p.x*d.W,(1-p.y)*d.H);
            }
            float k=d.H/810;
            var p=Project(display+back*.016f);
            var q=Project(binnacle+back*.01f);
            if(p.x>=0&&p.x<=d.W && p.y>0&&p.y<d.H)
            {
                d.Label(modelName,p.x,p.y-24*k,20*k,TintColor("83F1CF"),Dashboard.Italic,1);
                d.Label($"{RoundToInt(car.Rpm)}  rpm",p.x,p.y+6*k,19*k,Color.white,Dashboard.Condensed,1);
                d.Box(p.x-73*k,p.y+27*k,146*k,5*k,TintColor("304759"),2);
                d.Box(p.x-73*k,p.y+27*k,146*k*Clamp01(car.Rpm/6800),5*k,TintColor("FFC548"),2);
            }
            d.Label(gear,q.x,q.y-54*k,17*k,TintColor("FFCE48"),Dashboard.Bold,1);
            d.Label(RoundToInt(Abs(car.Speed)*3.6f).ToString("00"),q.x,q.y-30*k,26*k,Color.white,Dashboard.Condensed,1);
        }

        static Color TintColor(string hex)=>C(hex,1);
        public void Dispose()
        {
            if(mirror)mirror.targetTexture=null;
            reflection.Release();Object.Destroy(reflection);Object.Destroy(glass);
            if(!root)return;
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))Object.Destroy(filter.sharedMesh);
            Object.Destroy(root.gameObject);
        }
    }
}
