using System;
using Kiyi;
using UnityEngine;
using static Kiyi.Driving;

public static class RulesTest
{
    static int n;
    static void Check(bool ok,string name)
    {
        if(!ok) throw new Exception("Failed: "+name);
        n++;
    }
    public static void Main()
    {
        var bay = new Footprint(new Vector2(8,12),0,3.4f,6f);
        var car = new Vehicle(8,12,0);
        Check(bay.Contains(car.Body),"centred");
        Check(!bay.Contains(new Vehicle(8.76f,12,0).Body),"right edge");
        Check(!bay.Contains(new Vehicle(8,12.82f,0).Body),"front edge");
        Check(!bay.Contains(new Vehicle(8.66f,12,6).Body),"corner");
        Check(!car.Body.Touches(new Footprint(new Vector2(8,15.21f),0,2,2)),"outside");
        Check(car.Body.Touches(new Footprint(new Vector2(8,15.17f),0,2,2)),"nose");
        Check(car.Body.Touches(new Footprint(new Vector2(9.98f,12),45,2,2)),"rotated overlap");
        Check(!car.Body.Touches(new Footprint(new Vector2(12,12),45,2,2)),"rotated miss");
        Check(InPosition(car,bay,true),"correct orientation");
        Check(!InPosition(new Vehicle(8,12,180),bay,true),"wrong orientation");
        Check(InPosition(new Vehicle(8,12,179),bay,false),"two-way");
        Check(!InPosition(new Vehicle(8,12,11),bay,true),"skew");
        Check(InPosition(new Vehicle(8,12,359),bay,true),"wrap angle");
        car.Speed = .5f;
        Check(!InPosition(car,bay,true),"moving");
        car=new Vehicle(0,0,0);
        for(int i=0;i<100;i++) car.Step(1,0,false,.01f);
        Check(car.Position.y>1 && car.Position.x==0,"forward");
        for(int i=0;i<100;i++) car.Step(1,1,false,.01f);
        Check(car.Position.x>0 && car.Yaw>0,"right");
        for(int i=0;i<30;i++) car.Step(1,0,true,.01f);
        for(int i=0;i<100;i++) car.Step(0,0,true,.01f);
        Check(car.Speed==0,"brake");
        car=new Vehicle(0,0,0);
        for(int i=0;i<150;i++) car.Step(-1,1,false,.01f);
        Check(car.Position.y<0 && car.Yaw<0,"reverse");
        car=new Vehicle(0,0,0);
        car.Speed=1.5f;
        for(int i=0;i<24;i++) car.Step(-1,0,false,.01f);
        Check(car.Speed==0,"direction delay");
        for(int i=0;i<55;i++) car.Step(-1,0,false,.01f);
        Check(car.Speed<0,"hold to reverse");
        for(int i=0;i<300;i++) car.Step(-1,0,false,.01f);
        Check(car.Speed>=-4.5f,"reverse cap");
        for(int i=0;i<2500;i++) car.Step(1,0,false,.01f);
        Check(car.Speed>12 && car.Speed<=15.3f,"road speed");
        Check(Stars(1,60,0)==3 && Stars(45,60,1)==2 && Stars(61,60,1)==1 && Stars(20,60,3)==0,"scoring");
        foreach(var lesson in Curriculum.Exams)
        {
            var b=lesson.Bay;
            var parked=new Vehicle(b.Center.x,b.Center.y,b.Yaw);
            Check(InPosition(parked,b,lesson.Directed),lesson.Name+" target");
            bool clearStart=true,clearFinish=true;
            foreach(var obstacle in Curriculum.Solids())
            {
                clearStart&=!lesson.Start.Body.Touches(obstacle,.1f);
                clearFinish&=!parked.Body.Touches(obstacle,.1f);
            }
            Check(clearStart,lesson.Name+" free spawn");
            Check(clearFinish,lesson.Name+" free bay");
            foreach(var gate in lesson.Route)
            {
                bool clear=true;
                foreach(var obstacle in Curriculum.Solids()) clear&=obstacle.Distance(gate.Point)>1;
                Check(clear,lesson.Name+" gate");
            }
        }
        Console.WriteLine("Passed "+n+" rules.");
    }
}
