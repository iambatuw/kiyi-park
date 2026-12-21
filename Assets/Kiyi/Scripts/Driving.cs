using UnityEngine;

namespace Kiyi
{
    public static class Driving
    {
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
        }

        public struct Vehicle
        {
            public Vector2 Position;
            public float Yaw, Speed, Steering, Travel;
            float shiftTime;
            public Vehicle(float x,float z,float yaw)
            {
                Position=new Vector2(x,z); Yaw=yaw;
                Speed=Steering=Travel=shiftTime=0;
            }
            public Footprint Body => new Footprint(Position,Yaw,1.92f,4.38f);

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
                    Speed=Mathf.MoveTowards(Speed,gas*(gas>0?15.25f:4.4f),dt*accel);
                }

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
            Mathf.Abs(car.Speed)<.12f && Error(car.Yaw,bay.Yaw,directed)<=9 && bay.Contains(car.Body);

        public static int Stars(float seconds,float par,int hits) =>
            hits>=3?0:Mathf.Max(1,3-hits-(seconds>par?1:0));
    }
}
