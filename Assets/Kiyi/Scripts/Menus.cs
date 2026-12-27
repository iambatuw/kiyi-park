using UnityEngine;
using static Kiyi.Curriculum;
using static Kiyi.Dashboard;
using static UnityEngine.Mathf;

namespace Kiyi
{
    public sealed partial class KiyiGame
    {
        static Color Tint(string hex, float alpha=1)
        {
            var c=Geo.C(hex); c.a=alpha;return c;
        }
        static Color Alpha(Color col,float a){col.a=a;return col;}
        readonly Color ink=Tint("0D203A"), glass=Tint("10243C",.93f), white=Tint("FFFBEF"),
            soft=Tint("AFCCE0"), gold=Tint("FFCE45"), sea=Tint("58F0C6"), danger=Tint("FF675C"),
            line=Tint("86A8BB",.25f), hover=Tint("224768");
        readonly string[] colors={"Mango","Nar","Lagün","İnci","Kobalt","Mor ötesi","Gece","Limon"};
        readonly string[] wraps={"Sade","Şerit","Pist","Özel"};
        float W=>ui.W;
        float H=>ui.H;
        float Top=>(H-810)*.5f;
        static Vector2 P(float x,float y)=>new Vector2(x,y);

        void Draw()
        {
            if(!ui || W<1||H<1)return;
            ui.Begin();
            switch(page)
            {
                case Page.Home:Home();break;
                case Page.Garage:Garage();break;
                case Page.Inspect:Inspect();break;
                case Page.Map:Map();break;
                case Page.Report:ReportCard();break;
                case Page.Drive:Instruments();break;
                case Page.Photo:PhotoControls();break;
                case Page.Pass:case Page.Fail:Results();break;
                default:Modal();break;
            }
            ui.End();
        }

        void Chevron(float x,float y,float s,int direction,Color c,float width=4)
        {
            ui.Line(x-s*direction*.42f,y-s*.73f,x+s*direction*.39f,y+1,width,c);
            ui.Line(x+s*direction*.39f,y-1,x-s*direction*.42f,y+s*.73f,width,c);
        }
        void Logo(float x,float y)
        {
            ui.Disc(x,y,23,gold);
            for(int i=0;i<3;i++)
            {
                float top=y+i*7;
                ui.Line(x-30,top+4,x+30,top-5,4,ink);
            }
        }
        void Icon(float x,float y,Action a,Color c)
        {
            void L(float x1,float y1,float x2,float y2,float w=3.4f)=>ui.Line(x+x1,y+y1,x+x2,y+y2,w,c);
            switch(a)
            {
                case Action.Play:case Action.Next:case Action.Resume:
                    ui.Tri(P(x-8,y-13),P(x+13,y),P(x-8,y+13),c);break;
                case Action.Sound:case Action.Horn:
                    ui.Box(x-15,y-5,7,10,c,1);
                    ui.Quad(P(x-9,y-5),P(x+1,y-13),P(x+1,y+13),P(x-9,y+5),c);
                    if(a==Action.Sound&&soundOff){L(6,-5,16,5);L(6,5,16,-5);}
                    else{ui.Arc(x,y,9,-49,98,3,c,12);ui.Arc(x,y,15,-52,104,3,c,14);}
                    break;
                case Action.Sun:
                    ui.Disc(x,y,7.5f,c);for(int i=0;i<8;i++){float angle=i*PI/4;L(Cos(angle)*10,Sin(angle)*10,Cos(angle)*16,Sin(angle)*16,2.7f);}break;
                case Action.Settings:
                    for(int i=0;i<3;i++)
                    {
                        L(-13,i*9-9,13,i*9-9,2.7f);
                        ui.Disc(x+(i==1?-5:i==0?6:2),y+i*9-9,4,c);
                    }
                    break;
                case Action.Help:ui.Arc(x,y,15,0,360,2.8f,c);ui.Label("?",x,y,23,c,Bold,1);break;
                case Action.Map:
                    for(int i=0;i<3;i++){L(-6,i*10-10,14,i*10-10,3);ui.Disc(x-12,y+i*10-10,2.4f,c,8);}break;
                case Action.Garage:
                    L(-16,-5,0,-15);L(0,-15,16,-5);L(-13,-6,-13,12);L(13,-6,13,12);
                    for(int i=0;i<3;i++)L(-8,0+i*5,8,0+i*5,2.6f); break;
                case Action.Free:
                    ui.Arc(x,y,16,0,360,2.6f,c);
                    ui.Tri(P(x+9,y-10),P(x+3,y+3),P(x-3,y-3),c);
                    ui.Tri(P(x-9,y+10),P(x-3,y-3),P(x+3,y+3),Alpha(c,.6f));break;
                case Action.Pause:L(-6,-11,-6,11,6);L(6,-11,6,11,6);break;
                case Action.Inspect:case Action.Camera:
                    ui.Box(x-15,y-10,30,22,c,4);ui.Box(x-7,y-14,14,8,c,2);ui.Disc(x,y+1,7,ink);ui.Disc(x,y+1,4.5f,c);break;
                case Action.Again:ui.Arc(x,y,14,-60,316,3.4f,c);ui.Tri(P(x+1,y-20),P(x-8,y-13),P(x+1,y-6),c);break;
                case Action.Quit:case Action.Exit:
                    ui.Arc(x,y+1,13,-59,298,3.4f,c);L(0,-16,0,1);break;
                case Action.Home:case Action.Close:L(-9,-9,9,9);L(-9,9,9,-9);break;
                default:Chevron(x,y,14,a==Action.PreviousCar||a==Action.Left?-1:1,c);break;
            }
        }

