using System.Collections.Generic;
using UnityEngine;
using static Kiyi.Driving;

namespace Kiyi
{
    // Reference manoeuvres use signed distances and constant-radius turns at parking speed.
    // A negative radius travels backwards. Heading changes are always in world degrees.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Instructor
    {
        public readonly struct Leg
        {
            public readonly float Metres, Degrees;
            public Leg(float lengthOrRadius,float degrees=0)
            {
                Metres=degrees==0?lengthOrRadius:lengthOrRadius*Mathf.Abs(degrees)*Mathf.Deg2Rad;
                Degrees=degrees;
            }
            public float Steer => Mathf.Atan(Degrees*Mathf.Deg2Rad*2.64f/Metres)*Mathf.Rad2Deg/38;
            public static implicit operator Leg(float metres)=>new Leg(metres);
        }
        static Leg Arc(float radius,float angle)=>new Leg(radius,angle);
        public static readonly Leg[][] Lessons={
            new Leg[]{26.5f},
            new Leg[]{11.32f,Arc(4,90),2.68f},
            new Leg[]{21.32f,Arc(-4,-90),-4.32f},
            new Leg[]{12.29f,Arc(6,-45),15.6f,Arc(6,-45),4.8f},
            new Leg[]{23,30.32f,Arc(6,-90),11.18f},
            new Leg[]{6,Arc(7,-40),7.4f,Arc(7,40),8.99f,Arc(-5,50),Arc(-5,-50)},
            new Leg[]{23,9,Arc(5,-90),8.35f,Arc(5,95),Arc(5,-95),6.36f,Arc(4,-60),Arc(-4,-30),-8.268f},
            new Leg[]{13,6.92f,Arc(7,-90),41.58f,Arc(11.62f,-90),34.66f,7.52f,Arc(6,-90),19.6f,Arc(6,90),26.98f}
        };

        public readonly struct Point
        {
            public readonly Vector2 Position;
            public readonly float Yaw;
            public readonly bool Reverse;
            public Point(Vector2 pos,float yaw,bool reverse){Position=pos;Yaw=yaw;Reverse=reverse;}
        }
        public static List<Point> Trace(int lesson)
        {
            var state=Curriculum.Exams[lesson].Start;
            var points=new List<Point>();
            foreach(var leg in Lessons[lesson])
            {
                var rear=state.Position-Ahead(state.Yaw)*1.32f;
                int steps=Mathf.CeilToInt(Mathf.Abs(leg.Metres)/1.3f);
                float dh=leg.Degrees/steps;
                float ds=leg.Metres/steps;
                for(int i=0;i<steps;i++)
                {
                    rear+=Ahead(state.Yaw+dh*.5f)*ds;
                    state.Yaw+=dh;
                    state.Position=rear+Ahead(state.Yaw)*1.32f;
                    points.Add(new Point(state.Position,state.Yaw,ds<0));
                }
            }
            return points;
        }
    }
}
