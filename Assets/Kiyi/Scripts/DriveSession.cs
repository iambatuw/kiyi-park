using UnityEngine;
using System.Collections.Generic;
using static Kiyi.Driving;
using static Kiyi.Curriculum;
using static UnityEngine.Mathf;

namespace Kiyi
{
    public sealed partial class KiyiGame
    {
        enum Page { Home, Garage, Map, Settings, Drive, Paused, Pass, Fail, Controls, Quit, Inspect, Report, TourStops, Photo }
        Page page, back;
        int level, unlocked, gate, hits, stars, view, tourCount, tourStop;
        int tourLegHits,tourBestHits;
        readonly int[] records=new int[Exams.Length];
        readonly float[] times=new float[Exams.Length];
        readonly HashSet<int> tourVisited=new HashSet<int>();
        bool free, assist=true, bumped, snap, inReverse, soundOff;
        bool motionEffects=true, newBest, tourJustCompleted;
        BodyWear bodyWear;
        Indicator indicator;
        float indicatorClock;
        bool indicatorCanCancel;
        float elapsed, parked, held, damage, jolt, cueTimer, hintTimer, angle, lift, bestDistance, bellCooldown;
        float tourLegStart,tourBestTime;
        float music=.53f, effects=.8f;
        string hint;
        Traffic traffic;
        Cockpit cockpit;
        float head, pitchOffset, lookYaw, lookPitch;
        int outsideView;
        bool rearView;
        CoastAudio audioBus;
        readonly List<Footprint> solids=new List<Footprint>();
        readonly List<Vector2> tourRoute=new List<Vector2>();
        TourRoute tourPlanner;
        float tourRouteDelay;
        Transform marker, stopMarker, goal, arrow;
        bool showTrace;
        GameObject routeArt;
        int routeIndex=-1;
        Lesson Lesson => Exams[level];
        Footprint TargetBay => free?TourStop(tourStop).Bay:Lesson.Bay;
        bool AtService => free&&TargetBay.Center==ServiceBay.Center;
        int NextTourStop => (tourStop+1)%TourStopCount;
        static string TourRecordKey => $"KP.tour.{TourStopCount}.";
        bool AtBay => free || gate==Lesson.Route.Length;
        bool InWorld => page==Page.Drive||page==Page.Paused||page==Page.Pass||page==Page.Fail||
            ((page==Page.Controls||page==Page.Settings)&&back==Page.Paused)||page==Page.TourStops||page==Page.Photo;
        Checkpoint Next => Lesson.Route[gate];
        Vector2 Destination => AtBay ? TargetBay.Center:Next.Point;
        int Total { get {int score=0; foreach(int n in records)score+=n;return score;} }

        Vector2 GuidancePoint(out bool guiding)
        {
            if(free&&assist&&(Destination-car.Position).sqrMagnitude>81)
            {
                for(int i=0;i<tourRoute.Count-1;i++)
                {
                    if((tourRoute[i]-car.Position).sqrMagnitude<16)continue;
                    guiding=true;
                    return tourRoute[i];
                }
            }
            guiding=false;
            return Destination;
        }

