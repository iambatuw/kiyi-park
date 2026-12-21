using UnityEngine;
using System.Collections.Generic;
using static Kiyi.Driving;
using static Kiyi.Curriculum;
using static UnityEngine.Mathf;

namespace Kiyi
{
    public sealed partial class KiyiGame
    {
        enum Page { Home, Garage, Map, Settings, Drive, Paused, Pass, Fail, Controls, Quit }
        Page page, back;
        int level, unlocked, gate, hits, stars, view, tourCount;
        readonly int[] records=new int[Exams.Length];
        readonly float[] times=new float[Exams.Length];
        bool free, assist=true, bumped, snap, inReverse, soundOff;
        float elapsed, parked, held, damage, jolt, cueTimer, hintTimer, angle, lift, bestDistance, bellCooldown;
        float music=.53f, effects=.8f;
        string hint;
        Traffic traffic;
        Cockpit cockpit;
        float head;
        bool rearView;
        CoastAudio audioBus;
        readonly List<Footprint> solids=new List<Footprint>();
        Transform marker, goal, arrow;
        Lesson Lesson => Exams[level];
        bool AtBay => free || gate==Lesson.Route.Length;
        bool InWorld => page==Page.Drive||page==Page.Paused||page==Page.Pass||page==Page.Fail||
            ((page==Page.Controls||page==Page.Settings)&&back==Page.Paused);
        Checkpoint Next => Lesson.Route[gate];
        Vector2 Destination => AtBay ? Lesson.Bay.Center:Next.Point;
        int Total { get {int score=0; foreach(int n in records)score+=n;return score;} }

        void SetUpGame()
        {
            for(int i=0;i<records.Length;i++)
            {
                records[i]=Clamp(PlayerPrefs.GetInt("KP.stars."+i),0,3);
                times[i]=Max(0,PlayerPrefs.GetFloat("KP.best."+i));
                if(i==unlocked && records[i]>0) unlocked=Min(Exams.Length-1,i+1);
            }
            level=unlocked;
            model=Clamp(PlayerPrefs.GetInt("KP.car"),0,2);
            color=Clamp(PlayerPrefs.GetInt("KP.paint"),0,City.Paints.Length-1);
            skin=Clamp(PlayerPrefs.GetInt("KP.livery"),0,3);
            music=Clamp01(PlayerPrefs.GetFloat("KP.music",music)); effects=Clamp01(PlayerPrefs.GetFloat("KP.effects",effects));
            assist=PlayerPrefs.GetInt("KP.assist",1)==1;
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
            PlayerPrefs.SetInt("KP.dusk",dusk>.5f?1:0);
            PlayerPrefs.SetInt("KP.mute",soundOff?1:0);
            PlayerPrefs.Save();
            SetVolume();
        }

