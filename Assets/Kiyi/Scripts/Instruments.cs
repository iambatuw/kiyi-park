using UnityEngine;
using static Kiyi.Curriculum;
using static Kiyi.Driving;
using static Kiyi.Dashboard;
using static UnityEngine.Mathf;

namespace Kiyi
{
    public sealed partial class KiyiGame
    {
        void Instruments()
        {
            if(rewinding){RewindOverlay();return;}
            float distance=Vector2.Distance(Destination,car.Position);
            bool stop=!AtBay&&Next.Stop;
            float cueY=TouchControls?101:28;
            Color accent=AtBay?sea:stop?danger:Tint("6CE9FF");
            if(assist && (rearView||view!=1&&(inReverse||lift>.52f)) && Abs(car.Speed)<6 && parked==0) Predict();
            Pin(distance,stop,accent);
            if(damage>0)
            {
                var c=Alpha(danger,damage*.7f);
                ui.Fade(0,0,W,121,c,Alpha(c,0),true);ui.Fade(0,H-121,W,121,Alpha(c,0),c,true);
            }
            ui.Box(28,28,337,112,glass,18);
            ui.Label(free?"SERBEST SÜRÜŞ":$"SINAV  {level+1:00} / 08",50,55,18,sea);
            ui.Label(free?"Kordon":Lesson.Name,50,91,32,white);
            ui.Label(free?$"{tourCount} park":FormatSeconds(elapsed),342,55,19,soft,Bold,2);
            bool crossing=!free&&showTrace&&(level==5||level==7)&&traffic.Crossing(car);
            if(CanRewind&&(!crossing||TouchControls))RewindButton();
            if(crossing)
            {
                ui.Box(28,149,337,48,glass,14);
                ui.Disc(52,173,7,danger);
                ui.Label("Trafiğe dikkat",72,173,22,gold);
            }
            if(free)
            {
                ui.Label(TourStop(tourStop).Name,50,122,16,soft,Regular);
                ui.Label(FormatSeconds(elapsed-tourLegStart),342,121,16,soft,Regular,2);
            }
            else
            {
                ui.Label("TEMAS",50,122,15,soft);
                for(int i=0;i<3;i++)ui.Box(117+31*i,118,25,8,i<hits?danger:line,4);
                ui.Label($"Hedef {Lesson.Par:0} sn",342,121,16,gold,Regular,2);
            }
            Tool(W-61,56,Action.Pause);Tool(W-128,56,Action.Camera);
            if(indicator!=Indicator.Off)
            {
                float x=W-(TouchControls?570:369);
                var lit=LitIndicators(indicator,indicatorClock);
                ui.Box(x-29,37,58,38,glass,13);
                if((indicator&Indicator.Left)!=0)Chevron(x-14,56,8,-1,(lit&Indicator.Left)!=0?gold:soft,3);
                if((indicator&Indicator.Right)!=0)Chevron(x+14,56,8,1,(lit&Indicator.Right)!=0?gold:soft,3);
            }
            if(!free)
            {
                float x=W-(TouchControls?516:318);
                bool hot=ui.Target(new Rect(x,30,143,52),(int)Action.Route);
                ui.Box(x,30,143,52,hot?hover:glass,26);
                ui.Disc(x+23,56,6,showTrace?sea:soft);
                ui.Label(TouchControls?"Eğitmen":"F   Eğitmen",x+42,56,18,showTrace?sea:white);
            }
            if(TouchControls)
            {
                Tool(W-195,56,Action.Horn);
                ui.Box(W-345,30,56,52,ui.Target(new Rect(W-345,30,56,52),(int)Action.Rear)?hover:glass,16);
                ui.Label("ARKA",W-317,56,16,white,Bold,1);
            }
            if(AtBay && distance<8.7f)
            {
                var b=TargetBay;
                float error=Error(car.Yaw,b.Yaw,Lesson.Directed&&!free);
                bool inside=b.Contains(car.Body);
                if(error>9)HeadingAid(b,error,distance,cueY);
                else
                {
                    string text=!inside?"Çizgilerin içine gir":Abs(car.Speed)>=StoppedSpeed?"Fren yap":"Konumunu koru";
                    ui.Box(W/2-165,cueY,330,72,glass,18);
                    ui.Label(text,W/2,cueY+27,24,white,Bold,1);
                    ui.Box(W/2-138,cueY+51,276,6,line,3);
                    if(parked>.002f)ui.Box(W/2-138,cueY+51,276*Clamp01(parked/ParkHoldSeconds),6,sea,3);
                }
            }
            else if(stop && distance<Next.Radius)
            {
                ui.Box(W/2-160,cueY,320,70,glass,17);
                float remaining=Ceil((Next.HoldSeconds-held)*10)*.1f;
                ui.Label(held>0?$"{FormatSeconds(remaining)} daha bekle":"DUR  •  Fren yap",W/2,cueY+29,25,danger,Bold,1);
                ui.Box(W/2-132,cueY+50,264,6,line,3);
                if(held>0)ui.Box(W/2-132,cueY+50,264*Clamp01(held/Next.HoldSeconds),6,danger,3);
            }
            if(assist&&bestDistance<1.46f)
            {
                ui.Box(W/2-83,H-160,166,49,glass,22);
                ui.Label(FormatMetres(bestDistance),W/2,H-136,23,bestDistance<.5f?danger:gold,Bold,1);
            }
            if(hintTimer>0 && (!AtBay||distance>8||damage>0))
            {
                float w=Min(840,hint.Length*11.9f+84);
                ui.Box((W-w)/2,H-103,w,55,glass,26);
                ui.Label(hint,W/2,H-76,22,damage>0?danger:white,Regular,1);
            }
            else if(!TouchControls && view!=1)
            {
                ui.Box(W/2-325,H-80,650,45,Alpha(ink,.80f),22);
                ui.Label("WASD  Sür    •    Boşluk  Fren    •    C  Kamera    •    V  Kokpit    •    R  Tekrar    •    Esc  Menü",W/2,H-58,17,white,Regular,1);
            }
            if(view!=1||rearView||TouchControls||Abs(head)>22)
            {
                float mapY=TouchControls?(crossing?315:277):H-143;
                if(assist&&AtBay&&distance<8.7f)ParkingPlan(142,mapY);
                else Radar(142,mapY,accent);
                Dial(W-143,TouchControls?236:H-139);
            }
            if(TouchControls)
            {
                void Pad(float x,float y,float w,string text,Action a)
                {
                    bool hot=ui.Target(new Rect(x,y,w,103),(int)a);
                    ui.Box(x,y,w,103,hot?gold:glass,24);
                    if(text==null)Chevron(x+w*.5f,y+52,26,a==Action.Left?-1:1,hot?ink:white,7);
                    else ui.Label(text,x+w*.5f,y+52,23,hot?ink:white,Bold,1);
                }
                Pad(27,H-135,108,null,Action.Left);Pad(147,H-135,108,null,Action.Right);
                Pad(W-358,H-135,101,"FREN",Action.Brake);Pad(W-245,H-135,103,"GERİ",Action.Reverse);
                Pad(W-130,H-135,103,"GAZ",Action.Gas);
                Tool(W-260,56,Action.Again);
            }
        }