        void SetUpGame()
        {
            for(int i=0;i<records.Length;i++)
            {
                records[i]=Clamp(PlayerPrefs.GetInt("KP.stars."+i),0,3);
                times[i]=Max(0,PlayerPrefs.GetFloat("KP.best."+i));
                if(i==unlocked && records[i]>0) unlocked=Min(Exams.Length-1,i+1);
            }
            level=unlocked;
            tourBestTime=Max(0,PlayerPrefs.GetFloat(TourRecordKey+"time"));
            tourBestHits=Max(0,PlayerPrefs.GetInt(TourRecordKey+"hits"));
            model=Clamp(PlayerPrefs.GetInt("KP.car"),0,SportsCar.ModelCount-1);
            color=Clamp(PlayerPrefs.GetInt("KP.paint"),0,City.Paints.Length-1);
            skin=Clamp(PlayerPrefs.GetInt("KP.livery"),0,3);
            music=Clamp01(PlayerPrefs.GetFloat("KP.music",music)); effects=Clamp01(PlayerPrefs.GetFloat("KP.effects",effects));
            assist=PlayerPrefs.GetInt("KP.assist",1)==1;
            motionEffects=PlayerPrefs.GetInt("KP.motionEffects",1)==1;
            TouchControls=PlayerPrefs.GetInt("KP.touch",TouchControls?1:0)==1;
            showTrace=PlayerPrefs.GetInt("KP.trace",1)==1;
            soundOff=PlayerPrefs.GetInt("KP.mute")==1;
            dusk=PlayerPrefs.GetInt("KP.dusk")==1?1:0;
            LightRig();
            audioBus=gameObject.AddComponent<CoastAudio>();
            SetVolume();
            traffic=new Traffic(city);
            solids.AddRange(Solids());
            MakeRoute();
            BuildInput();
            ui=Dashboard.Create(transform);
            Go(Page.Home);
        }

        void SetVolume()=>audioBus.Mix(soundOff?0:music,soundOff?0:effects);
        void SaveOptions()
        {
            PlayerPrefs.SetInt("KP.car",model); PlayerPrefs.SetInt("KP.paint",color);
            PlayerPrefs.SetInt("KP.livery",skin);
            PlayerPrefs.SetFloat("KP.music",music);PlayerPrefs.SetFloat("KP.effects",effects);
            PlayerPrefs.SetInt("KP.assist",assist?1:0);
            PlayerPrefs.SetInt("KP.motionEffects",motionEffects?1:0);
            PlayerPrefs.SetInt("KP.touch",TouchControls?1:0);
            PlayerPrefs.SetInt("KP.dusk",dusk>.5f?1:0);
            PlayerPrefs.SetInt("KP.mute",soundOff?1:0);
            PlayerPrefs.Save();
            SetVolume();
        }

        void Go(Page next)
        {
            if(next==Page.Settings||next==Page.Controls||next==Page.TourStops) back=page;
            // Impact decay runs only while driving. Never carry a live shake into a menu.
            if(next!=Page.Drive)jolt=0;
            page=next;
            ui.Cancel();
            if(!InWorld)
            {
                if(cockpit!=null)cockpit.Active=false;
                if(hero!=null)hero.Root.gameObject.SetActive(true);
                showroomAngle=0;
                head=pitchOffset=lookYaw=lookPitch=0;
                goal.gameObject.SetActive(false);
                marker.gameObject.SetActive(false);
                stopMarker.gameObject.SetActive(false);
                if(routeArt)routeArt.SetActive(false);
                arrow.gameObject.SetActive(false);
                foreach(var bot in traffic.Cars)
                {
                    bot.Art.Root.gameObject.SetActive(false);
                    bot.Shadow.gameObject.SetActive(false);
                }
            }
        }

        public void StartLesson(int index)
        {
            free=index<0;
            if(!free)level=Clamp(index,0,unlocked);
            car=free?Cruise:Lesson.Start;
            foreach(var bot in traffic.Cars)
            {
                bot.Art.Root.gameObject.SetActive(true);
                bot.Shadow.gameObject.SetActive(true);
            }
            traffic.Reset(car.Body);
            city.RestoreParkedWear();
            elapsed=parked=held=damage=jolt=cueTimer=hintTimer=bellCooldown=tourLegStart=0;
            gate=hits=stars=view=tourCount=tourStop=tourLegHits=0;
            bumped=inReverse=rearView=false; head=pitchOffset=lookYaw=lookPitch=0;outsideView=0;snap=true;
            newBest=false;
            bodyWear=default;
            tourVisited.Clear();
            tourJustCompleted=false;
            SetIndicator(Indicator.Off);
            rewindSpent=false;
            ClearHistory();
            Go(Page.Drive);
            InstructorTrail();
            MarkRoute();
            audioBus.Cue("start");
            Flash(free?"Şehri keşfet. İstersen işaretli ceplere park et.":Lesson.Hint,6);
        }

