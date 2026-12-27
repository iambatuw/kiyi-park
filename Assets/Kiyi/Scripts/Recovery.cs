using UnityEngine;
using static Kiyi.Driving;
using static UnityEngine.Mathf;
using static Kiyi.Dashboard;

namespace Kiyi
{
    public sealed partial class KiyiGame
    {
        // Keep four seconds at 20 Hz. Replay is local to a manoeuvre, never a saved score.
        sealed class Snapshot
        {
            public Vehicle Vehicle;
            public BodyWear Wear;
            public int Gate,Hits;
            public bool Reverse;
            public readonly Traffic.Sample[] Cars=new Traffic.Sample[Traffic.Size];
            public readonly BodyWear[] Parked=new BodyWear[Curriculum.FixedCars.Count];
            public void Store(KiyiGame g)
            {
                Vehicle=g.car;Gate=g.gate;Hits=g.hits;Reverse=g.inReverse;
                Wear=g.bodyWear;
                g.traffic.SaveTo(Cars);
                g.city.SaveParkedWear(Parked);
            }
        }

        const int HistoryLength=81;
        const float Interval=.05f;
        readonly Snapshot[] history=new Snapshot[HistoryLength];
        int historyFirst,historyCount;
        bool rewindSpent,rewinding;
        float sampleClock,rewindProgress,rewindDuration;
        bool CanRewind=>!rewinding&&(!rewindSpent||free)&&(historyCount>1||hits>0);

        void ClearHistory()
        {
            historyFirst=0;historyCount=1;
            sampleClock=rewindProgress=0;
            rewinding=false;
            tourRouteDelay=0;
            tourRoute.Clear();
            (history[0]??=new Snapshot()).Store(this);
        }

        void SaveHistory(float dt)
        {
            // Do not let time spent pressed against an obstruction displace a clean frame.
            if((rewindSpent&&!free)||bumped||page!=Page.Drive)return;
            sampleClock+=dt;
            if(sampleClock<Interval-.00001f)return;
            sampleClock-=Interval;
            int k=(historyFirst+historyCount)%HistoryLength;
            (history[k]??=new Snapshot()).Store(this);
            if(historyCount==HistoryLength)historyFirst=(historyFirst+1)%HistoryLength;
            else historyCount++;
        }

        void BeginRewind()
        {
            if(!CanRewind||(page!=Page.Drive&&page!=Page.Fail))return;
            if(page==Page.Fail)Go(Page.Drive);
            rewinding=true;
            rewindProgress=0;
            rewindDuration=Clamp(historyCount*Interval*.24f,.3f,.96f);
            hintTimer=damage=jolt=held=parked=0;
            rearView=false;
            bestDistance=4;
            ui.Cancel();
        }

        void RewindStep(float dt)
        {
            rewindProgress=Min(1,rewindProgress+dt/rewindDuration);
            float pos=(historyCount-1)*(1-rewindProgress);
            int i=FloorToInt(pos);
            var entry=history[(historyFirst+i)%HistoryLength];
            car=entry.Vehicle;
            bodyWear=entry.Wear;
            if(i+1<historyCount)
            {
                var b=history[(historyFirst+i+1)%HistoryLength].Vehicle;
                float blend=pos-i;
                car.Position=Vector2.Lerp(car.Position,b.Position,blend);
                car.Yaw=LerpAngle(car.Yaw,b.Yaw,blend);
                car.Travel=Lerp(car.Travel,b.Travel,blend);
                car.Steering=Lerp(car.Steering,b.Steering,blend);
            }
            inReverse=entry.Reverse;
            hits=entry.Hits;
            if(gate!=entry.Gate){gate=entry.Gate;MarkRoute();}
            traffic.RestoreFrom(entry.Cars);
            city.RestoreParkedWear(entry.Parked);
            if(rewindProgress<1)return;
            if(!free){rewindSpent=true;elapsed+=5;}
            car.ContactStop();car.Steering=0;
            bellCooldown=cueTimer=0;bumped=false;snap=true;
            ClearHistory();
            Flash(free?"Manevrayı yeniden deneyebilirsin.":"Tekrar dene    •    Süreye 5 sn eklendi.",2.2f);
        }

        void RewindOverlay()
        {
            float cx=W*.5f;
            ui.Fade(0,0,W,146,Alpha(ink,.8f),Alpha(ink,0),true);
            ui.Fade(0,H-220,W,220,Alpha(sea,0),Alpha(sea,.45f),true);
            ui.Box(cx-206,H-167,412,94,glass,23);
            for(int j=0;j<2;j++)Chevron(cx-128+j*19,H-127,14,-1,sea,6);
            ui.Label("GERİ SARILIYOR",cx+27,H-131,35,white,Italic,1);
            ui.Box(cx-164,H-99,328,6,line,3);
            ui.Box(cx-164,H-99,328*rewindProgress,6,sea,3);
        }

        void RewindButton()
        {
            float x=TouchControls?381:28,y=TouchControls?32:151;
            float w=free?173:229;
            bool hoverNow=ui.Target(new Rect(x,y,w,45),(int)Action.Rewind);
            ui.Box(x,y,w,45,hoverNow?hover:glass,15);
            for(int j=0;j<2;j++)Chevron(x+20+j*11,y+22,8,-1,sea,3.5f);
            ui.Label(TouchControls?"Geri sar":"Z   Geri sar",x+52,y+22,19,white);
            if(!free)ui.Label("+5 sn",x+w-18,y+22,17,gold,Bold,2);
        }
    }
}
