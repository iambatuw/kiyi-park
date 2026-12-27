using UnityEngine;
using static Kiyi.Geo;
using static Kiyi.Driving;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Kiyi
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class City
    {
        public readonly Material Paint, Shade;
        public readonly Transform Root;
        readonly Geo g = new Geo();
        readonly System.Random rng = new System.Random(423);
        readonly ParkedCar[] parked=new ParkedCar[Curriculum.FixedCars.Count];
        public readonly Transform Wheel;
        readonly Transform hourHand,minuteHand;
        readonly GameObject clockLight;
        float clockMinutes;
        readonly Color chalk=C("FFF8DA"), yellow=C("FFBC2D"), rail=C("25455E"), red=C("F84A42"), mint=C("3EBEAA");
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        public static readonly string[] Paints={"FF911F","F23450","10D3C2","FFF4DE","4169FF","A650F3","27334B","D1F244"};

        public City(Transform parent)
        {
            Root=new GameObject("Kıyı • Şehir").transform;
            Root.SetParent(parent,false);
            Paint=new Material(Resources.Load<Shader>("Sunlit")){name="Akdeniz • Güneş"};
            Shade=new Material(Resources.Load<Shader>("Contact"));
            Road();
            RoadDetails();
            Blocks();
            Props();
            (hourHand,minuteHand,clockLight)=ClockSquare();
            FishMarket();
            SailWorkshop();
            MarinaService();
            Library();
            Seafront.Harbor(g,Root,Paint,new Material(Resources.Load<Shader>("Lagoon")));
            Wheel=FerrisWheel();
            ParkedCars();
        }

        void Road()
        {
            g.Panel(0,0,0,162,140,C("46536B",.02f));
            foreach(var block in Curriculum.Islands)
            {
                const float rim=.28f;
                var paving=C("F2DDBF");
                g.Box(block.Center.Ground(-.425f),V(block.HalfW*2-rim*2,1.17f,block.HalfL*2-rim*2),paving);
                void Edge(bool alongX,int side,float inset)
                {
                    float fixedAxis=alongX?block.Center.y+side*(block.HalfL-rim*.5f):block.Center.x+side*(block.HalfW-rim*.5f);
                    foreach(var span in Curriculum.CurbRuns(block,alongX,side,inset))
                    {
                        float center=(span.Start+span.End)*.5f,length=span.End-span.Start;
                        float y=span.Shared?-.425f:-.41f,height=span.Shared?1.17f:1.2f;
                        Color color=span.Shared?paving:span.Tile%2==0?chalk:C("E8D4B5");
                        if(alongX)g.Box(center,y,fixedAxis,length,height,rim,color);
                        else g.Box(fixedAxis,y,center,rim,height,length,color);
                    }
                }
                for(int side=-1;side<=1;side+=2)
                {
                    Edge(true,side,0);
                    Edge(false,side,rim);
                }
            }
            g.Bake(Root,"Yollar ve kaldırımlar",Paint,keepReadableInEditor:true);
            for(int axis=0;axis<2;axis++) for(int col=-1;col<2;col++)
            {
                g.At(axis==0?55*col:0,0,axis==1?55*col:0,axis*90);
                for(int row=-1;row<=0;row++)
                {
                    int mid=row*55;
                    for(int p=10;p<47;p+=5) g.Panel(0,.008f,p+mid,.158f,2.44f,chalk);
                    for(int k=-1;k<=1;k+=2)
                    {
                        float z=k>0?mid+45:mid+10;
                        g.Panel(k*2.92f,.011f,z,4.9f,.31f,chalk);
                        for(int j=-5;j<=5;j++)
                            g.Panel(j*.93f,.009f,z+k*1.73f,.49f,2.12f,chalk);
                        for(int j=0;j<2;j++)
                        {
                            float x=k*2.88f,z2=z-k*(4.5f+18*j);
                            g.Panel(x,.008f,z2-.06f*k,.26f,1.94f,chalk);
                            g.Tri(V(x-.82f*k,.008f,z2+.91f*k),V(x,.008f,z2+2.14f*k),V(x+.82f*k,.008f,z2+.91f*k),chalk);
                        }
                    }
                    if(col!=0)
                    {
                        g.Panel(col*5.27f,.01f,mid+27.5f,.178f,42.85f,yellow);
                        g.Panel(col*5.59f,.01f,mid+27.5f,.111f,42.85f,yellow);
                    }
                }
            }
            foreach(var space in Curriculum.Lots)
            {
                g.At(space.Center.Ground(.009f),space.Yaw);
                float w=space.HalfW,l=space.HalfL;
                for(int j=-1;j<=1;j+=2)
                {
                    g.Panel(j*w,0,0,.11f,2*l-.115f,chalk);
                    for(int k=-1;k<=1;k+=2) g.Panel(j*(w-.27f),0,k*l,.65f,.115f,chalk);
                }
                // A painted P marks each allocated space.
                Color ink=C("A1ADBA");
                g.Panel(-.34f,0,0,.17f,1.32f,ink); g.Panel(.09f,0,.58f,.69f,.16f,ink);
                g.Panel(.09f,0,0,.69f,.16f,ink); g.Panel(.36f,0,.29f,.15f,.42f,ink);
            }
            g.Bake(Root,"Yaya geçitleri ve park çizgileri",Paint,false);
            foreach(var p in Curriculum.Cones)
            {
                g.At(p.Ground());
                g.Box(0,.047f,0,.55f,.092f,.55f,rail);
                for(int i=0;i<5;i++)
                    g.Cone(up*(.09f+i*.141f),up*(.231f+i*.141f),.247f-i*.041f,.206f-i*.041f,
                           i%2==0?C("FF601C"):chalk,10);
            }
            g.Bake(Root,"Eğitim konileri",Paint);
            foreach(var sign in Curriculum.StopSigns)
            {
                bool sidewalk=Curriculum.Islands.Exists(block=>block.Contains(sign));
                g.At(sign.Center.Ground(sidewalk?.19f:.012f),sign.Yaw);
                StopSign();
            }
            g.Bake(Root,"DUR levhaları",Paint);
        }

        void StopSign()
        {
            const float height=1.87f;
            g.Box(0,.058f,0,.36f,.116f,.36f,rail);
            g.Rod(up*.115f,up*height,.038f,rail,8);
            Vector3 Rim(int corner,float radius,float depth)
            {
                float angle=(corner+.5f)*PI/4;
                return V(radius*Cos(angle),height+radius*Sin(angle),depth);
            }
            for(int i=0;i<8;i++)
            {
                var a=Rim(i,.38f,.061f);var b=Rim(i+1,.38f,.061f);
                var c=Rim(i,.348f,.061f);var d=Rim(i+1,.348f,.061f);
                g.Quad(a,b,d,c,chalk);
                g.Tri(V(0,height,.061f),c,d,red);
                g.Quad(Rim(i+1,.38f,.022f),Rim(i,.38f,.022f),a,b,rail);
                g.Tri(V(0,height,.022f),Rim(i+1,.38f,.022f),Rim(i,.38f,.022f),rail);
            }

            void Letter(float advance,params Vector2[] path)
            {
                for(int i=1;i<path.Length;i++)
                {
                    var a=V(advance-path[i-1].x,height-.12f+path[i-1].y,.063f);
                    var b=V(advance-path[i].x,height-.12f+path[i].y,.063f);
                    var edge=Cross(forward,b-a).normalized*.016f;
                    g.Quad(a-edge,b-edge,b+edge,a+edge,chalk);
                }
            }
            Letter(.266f,new Vector2(0,0),new Vector2(0,.24f),new Vector2(.095f,.24f),
                new Vector2(.151f,.185f),new Vector2(.151f,.055f),new Vector2(.095f,0),new Vector2(0,0));
            Letter(.072f,new Vector2(0,.24f),new Vector2(0,.043f),new Vector2(.038f,0),new Vector2(.11f,0),
                new Vector2(.15f,.043f),new Vector2(.15f,.24f));
            Letter(-.122f,new Vector2(0,0),new Vector2(0,.24f),new Vector2(.113f,.24f),new Vector2(.15f,.203f),
                new Vector2(.15f,.154f),new Vector2(.11f,.119f),new Vector2(0,.119f));
            Letter(-.122f,new Vector2(.058f,.119f),new Vector2(.166f,0));
        }

        void RoadDetails()
        {
            var seam=C("333C4C",.025f);
            var asphalt=C("434B59",.024f);
            var iron=C("57606B",.10f);

            void UtilityCover(float x,float z,float yaw)
            {
                g.At(x,.0025f,z,yaw);
                g.Panel(0,0,0,2.31f,1.49f,seam);
                g.Panel(.018f,.0008f,-.011f,2.25f,1.44f,asphalt);
                g.Rod(V(.4f,.0014f,-.12f),V(.4f,.0043f,-.12f),.395f,seam,24);
                g.Rod(V(.4f,.004f,-.12f),V(.4f,.0056f,-.12f),.35f,iron,24);
                for(int j=-1;j<=1;j++)
                    g.Panel(.4f,.0059f,-.12f+j*.112f,.43f,.018f,seam);
                for(int side=-1;side<=1;side+=2)
                    g.Panel(.4f+side*.23f,.006f,-.12f,.044f,.12f,seam);
            }

            UtilityCover(-36.3f,-56.9f,3);
            UtilityCover(16.4f,3.92f,0);
            UtilityCover(-3.74f,28.4f,93);
            UtilityCover(54.15f,39.9f,88);

            void Drain(float x,float z,float yaw)
            {
                g.At(x,.004f,z,yaw);
                g.Panel(0,0,0,.87f,.36f,asphalt);
                g.Panel(0,.001f,0,.79f,.29f,iron);
                for(int slot=-3;slot<=3;slot++)
                    g.Panel(slot*.1f,.002f,0,.049f,.211f,seam);
            }

            Drain(29.7f,60.73f,0);
            Drain(50.3f,60.73f,0);
            Drain(60.72f,12.8f,90);
            Drain(60.72f,31.2f,90);
            Drain(-60.72f,Curriculum.LibrarySouth-1,-90);
            Drain(-60.72f,Curriculum.LibraryNorth+1,-90);
            Drain(12.4f,-60.73f,180);
            Drain(-34.2f,-60.73f,180);
            g.Bake(Root,"Yol kapakları ve yağmur ızgaraları",Paint,false);
        }

        void Blocks()
        {
            void Row(string label,float x,float z,float yaw,float span,float depth,int[] styles,int openLot=-1)
            {
                float w=span/styles.Length;
                var along=RightOf(Ahead(yaw));
                int count=0;
                for(int i=0;i<styles.Length;i++)
                {
                    var center=new Vector2(x,z)+along*(w*(i+.5f)-span*.5f);
                    g.At(center.Ground(.16f),yaw);
                    int s=styles[i];
                    int floors=s==0||s==3||s==6?rng.Next(4,7):rng.Next(2,4);
                    int seed=rng.Next(10000);
                    if(i!=openLot)Architecture.Building(g,w-.39f,depth,floors,s,seed);
                    if((i+1)%3==0||i==styles.Length-1)
                        g.Bake(Root,label+" • "+(++count),Paint);
                }
            }
            Row("Kuzey caddesi",0,72.5f,180,120,11,new[]{1,3,2,5,0,6,7,4,3,2});
            Row("Günbatımı",-70,0,90,123,11,new[]{6,1,3,2,0,7,5,4,6,3},openLot:7);
            Row("Gündoğumu",72.5f,0,-90,123,11,new[]{2,4,0,7,3,5,2,3,6,1});
            Row("Sürüş akademisi",41.65f,27.5f,-90,39,9,new[]{2,0,5});
            Row("Butikler",19.5f,44.65f,180,24,6.1f,new[]{4,1});
            Row("Çarşı",-42.55f,27.5f,90,38,8.1f,new[]{7,6,4});
            Row("Kordon",-21,31.2f,180,26,9,new[]{1,2});
            Row("Balıkçılar",-21,43,0,25,7,new[]{5,3});
            Row("Yalılar",-27,-34,180,38,9.5f,new[]{3,5,0});
            Row("Limon sokak",-27,-14.4f,0,38,10.4f,new[]{7,1,6});
            Row("Sahil otelleri",34,-41.7f,180,24,8.9f,new[]{0,4});
            Row("Marina caddesi",41.75f,-21,90,25,8,new[]{2,6});
            Row("Begonvil",26.8f,-21,-90,25,8,new[]{7,1});
        }

        void Props()
        {
            int seed=0;
            void Garden(float x,float z,bool palm)
            {
                g.At(x,.16f,z,seed*17);
                g.Rod(zero,up*.095f,.77f,C("C9956F"),10);
                if(palm) Seafront.Palm(g,rng.Next(47,68)*.1f,++seed);
                else Seafront.Tree(g,rng.Next(39,54)*.1f,++seed);
            }
            for(int side=-1;side<=1;side+=2)
            {
                bool ParkPocket(float z)=>side>0
                    ?z>Curriculum.WorkshopSouth-.8f&&z<Curriculum.WorkshopNorth+.8f
                    :z>Curriculum.LibrarySouth-.8f&&z<Curriculum.LibraryNorth+.8f;
                for(int j=-5;j<=5;j++)
                {
                    float z=j*11,poleZ=z+5.65f;
                    Garden((ParkPocket(z)?65.85f:62.62f)*side,z,j%2==0);
                    if(j<5)
                    {
                        g.At((ParkPocket(poleZ)?65.14f:62)*side,.16f,poleZ,-90*side);
                        Seafront.LightPole(g,j);
                    }
                }
                g.Bake(Root,"Bulvar ağaçları",Paint);
            }
            for(int j=-5;j<=5;j++)
            {
                if(j*11<Curriculum.SquareWest||j*11>Curriculum.SquareEast)
                    Garden(j*11,62.7f,j%3==0);
                Garden(j*11,-63.2f,true);
                if(j==5) continue;
                g.At(j*11+5.5f,.16f,-62,0);Seafront.LightPole(g,j);
                g.At(j*11+5.5f,.16f,-65.5f,180);Seafront.Bench(g);
                g.At(j*11+2.4f,.16f,-67.32f,0); Seafront.Canopy(g,j%2==0?red:mint);
            }
            g.Bake(Root,"Kordon boyu",Paint);
            foreach(var p in new[]{V(35.5f,0,9),V(35.5f,0,22),V(35.5f,0,37),V(8,0,41),V(23,0,41),
                V(-37,0,9),V(-37.3f,0,22),V(-8,0,25.38f),V(-22,0,25.38f),V(-8,0,-8),V(-21,0,-7.42f),
                V(-35,0,-7.42f),V(-47,0,-7.42f),V(21,0,-8),V(21,0,-21),V(21,0,-33),V(21,0,-46),
                V(48,0,-35),V(48,0,-20),V(48,0,-8),V(31,0,-7),V(-44,0,-41),V(-30,0,-41),V(-12,0,-41)})
                Garden(p.x,p.z,++seed%3==0);
            g.Bake(Root,"Sokak bahçeleri",Paint);
            for(int i=0;i<11;i++)
            {
                Garden(-9.2f-i*3.45f,-24.5f,true);
                g.At(-9.2f-i*3.45f,.19f,-24.5f);
                g.Box(0,.33f,0,3.45f,.66f,3.7f,C("72B553"));
            }
            foreach(var pos in new[]{V(31,0,40.7f),V(-7,0,24.66f),V(-8,0,-41.4f),V(20.25f,0,-26)})
            {
                g.At(pos+up*.16f,pos.x>19&&pos.z<0?-90:180);
                g.Rod(zero,up*3.1f,.047f,rail);
                g.Box(0,2.57f,0,1.31f,1.31f,.1f,chalk);
                g.Box(0,2.57f,0,1.21f,1.21f,.12f,C("246ED0"));
                g.Box(-.24f,2.57f,.08f,.148f,.94f,.04f,chalk);
                g.Box(.06f,2.97f,.08f,.58f,.14f,.04f,chalk);
                g.Box(.06f,2.57f,.08f,.58f,.14f,.04f,chalk);
                g.Box(.27f,2.77f,.08f,.16f,.4f,.04f,chalk);
            }
            g.Bake(Root,"Kent mobilyaları",Paint);
        }

        (Transform Hour,Transform Minute,GameObject Light) ClockSquare()
        {
            Color sandstone=C("D6B28F"), limestone=C("EFE0C4"), copper=C("387E79"), ink=C("253649");
            g.At(40,.19f,65.75f);
            g.Box(0,.19f,0,2.25f,.38f,1.76f,sandstone);
            g.Box(0,1.6f,0,1.69f,2.8f,1.3f,limestone);
            for(int i=0;i<4;i++)g.Box(0,.69f+i*.53f,-.659f,1.69f,.025f,.022f,sandstone);
            g.Box(0,3.08f,0,1.88f,.19f,1.54f,sandstone);
            g.Box(0,3.79f,0,1.58f,1.31f,1.22f,limestone);
            g.Box(0,4.49f,0,1.84f,.17f,1.47f,sandstone);
            g.Cone(up*4.57f,up*5.36f,1.02f,.045f,copper,4);
            g.Rod(up*5.35f,up*5.68f,.045f,rail,8);
            g.Ball(up*5.67f,V(.17f,.17f,.17f),yellow,8,5);

            Vector3 dial=V(0,3.82f,-.629f);
            g.Rod(dial,dial-back*.014f,.53f,sandstone,32);
            g.Rod(dial,dial+back*.03f,.46f,chalk,32);
            for(int i=0;i<12;i++)
            {
                float a=i*PI/6;
                Vector3 dir=V(Sin(a),Cos(a),0);
                g.Rod(dial+back*.041f+dir*(i%3==0?.308f:.354f),dial+back*.041f+dir*.403f,.016f,ink,6);
            }
            g.Rod(dial+back*.061f,dial+back*.097f,.057f,copper,10);
            foreach(float x in new[]{36f,44f})
            {
                g.At(x,.19f,65.52f);
                g.Box(0,.23f,0,1.55f,.46f,.7f,sandstone);
                g.Box(0,.48f,0,1.65f,.09f,.78f,limestone);
            }
            g.Bake(Root,"Saat Kulesi Meydanı",Paint);

            Vector3 clockCenter=V(40,.19f+dial.y,65.75f+dial.z);
            g.Rod(back*.051f,back*.052f,.455f,C("F9D598",1),32);
            for(int i=0;i<12;i++)
            {
                float a=i*PI/6;
                var tick=V(Sin(a),Cos(a),0);
                var faceDepth=back*.056f;
                g.Rod(faceDepth+tick*(i%3==0?.3f:.355f),faceDepth+tick*.402f,.015f,ink,6);
            }
            var face=g.Bake(Root,"Saat aydınlatması",Paint,false);
            face.transform.localPosition=clockCenter;
            face.SetActive(false);

            Transform Hand(string name,float length,float radius,float depth)
            {
                g.Rod(down*.035f,up*length,radius,ink,8);
                var hand=g.Bake(Root,name,Paint,false).transform;
                hand.localPosition=clockCenter+back*depth;
                return hand;
            }
            return (Hand("Akrep",.25f,.028f,.064f),Hand("Yelkovan",.363f,.018f,.076f),face);
        }

        public void TickClock(float evening,float seconds)
        {
            bool dusk=evening>.5f;
            clockMinutes=Repeat(clockMinutes+seconds/20,720);
            float minutes=(dusk?1115:725)+clockMinutes;
            hourHand.localRotation=Quaternion.Euler(0,0,-Repeat(minutes,720)*.5f);
            minuteHand.localRotation=Quaternion.Euler(0,0,-Repeat(minutes,60)*6);
            if(clockLight.activeSelf!=dusk)clockLight.SetActive(dusk);
        }

        void FishMarket()
        {
            g.At(-26,.19f,25.38f,180);
            Seafront.FishStall(g,C("287D82"),false);
            g.At(-16.4f,.19f,25.52f,180);
            Seafront.FishStall(g,C("A85B3E"),true);
            g.Bake(Root,"Balıkçılar Sokağı tezgâhları",Paint);
        }

        void SailWorkshop()
        {
            Color wood=C("835941"), rope=C("E7C699"), blue=C("307A86");
            g.At(66.18f,.19f,21.4f,-90);
            g.Box(0,.11f,0,2.75f,.22f,1.18f,wood);
            g.Box(.37f,.48f,-.16f,1.31f,.51f,.67f,wood);
            g.Box(.37f,.76f,-.16f,1.45f,.09f,.75f,C("CF9F70"));

            var foot=V(-.78f,.22f,.14f);var peak=V(-.78f,3.46f,.14f);
            g.Rod(foot,peak,.05f,wood,10);
            var tack=V(-.7f,.66f,.14f);var clew=V(1.01f,.66f,.14f);
            var belly=V(.04f,1.48f,.29f);
            g.Tri(peak,tack,belly,chalk);g.Tri(peak,belly,clew,chalk);
            g.Tri(belly,tack,clew,blue);
            g.Tri(belly,tack,peak,chalk);g.Tri(clew,belly,peak,chalk);
            g.Tri(clew,tack,belly,blue);
            g.Rod(tack,clew,.021f,rope,6);
            g.Rod(peak,clew,.019f,rope,6);
            g.Rod(clew,V(1.21f,.24f,.17f),.016f,rope,6);
            for(int i=0;i<3;i++)
            {
                var center=V(.31f+i*.29f,.93f,-.08f);
                g.Rod(center-back*.14f,center+back*.14f,.14f,wood,14);
                for(int coil=0;coil<5;coil++)
                {
                    var layer=center+back*(-.096f+coil*.044f);
                    g.Rod(layer,layer+back*.037f,.122f,rope,14);
                }
            }
            g.Bake(Root,"Yelken Atölyesi",Paint);
        }

        void MarinaService()
        {
            Color enamel=C("2D5965"), steel=C("A1ADB0"), rubber=C("2A333B"), rust=C("A65043");
            g.At(20.72f,.19f,Curriculum.ServiceBay.Center.y,-90);
            g.Box(0,.46f,0,1.5f,.85f,.77f,rust);
            g.Box(0,.91f,0,1.61f,.09f,.86f,enamel);
            for(int row=0;row<3;row++)
            {
                float h=.26f+row*.205f;
                g.Box(0,h,.392f,1.35f,.172f,.03f,C("B96D5A"));
                g.Box(0,h+.024f,.418f,.74f,.027f,.03f,steel);
                g.Rod(V(-1.09f,.13f+row*.224f,0),V(-1.09f,.32f+row*.224f,0),.36f,rubber,16);
            }
            for(int side=-1;side<=1;side+=2)
                g.Rod(V(side*.78f,0,-.39f),V(side*.78f,2.48f,-.39f),.042f,enamel,8);
            g.Box(0,2.32f,-.32f,1.92f,.62f,.12f,enamel);
            g.Box(0,2.32f,-.251f,1.77f,.51f,.021f,C("497F87"));
            var handle=V(-.41f,2.16f,-.232f);var jaw=V(.2f,2.41f,-.232f);
            g.Rod(handle,jaw,.039f,chalk,8);
            g.Rod(jaw,V(.17f,2.48f,-.232f),.037f,chalk,8);
            g.Rod(jaw,V(.38f,2.39f,-.232f),.037f,chalk,8);
            g.Bake(Root,"Marina Servisi",Paint);
        }

        void Library()
        {
            float z=Curriculum.LibraryBay.Center.y;
            Color plaster=C("E9D0AE"),wood=C("815542"),turquoise=C("317D7B"),ochre=C("C98242");
            g.At(-69.4f,.16f,z,90);
            g.Box(0,.075f,.51f,5.22f,.15f,4.2f,plaster);
            g.Box(0,1.48f,-1.39f,4.64f,2.83f,.29f,plaster);
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(side*2.16f,1.48f,-.24f,.31f,2.83f,2.48f,plaster);
                g.Box(side*2.16f,1.62f,1.016f,.37f,2.9f,.11f,turquoise);
            }
            g.Box(0,3.06f,-.23f,4.92f,.22f,2.68f,ochre);
            g.Box(0,2.62f,1.02f,4.31f,.51f,.22f,turquoise);
            for(int stripe=0;stripe<11;stripe++)
            {
                Color color=stripe%2==0?ochre:chalk;
                float x=(stripe-5)*.424f;
                g.Box(V(x,2.33f,1.56f),V(.424f,.055f,1.45f),color,Quaternion.Euler(12,0,0));
                g.Box(x,2.166f,2.26f,.424f,.12f,.055f,color);
            }
            g.Quad(V(-.56f,2.53f,1.137f),V(0,2.44f,1.137f),V(0,2.65f,1.137f),V(-.56f,2.72f,1.137f),chalk);
            g.Quad(V(0,2.44f,1.137f),V(.56f,2.53f,1.137f),V(.56f,2.72f,1.137f),V(0,2.65f,1.137f),chalk);
            g.Box(0,2.54f,1.145f,.032f,.21f,.017f,turquoise);

            Color[] covers={C("9A493D"),C("E0AA55"),C("577E62"),C("426286"),C("F4DFC6"),C("86617E")};
            for(int row=0;row<3;row++)
            {
                float y=.55f+row*.49f;
                g.Box(0,y,-.86f,3.87f,.075f,.69f,wood);
                for(int book=0;book<31;book++)
                {
                    if((book*7+row*3)%11>8)continue;
                    float x=(book-15)*.117f,h=.205f+.028f*((book*11+row)%6),w=.074f+.009f*(book%4);
                    g.Box(x,y+.039f+h*.5f,-.69f,w,h,.265f,covers[(book*7+row*5)%covers.Length]);
                    g.Box(x,y+h*.7f,-.554f,w*.52f,.017f,.008f,chalk);
                }
            }
            g.Box(0,.55f,.75f,3.61f,.8f,.43f,turquoise);
            g.Box(0,1,.75f,3.76f,.1f,.56f,wood);
            for(int stack=0;stack<4;stack++)
            {
                float x=.44f+stack*.052f;
                g.Box(x,1.071f+stack*.043f,.72f,.43f-stack*.023f,.039f,.32f,covers[stack]);
                g.Box(x,1.071f+stack*.043f,.883f,.37f-stack*.023f,.025f,.009f,chalk);
            }
            for(int tile=-6;tile<=6;tile++)
            {
                float x=tile*.37f;
                g.Panel(x,.152f,2.33f,.355f,.355f,tile%2==0?turquoise:chalk);
                g.Panel(x,.153f,2.33f,.118f,.118f,tile%2==0?chalk:turquoise);
            }
            for(int side=-1;side<=1;side+=2)
            {
                g.At(-67.46f,.16f,z+side*4.15f,90);
                Seafront.Bench(g);
                g.At(-68.55f,.16f,z+side*4.37f);
                g.Cone(zero,up*.43f,.31f,.43f,ochre,12);
                g.Rod(up*.42f,up*.44f,.39f,C("735D46"),12);
                g.Ball(up*.57f,V(.68f,.43f,.73f),C("55795C"),9,6);
            }
            g.Bake(Root,"Mahalle Kütüphanesi",Paint);
        }

        Transform FerrisWheel()
        {
            g.At(-55,10.7f,-84,22);
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-1;j<=1;j+=2) g.Rod(V(j*4,-11.8f,k*3),V(0,0,k*1.85f),.38f,red);
                g.Box(0,-10.72f,0,14,.86f,10,rail);
            }
            g.Bake(Root,"Dönme dolap iskelesi",Paint);
            for(int i=0;i<16;i++)
            {
                float a=i*PI/8;
                Vector3 p=V(Cos(a),Sin(a),0)*9.5f;
                Vector3 q=V(Cos(a+PI/8),Sin(a+PI/8),0)*9.5f;
                for(int k=-1;k<=1;k+=2)
                {
                    g.Rod(p+forward*k,q+forward*k,.127f,chalk);
                    g.Rod(p+forward*k,forward*k,.068f,chalk);
                }
                g.Rod(p-forward,p+forward,.13f,rail);
                g.Ball(p,V(1.83f,1.83f,2.1f),i%3==0?yellow:i%3==1?red:mint);
            }
            g.Rod(back*1.5f,forward*1.5f,1.3f,yellow,16);
            Transform wheel=g.Bake(Root,"Lunapark",Paint).transform;
            wheel.SetPositionAndRotation(V(-55,10.7f,-84),Quaternion.Euler(0,22,0));
            return wheel;
        }

        void ParkedCars()
        {
            int n=0;
            var anadol=Resources.Load<GameObject>("AnadolA1");
            var sahin=Resources.Load<GameObject>("Sahin");
            foreach(var b in Curriculum.FixedCars)
            {
                var classic=b.Center==new Vector2(-26,20.5f)?anadol:
                    b.Center==new Vector2(22,36.5f)?sahin:null;
                Transform car;
                SportsCar art=null;
                if(classic)
                {
                    car=Object.Instantiate(classic,Root).transform;
                    car.name=classic==anadol?"Anadol A1":"Tofaş Şahin";
                    foreach(var renderer in car.GetComponentsInChildren<MeshRenderer>())
                        renderer.sharedMaterial=Paint;
                }
                else
                {
                    art=SportsCar.Create(Root,Paint,n%3,C(Paints[(n*5+3)%8]),0,false);
                    car=art.Root;
                }
                car.SetPositionAndRotation(b.Center.Ground(),Quaternion.Euler(0,b.Yaw,0));
                parked[n]=new ParkedCar(b,car,art,classic&&classic==sahin);
                g.At(b.Center.Ground(.019f),b.Yaw);
                g.Panel(0,0,0,2.6f,5.1f,C("303748"));
                n++;
            }
            g.Bake(Root,"Park gölgeleri",Shade,false);
        }

        internal void RecordParkedImpact(Footprint obstacle,Footprint player,float speed)
        {
            foreach(var car in parked)
            {
                if(!car.Body.Center.Equals(obstacle.Center)||car.Body.HalfW!=obstacle.HalfW||car.Body.HalfL!=obstacle.HalfL)
                    continue;
                var wear=car.Wear;
                wear.Record(car.Body,player,speed);
                car.SetWear(wear,Paint);
                return;
            }
        }

        internal void SaveParkedWear(BodyWear[] to)
        {
            for(int i=0;i<parked.Length;i++)to[i]=parked[i].Wear;
        }

        internal void RestoreParkedWear(BodyWear[] from=null)
        {
            for(int i=0;i<parked.Length;i++)parked[i].SetWear(from==null?default:from[i],Paint);
        }

        sealed class ParkedCar
        {
            public readonly Footprint Body;
            public BodyWear Wear {get;private set;}
            readonly Transform root;
            readonly SportsCar art;
            readonly bool sahin;
            GameObject[] marks;

            public ParkedCar(Footprint body,Transform root,SportsCar art,bool sahin)
            {
                Body=body;
                this.root=root;
                this.art=art;
                this.sahin=sahin;
            }

            public void SetWear(BodyWear wear,Material paint)
            {
                if(Wear.Scraped==wear.Scraped&&Wear.Dented==wear.Dented)return;
                Wear=wear;
                if(art!=null){art.SetWear(wear);return;}

                marks??=new GameObject[8];
                for(int i=0;i<marks.Length;i++)
                {
                    var panel=(ImpactPanel)(1<<(i%4));
                    bool dent=i>=4;
                    bool visible=((dent?wear.Dented:wear.Scraped)&panel)!=0;
                    if(visible&&!marks[i])marks[i]=Mark(panel,dent,paint);
                    if(marks[i]&&marks[i].activeSelf!=visible)marks[i].SetActive(visible);
                }
            }

            GameObject Mark(ImpactPanel panel,bool dent,Material paint)
            {
                bool side=panel==ImpactPanel.Left||panel==ImpactPanel.Right;
                // These two imported bodies use the sill and bumper dimensions from their Blender models.
                float depth=side?(sahin?.806f:.789f):(sahin?2.159f:2.086f);
                float center=side?0:.45f, height=side?.694f:(sahin?.427f:.401f);
                float yaw=panel==ImpactPanel.Left?-90:panel==ImpactPanel.Right?90:panel==ImpactPanel.Rear?180:0;
                var geo=new Geo();
                geo.At(0,0,0,yaw);
                void Strip(float length,float y,float slope,float width,float offset,Color color)
                {
                    Vector3 Point(int step,int edge)
                    {
                        float t=step/6f;
                        return V(center+(t-.5f)*length,y+t*slope+edge*width*Max(.12f,Sin(PI*t)),depth+offset);
                    }
                    for(int i=0;i<6;i++)geo.Quad(Point(i,-1),Point(i+1,-1),Point(i+1,1),Point(i,1),color);
                }
                float size=side?1:.61f;
                if(dent)
                {
                    Strip(.72f*size,height-.012f,-.023f,.044f,0,C("302B33"));
                    Strip(.56f*size,height-.028f,-.019f,.018f,.001f,C("14202A"));
                }
                else
                {
                    Strip(.68f*size,height+.015f,-.04f,.016f,.002f,C("534F51"));
                    Strip(.55f*size,height+.023f,-.047f,.007f,.003f,C("CDC3AC"));
                }
                return geo.Bake(root,PanelName(panel)+(dent?" • ezilme izi":" • sürtünme izi"),paint,false);
            }
        }
    }
}
