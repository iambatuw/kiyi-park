using System.Collections.Generic;
using UnityEngine;
using static Kiyi.Driving;

namespace Kiyi
{
    public readonly struct Checkpoint
    {
        public readonly Vector2 Point;
        public readonly bool Stop;
        public readonly float Radius;
        public Checkpoint(float x,float z,bool stop=false,float radius=3.5f)
        {
            Point=new Vector2(x,z); Stop=stop; Radius=radius;
        }

        public float HoldSeconds => Stop?.76f:.001f;

        public bool Advance(Vehicle car,float dt,ref float held)
        {
            bool inside=(car.Position-Point).sqrMagnitude<Radius*Radius;
            held=inside&&(!Stop||Mathf.Abs(car.Speed)<StoppedSpeed)?held+dt:0;
            return held>=HoldSeconds;
        }
    }

    public sealed class Lesson
    {
        public readonly string Name, Hint;
        public readonly Vehicle Start;
        public readonly Footprint Bay;
        public readonly Checkpoint[] Route;
        public readonly float Par;
        public readonly bool Directed;
        public Lesson(string name,string hint,Vehicle start,Footprint bay,float par,bool directed,params Checkpoint[] route)
        {
            Name=name; Hint=hint; Start=start; Bay=bay; Par=par; Directed=directed; Route=route;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Curriculum
    {
        public static Footprint Slot(float x,float z,float yaw=0,float width=3.6f,float length=6)
            => new Footprint(new Vector2(x,z),yaw,width,length);

        public static readonly Lesson[] Exams = {
            new Lesson("İlk durak","Konilerin arasından geç. Yeşil alanda fren yap ve dur.",
                new Vehicle(18,10,0),Slot(18,36.5f),35,false,new Checkpoint(18,23)),
            new Lesson("Sağa yanaş","Sağdaki iki aracın arasına önden gir.",
                new Vehicle(22,8,0),Slot(30,22,90),45,true,new Checkpoint(22,15)),
            new Lesson("Geri manevra","Cebi biraz geç. Geri giderken sağa kır ve çizgileri ortala.",
                new Vehicle(23,10,0),Slot(30,26,-90),65,true,new Checkpoint(23,30)),
            new Lesson("Koni koridoru","Kapıları sırayla geç. Son virajda hızını azalt.",
                new Vehicle(-42,-2.65f,90),Slot(-14,20.5f),60,false,
                new Checkpoint(-30,-2.65f),new Checkpoint(-22,4),new Checkpoint(-15,10)),
            new Lesson("Çarşı çıkışı","DUR işaretinde tam dur. Kavşaktan geçip sağdaki cebe gir.",
                new Vehicle(-2.7f,33,180),Slot(15.8f,-25,90),70,true,
                new Checkpoint(-2.7f,10,true),new Checkpoint(-2.7f,-11),new Checkpoint(6,-25)),
            new Lesson("Sahil paraleli","Geçen araçlara yol ver. İki aracın arasına paralel park et.",
                new Vehicle(-46,-57.6f,90),Slot(-24,-46,90,3.35f,7.4f),85,true,
                new Checkpoint(-34,-54,false,4.6f)),
            new Lesson("Ters açı","Kavşakta dur. Çarşıdaki cebe geri gir, aracın burnu yola baksın.",
                new Vehicle(2.6f,-33,0),Slot(-30,20.5f,180),90,true,
                new Checkpoint(2.6f,-10,true),new Checkpoint(-11,2.65f),new Checkpoint(-26,11)),
            new Lesson("Marina sınavı","DUR noktasında trafiği kontrol et. Sahil yolundan otele git.",
                new Vehicle(-2.6f,-32,180),Slot(26,36.5f),115,true,
                new Checkpoint(-2.6f,-45,true),new Checkpoint(14,-57.6f),
                new Checkpoint(43,-57.6f),new Checkpoint(57.6f,-37),
                new Checkpoint(57.6f,-10,true),new Checkpoint(44,2.6f),new Checkpoint(23,8))
        };

        public static readonly Vehicle Cruise=new Vehicle(-16,-57.6f,90);
        public const float SquareWest=32, SquareEast=48, SquareCurb=64.8f;
        public static readonly Footprint SquareBay=Slot(40,62.85f,-90,3.35f,7.8f);
        public const float WorkshopSouth=14, WorkshopNorth=30, WorkshopCurb=64.8f;
        public static readonly Footprint WorkshopBay=Slot(62.85f,22,0,3.35f,7.8f);
        public const float LibrarySouth=-38, LibraryNorth=-23, LibraryCurb=-64.8f;
        public static readonly Footprint LibraryBay=Slot(-62.85f,-30.5f,0,3.35f,7.8f);
        public static readonly Footprint ServiceBay=Slot(15.8f,-41,90);
        static readonly (string Name,Footprint Bay)[] ExtraTourStops={
            ("Balıkçılar Sokağı",Slot(-22,20.5f)),
            ("Akademi Avlusu",Slot(9.5f,18,-90)),
            ("Marina Caddesi",Slot(15.8f,-33,90)),
            ("Saat Kulesi Meydanı",SquareBay),
            ("Yelken Atölyesi",WorkshopBay),
            ("Marina Servisi",ServiceBay),
            ("Mahalle Kütüphanesi",LibraryBay)
        };

        public static int TourStopCount => Exams.Length+ExtraTourStops.Length;

        public static (string Name,Footprint Bay) TourStop(int index) => index<Exams.Length
            ? (Exams[index].Name,Exams[index].Bay) : ExtraTourStops[index-Exams.Length];

        public static readonly List<Footprint> Lots = new List<Footprint>();
        public static readonly List<Footprint> FixedCars = new List<Footprint>();
        public static readonly List<Vector2> Cones = new List<Vector2>();
        public static readonly List<Footprint> Islands = new List<Footprint>();
        public static readonly Footprint[] StopSigns={
            Slot(-6.35f,10,0,.36f,.36f), Slot(6.35f,-10,180,.36f,.36f),
            Slot(-6.1f,-43.75f,0,.36f,.36f), Slot(61.45f,-10,180,.36f,.36f)
        };

        static Curriculum()
        {
            void Island(float x0,float x1,float z0,float z1) =>
                Islands.Add(Slot((x0+x1)/2,(z0+z1)/2,0,x1-x0,z1-z0));
            Island(34,49,6,49); Island(6,34,40,49);
            Island(-49,-36,6,49); Island(-36,-6,24,49);
            Island(-49,-6,-42,-6);
            Island(19.5f,49,-49,-6);
            Island(-81,-61,-66,LibrarySouth); Island(-81,LibraryCurb,LibrarySouth,LibraryNorth);
            Island(-81,-61,LibraryNorth,80);
            Island(61,81,-66,WorkshopSouth); Island(WorkshopCurb,81,WorkshopSouth,WorkshopNorth);
            Island(61,81,WorkshopNorth,80);
            Island(-61,SquareWest,61,80); Island(SquareWest,SquareEast,SquareCurb,80);
            Island(SquareEast,61,61,80); Island(-61,61,-71,-61);
            Lots.Add(SquareBay);
            Lots.Add(WorkshopBay);
            Lots.Add(LibraryBay);

            void Space(float x,float z,float yaw,bool full,float w=3.6f,float l=6)
            {
                Lots.Add(Slot(x,z,yaw,w,l));
                if(full) FixedCars.Add(Slot(x,z,yaw,1.92f,4.38f));
            }
            for(int i=0;i<6;i++)
            {
                Space(10+i*4,36.5f,i%2*180,i==1||i==3||i==5);
                Space(30,10+i*4,i%2==0?90:-90,i==0||i==2||i==5);
                Space(15.8f,-41+i*4,i%2==0?90:-90,i==1||i==3||i==5);
            }
            for(int i=0;i<7;i++) Space(-34+i*4,20.5f,i%2*180,i==0||i==2||i==4||i==6);
            for(int i=0;i<5;i++) Space(-40+8*i,-46,90,i!=2,3.35f,7.4f);
            for(int i=0;i<3;i++) Space(9.5f,14+i*4,-90,i!=1);
            for(int i=0;i<2;i++) Space(15.8f,-13+i*4,90,true);

            foreach(float z in new float[]{15,20,25,30})
            {
                Cones.Add(new Vector2(15.65f,z)); Cones.Add(new Vector2(20.35f,z));
            }
            Cones.AddRange(new[]{new Vector2(-32,1),new Vector2(-30,-5.4f),new Vector2(-25.1f,4.8f),
                new Vector2(-19.6f,1.1f),new Vector2(-20.4f,10.7f),new Vector2(-12.2f,7.5f),
                new Vector2(6.3f,-15.5f),new Vector2(9,-17.4f),new Vector2(10.7f,-19.6f),
                new Vector2(35,3.8f),new Vector2(37,4.4f),new Vector2(39,5)});
        }

        public static IEnumerable<Footprint> Solids()
        {
            foreach(var b in Islands) yield return b;
            foreach(var b in FixedCars) yield return b;
            foreach(var p in Cones) yield return new Footprint(p,0,.48f,.48f);
            foreach(var sign in StopSigns) yield return sign;
        }

        public static IEnumerable<(float Start,float End,int Tile,bool Shared)> CurbRuns(
            Footprint block,bool alongX,int side,float endInset)
        {
            const float epsilon=.0001f;
            float center=alongX?block.Center.x:block.Center.y;
            float half=alongX?block.HalfW:block.HalfL;
            float across=alongX?block.Center.y:block.Center.x;
            float edge=across+side*(alongX?block.HalfL:block.HalfW);
            float min=center-half+endInset,max=center+half-endInset;
            int tiles=Mathf.CeilToInt((max-min)/2);
            float stride=(max-min)/tiles;
            var cuts=new SortedSet<float>{min,max};
            for(int i=1;i<tiles;i++)cuts.Add(min+i*stride);

            var shared=new List<(float Begin,float End)>();
            foreach(var neighbor in Islands)
            {
                float near=alongX?neighbor.Center.y-side*neighbor.HalfL:neighbor.Center.x-side*neighbor.HalfW;
                if(Mathf.Abs(near-edge)>epsilon)continue;
                float otherCenter=alongX?neighbor.Center.x:neighbor.Center.y;
                float otherHalf=alongX?neighbor.HalfW:neighbor.HalfL;
                float left=Mathf.Max(min,otherCenter-otherHalf),right=Mathf.Min(max,otherCenter+otherHalf);
                if(right-left<=epsilon)continue;
                shared.Add((left,right)); cuts.Add(left); cuts.Add(right);
            }

            float start=min;
            foreach(float end in cuts)
            {
                if(end-start<=epsilon)continue;
                float middle=(start+end)*.5f;
                bool joined=shared.Exists(span=>middle>=span.Begin&&middle<=span.End);
                yield return (start,end,Mathf.FloorToInt((middle-min)/stride),joined);
                start=end;
            }
        }
    }
}