        void Flash(string message,float seconds)
        {
            hint=message; hintTimer=seconds;
        }

        void SetIndicator(Indicator value)
        {
            indicator=indicator==value?Indicator.Off:value;
            indicatorClock=0;
            indicatorCanCancel=false;
            if(indicator!=Indicator.Off)audioBus.IndicatorTick(true);
        }

        void UpdateIndicators(float dt)
        {
            if(indicator==Indicator.Off||page!=Page.Drive)return;
            if(indicator!=Indicator.Hazards)
            {
                float sign=indicator==Indicator.Left?-1:1;
                if(car.Speed>.2f&&car.Steering*sign>14)indicatorCanCancel=true;
                if(indicatorCanCancel&&Abs(car.Steering)<5)
                {
                    SetIndicator(Indicator.Off);
                    return;
                }
            }
            var previous=LitIndicators(indicator,indicatorClock);
            indicatorClock+=dt;
            var current=LitIndicators(indicator,indicatorClock);
            if(current!=previous)audioBus.IndicatorTick(current!=Indicator.Off);
        }

        void Pass()
        {
            if(free)
            {
                tourCount++;
                tourJustCompleted=tourVisited.Add(tourStop)&&tourVisited.Count==TourStopCount;
                newBest=tourJustCompleted&&IsBetterTour(hits,elapsed,tourBestHits,tourBestTime);
                if(newBest)
                {
                    tourBestTime=elapsed;
                    tourBestHits=hits;
                    PlayerPrefs.SetFloat(TourRecordKey+"time",tourBestTime);
                    PlayerPrefs.SetInt(TourRecordKey+"hits",tourBestHits);
                    PlayerPrefs.Save();
                }
                audioBus.Cue(tourJustCompleted?"unlock":"win");
                Go(Page.Pass);
                return;
            }
            stars=Stars(elapsed,Lesson.Par,hits);
            records[level]=Max(records[level],stars);
            newBest=times[level]>0 && elapsed<times[level];
            if(times[level]<=0||newBest) times[level]=elapsed;
            PlayerPrefs.SetInt("KP.stars."+level,records[level]);
            PlayerPrefs.SetFloat("KP.best."+level,times[level]);
            PlayerPrefs.Save();
            unlocked=Max(unlocked,Min(level+1,Exams.Length-1));
            audioBus.Cue(level==Exams.Length-1?"unlock":"win");
            Go(Page.Pass);
        }

        int NextLevel => (level+1)%Exams.Length;

        void Advance()
        {
            if(page!=Page.Pass)return;
            if(!free)
            {
                if(NextLevel==0)Go(Page.Report);
                else StartLesson(NextLevel);
                return;
            }
            SelectTourStop(NextTourStop);
        }

        void SelectTourStop(int index)
        {
            if(index==tourStop)
            {
                Go(Page.Drive);
                return;
            }
            tourStop=index;
            tourLegStart=elapsed;
            tourLegHits=hits;
            parked=0;
            ClearHistory();
            Go(Page.Drive);
            MarkRoute();
            Flash($"Sıradaki cep  •  {TourStop(tourStop).Name}",3);
        }

        bool Blocked(Footprint body,float margin=0)=>Blocked(body,out _,out _,margin);

        bool Blocked(Footprint body,out Footprint obstacle,out Traffic.Driver otherCar,float margin=0)
        {
            otherCar=null;
            foreach(var solid in solids)
                if(body.Touches(solid,margin)){obstacle=solid;return true;}
            foreach(var agent in traffic.Cars)
                if(body.Touches(agent.Body,margin)){obstacle=agent.Body;otherCar=agent;return true;}
            obstacle=default;
            return false;
        }