        void Go(Page next)
        {
            if(next==Page.Settings||next==Page.Controls) back=page;
            page=next;
            ui.Cancel();
            if(!InWorld)
            {
                if(cockpit!=null)cockpit.Active=false;
                if(hero!=null)hero.Root.gameObject.SetActive(true);
                showroomAngle=0;
                goal.gameObject.SetActive(false);
                marker.gameObject.SetActive(false);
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
            level=free?0:Clamp(index,0,unlocked);
            car=free?Cruise:Lesson.Start;
            foreach(var bot in traffic.Cars)
            {
                bot.Art.Root.gameObject.SetActive(true);
                bot.Shadow.gameObject.SetActive(true);
            }
            traffic.Reset(car.Body);
            elapsed=parked=held=damage=jolt=cueTimer=hintTimer=bellCooldown=0;
            gate=hits=stars=view=tourCount=0;
            bumped=inReverse=rearView=false; head=0;snap=true;
            Go(Page.Drive);
            MarkRoute();
            audioBus.Cue("start");
            Flash(free?"Şehri keşfet. İstersen işaretli ceplere park et.":Lesson.Hint,6);
        }

        void Flash(string message,float seconds)
        {
            hint=message; hintTimer=seconds;
        }

        void Pass()
        {
            if(free)
            {
                tourCount++;
                level=(level+3)%Exams.Length;
                parked=0;
                Flash("Park tamam!  •  Yeni hedef seçildi.",3);
                audioBus.Cue("win");
                MarkRoute();
                return;
            }
            stars=Stars(elapsed,Lesson.Par,hits);
            records[level]=Max(records[level],stars);
            if(times[level]<=0||times[level]>elapsed) times[level]=elapsed;
            PlayerPrefs.SetInt("KP.stars."+level,records[level]);
            PlayerPrefs.SetFloat("KP.best."+level,times[level]);
            PlayerPrefs.Save();
            unlocked=Max(unlocked,Min(level+1,Exams.Length-1));
            audioBus.Cue(level==Exams.Length-1?"unlock":"win");
            Go(Page.Pass);
        }

        bool Blocked(Footprint body,float margin=0)
        {
            for(int i=0;i<solids.Count;i++) if(body.Touches(solids[i],margin)) return true;
            foreach(var a in traffic.Cars) if(body.Touches(a.Body,margin)) return true;
            return false;
        }

        void Simulate(float dt)
        {
            elapsed+=dt;
            var prev=car;
            car.Step(throttle,turn,handbrake,dt);
            if(car.Speed<-.04f) inReverse=true;
            if(car.Speed>.04f) inReverse=false;
            if(Blocked(car.Body))
            {
                float speed=Abs(car.Speed), steer=car.Steering;
                car=prev; car.Steering=steer; car.ContactStop();
                inReverse=car.Gear<0;
                if(!bumped && bellCooldown<=0)
                {
                    hits++; damage=.72f; jolt=Clamp(.03f*speed,.052f,.28f);
                    audioBus.Cue("hit");
                    Flash("Temas!  •  Ters yönde manevra yap.",2.4f);
                    if(!free && hits>=3) {Go(Page.Fail);audioBus.Cue("fail");return;}
                }
                bellCooldown=.75f;
                bumped=true;
            }
            else if(!Blocked(car.Body,.13f)) bumped=false;
            bellCooldown-=dt;
            traffic.Step(dt,car.Body,false);
            if(!AtBay)
            {
                bool inside=(car.Position-Next.Point).sqrMagnitude<Next.Radius*Next.Radius;
                if(inside&&(!Next.Stop||Abs(car.Speed)<.12f)) held+=dt; else held=0;
                if(held>=(Next.Stop?.76f:.001f))
                {
                    gate++; held=0; audioBus.Cue("gate"); MarkRoute();
                    if(AtBay) Flash(Lesson.Directed?"Ok yönünde park et ve tamamen dur.":"Yeşil çizgilerin içinde tamamen dur.",3);
                    else if(Next.Stop) Flash("DUR  •  Kırmızı bölgede kısa süre bekle.",3);
                }
            }
            else
            {
                if(InPosition(car,Lesson.Bay,Lesson.Directed&&!free)) parked+=dt;
                else parked=0;
                if(parked>=1.15f) Pass();
            }
        }

        void Update()
        {
            if(ui==null)return;
            float dt=Min(.10f,Time.unscaledDeltaTime);
            ReadInput();
            if(page==Page.Drive)
            {
                damage=Max(0,damage-dt); jolt=Max(0,jolt-.72f*dt);
                hintTimer-=dt;
                int steps=Max(1,CeilToInt(dt*100));
                for(int i=0;i<steps && page==Page.Drive;i++) Simulate(dt/steps);
                bestDistance=4;
                if(assist && (inReverse||AtBay) && Abs(car.Speed)<5.4f)
                {
                    foreach(var b in solids)
                    {
                        if(b.Distance(car.Position)>6) continue;
                        var f=car.Body;
                        for(int i=-1;i<=1;i++)
                            bestDistance=Min(bestDistance,b.Distance(f.Corner(i,inReverse?-1:1)));
                    }
                    cueTimer-=dt;
                    if(bestDistance<1.46f&&cueTimer<=0 && Abs(car.Speed)>.09f)
                    {
                        audioBus.Cue("beep");
                        cueTimer=.14f+bestDistance*.34f;
                    }
                }
            }
            if(page==Page.Garage)
                showroomAngle+=ui.Swipe()*.28f;
            audioBus.Drive(car,throttle,page==Page.Drive,handbrake&&Abs(car.Speed)>3.5f);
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
        }

        void MarkRoute()
        {
            marker.gameObject.SetActive(!AtBay);
            goal.gameObject.SetActive(AtBay);
            arrow.gameObject.SetActive(AtBay&&!free&&Lesson.Directed);
            if(AtBay)
            {
                var b=Lesson.Bay;
                goal.SetPositionAndRotation(b.Center.Ground(.03f),Quaternion.Euler(0,b.Yaw,0));
                goal.localScale=new Vector3(b.HalfW,1,b.HalfL);
                arrow.SetPositionAndRotation(b.Center.Ground(.033f),goal.rotation);
            }
            else
            {
                marker.position=Next.Point.Ground(.034f);
                marker.localScale=Vector3.one*Next.Radius;
            }
        }

        void DriveView()
        {
            if(view==1 && !rearView)
            {
                if(cockpit==null) cockpit=new Cockpit(transform,city.Paint,model,Geo.C(City.Paints[color]));
                cockpit.Active=true; hero.Root.gameObject.SetActive(false);
                float targetHead=nextCar.IsPressed()?57:prevCar.IsPressed()?-57:0;
                head=Lerp(head,targetHead,1-Exp(-Time.unscaledDeltaTime*14));
                cockpit.Follow(car,cam,head,inReverse);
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
            foreach(var area in Islands)
            {
                Vector2 backPoint=car.Position-Ahead(car.Yaw)*5.5f;
                target=Max(target,1-InverseLerp(.75f,3.3f,area.Distance(backPoint)));
            }
            float dt=Min(Time.unscaledDeltaTime,.08f);
            if(snap) {angle=car.Yaw; lift=target;snap=false;}
            angle=LerpAngle(angle,car.Yaw,1-Exp(-dt*12));
            lift=Lerp(lift,target,1-Exp(-dt*6));
            var center=car.Position.Ground();
            float pitch=Lerp(26,82,lift);
            var rotation=Quaternion.Euler(pitch,angle,0);
            float distance=Lerp(10.65f+speed*.13f,14.8f,lift);
            var pivot=center+Ahead(angle).Ground()*(Lerp(2.28f,0,lift)+speed*.04f)+Vector3.up*.25f;
            var shake=new Vector3(Sin(Time.time*103),Cos(Time.time*88),0)*jolt;
            cam.transform.SetPositionAndRotation(pivot-rotation*Vector3.forward*distance+shake,rotation);
            cam.fieldOfView=Lerp(54+speed*.56f,49,lift);
        }
    }
}