        void HeadingAid(Footprint bay,float error,float distance,float y)
        {
            // Never hide the target orientation underneath a car parked the wrong way round.
            float cx=W*.5f, target=bay.Yaw;
            if((free||!Lesson.Directed)&&Abs(DeltaAngle(car.Yaw,target))>90)target+=180;
            bool opposite=error>=120;
            bool reverseBay=!free&&(level==2||level==6);
            bool turnAround=opposite&&distance<3.65f;
            bool explain=reverseBay&&turnAround;
            string tip=reverseBay?"Aracın burnu yola baksın."
                :!turnAround?"Sarı oku yeşil okla hizala."
                :level==5?"Ters yönden paralel park et.":"Cepten çık, önden gir.";
            float height=explain?115:92;
            ui.Box(cx-198,y,396,height,glass,20);
            var center=P(cx-147,y+height*.5f);
            ui.Disc(center.x,center.y,34,Alpha(soft,.13f));
            void Direction(float angle,Color tint,float length)
            {
                var dir=Ahead(angle-cam.transform.eulerAngles.y);dir.y*=-1;
                var side=P(-dir.y,dir.x);
                var end=center+dir*length;
                ui.Line(center,end-dir*8,5,tint);
                ui.Tri(end,end-dir*13+side*9,end-dir*13-side*9,tint);
            }
            Direction(target,sea,31);
            Direction(car.Yaw,gold,24);
            ui.Disc(center.x,center.y,4.4f,white);
            ui.Label(opposite?"Ters yön":$"Hizala   {CeilToInt(error)}°",cx-96,y+28,25,opposite?gold:white);
            ui.Label(tip,cx-96,y+(explain?59:64),19,white,Regular);
            if(explain)ui.Label("Cepten çık, geri viteste gir.",cx-96,y+87,19,sea,Regular);
        }

        Vector2 Project(Vector2 p,float y,out bool visible)
        {
            var q=cam.WorldToViewportPoint(p.Ground(y));
            visible=q.z>cam.nearClipPlane;
            return P(q.x*W,(1-q.y)*H);
        }