        void Simulate(float dt)
        {
            elapsed+=dt;
            var prev=car;
            car.Step(throttle,turn,handbrake,dt);
            if(car.Speed<-.04f) inReverse=true;
            if(car.Speed>.04f) inReverse=false;
            var impactBody=car.Body;
            if(Blocked(impactBody,out var obstacle,out var otherCar))
            {
                float velocity=car.Speed, speed=Abs(velocity), steer=car.Steering;
                car=prev; car.Steering=steer; car.ContactStop();
                inReverse=car.Gear<0;
                if(!bumped && bellCooldown<=0)
                {
                    float impactSpeed=otherCar==null?speed:
                        (impactBody.Forward*velocity-otherCar.Body.Forward*otherCar.Speed).magnitude;
                    var panel=bodyWear.Record(impactBody,obstacle,impactSpeed);
                    if(otherCar!=null)otherCar.RecordImpact(impactBody,impactSpeed);
                    else city.RecordParkedImpact(obstacle,impactBody,impactSpeed);
                    hits++; damage=.72f; jolt=motionEffects?Clamp(.03f*impactSpeed,.052f,.28f):0;
                    audioBus.Impact(impactSpeed,DentsOnImpact(obstacle,impactSpeed));
                    string recovery=CanRewind?"Z ile geri sar veya ters yönde çık.":"Ters yönde manevra yap.";
                    Flash($"{PanelName(panel)} hasar gördü. {recovery}",2.7f);
                    if(!free && hits>=3) {Go(Page.Fail);audioBus.Cue("fail");return;}
                }
                bellCooldown=.75f;
                bumped=true;
            }
            else if(!Blocked(car.Body,.13f)) bumped=false;
            bellCooldown-=dt;
            traffic.Step(dt,car.Body);
            if(!AtBay)
            {
                if(Next.Advance(car,dt,ref held))
                {
                    gate++; held=0; audioBus.Cue("gate"); MarkRoute();
                    if(AtBay) Flash(Lesson.Directed?"Ok yönünde park et ve tamamen dur.":"Yeşil çizgilerin içinde tamamen dur.",3);
                    else if(Next.Stop) Flash("DUR  •  Kırmızı bölgede kısa süre bekle.",3);
                    else if(level==7&&gate==1)Flash("Sağdan ve soldan gelen araçlara yol ver.",4.5f);
                }
            }
            else
            {
                if(InPosition(car,TargetBay,!free&&Lesson.Directed)) parked+=dt;
                else parked=0;
                if(parked>=ParkHoldSeconds) Pass();
            }
            SaveHistory(dt);
        }

        void Update()
        {
            if(ui==null)return;
            float dt=Min(.10f,Time.unscaledDeltaTime);
            ReadInput();
            if(page==Page.Drive&&rewinding)RewindStep(dt);
            else if(page==Page.Drive)
            {
                damage=Max(0,damage-dt); jolt=Max(0,jolt-.72f*dt);
                hintTimer-=dt;
                int steps=Max(1,CeilToInt(dt*100));
                for(int i=0;i<steps && page==Page.Drive;i++) Simulate(dt/steps);
                UpdateIndicators(dt);
                if(free&&assist)
                {
                    tourRouteDelay-=dt;
                    if(tourRouteDelay<=0)
                    {
                        tourRouteDelay=.28f;
                        (tourPlanner??=new TourRoute(solids)).Find(car.Position,Destination,tourRoute);
                    }
                }
                bestDistance=4;
                if(assist && (inReverse||AtBay) && Abs(car.Speed)<5.4f)
                {
                    var body=car.Body;
                    foreach(var b in solids)
                        bestDistance=ParkingClearance(body,b,inReverse,bestDistance);
                    foreach(var bot in traffic.Cars)
                        bestDistance=ParkingClearance(body,bot.Body,inReverse,bestDistance);
                    cueTimer-=dt;
                    if(bestDistance<1.46f&&cueTimer<=0 && Abs(car.Speed)>.09f)
                    {
                        audioBus.Cue("beep");
                        cueTimer=.14f+bestDistance*.34f;
                    }
                }
            }
            if(page==Page.Garage)
                showroomAngle+=ui.Swipe().x*.28f;
            audioBus.Drive(car,throttle,page==Page.Drive&&!rewinding,handbrake&&Abs(car.Speed)>3.5f);
        }

