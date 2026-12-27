using System.Collections.Generic;
using UnityEngine;
using static Kiyi.Driving;

namespace Kiyi
{
    public sealed class Traffic
    {
        public sealed class Driver : TrafficFlow.Car
        {
            public readonly SportsCar Art;
            public readonly Transform Shadow;
            public BodyWear Wear;

            public Driver(int index,SportsCar art,Transform shadow) : base(index)
            {
                Art=art;
                Shadow=shadow;
            }

            public void RecordImpact(Footprint other,float speed)
            {
                Wear.Record(Body,other,speed);
                Art.SetWear(Wear);
            }
        }

        public readonly List<Driver> Cars=new List<Driver>();
        public const int Size=TrafficFlow.Size;
        bool needsPresentation;

        public Traffic(City city)
        {
            var g=new Geo();
            g.Panel(0,.017f,0,2.6f,5.1f,Geo.C("263542"));
            Transform shadow=g.Bake(city.Root,"Trafik gölgesi",city.Shade,false).transform;
            for(int i=0;i<Size;i++)
            {
                var art=SportsCar.Create(city.Root,city.Paint,i%3,Geo.C(City.Paints[(i*5+3)%8]),0,false,liveTraffic:true);
                Cars.Add(new Driver(i,art,i==0?shadow:Object.Instantiate(shadow,city.Root)));
            }
        }

        public void Reset(Footprint avoid)
        {
            TrafficFlow.Reset(Cars,avoid);
            foreach(var car in Cars)car.Wear=default;
            MoveAll();
        }

        internal void SaveTo(Vector2[] samples,BodyWear[] wear)
        {
            for(int i=0;i<Cars.Count;i++)
            {
                samples[i]=new Vector2(Cars[i].Distance,Cars[i].Speed);
                wear[i]=Cars[i].Wear;
            }
        }

        internal void RestoreFrom(Vector2[] samples,BodyWear[] wear)
        {
            for(int i=0;i<Cars.Count;i++)
            {
                var a=Cars[i];
                a.Distance=samples[i].x;
                a.Speed=samples[i].y;
                a.Body=TrafficFlow.At(a.Distance,a.Lane);
                a.Braking=a.Speed<=.1f;
                a.Wear=wear[i];
            }
            MoveAll();
        }

        public bool Crossing(Vehicle player)=>TrafficFlow.Crossing(Cars,player);

        public void Step(float dt,Footprint player)
        {
            TrafficFlow.Step(Cars,dt,player);
            needsPresentation=true;
        }

        public void Present()
        {
            if(needsPresentation)MoveAll();
        }

        void MoveAll()
        {
            needsPresentation=false;
            foreach(var a in Cars)
            {
                a.Art.SetBrakeLights(a.Braking);
                a.Art.SetWear(a.Wear);
                Quaternion turn=Quaternion.Euler(0,a.Body.Yaw,0);
                a.Art.Root.SetPositionAndRotation(a.Body.Center.Ground(.022f),turn);
                a.Shadow.SetPositionAndRotation(a.Body.Center.Ground(),turn);
            }
        }
    }
}