        void Tool(float x,float y,Action a,float size=53)
        {
            bool hot=ui.Target(new Rect(x-size/2,y-size/2,size,size),(int)a);
            ui.Disc(x,y+3,size*.5f,Alpha(ink,.32f));
            ui.Disc(x,y,size*.5f,hot?gold:glass);
            Icon(x,y,a,hot?ink:white);
        }
        void Tools()
        {
            Tool(W-271,55,Action.Sun);Tool(W-202,55,Action.Sound);
            Tool(W-133,55,Action.Help);Tool(W-64,55,Action.Settings);
        }
        void Button(float x,float y,float w,float h,string label,Action a,bool primary=false,bool icon=false)
        {
            bool hot=ui.Target(new Rect(x,y,w,h),(int)a);
            Color bg=primary?(hot?Tint("FFE694"):gold):hot?hover:glass;
            Color fg=primary?ink:white;
            ui.Box(x,y+5,w,h,Alpha(ink,.38f),15);
            ui.Box(x,y,w,h,bg,15);
            if(icon)
            {
                Icon(x+37,y+h/2,a,primary?ink:sea);
                ui.Label(label,x+73,y+h/2,primary?31:26,fg,Bold);
                if(w>=280)Chevron(x+w-32+(hot?4:0),y+h/2,10,1,primary?ink:soft,3.3f);
            }
            else ui.Label(label,x+w/2,y+h/2,primary?26:23,fg,Bold,1);
        }
        void BackButton(float x,float y)
        {
            bool hot=ui.Target(new Rect(x,y,131,52),(int)Action.Close);
            ui.Box(x,y,131,52,hot?gold:glass,26);
            Chevron(x+26,y+26,11,-1,hot?ink:white);
            ui.Label("Geri",x+52,y+26,23,hot?ink:white);
        }

        void Sidebar()
        {
            ui.Fade(0,0,Min(1030,W*.72f),H,Tint("07192E",.99f),Tint("0B2339",0));
            ui.Fade(0,0,610,H,Tint("071C36",.77f),Tint("0A233E",0));
            ui.Fade(0,H-185,W,185,Alpha(ink,0),Alpha(ink,.64f),true);
        }
        void Home()
        {
            Sidebar(); Tools();
            float x=73,y=Top;
            Logo(x+25,y+83);
            ui.Label("K O R D O N    •    S Ü R Ü Ş   O K U L U",x+67,y+83,17,sea);
            ui.Label("KIYI",x+3,y+190,151,Alpha(ink,.7f),Italic);
            ui.Label("PARK",x+3,y+303,151,Alpha(ink,.7f),Italic);
            ui.Label("KIYI",x,y+183,151,white,Italic);
            ui.Label("PARK",x,y+296,151,gold,Italic);
            for(int i=0;i<3;i++)
            {
                float l=x+260+32*i;
                ui.Quad(P(l,y+226),P(l+20,y+226),P(l+40,y+156),P(l+20,y+156),i==2?gold:Alpha(gold,.65f-.15f*i));
            }
            ui.Label($"SEVİYE  {level+1:00}    /    {Exams.Length:00}",x+3,y+409,19,sea);
            ui.Star(x+309,y+409,12.5f,gold);
            ui.Label($"{Total} / 24",x+331,y+408,20,white);
            Button(x,y+437,400,75,records[level]>0?"Tekrar sür":level>0?"Devam et":"Sürüşe başla",Action.Play,true,true);
            Button(x,y+528,400,59,"Seviyeler",Action.Map,false,true);
            Button(x,y+600,400,59,"Garaj",Action.Garage,false,true);
            Button(x,y+672,400,59,"Serbest sürüş",Action.Free,false,true);
            bool exit=ui.Target(new Rect(x,H-66,145,51),(int)Action.Quit);
            Icon(x+18,H-39,Action.Quit,exit?gold:soft);ui.Label("Çıkış",x+45,H-39,19,exit?gold:soft);
            float cx=W*.688f;
            ui.Box(cx-166,y+674,332,74,glass,38);
            Tool(cx-125,y+711,Action.PreviousCar,50);Tool(cx+125,y+711,Action.NextCar,50);
            ui.Label(SportsCar.DisplayName(model),cx,y+701,31,white,Italic,1);
            ModelDots(cx,y+726);
        }