        void MakeRoute()
        {
            var g=new Geo();
            Color ice=Geo.C("25FFBC",1), stop=Geo.C("FF6449",1);
            for(int k=-1;k<=1;k+=2)
            {
                g.Panel(k*.968f,0,0,.064f,2,ice);
                for(int j=-1;j<=1;j+=2)
                {
                    g.Panel(k*.72f,0,j*.974f,.56f,.052f,ice);
                    g.Panel(k*.88f,0,j*.79f,.044f,.34f,ice);
                }
            }
            goal=g.Bake(transform,"Park hedefi",city.Paint,false).transform;
            g.Line(new Vector3(-.66f,0,.06f),new Vector3(0,0,.7f),.17f,ice);
            g.Line(new Vector3(0,0,.7f),new Vector3(.66f,0,.06f),.17f,ice);
            g.Panel(0,0,-.25f,.16f,1.64f,ice);
            arrow=g.Bake(transform,"Park yönü",city.Paint,false).transform;
            for(int j=0;j<32;j++)
            {
                var a=Ahead(j*11.25f).Ground();
                var b=Ahead((j+.82f)*11.25f).Ground();
                g.Line(a,b,.066f,Geo.C("2BE4FF",1));
            }
            marker=g.Bake(transform,"Kontrol noktası",city.Paint,false).transform;
            for(int j=0;j<32;j++)
            {
                var a=Ahead(j*11.25f).Ground();
                var b=Ahead((j+.86f)*11.25f).Ground();
                g.Line(a,b,.07f,stop);
            }
            g.Panel(0,0,0,1.73f,.075f,stop);
            stopMarker=g.Bake(transform,"Dur çizgisi",city.Paint,false).transform;
        }

        void InstructorTrail()
        {
            if(free){if(routeArt)routeArt.SetActive(false);return;}
            if(level!=routeIndex)
            {
                if(routeArt)
                {
                    Destroy(routeArt.GetComponent<MeshFilter>().sharedMesh);
                    Destroy(routeArt);
                }
                routeIndex=level;
                var g=new Geo();
                var path=Instructor.Trace(level);
                for(int i=0;i<path.Count;i++)
                {
                    var p=path[i];
                    if(Vector2.Distance(p.Position,Lesson.Bay.Center)<3.6f)continue;
                    var c=p.Reverse?Geo.C("FFAD22",.98f):Geo.C("33EEC9",.96f);
                    g.At(p.Position.Ground(.025f),p.Yaw+(p.Reverse?180:0));
                    g.Line(new Vector3(-.32f,0,-.15f),new Vector3(0,0,.14f),.125f,c);
                    g.Line(new Vector3(0,0,.14f),new Vector3(.32f,0,-.15f),.125f,c);
                    if(i+1<path.Count&&p.Reverse!=path[i+1].Reverse)
                    {
                        g.Panel(0,0,.59f,1.77f,.088f,Geo.C("FFAF23",1));
                        g.Panel(0,0,.81f,1.77f,.088f,Geo.C("FFAF23",1));
                    }
                }
                routeArt=g.Bake(transform,"Eğitmen izi",city.Paint,false);
            }
            routeArt.SetActive(showTrace);
        }

        void MarkRoute()
        {
            marker.gameObject.SetActive(!AtBay&&!Next.Stop);
            stopMarker.gameObject.SetActive(!AtBay&&Next.Stop);
            goal.gameObject.SetActive(AtBay);
            arrow.gameObject.SetActive(AtBay&&!free&&Lesson.Directed);
            if(AtBay)
            {
                var b=TargetBay;
                goal.SetPositionAndRotation(b.Center.Ground(.03f),Quaternion.Euler(0,b.Yaw,0));
                goal.localScale=new Vector3(b.HalfW,1,b.HalfL);
                arrow.SetPositionAndRotation(b.Center.Ground(.033f),goal.rotation);
            }
            else
            {
                var active=Next.Stop?stopMarker:marker;
                active.position=Next.Point.Ground(.034f);
                active.localScale=Vector3.one*Next.Radius;
            }
        }

