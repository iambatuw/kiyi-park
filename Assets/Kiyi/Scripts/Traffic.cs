using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Kiyi.Driving;

namespace Kiyi
{
    // Rounded perimeter with opposite travel directions. Distances are arc lengths.
    public sealed class Traffic
    {
        public sealed class Driver
        {
            public Footprint Body;
            public SportsCar Art;
            public Transform Shadow;
            public float Distance, Speed, Preferred;
            public int Lane;
        }
        public readonly List<Driver> Cars=new List<Driver>();
        const int Count=8;
        public const int Size=2*Count;
        const float Straight=92;
        static float Radius(int lane) => lane==1?11.62f:6.37f;
        static float Section(int lane) => Straight+Radius(lane)*PI*.5f;

        static Footprint At(float distance,int lane)
        {
            float segment=Section(lane);
            float t=Repeat(distance,4*segment);
            int quadrant=FloorToInt(t/segment);
            t-=quadrant*segment;
            Vector2 pos; float yaw;
            float r=Radius(lane);
            if(t<Straight)
            {
                pos=new Vector2(t-46,-46-r);
                yaw=90;
            }
            else
            {
                float a=(t-Straight)/r;
                pos=new Vector2(46+r*Sin(a),-46-r*Cos(a));
                yaw=90-a*Rad2Deg;
            }
            for(int i=0;i<quadrant;i++) pos=new Vector2(-pos.y,pos.x);
            return new Footprint(pos,yaw-90*quadrant+(lane<0?180:0),1.92f,4.38f);
        }

        public Traffic(City city)
        {
            var g=new Geo();
            g.Panel(0,.017f,0,2.6f,5.1f,Geo.C("263542"));
            Transform shadow=g.Bake(city.Root,"Trafik gölgesi",city.Shade,false).transform;
            for(int i=0;i<Count*2;i++)
            {
                var art=SportsCar.Create(city.Root,city.Paint,i%3,Geo.C(City.Paints[(i*5+3)%8]),0,false,liveTraffic:true);
                Cars.Add(new Driver { Art=art,Lane=i<Count?1:-1,Preferred=5.9f+(i*3%4)*.45f,
                    Shadow=i==0?shadow:Object.Instantiate(shadow,city.Root) });
            }
        }

        public void Reset(Footprint avoid)
        {
            for(int i=0;i<Cars.Count;i++)
            {
                var a=Cars[i];
                a.Distance=(i%Count+.45f)*Section(a.Lane)*4/Count;
                a.Speed=a.Preferred;
                if(At(a.Distance,a.Lane).Touches(avoid,6f)) a.Distance-=a.Lane*13;
                a.Body=At(a.Distance,a.Lane);
                a.Art.SetBrakeLights(false);
                Move(a);
            }
        }

        internal void SaveTo(Vector2[] samples)
        {
            for(int i=0;i<Cars.Count;i++)samples[i]=new Vector2(Cars[i].Distance,Cars[i].Speed);
        }

        internal void RestoreFrom(Vector2[] samples)
        {
            for(int i=0;i<Cars.Count;i++)
            {
                var a=Cars[i];
                a.Distance=samples[i].x;
                a.Speed=samples[i].y;
                a.Body=At(a.Distance,a.Lane);
                a.Art.SetBrakeLights(a.Speed<=.1f);
                Move(a);
            }
        }

        public bool Crossing(Vehicle player)
        {
            var forward=Ahead(player.Yaw)*(player.Gear<0?-1:1);
            var approach=player.Position+forward*4;
            foreach(var c in Cars)
            {
                if((c.Body.Center-player.Position).sqrMagnitude>400)continue;
                if(c.Speed<.7f || Vector2.Dot(c.Body.Forward,forward)>.7f)continue;
                var future=approach-c.Body.Center;
                float along=Vector2.Dot(future,c.Body.Forward);
                if(along>-2 && along<2.3f*c.Speed+2 && Mathf.Abs(Vector2.Dot(future,c.Body.Right))<4.7f)return true;
            }
            return false;
        }

        public void Step(float dt,Footprint player)
        {
            for(int i=0;i<Cars.Count;i++)
            {
                var a=Cars[i];
                float length=4*Section(a.Lane);
                var front=Cars[i-i%Count+(i%Count+a.Lane+Count)%Count];
                float gap=Repeat((front.Distance-a.Distance)*a.Lane,length);
                float limit=Clamp01((gap-6)/9)*a.Preferred;
                if((player.Center-a.Body.Center).sqrMagnitude<24*24)
                {
                    for(float j=1;j<=13;j+=2)
                    {
                        if(!At(a.Distance+j*a.Lane,a.Lane).Touches(player,.45f)) continue;
                        limit=Min(limit,Max(0,(j-2)*.88f));
                        break;
                    }
                }
                float previousSpeed=a.Speed;
                a.Speed=MoveTowards(a.Speed,limit,(limit>a.Speed?2.2f:11.3f)*dt);
                float next=Repeat(a.Distance+dt*a.Lane*a.Speed,length);
                var candidate=At(next,a.Lane);
                if(candidate.Touches(player,.05f) || candidate.Touches(front.Body,.5f)) a.Speed=0;
                else {a.Distance=next;a.Body=candidate;}
                a.Art.SetBrakeLights(a.Speed<=.1f||previousSpeed-a.Speed>dt*1.4f);
                Move(a);
            }
        }

        static void Move(Driver a)
        {
            Quaternion turn=Quaternion.Euler(0,a.Body.Yaw,0);
            a.Art.Root.SetPositionAndRotation(a.Body.Center.Ground(.022f),turn);
            a.Shadow.SetPositionAndRotation(a.Body.Center.Ground(),turn);
        }
    }
}
