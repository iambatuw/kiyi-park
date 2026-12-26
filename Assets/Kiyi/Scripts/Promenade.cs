using UnityEngine;
using static Kiyi.Geo;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Kiyi
{
    /// <summary>Pedestrians stay on the two paths between the palms and the seafront cafés.</summary>
    public sealed class Promenade
    {
        sealed class Walker
        {
            public Transform Body, Chest;
            public readonly Transform[] Hips=new Transform[2],Knees=new Transform[2],Arms=new Transform[2];
            public float Height, X, Speed, Phase, West, East, Lane, Heading;

            public void Advance(float dt)
            {
                float next=X+Speed*dt;
                if(Speed>0?next>=East:next<=West)Speed=-Speed;
                float direction=Sign(Speed);
                float target=90*direction;
                Heading=MoveTowardsAngle(Heading,target,dt*210);
                Lane=MoveTowards(Lane,direction*.32f,dt*.98f);
                float alignment=Abs(DeltaAngle(Heading,target));
                X=Clamp(X+Speed*dt*Clamp01(1-alignment/85),West,East);
                Phase+=dt*Abs(Speed)*4.5f*(1-.32f*Clamp01(alignment/120))/Height;
            }
        }
        readonly Walker[] walkers=new Walker[10];
        readonly Transform[] gulls=new Transform[7];
        readonly Transform[,] wings=new Transform[7,2];
        readonly Transform harbor;
        readonly Transform ferry,ferryWake;
        readonly Geo g=new Geo();
        float clock;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        public Promenade(City city)
        {
            harbor=city.Root.Find("Yelkenliler");
            (ferry,ferryWake)=Seafront.Ferry(g,city.Root,city.Paint);
            Color[] shirts={C("EB464A"),C("58CBD8"),C("FFF0CE"),C("FFBD27"),C("654DC9")};
            Color[] skins={C("E3A779"),C("B87452"),C("FFCD9E"),C("8B5644")};
            Color hair=C("422C37"),feet=C("EEECDD"),denim=C("2C4B73"),ink=C("1D2A47");
            for(int i=0;i<walkers.Length;i++)
            {
                Color skin=skins[i%skins.Length],shirt=shirts[i%shirts.Length];
                float direction=i%2==0?1:-1;
                var w=new Walker {X=-53+i*11,Speed=direction*(.93f+.071f*(i*7%6)),Height=.91f+.042f*(i%4),Phase=i,
                    West=-58+.61f*(i%4),East=58-.47f*(i%3),Lane=direction*.32f,Heading=90*direction};
                walkers[i]=w;
                var root=w.Body=new GameObject("Gezinti").transform; root.SetParent(city.Root,false);
                g.Cone(up*.817f,up*1.346f,.164f,.206f,shirt,8);
                g.Ball(up*.839f,V(.35f,.25f,.32f),denim);
                g.Rod(up*1.316f,up*1.473f,.083f,skin,7);
                g.Ball(up*1.56f,V(.312f,.387f,.323f),skin,10,7);
                g.Ball(V(0,1.649f,-.028f),V(.338f,.272f,.339f),hair,10,6);
                g.Box(0,1.557f,.145f,.305f,.059f,.04f,ink);
                if(i%3==0)
                {
                    g.Rod(up*1.683f,up*1.715f,.251f,feet,13);
                    g.Cone(up*1.709f,up*1.799f,.15f,.105f,feet,11);
                    g.Rod(up*1.723f,up*1.745f,.144f,shirt,11);
                }
                if(i%3==1)
                {
                    g.Ball(V(0,1.699f,-.01f),V(.347f,.2f,.342f),denim,8,5);
                    g.Box(0,1.665f,.16f,.302f,.027f,.21f,denim);
                    g.Box(0,1.129f,-.191f,.286f,.37f,.18f,C("D8853B"));
                    g.Box(0,1.063f,-.294f,.245f,.14f,.056f,C("F4AF52"));
                }
                w.Chest=g.Bake(root,"Yolcu",city.Paint).transform;
                for(int j=0;j<2;j++)
                {
                    float leg=j==0?-.09f:.09f;
                    g.Cone(zero,down*.36f,.094f,.071f,denim);
                    g.Rod(down*.346f,down*.425f,.062f,skin);
                    var hip=w.Hips[j]=g.Bake(root,"Adım",city.Paint).transform;
                    hip.localPosition=V(leg,.823f,0);
                    g.Cone(zero,down*.335f,.063f,.044f,skin);
                    g.Box(0,-.37f,.047f,.123f,.093f,.233f,feet);
                    var knee=w.Knees[j]=g.Bake(hip,"Ayak",city.Paint).transform;
                    knee.localPosition=down*.41f;
                    g.Rod(zero,down*.194f,.086f,shirt);
                    g.Rod(down*.187f,down*.298f,.062f,skin);
                    g.Cone(down*.297f,V(0,-.548f,.079f),.062f,.044f,skin);
                    g.Ball(V(0,-.568f,.09f),V(.108f,.146f,.108f),skin,6,4);
                    var arm=w.Arms[j]=g.Bake(w.Chest,"Kol",city.Paint).transform;
                    arm.localPosition=V(leg*2.43f,1.31f,0);
                }
                root.localScale=one*w.Height;
            }
            for(int i=0;i<gulls.Length;i++)
            {
                g.Ball(zero,V(.18f,.18f,.53f),feet,7,4);
                g.Cone(forward*.19f,forward*.386f,.077f,0,C("FFAC2C"),6);
                gulls[i]=g.Bake(city.Root,"Martı",city.Paint,false).transform;
                for(int j=0;j<2;j++)
                {
                    float s=j==0?-1:1;
                    var joint=V(s*.43f,.18f,0);
                    var tip=V(s*.86f,.045f,-.18f);
                    g.Tri(forward*.12f,back*.18f,joint,feet);
                    g.Tri(back*.18f,joint+back*.16f,joint,feet);
                    g.Tri(joint,joint+back*.16f,tip,feet);
                    g.Tri(Vector3.Lerp(joint,tip,.6f),Vector3.Lerp(joint+back*.16f,tip,.6f),tip+back*.055f,ink);
                    wings[i,j]=g.Bake(gulls[i],"Kanat",city.Paint,false,true).transform;
                }
            }
            Step(0);
        }

        public void Step(float dt)
        {
            clock+=dt;
            harbor.localPosition=up*(.096f*Sin(clock*.91f));
            float course=clock*(2*PI/235)+.72f;
            float east=96*Cos(course),north=-124+6*Sin(course);
            float yaw=Atan2(-96*Sin(course),6*Cos(course))*Rad2Deg;
            var heading=Quaternion.Euler(0,yaw,0);
            ferry.SetLocalPositionAndRotation(V(east,-.92f+.023f*Sin(clock*.86f),north),heading);
            ferryWake.SetLocalPositionAndRotation(V(east,-.92f,north),heading);
            ferryWake.localScale=V(1,1,Lerp(.22f,1,Abs(Sin(course))));
            foreach(var w in walkers)
            {
                w.Advance(dt);
                float bob=.032f*Abs(Cos(w.Phase));
                w.Body.localPosition=V(w.X,.16f-w.Height*bob,-64.48f+w.Lane);
                w.Body.localRotation=Quaternion.Euler(0,w.Heading,0);
                w.Chest.localRotation=Quaternion.Euler(0,Sin(w.Phase)*4,0);
                for(int j=0;j<2;j++)
                {
                    float phase=w.Phase+PI*j;
                    float flex=Max(0,Sin(phase));
                    w.Hips[j].localRotation=Quaternion.Euler(21*Cos(phase)-14*flex,0,0);
                    w.Knees[j].localRotation=Quaternion.Euler(6+31*flex,0,0);
                    w.Arms[j].localRotation=Quaternion.Euler(-18*Cos(phase),0,0);
                }
            }
            for(int i=0;i<gulls.Length;i++)
            {
                float a=clock*.115f+i*.87f;
                gulls[i].localPosition=V(48*Cos(a)+4,8.3f+i*1.48f+Sin(clock+i),-57f-19*Sin(a));
                gulls[i].localRotation=Quaternion.LookRotation(V(-48*Sin(a),Cos(clock+i),-19*Cos(a)));
                float flap=Sin(clock*6+i)*26*Clamp01(Sin(clock*.74f+i)+.22f);
                wings[i,0].localRotation=Quaternion.Euler(0,0,-flap);
                wings[i,1].localRotation=Quaternion.Euler(0,0,flap);
            }
        }
    }
}
