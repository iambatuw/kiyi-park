using UnityEngine;

namespace Kiyi
{
    public static class Driving
    {
        public const float StoppedSpeed=.12f, ParkHoldSeconds=1.15f;
        [System.Flags]
        public enum Indicator { Off=0, Left=1, Right=2, Hazards=Left|Right }

        [System.Flags]
        public enum ImpactPanel { None=0, Left=1, Right=2, Front=4, Rear=8 }

        public static string PanelName(ImpactPanel panel)=>panel switch
        {
            ImpactPanel.Left=>"Sol yan",
            ImpactPanel.Right=>"Sağ yan",
            ImpactPanel.Front=>"Ön tampon",
            ImpactPanel.Rear=>"Arka tampon",
            _=>"Gövde"
        };

        public struct BodyWear
        {
            public ImpactPanel Scraped {get;private set;}
            public ImpactPanel Dented {get;private set;}

            public ImpactPanel Record(Footprint car,Footprint obstacle,float impactSpeed)
            {
                var delta=obstacle.ClosestPoint(car.Center)-car.Center;
                if(delta.sqrMagnitude<.0001f)delta=obstacle.Center-car.Center;
                float across=Vector2.Dot(delta,car.Right)/car.HalfW;
                float along=Vector2.Dot(delta,car.Forward)/car.HalfL;
                ImpactPanel panel=Mathf.Abs(across)>Mathf.Abs(along)
                    ? (across<0?ImpactPanel.Left:ImpactPanel.Right)
                    : (along<0?ImpactPanel.Rear:ImpactPanel.Front);
                Scraped|=panel;
                if(DentsOnImpact(obstacle,impactSpeed))Dented|=panel;
                return panel;
            }

            public Vector2 WheelOffsets(bool front,bool left)
            {
                var axle=front?ImpactPanel.Front:ImpactPanel.Rear;
                var side=left?ImpactPanel.Left:ImpactPanel.Right;
                float direction=left?-1:1;
                float toe=(Dented&axle)!=0?direction*(front?6:4):0;
                float camber=(Dented&side)!=0?-direction*5:0;
                return new Vector2(toe,camber);
            }
        }

        public static bool DentsOnImpact(Footprint obstacle,float speed)=>
            speed>=3.75f&&(obstacle.HalfL>.5f||obstacle.HalfW>.5f);

        public static Indicator LitIndicators(Indicator indicator,float seconds) =>
            Mathf.Repeat(seconds,.8f)<.4f?indicator:Indicator.Off;

        public static Vector2 Ahead(float yaw)
        {
            float t=yaw*Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(t),Mathf.Cos(t));
        }
        public static Vector2 RightOf(Vector2 forward) => new Vector2(forward.y,-forward.x);
        public static Vector3 Ground(this Vector2 p, float height=0) => new Vector3(p.x,height,p.y);