        void Garage()
        {
            Sidebar();BackButton(58,42);Tools();
            float x=67,y=Top;
            ui.Label("GARAJ",x,y+164,77,white,Italic);
            ui.Label("MODEL",x,y+237,18,sea);
            for(int i=0;i<SportsCar.ModelCount;i++)
            {
                float yy=y+253+40*i;
                bool hot=ui.Target(new Rect(x,yy,409,36),ModelBase+i);
                ui.Box(x,yy,409,36,i==model?gold:hot?hover:glass,10);
                ui.Label($"{i+1:00}",x+23,yy+18,20,model==i?ink:soft);
                ui.Label(SportsCar.DisplayName(i),x+84,yy+18,26,i==model?ink:white,Italic);
                if(i==model)Chevron(x+378,yy+18,10,1,ink);
            }
            ui.Label("BOYA",x,y+466,18,sea);ui.Label(colors[color],x+406,y+466,22,white,Bold,2);
            for(int i=0;i<City.Paints.Length;i++)
            {
                float cx=x+22+52*i,cy=y+511;
                bool hot=ui.Target(new Rect(cx-25,cy-25,50,50),PaintBase+i);
                ui.Disc(cx,cy,24,hot||color==i?white:ink);
                ui.Disc(cx,cy,20,ink);ui.Disc(cx,cy,18,Tint(City.Paints[i]));
            }
            ui.Label("KAPLAMA",x,y+574,18,sea);
            for(int i=0;i<4;i++)
            {
                float xx=x+i*104;
                bool hot=ui.Target(new Rect(xx,y+600,95,51),LiveryBase+i);
                ui.Box(xx,y+600,95,51,skin==i?gold:hot?hover:glass,11);
                ui.Label(wraps[i],xx+47,y+626,21,skin==i?ink:white,Bold,1);
            }
            Button(x,y+695,409,70,"Sürüşe başla",Action.Play,true,true);
            float mid=W*.68f;
            ui.Box(mid-299,H-101,306,53,glass,27);
            Chevron(mid-272,H-75,10,-1,sea);Chevron(mid-20,H-75,10,1,sea);
            ui.Label("Döndürmek için sürükle",mid-146,H-75,19,white,Regular,1);
            Button(mid+27,H-104,246,56,"V   Kokpit",Action.Inspect,false,true);
        }

        void Inspect()
        {
            BackButton(40,32);
            Tool(220,58,Action.Sun);
            float cx=W/2;
            ui.Box(cx-166,23,332,70,glass,36);
            Tool(cx-125,58,Action.PreviousCar,50);Tool(cx+125,58,Action.NextCar,50);
            ui.Label(SportsCar.DisplayName(model),cx,49,31,white,Italic,1);
            ModelDots(cx,73);
            Button(W-298,30,256,56,"Sürüşe başla",Action.Play,true);
            ui.Box(38,H-125,363,88,glass,19);
            ui.Label("KOKPİT",61,H-99,19,sea);
            ui.Label("Q / E   veya   sağ fare ile etrafa bak",61,H-65,20,white,Regular);
        }

        void ModelDots(float center,float y)
        {
            float left=center-7-(SportsCar.ModelCount-1)*10;
            for(int i=0;i<SportsCar.ModelCount;i++)ui.Box(left+20*i,y,14,4,i==model?gold:line,2);
        }

        void Map()
        {
            ui.Box(0,0,W,H,Alpha(ink,.81f));
            BackButton(57,44);
            float x=W/2-571,y=Top;
            ui.Label("SEVİYELER",W/2,y+122,68,white,Italic,1);
            ui.Star(W-160,69,20,gold);ui.Label($"{Total} / 24",W-126,69,26,white);
            ui.Label(unlocked==7&&records[7]>0?"Tebrikler! Kıyı Park ehliyetini aldın.":"Sonraki sınav için en az bir yıldız kazan.",W/2,y+190,24,sea,Regular,1);
            Button(W/2-155,y+724,310,55,"Sürüş karnem",Action.Report);
            for(int i=0;i<8;i++)
            {
                float xx=x+(i/4)*582,yy=y+244+(i%4)*119;
                bool open=i<=unlocked;
                bool hot=open && ui.Target(new Rect(xx,yy,560,100),LevelBase+i);
                Color main=hot||i==level?gold:open?white:soft;
                ui.Box(xx,yy,560,100,hot?hover:glass,18);
                ui.Box(xx+20,yy+19,62,62,open?Alpha(main,.13f):line,15);
                ui.Label((i+1).ToString("00"),xx+51,yy+50,34,main,Italic,1);
                ui.Label(Exams[i].Name,xx+108,yy+35,28,main);
                ui.Label(!open?"Kilitli":records[i]==0?$"Hedef  {Exams[i].Par:0} sn":$"En iyi  {FormatSeconds(times[i])}",xx+109,yy+71,19,soft,Regular);
                if(open)
                {
                    for(int j=0;j<3;j++)ui.Star(xx+414+32*j,yy+50,15,j<records[i]?gold:line);
                    Chevron(xx+525,yy+50,11,1,main);
                }
                else
                {
                    ui.Arc(xx+516,yy+45,11,180,180,4,soft);
                    ui.Box(xx+503,yy+43,26,22,soft,4);
                }
            }
        }
    }
}
