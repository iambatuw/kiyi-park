using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Kiyi.Driving;

namespace Kiyi
{
    // Distances are arc lengths around the two lanes of the boulevard.
    public static class TrafficFlow
    {
        public class Car
        {
            public readonly int Lane;
            public readonly float Preferred;
            public Footprint Body;
            public float Distance,Speed,ImpactBrake;
            public bool Braking;

            public Car(int index)
            {
                Lane=index<LaneSize?1:-1;
                Preferred=5.9f+(index*3%4)*.45f;
            }

            public void BrakeAfterImpact(float speed)
            {
                ImpactBrake=Max(ImpactBrake,speed>=3.75f?1.35f:.35f);
            }
        }

        const int LaneSize=8;
        public const int Size=2*LaneSize;
        const float Straight=92;
        static float Radius(int lane)=>lane==1?11.62f:6.37f;
        static float Section(int lane)=>Straight+Radius(lane)*PI*.5f;

        internal static Footprint At(float distance,int lane)
        {
            float segment=Section(lane);
            float t=Repeat(distance,4*segment);
            int quadrant=FloorToInt(t/segment);
            t-=quadrant*segment;
            Vector2 pos;
            float yaw;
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
            for(int i=0;i<quadrant;i++)pos=new Vector2(-pos.y,pos.x);
            return new Footprint(pos,yaw-90*quadrant+(lane<0?180:0),1.92f,4.38f);
        }

        public static void Reset(IReadOnlyList<Car> cars,Footprint avoid)
        {
            for(int i=0;i<cars.Count;i++)
            {
                var car=cars[i];
                car.Distance=(i%LaneSize+.45f)*Section(car.Lane)*4/LaneSize;
                car.Speed=car.Preferred;
                car.ImpactBrake=0;
                if(At(car.Distance,car.Lane).Touches(avoid,6))car.Distance-=car.Lane*13;
                car.Body=At(car.Distance,car.Lane);
                car.Braking=false;
            }
        }

        public static bool Crossing(IReadOnlyList<Car> cars,Vehicle player)
        {
            var forward=Ahead(player.Yaw)*(player.Gear<0?-1:1);
            var approach=player.Position+forward*4;
            foreach(var car in cars)
            {
                if((car.Body.Center-player.Position).sqrMagnitude>400)continue;
                if(car.Speed<.7f||Vector2.Dot(car.Body.Forward,forward)>.7f)continue;
                var future=approach-car.Body.Center;
                float along=Vector2.Dot(future,car.Body.Forward);
                if(along>-2&&along<2.3f*car.Speed+2&&Abs(Vector2.Dot(future,car.Body.Right))<4.7f)return true;
            }
            return false;
        }

        public static void Step(IReadOnlyList<Car> cars,float dt,Footprint player)
        {
            for(int i=0;i<cars.Count;i++)
            {
                var car=cars[i];
                float length=4*Section(car.Lane);
                var front=cars[i-i%LaneSize+(i%LaneSize+car.Lane+LaneSize)%LaneSize];
                float gap=Repeat((front.Distance-car.Distance)*car.Lane,length);
                float limit=Clamp01((gap-6)/9)*car.Preferred;
                bool impactStop=car.ImpactBrake>0;
                car.ImpactBrake=Max(0,car.ImpactBrake-dt);
                if(impactStop)limit=0;
                else if((player.Center-car.Body.Center).sqrMagnitude<24*24)
                {
                    for(float ahead=1;ahead<=13;ahead+=2)
                    {
                        if(!At(car.Distance+ahead*car.Lane,car.Lane).Touches(player,.45f))continue;
                        limit=Min(limit,Max(0,(ahead-2)*.88f));
                        break;
                    }
                }
                float previousSpeed=car.Speed;
                car.Speed=MoveTowards(car.Speed,limit,(limit>car.Speed?2.2f:11.3f)*dt);
                float next=Repeat(car.Distance+dt*car.Lane*car.Speed,length);
                var candidate=At(next,car.Lane);
                if(candidate.Touches(player,.05f)||candidate.Touches(front.Body,.5f))car.Speed=0;
                else {car.Distance=next;car.Body=candidate;}
                car.Braking=impactStop||car.Speed<=.1f||previousSpeed-car.Speed>dt*1.4f;
            }
        }
    }
}