        void PreviewInterior()
        {
            car=Cruise;
            shadow.SetPositionAndRotation(car.Position.Ground(),Quaternion.Euler(0,car.Yaw,0));
            if(cockpit==null)cockpit=new Cockpit(transform,model,Geo.C(City.Paints[color]));
            cockpit.Active=true; hero.Root.gameObject.SetActive(false);
            UpdateLook();
            cockpit.Follow(car,cam,head,pitchOffset,false,Lesson.Bay.Center,Lesson.Bay.Center,"P",4,true);
        }

        void DriveView()
        {
            if(view==1 && !rearView)
            {
                shadow.SetPositionAndRotation(car.Position.Ground(),Quaternion.Euler(0,car.Yaw,0));
                if(cockpit==null) cockpit=new Cockpit(transform,model,Geo.C(City.Paints[color]));
                cockpit.Active=true; hero.Root.gameObject.SetActive(false);
                if(page==Page.Drive||page==Page.Photo)UpdateLook();
                var guidance=GuidancePoint(out bool guiding);
                cockpit.Follow(car,cam,head,pitchOffset,inReverse,Destination,guidance,GearName,bestDistance,
                    AtBay&&!guiding,free&&assist?tourRoute:null);
                return;
            }
            if(cockpit!=null)cockpit.Active=false;
            if(!hero.Root.gameObject.activeSelf)hero.Root.gameObject.SetActive(true);
            Pose(car.Steering,handbrake||throttle*car.Speed<0);
            if(rearView)
            {
                hero.Root.gameObject.SetActive(false);
                var behind=Quaternion.Euler(0,car.Yaw+180,0);
                cam.transform.SetPositionAndRotation(car.Position.Ground(1.09f)+behind*Vector3.forward*2.19f,behind*Quaternion.Euler(18,0,0));
                cam.fieldOfView=75; return;
            }
            float speed=Abs(car.Speed);
            float close=AtBay?1-InverseLerp(5,14,Vector2.Distance(car.Position,Destination)):0;
            float target=view==2?1:view==3?0:Max(close*.87f,inReverse?.86f:0);
            var backPoint=car.Position-Ahead(car.Yaw)*6.8f;
            foreach(var area in Islands)
            {
                target=Max(target,1-InverseLerp(.75f,3.3f,area.Distance(backPoint)));
            }
            float dt=page==Page.Drive?Min(Time.unscaledDeltaTime,.08f):0;
            if(snap) {angle=car.Yaw; lift=target;snap=false;}
            angle=LerpAngle(angle,car.Yaw,1-Exp(-dt*12));
            lift=Lerp(lift,target,1-Exp(-dt*6));
            var center=car.Position.Ground();
            float pitch=Lerp(26,82,lift);
            bool photoView=page==Page.Photo;
            float orbitPitch=photoView?Clamp(pitch+photoPitch,11,85):pitch;
            float orbitYaw=photoView?angle+photoYaw:angle;
            var rotation=Quaternion.Euler(orbitPitch,orbitYaw,0);
            float distance=Lerp(10.65f+speed*.13f,15.2f,lift);
            if(photoView)distance*=photoRadius;
            var pivot=center+Ahead(angle).Ground()*(Lerp(2.28f,0,lift)+speed*.04f)+Vector3.up*.25f;
            if(AtBay)
            {
                // Keep the bay and both bumpers on screen during a reverse approach.
                float blend=1-InverseLerp(9,16,Vector2.Distance(car.Position,Destination));
                pivot+=Vector3.ClampMagnitude((Destination-car.Position).Ground(),8)*(.37f*blend*lift);
            }
            var shake=new Vector3(Sin(Time.time*103),Cos(Time.time*88),0)*jolt;
            cam.transform.SetPositionAndRotation(pivot-rotation*Vector3.forward*distance+shake,rotation);
            cam.fieldOfView=Lerp(54+speed*.56f,49,lift);
        }
    }
}