        void Pin(float distance,bool stop,Color accent)
        {
            if(AtBay&&distance<5.8f || !AtBay&&distance<2.3f)return;
            var point=Destination;
            bool guiding=false;
            if(free&&assist&&distance>9)
            {
                for(int i=0;i<tourRoute.Count-1;i++)
                {
                    if((tourRoute[i]-car.Position).sqrMagnitude<16)continue;
                    point=tourRoute[i];
                    distance=Vector2.Distance(point,car.Position);
                    guiding=true;
                    break;
                }
            }
            Vector2 pos=Project(point,1.85f,out bool front);
            var relative=point-car.Position;
            float dir=DeltaAngle(cam.transform.eulerAngles.y,Atan2(relative.x,relative.y)*Rad2Deg);
            bool outside=!front||pos.x<90||pos.x>W-90||pos.y>H-122;
            if(outside)
            {
                pos=P(dir>0?W-90:90,H*(view==1&&!rearView?.397f:.51f));
            }
            pos.y=Clamp(pos.y,202,H-181);
            float x=pos.x,y=pos.y+4*Sin(Time.unscaledTime*4);
            ui.Box(x-59,y-70,118,77,glass,18);
            if(!outside)ui.Tri(P(x-14,y+5),P(x,y+23),P(x+14,y+5),accent);
            else Chevron(x+(dir>0?65:-65),y-28,13,dir>0?1:-1,accent);
            ui.Label(guiding?"ROTA":AtBay?"PARK":stop?"DUR":$"KAPI {gate+1}/{Lesson.Route.Length}",x,y-47,21,accent,Bold,1);
            ui.Label($"{CeilToInt(distance)} m",x,y-16,23,white,Bold,1);
        }

        void Dial(float x,float y)
        {
            float speed=Abs(car.Speed)*3.6f;
            ui.Disc(x,y,106,glass,54);
            ui.Arc(x,y,98,144,252,8,line,57);
            ui.Arc(x,y,98,144,252*Clamp01(car.Rpm/6800),8,inReverse?danger:gold,50);
            for(int i=0;i<13;i++)
            {
                float a=(144+21*i)*Deg2Rad;
                ui.Line(x+Cos(a)*80,y+Sin(a)*80,x+Cos(a)*87,y+Sin(a)*87,2.5f,soft);
            }
            ui.Label(RoundToInt(speed).ToString("00"),x,y-17,76,white,Italic,1);
            ui.Label("km/sa",x,y+30,19,soft,Regular,1);
            ui.Box(x-23,y+50,46,37,inReverse?danger:gold,10);
            ui.Label(GearName,x,y+68,23,ink,Bold,1);
        }
        string GearName=>handbrake&&Abs(car.Speed)<.05f?"P":car.Gear<0?"R":"D"+car.Gear;

        void ParkingPlan(float x,float y)
        {
            var bay=TargetBay;
            var body=car.Body;
            const float scale=8.2f;
            Vector2 Pt(Vector2 point)
            {
                var delta=point-bay.Center;
                return P(x+Vector2.Dot(delta,bay.Right)*scale,y-Vector2.Dot(delta,bay.Forward)*scale);
            }

            ui.Box(x-110,y-110,220,220,glass,23);
            for(int i=-4;i<=4;i++)
            {
                float grid=i*scale*2;
                ui.Line(P(x+grid,y-83),P(x+grid,y+83),1,Alpha(soft,.12f));
                ui.Line(P(x-83,y+grid),P(x+83,y+grid),1,Alpha(soft,.12f));
            }

            float halfWidth=bay.HalfW*scale, halfLength=bay.HalfL*scale;
            ui.Box(x-halfWidth,y-halfLength,halfWidth*2,halfLength*2,Alpha(sea,.17f));
            for(int side=-1;side<=1;side+=2)
            {
                float edge=x+side*halfWidth;
                ui.Line(P(edge,y-halfLength),P(edge,y+halfLength),2.5f,sea);
                for(int end=-1;end<=1;end+=2)
                    ui.Line(P(edge,y+end*halfLength),P(edge-side*7,y+end*halfLength),2.5f,sea);
            }

            if(!free&&Lesson.Directed)
                ui.Tri(P(x,y-halfLength-10),P(x+5,y-halfLength-3),P(x-5,y-halfLength-3),sea);

            var backLeft=body.Corner(-1,-1); var backRight=body.Corner(1,-1);
            var frontRight=body.Corner(1,1); var frontLeft=body.Corner(-1,1);
            var a=Pt(backLeft); var b=Pt(backRight); var c=Pt(frontRight); var d=Pt(frontLeft);
            ui.Quad(a,b,c,d,Tint("294B68",.96f));
            ui.Line(a,b,1.7f,white);ui.Line(b,c,1.7f,white);ui.Line(c,d,1.7f,white);ui.Line(d,a,1.7f,white);
            void Corner(Vector2 point,Vector2 pixel)
            {
                if(bay.Distance(point)<=.0001f)ui.Disc(pixel.x,pixel.y,3,sea,10);
                else
                {
                    ui.Line(pixel-P(3,3),pixel+P(3,3),2,danger);
                    ui.Line(pixel-P(3,-3),pixel+P(3,-3),2,danger);
                }
            }
            Corner(backLeft,a);Corner(backRight,b);Corner(frontRight,c);Corner(frontLeft,d);
            var nose=(c+d)*.5f;
            var middle=Pt(body.Center);
            var pointing=(nose-middle).normalized;
            var width=P(-pointing.y,pointing.x)*4;
            ui.Tri(nose+pointing*6,nose+width-pointing*3,nose-width-pointing*3,gold);
            ui.Label("PARK CEBİ",x,y-96,12,soft,Bold,1);
        }

