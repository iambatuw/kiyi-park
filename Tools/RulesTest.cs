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
        var bumperCar=new Vehicle(0,0,90).Body;
        var approaching=new Vehicle(-4.9f,0,90).Body;
        Check(Math.Abs(ParkingClearance(bumperCar,approaching,true,4)-.52f)<.001f,"reverse sensor sees car behind");
        Check(ParkingClearance(bumperCar,approaching,false,4)==4,"front sensor ignores car behind");
        Check(ParkingClearance(bumperCar,approaching,true,.3f)==.3f,"sensor keeps nearer obstacle");
        Check(LitIndicators(Indicator.Left,0)==Indicator.Left,"left signal lights immediately");
        Check(LitIndicators(Indicator.Right,.55f)==Indicator.Off,"right signal blinks off");
        Check(LitIndicators(Indicator.Hazards,.95f)==(Indicator.Left|Indicator.Right),"hazards flash together");
        Check(LitIndicators(Indicator.Off,.95f)==Indicator.Off,"no indicator when switched off");
        var wear=new BodyWear();
        var cone=new Footprint(new Vector2(0,-1.16f),0,.48f,.48f);
        var conePanel=wear.Record(bumperCar,cone,5);
        Check(conePanel==ImpactPanel.Right&&wear.Scraped==ImpactPanel.Right&&wear.Dented==ImpactPanel.None,"cone scrapes the correct flank without a dent");
        var beforeImpact=wear;
        var wall=new Footprint(new Vector2(2.6f,7.8f),0,1,18);
        wear.Record(bumperCar,wall,4.5f);
        Check(wear.Scraped==(ImpactPanel.Right|ImpactPanel.Front)&&wear.Dented==ImpactPanel.Front,"the near face of a wall marks the front, not its center");
        Check(wear.WheelOffsets(true,true).x<0&&wear.WheelOffsets(true,false).x>0&&wear.WheelOffsets(false,false)==Vector2.zero,
            "a hard frontal impact visibly misaligns only the front wheels");
        wear.Record(bumperCar,approaching,1.5f);
        Check((wear.Scraped&ImpactPanel.Rear)!=0&&wear.Dented==ImpactPanel.Front,"slow reversing contact adds a rear scrape only");
        Check(beforeImpact.Scraped==ImpactPanel.Right&&beforeImpact.Dented==ImpactPanel.None,"rewind samples preserve prior wear independently");
        Check(beforeImpact.WheelOffsets(true,false)==Vector2.zero,"light scrapes do not alter wheel alignment");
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
        int seen=0, previous=0, shifts=0;
        bool dropped=false, braking=false, badJump=false, overspeed=false;
        Check(car.Gear==-1,"reverse gear");
        for(int i=0;i<2500;i++)
        {
            float rpm=car.Rpm;
            car.Step(1,0,false,.01f);
            if(car.Speed<0 && car.Gear!=-1) braking=true;
            if(car.Gear>0)
            {
                if(car.Gear!=previous)
                {
                    if(previous>0 && car.Gear!=previous+1)badJump=true;
                    if(car.Gear>1 && car.Rpm<rpm) dropped=true;
                    previous=car.Gear; shifts++;
                }
                seen|=1<<(car.Gear-1);
            }
            if(car.Rpm<850||car.Rpm>6800) overspeed=true;
        }
        Check(!braking,"braking preserves gear");
        Check(!badJump&&seen==31&&shifts==5,"five sequential forward gears");
        Check(dropped&&!overspeed,"shift rpm drop and limiter");
        Check(car.Speed>12 && car.Speed<=15.3f,"road speed");
        int gear=car.Gear;
        bool skipped=false;
        for(int i=0;i<1000;i++)
        {
            car.Step(0,0,false,.01f);
            if(car.Gear<gear-1||car.Gear>gear)skipped=true;
            gear=car.Gear;
        }
        Check(!skipped&&gear==1&&car.Rpm==850,"sequential downshift and idle");
        for(int i=0;i<900;i++) car.Step(.3f,0,false,.01f);
        int cruising=car.Gear;
        bool hunting=false;
        for(int i=0;i<600;i++)
        {
            car.Step(.3f+.001f*(i%2),0,false,.01f);
            if(car.Gear!=cruising)hunting=true;
        }
        Check(!hunting&&cruising>1,"no hunting");
        Check(Stars(1,60,0)==3 && Stars(45,60,1)==2 && Stars(61,60,1)==1 && Stars(20,60,3)==0,"scoring");
        Check(IsBetterTour(4,300,0,0),"the first complete tour establishes a record");
        Check(IsBetterTour(0,275,1,155)&&!IsBetterTour(1,155,0,275),"the tour record prioritizes fewer contacts");
        Check(IsBetterTour(0,205,0,210)&&!IsBetterTour(0,210,0,210),"equally clean tours use the shorter time");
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
        for(int i=0;i<Curriculum.TourStopCount;i++)
        {
            var (name,tourBay)=Curriculum.TourStop(i);
            if(i<Curriculum.Exams.Length)
            {
                Check(name==Curriculum.Exams[i].Name && tourBay.Center==Curriculum.Exams[i].Bay.Center,"existing tour stop order");
                continue;
            }
            Check(Curriculum.Lots.Exists(lot=>lot.Contains(tourBay)),name+" road markings");
            var carInBay=new Vehicle(tourBay.Center.x,tourBay.Center.y,tourBay.Yaw);
            Check(InPosition(carInBay,tourBay,false),name+" parking space");
            if(tourBay.Center==Curriculum.SquareBay.Center||tourBay.Center==Curriculum.WorkshopBay.Center||
                tourBay.Center==Curriculum.LibraryBay.Center)continue;
            for(int metres=0;metres<=8;metres++)
            {
                carInBay.Position=tourBay.Center-tourBay.Forward*metres;
                bool clear=true;
                foreach(var obstacle in Curriculum.Solids()) clear&=!carInBay.Body.Touches(obstacle,.1f);
                Check(clear,name+" clear approach at "+metres+" m");
            }
        }
        PulloutParking(new Vehicle(46,57.62f,-90),Curriculum.SquareBay,-82,"clock square");
        PulloutParking(new Vehicle(57.62f,16,0),Curriculum.WorkshopBay,8,"sail workshop");
        PulloutParking(new Vehicle(-57.62f,Curriculum.LibraryBay.Center.y-6,0),Curriculum.LibraryBay,-8,"library");
        for(int i=0;i<Curriculum.Exams.Length;i++) Route(i);
        CheckpointHold();
        Curbs();
        Navigation();
        Traffic();
        Console.WriteLine("Passed "+n+" rules.");
    }

    static void Navigation()
    {
        var fixedBodies=new System.Collections.Generic.List<Footprint>(Curriculum.Solids());
        var planner=new TourRoute(fixedBodies);
        var points=new System.Collections.Generic.List<Vector2>();
        var cruise=Curriculum.Cruise.Position;
        planner.Find(cruise,cruise+new Vector2(8,0),points);
        Check(points.Count==1,"tour navigation uses an open straight road");
        planner.Find(cruise,Curriculum.LibraryBay.Center,points);
        Check(points.Count>1,"tour navigation bends around the west blocks to the library");
        var byCurb=new Vector2(Curriculum.LibraryCurb+1,Curriculum.LibraryBay.Center.y);
        planner.Find(byCurb,cruise,points);
        Check(points.Count>1&&Vector2.Distance(points[0],byCurb)<.39f&&points[points.Count-1]==cruise,
            "a car parked close to the curb can get directions back to the boulevard");
        planner.Find(new Vector2(-80,-60),cruise,points);
        Check(points.Count==0,"a point deep inside scenery cannot jump onto the road");
        for(int i=-1;i<Curriculum.TourStopCount;i++)for(int j=0;j<Curriculum.TourStopCount;j++)
        {
            if(i==j)continue;
            var start=i<0?cruise:Curriculum.TourStop(i).Bay.Center;
            var finish=Curriculum.TourStop(j).Bay.Center;
            planner.Find(start,finish,points);
            if(points.Count==0||points[points.Count-1]!=finish)
                throw new Exception($"No tour route from {i} to {j}");
            foreach(var point in points)
            {
                int steps=Math.Max(1,(int)Vector2.Distance(start,point)*2);
                for(int step=0;step<=steps;step++)
                {
                    var sample=new Footprint(Vector2.Lerp(start,point,step/(float)steps),0,1.86f,1.86f);
                    foreach(var obstacle in fixedBodies)
                        if(sample.Touches(obstacle,.04f))throw new Exception($"Tour route intersects scenery from {i} to {j}");
                }
                start=point;
            }
        }
        Check(true,"every tour stop is connected to the other stops on clear roads");
    }

    static void Curbs()
    {
        bool continuous=true;
        foreach(var island in Curriculum.Islands)
        foreach(bool alongX in new[]{true,false})
        foreach(int side in new[]{-1,1})
        {
            float center=alongX?island.Center.x:island.Center.y;
            float half=alongX?island.HalfW:island.HalfL;
            float inset=alongX?0:.28f;
            float last=center-half+inset;
            foreach(var run in Curriculum.CurbRuns(island,alongX,side,inset))
            {
                continuous&=Math.Abs(run.Start-last)<.001f&&run.End>run.Start;
                last=run.End;
            }
            continuous&=Math.Abs(last-(center+half-inset))<.001f;
        }
        Check(continuous,"every curb edge is continuous without overlapping sections");

        var clock=Curriculum.Islands.Find(b=>Math.Abs(b.Center.x+b.HalfW-Curriculum.SquareWest)<.001f&&b.Center.y>61);
        var workshop=Curriculum.Islands.Find(b=>Math.Abs(b.Center.y+b.HalfL-Curriculum.WorkshopSouth)<.001f&&b.Center.x>61);
        var library=Curriculum.Islands.Find(b=>Math.Abs(b.Center.y+b.HalfL-Curriculum.LibrarySouth)<.001f&&b.Center.x<-61);
        Check(SharedAfter(clock,false,.28f,Curriculum.SquareCurb),"clock square has no internal curb beyond the opening");
        Check(SharedAfter(workshop,true,0,Curriculum.WorkshopCurb),"workshop has no internal curb beyond the opening");
        bool librarySeam=true,libraryEdge=false;
        foreach(var run in Curriculum.CurbRuns(library,true,1,0))
        {
            librarySeam&=run.Shared?run.End<=Curriculum.LibraryCurb+.001f:run.Start>=Curriculum.LibraryCurb-.001f;
            libraryEdge|=run.Shared;
        }
        Check(librarySeam&&libraryEdge,"library paving has no internal curb beyond the opening");

        var promenade=Curriculum.Islands.Find(b=>b.Center.x==0&&b.Center.y==-66);
        bool outer=true;
        foreach(var run in Curriculum.CurbRuns(promenade,true,1,0))outer&=!run.Shared;
        Check(outer,"the entire seafront curb remains raised");

        bool SharedAfter(Footprint island,bool alongX,float inset,float boundary)
        {
            bool correct=true,before=false,after=false;
            foreach(var run in Curriculum.CurbRuns(island,alongX,1,inset))
            {
                before|=!run.Shared;
                after|=run.Shared;
                correct&=run.Shared?run.Start>=boundary-.001f:run.End<=boundary+.001f;
            }
            return correct&&before&&after;
        }
    }

    static void CheckpointHold()
    {
        var stop=new Checkpoint(0,0,true);
        var car=new Vehicle(0,0,0);
        float held=0;
        Check(!stop.Advance(car,.4f,ref held)&&held==.4f,"stop requires sustained rest");
        car.Speed=StoppedSpeed;
        Check(!stop.Advance(car,.4f,ref held)&&held==0,"rolling at the stop resets its timer");
        car.Speed=0;
        Check(!stop.Advance(car,.4f,ref held)&&stop.Advance(car,.4f,ref held),"stop completes after the full hold");
        car.Position=new Vector2(0,stop.Radius);
        Check(!stop.Advance(car,.8f,ref held)&&held==0,"leaving the stop's radius resets its timer");
        car.Position=Vector2.zero;
        car.Speed=2;
        Check(new Checkpoint(0,0).Advance(car,.01f,ref held),"an ordinary gate may be crossed while moving");
    }

    static TrafficFlow.Car[] StartTraffic(Footprint player)
    {
        var cars=new TrafficFlow.Car[TrafficFlow.Size];
        for(int i=0;i<cars.Length;i++)cars[i]=new TrafficFlow.Car(i);
        TrafficFlow.Reset(cars,player);
        return cars;
    }

    static void Traffic()
    {
        var parked=new Vehicle(-16,-57.62f,90).Body;
        var cars=StartTraffic(parked);
        foreach(var car in cars)
            if(car.Body.Touches(parked))throw new Exception("Traffic spawn overlaps the player");
        bool overlaps=false,opposingLaneMoves=false;
        TrafficFlow.Car yielded=null;
        float oppositeStart=cars[cars.Length-1].Distance;
        for(int tick=0;tick<9000;tick++)
        {
            TrafficFlow.Step(cars,.01f,parked);
            opposingLaneMoves|=Math.Abs(cars[cars.Length-1].Distance-oppositeStart)>15;
            for(int i=0;i<cars.Length;i++)
            {
                var car=cars[i];
                overlaps|=car.Body.Touches(parked);
                for(int other=i+1;other<cars.Length;other++)overlaps|=car.Body.Touches(cars[other].Body);
                if(car.Lane==1&&car.Braking&&car.Speed<.1f&&car.Body.Distance(parked.Center)<12)yielded=car;
            }
        }
        Check(!overlaps,"traffic avoids the player and other cars");
        Check(opposingLaneMoves,"the clear lane keeps moving");
        Check(yielded!=null,"traffic brakes for a stopped player");
        var clear=new Vehicle(0,0,0).Body;
        for(int tick=0;tick<2000;tick++)TrafficFlow.Step(cars,.01f,clear);
        Check(yielded.Speed>2&&!yielded.Braking,"traffic resumes when the player clears the lane");

        TrafficFlow.Reset(cars,clear);
        var struck=cars[0];
        struck.BrakeAfterImpact(6);
        for(int tick=0;tick<80;tick++)TrafficFlow.Step(cars,.01f,clear);
        Check(struck.Speed==0&&struck.Braking&&struck.ImpactBrake>0,"a struck driver comes to a brief stop");
        for(int tick=0;tick<450;tick++)TrafficFlow.Step(cars,.01f,clear);
        Check(struck.Speed>2&&!struck.Braking&&struck.ImpactBrake==0,"a struck driver moves again after braking");

        var approaching=new[]{new TrafficFlow.Car(0){Body=new Vehicle(-8,-52.37f,90).Body,Speed=5}};
        var player=new Vehicle(0,-46,180);
        Check(TrafficFlow.Crossing(approaching,player),"crossing warning detects moving traffic");
        approaching[0].Speed=0;
        Check(!TrafficFlow.Crossing(approaching,player),"stopped cars do not trigger a crossing warning");
    }

    static void PulloutParking(Vehicle car,Footprint bay,float finishYaw,string label)
    {
        car.Speed=1.6f;
        float direction=Mathf.Sign(finishYaw-car.Yaw);
        var obstacles=new System.Collections.Generic.List<Footprint>(Curriculum.Solids());
        bool clear=true;
        void Tick(float steer,bool brake)
        {
            car.Step(1.6f/15.25f,steer,brake,.01f);
            foreach(var obstacle in obstacles)clear&=!car.Body.Touches(obstacle,.1f);
        }
        for(int i=0;i<254;i++)Tick(direction,false);
        for(int i=0;i<300 && (car.Yaw-finishYaw)*direction>0;i++)Tick(-direction,false);
        for(int i=0;i<25 && car.Speed>0;i++)Tick(0,true);
        Check(clear,label+" can be entered from the boulevard without contact");
        Check(InPosition(car,bay,false),label+" can be parked in");
    }

    static void Route(int index)
    {
        var lesson=Curriculum.Exams[index];
        var car=lesson.Start;
        var traffic=StartTraffic(car.Body);
        var obstacles=new System.Collections.Generic.List<Footprint>(Curriculum.Solids());
        int gate=0,legIndex=0;
        float held=0, elapsed=0, parked=0;
        const float dt=.01f;
        void Tick(float gas,float turn,bool brake)
        {
            elapsed+=dt;
            car.Step(gas,turn,brake,dt);
            if(elapsed>180)throw new Exception("Stuck: "+lesson.Name);
            foreach(var b in obstacles)
                if(car.Body.Touches(b,.045f))throw new Exception(lesson.Name+" contact at "+car.Position+" with "+b.Center);
            foreach(var agent in traffic)
                if(car.Body.Touches(agent.Body))throw new Exception(lesson.Name+" traffic contact at "+car.Position);
            TrafficFlow.Step(traffic,dt,car.Body);
            if(gate>=lesson.Route.Length)
            {
                parked=InPosition(car,lesson.Bay,lesson.Directed)?parked+dt:0;
                return;
            }
            if(lesson.Route[gate].Advance(car,dt,ref held)) { held=0;gate++; }
        }
        foreach(var leg in Instructor.Lessons[index])
        {
            float steering=leg.Steer;
            // Let the first cars clear the approach before the two coastal crossings.
            int yieldTicks=index==5&&legIndex==0?300:index==7&&legIndex==1?100:0;
            for(int i=0;i<yieldTicks;i++)Tick(0,0,true);
            legIndex++;
            for(int i=0;i<85;i++) Tick(0,steering,true);
            float start=car.Travel;
            float remaining=Math.Abs(leg.Metres);
            while(remaining>.001f)
            {
                float v=Math.Min(2.95f,remaining/dt);
                Tick(leg.Metres>0?v/15.25f:-v/4.4f,steering,false);
                remaining=Math.Abs(leg.Metres)-Math.Abs(car.Travel-start);
                if(remaining<.51f)break;
            }
            while(Math.Abs(car.Speed)>.001f)
            {
                float stop=Math.Abs(car.Speed)*(Math.Abs(car.Speed)/27f-.005f);
                Tick(leg.Metres>0?.156f:-.54f,steering,stop>=remaining-.003f);
                remaining=Math.Abs(leg.Metres)-Math.Abs(car.Travel-start);
            }
        }
        for(int i=0;i<140&&parked<ParkHoldSeconds;i++)Tick(0,0,true);
        float error=Vector2.Distance(lesson.Bay.Center,car.Position);
        Console.WriteLine($"{index+1}. {lesson.Name}: {elapsed:0.0} s, {gate}/{lesson.Route.Length} gates, offset {error:0.00} m, yaw {car.Yaw:0.0}");
        Check(gate==lesson.Route.Length,lesson.Name+" gate sequence");
        Check(InPosition(car,lesson.Bay,lesson.Directed),lesson.Name+" actual drive");
        Check(parked>=ParkHoldSeconds&&Stars(elapsed,lesson.Par,0)==3,lesson.Name+" three stars in traffic");
        var trace=Instructor.Trace(index);
        Check(Vector2.Distance(trace[trace.Count-1].Position,lesson.Bay.Center)<.21f,lesson.Name+" preview matches finish");
    }
}