        // Both the manoeuvring preview and collisions use this same footprint in XZ.
        public readonly struct Footprint
        {
            public readonly Vector2 Center, Right, Forward;
            public readonly float HalfW, HalfL, Yaw;
            public Footprint(Vector2 center,float yaw,float width,float length)
            {
                Center=center; Yaw=yaw;
                Forward=Ahead(yaw); Right=RightOf(Forward);
                HalfW=width*.5f; HalfL=length*.5f;
            }
            public Vector2 Corner(int x,int z) => Center+Right*(HalfW*x)+Forward*(HalfL*z);

            float Projection(Vector2 axis) =>
                Mathf.Abs(Vector2.Dot(Right,axis))*HalfW + Mathf.Abs(Vector2.Dot(Forward,axis))*HalfL;

            public bool Contains(Footprint other)
            {
                var d=Center-other.Center;
                return Mathf.Abs(Vector2.Dot(d,Right))+other.Projection(Right)<=HalfW+.0001f &&
                       Mathf.Abs(Vector2.Dot(d,Forward))+other.Projection(Forward)<=HalfL+.0001f;
            }

            public bool Touches(Footprint b,float extra=0)
            {
                var d=Center-b.Center;
                if(Mathf.Abs(d.x)>HalfL+HalfW+b.HalfW+b.HalfL+extra ||
                    Mathf.Abs(d.y)>HalfL+HalfW+b.HalfW+b.HalfL+extra) return false;
                return Mathf.Abs(Vector2.Dot(d,Right))<HalfW+b.Projection(Right)+extra &&
                       Mathf.Abs(Vector2.Dot(d,Forward))<HalfL+b.Projection(Forward)+extra &&
                       Mathf.Abs(Vector2.Dot(d,b.Right))<b.HalfW+Projection(b.Right)+extra &&
                       Mathf.Abs(Vector2.Dot(d,b.Forward))<b.HalfL+Projection(b.Forward)+extra;
            }

            public float Distance(Vector2 point)
            {
                var d=point-Center;
                return new Vector2(Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,Right))-HalfW),
                                   Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,Forward))-HalfL)).magnitude;
            }

            public Vector2 ClosestPoint(Vector2 point)
            {
                var delta=point-Center;
                return Center+Right*Mathf.Clamp(Vector2.Dot(delta,Right),-HalfW,HalfW)
                    +Forward*Mathf.Clamp(Vector2.Dot(delta,Forward),-HalfL,HalfL);
            }
        }

        public struct Vehicle
        {
            public Vector2 Position;
            public float Yaw, Speed, Steering, Travel;
            float shiftTime, clutch;
            public int Gear {get;private set;}
            public float Rpm {get;private set;}
            public float Shift => Mathf.Clamp01(clutch/.17f);
            public Vehicle(float x,float z,float yaw)
            {
                Position=new Vector2(x,z); Yaw=yaw;
                Speed=Steering=Travel=shiftTime=clutch=0;
                Gear=1; Rpm=850;
            }
            public Footprint Body => new Footprint(Position,Yaw,1.92f,4.38f);

            // Hysteresis between adjacent gears prevents hunting at a constant road speed.
            void Transmission(float gas,float dt)
            {
                float v=Mathf.Abs(Speed)*3.6f;
                int old=Gear;
                if(Speed<0) Gear=-1;
                else if(Speed>0 && Gear<1) Gear=1;
                else if(v<.01f && Gear>1) Gear=1;
                else if(Gear>0 && clutch<=0)
                {
                    float up=Gear==1?14:Gear==2?26:Gear==3?38:Gear==4?49:100;
                    float down=Gear==5?42:Gear==4?31:Gear==3?20:Gear==2?9:0;
                    if(v>=up) Gear++;
                    else if(v<down) Gear--;
                }
                if(old>0&&Gear>old) clutch=.17f;
                float ratio=Gear<0?211:Gear==1?283:Gear==2?166:Gear==3?119:Gear==4?94:73;
                float load=Mathf.Clamp01(gas*Mathf.Sign(Speed))*(1-Shift);
                Rpm=Mathf.Clamp(850+v*ratio+load*Mathf.Min(540,v*90),850,6800);
                clutch=Mathf.Max(0,clutch-dt);
            }

            public void ContactStop()
            {
                Speed=clutch=shiftTime=0; Gear=Gear<0?-1:1; Rpm=850;
            }

            public void Step(float gas,float turn,bool brake,float dt)
            {
                float v=Mathf.Abs(Speed);
                float steerCap=Mathf.Lerp(38,14,Mathf.InverseLerp(3,13,v));
                Steering=Mathf.MoveTowards(Steering,turn*steerCap,(Mathf.Abs(turn)<.01f?164:109)*dt);
                if(brake || gas==0)
                {
                    Speed=Mathf.MoveTowards(Speed,0,dt*(brake?13.5f:2.55f));
                    shiftTime=0;
                }
                else if(gas*Speed<0)
                {
                    Speed=Mathf.MoveTowards(Speed,0,9.7f*dt);
                    if(Speed==0) shiftTime=.25f;
                }
                else if(shiftTime>0) shiftTime-=dt;
                else
                {
                    float accel=gas>0 ? Mathf.Lerp(3.45f,5.65f,Mathf.InverseLerp(2,7,v)) : 3.25f;
                    if(gas>0) accel*=(1-Shift*.82f)*(Gear>=4?.78f:1);
                    Speed=Mathf.MoveTowards(Speed,gas*(gas>0?15.25f:4.4f),dt*accel);
                }
                Transmission(brake?0:gas,dt);

                // Integrate at the rear axle to keep the rear wheels tracking in tight turns.
                float ds=Speed*dt;
                Travel+=ds;
                float delta=ds*Mathf.Tan(Steering*Mathf.Deg2Rad)/2.64f*Mathf.Rad2Deg;
                Position+=Ahead(Yaw+.5f*delta)*ds+(Ahead(Yaw+delta)-Ahead(Yaw))*1.32f;
                Yaw+=delta;
            }
        }

        public static float Error(float yaw,float target,bool directed)
        {
            float angle=Mathf.Abs(Mathf.DeltaAngle(yaw,target));
            return directed?angle:Mathf.Min(angle,180-angle);
        }

        public static bool InPosition(Vehicle car,Footprint bay,bool directed) =>
            Mathf.Abs(car.Speed)<StoppedSpeed && Error(car.Yaw,bay.Yaw,directed)<=9 && bay.Contains(car.Body);

        public static float ParkingClearance(Footprint car,Footprint obstacle,bool reversing,float nearest)
        {
            if(obstacle.Distance(car.Center)>nearest+Mathf.Sqrt(car.HalfW*car.HalfW+car.HalfL*car.HalfL))
                return nearest;

            int bumper=reversing?-1:1;
            for(int i=-1;i<=1;i++)
                nearest=Mathf.Min(nearest,obstacle.Distance(car.Corner(i,bumper)));
            return nearest;
        }

        public static int Stars(float seconds,float par,int hits) =>
            hits>=3?0:Mathf.Max(1,3-hits-(seconds>par?1:0));

        public static bool IsBetterTour(int hits,float seconds,int bestHits,float bestSeconds) =>
            bestSeconds<=0||hits<bestHits||(hits==bestHits&&seconds<bestSeconds);
    }
}