        void Radar(float x,float y,Color accent)
        {
            ui.Box(x-110,y-110,220,220,glass,23);
            const float scale=1.43f, edge=66, north=66, shore=-69.9f;
            Vector2 Pt(Vector2 pt)=>P(x+pt.x*scale,y-pt.y*scale);
            void Plan(float left,float right,float bottom,float top,Color fill)
            {
                var origin=Pt(P(left,top));
                ui.Box(origin.x,origin.y,(right-left)*scale,(top-bottom)*scale,fill);
            }

            Plan(-edge,edge,shore,north,Tint("344B60"));
            Plan(-edge,edge,-72,shore,Tint("277079"));
            for(int i=-1;i<=1;i++)
            {
                float lane=55*i;
                for(int mark=-10;mark<=10;mark++)
                {
                    float z=mark*5;
                    if(mark==0)continue;
                    ui.Line(Pt(P(lane,z)),Pt(P(lane,z+1.9f)),.8f,Alpha(soft,.32f));
                    ui.Line(Pt(P(z,lane)),Pt(P(z+1.9f,lane)),.8f,Alpha(soft,.32f));
                }
            }
            foreach(var block in Islands)
            {
                float left=Max(-edge,block.Center.x-block.HalfW),right=Min(edge,block.Center.x+block.HalfW);
                float bottom=Max(shore,block.Center.y-block.HalfL),top=Min(north,block.Center.y+block.HalfL);
                Plan(left,right,bottom,top,Tint("1D3447"));
            }
            var square=Pt(SquareBay.Center);
            ui.Disc(square.x,square.y,2.4f,gold,8);
            ui.Label("K",x,y-101,11,soft,Bold,1);
            foreach(var bot in traffic.Cars)
            {
                var b=Pt(bot.Body.Center);ui.Disc(b.x,b.y,2,soft,8);
            }
            var target=Pt(Destination); var pos=Pt(car.Position);
            if(!free)ui.Line(pos,target,2.4f,Alpha(accent,.63f));
            else if(assist)
            {
                var from=pos;
                foreach(var waypoint in tourRoute)
                {
                    var to=Pt(waypoint);
                    ui.Line(from,to,2.4f,Alpha(accent,.72f));
                    from=to;
                }
            }
            if(AtBay)
            {
                var bay=TargetBay;
                var a=Pt(bay.Corner(-1,-1));var b=Pt(bay.Corner(1,-1));
                var c=Pt(bay.Corner(1,1));var d=Pt(bay.Corner(-1,1));
                ui.Quad(a,b,c,d,accent);
            }
            else
            {
                ui.Disc(target.x,target.y,6,accent);
                ui.Disc(target.x,target.y,2.7f,ink);
            }
            var f=Ahead(car.Yaw); f.y*=-1; var r=new Vector2(-f.y,f.x);
            ui.Tri(pos+f*12,pos-f*7+r*8,pos-f*7-r*8,ink);
            ui.Tri(pos+f*10,pos-f*5+r*6,pos-f*5-r*6,gold);
        }

        // Project the same steering geometry used by the live motor, including the rear offset.
        void Predict()
        {
            Vehicle next=car;
            int side=inReverse||rearView?-1:1;
            next.Speed=side*3;
            for(int i=0;i<14;i++)
            {
                var a=next.Body;
                next.Step(next.Speed>0?3/15.25f:-3/4.4f,car.Steering/38f,false,.132f);
                var b=next.Body;
                bool hit=Blocked(b);
                var c=hit?danger:i<4?gold:sea;
                for(int k=-1;k<=1;k+=2)
                {
                    var p=Project(a.Corner(k,side),.065f,out bool v);
                    var q=Project(b.Corner(k,side),.065f,out bool v2);
                    if(v&&v2)ui.Line(p,Vector2.Lerp(p,q,.76f),4.8f,Alpha(c,.92f));
                }
                if(hit)break;
            }
        }
    }
}
