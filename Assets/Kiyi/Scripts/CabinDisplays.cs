using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static Kiyi.Geo;
using static Kiyi.Dashboard;

namespace Kiyi
{
    public sealed partial class Cockpit
    {
        readonly Vector3 binnacle=V(0,-.135f,.568f), display=V(.347f,-.197f,.49f);
        readonly Quaternion displayRotation=Quaternion.Euler(9,15,0);
        Dashboard cluster,radio;
        readonly Color ice=C("F6FAFF",1), faint=C("809BB0",1), scale=C("304156",1),
            shade=C("081222",1),cream=C("F7DFAD",1),mint=C("4AEED4",1),gold=C("FFD068",1);
        static Vector2 P(float x,float y)=>new Vector2(x,y);

        void InstrumentPanel()
        {
            bool old=AnalogueCluster;
            Color bezel=model==1?ivory:graphite;
            var cap=binnacle+V(0,.068f,.009f);
            Pad(binnacle+forward*.008f,.43f,.163f,.037f,.175f,shell,.011f);
            Pad(binnacle+V(0,-.073f,.005f),.417f,.044f,.02f,.128f,trim,.006f);
            Pad(cap,.443f,.026f,.012f,.163f,shell,.006f);
            Seam(cap+V(-.2f,.001f,-.0008f),cap+V(.2f,.001f,-.0008f),piping);
            Pad(binnacle+forward*.004f,.414f,.148f,.032f,.042f,trim,.006f);
            Pad(binnacle+forward*.003f,.399f,.139f,.026f,.022f,bezel);
            Pad(binnacle+forward*.001f,.394f,.135f,.025f,.009f,screen);
            if(old)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var p=binnacle+right*(side*.11f);
                    Circle(p,.063f,.006f,model==1?chestnut:ink,64);
                    Hoop(p+back*.0011f,.062f,.0038f,bezel);
                    Circle(p+back*.0014f,.058f,.003f,screen,64);
                }
            }
            cluster=Dashboard.Panel(root,"Sürücü ekranı",binnacle+back*.0024f,Quaternion.identity,.384f,.128f);

            // Use the housing's own coordinate frame for both the inclined fascia and LCD.
            var frame=new GameObject("Orta konsol").transform;
            frame.SetParent(root,false); frame.localPosition=display;frame.localRotation=displayRotation;
            g.Bake(root,"Kabin ve gösterge siperliği",finish,false);
            Pad(V(0,0,.006f),.273f,.165f,.022f,.076f,trim,.009f);
            Pad(V(0,0,.003f),.267f,.156f,.021f,.052f,bezel);
            Pad(V(0,0,.001f),.262f,.152f,.018f,.018f,ink);
            Pad(zero,.248f,.139f,.012f,.009f,screen);
            Pad(V(0,-.116f,.005f),.26f,.071f,.024f,.092f,shell,.005f);
            Pad(V(0,-.116f,.002f),.249f,.062f,.019f,.019f,trim);
            for(int side=-1;side<=1;side+=2)
            {
                var p=V(.092f*side,-.116f,-.0145f);
                Knob(p,.020f,steel);
                Hoop(p+back*.0016f,.014f,.0016f,C("53C0FF",1),230,130,16);
                Hoop(p+back*.0016f,.014f,.0016f,red,0,130,16);
                for(int k=0;k<2;k++)
                {
                    var key=V(side*(.028f+.024f*k),-.114f,-.002f);
                    Pad(key,.021f,.033f,.006f,.008f,ink);
                    g.Box(key+V(0,.009f,-.0008f),V(.009f,.002f,.001f),k==0?piping:graphite);
                    for(int n=-1;n<=1;n++)g.Box(key+V(n*.003f,-.004f,-.0008f),V(.0014f,.006f,.0012f),white);
                }
            }
            var hazard=V(0,-.114f,-.003f);
            Pad(hazard,.028f,.035f,.007f,.011f,graphite);
            var a=hazard+V(-.008f,-.005f,-.001f);var b=hazard+V(.008f,-.005f,-.001f);var c=hazard+V(0,.009f,-.001f);
            g.Rod(a,b,.0013f,red);g.Rod(b,c,.0013f,red);g.Rod(c,a,.0013f,red);
            g.Bake(frame,"Klima ve multimedya",finish,false);
            radio=Dashboard.Panel(frame,"Yol bilgisayarı",back*.001f,Quaternion.identity,.24f,.128f);
        }

        void Readouts(Driving.Vehicle car,string gear,Vector2 dest,Vector2 guidance,bool reverse,float proximity,bool parking,
                      IReadOnlyList<Vector2> route)
        {
            float v=Abs(car.Speed)*3.6f,rpm=car.Rpm;
            var d=cluster;
            d.Begin();
            string speed=RoundToInt(v).ToString("00");
            Color primary=reverse?red:model==1?cream:accent;
            if(model==0)
            {
                d.Arc(576,260,226,197,146,27,scale,46);
                d.Arc(576,260,226,197,146*Clamp01(rpm/7000),27,primary,46);
                d.Arc(576,260,233,321,22,5,red,16);
                for(int i=0;i<=28;i++)
                {
                    float a=(197+146*i/28f)*Deg2Rad;var p=P(576,260);var q=P(Cos(a),Sin(a));
                    d.Line(p+q*228,p+q*(i%4==0?191:214),i%4==0?5:3,shade);
                    if(i%4==0)d.Label((i/4).ToString(),576+170*q.x,260+170*q.y,32,i>=24?red:faint,Condensed,1);
                }
                d.Label(speed,576,183,123,ice,Italic,1);
                d.Label("km/sa",576,248,32,faint,Bold,1);
                d.Label("VİTES",215,107,33,faint,Bold,1);
                d.Box(132,144,166,104,primary,24);
                d.Label(gear,215,198,83,shade,Italic,1);
                d.Label("DEVİR",937,107,33,faint,Bold,1);
                d.Label(RoundToInt(rpm).ToString(),937,179,79,ice,Italic,1);
                for(int k=0;k<9;k++)d.Box(833+k*24,231,18,19,k<rpm*9/6900?primary:scale,4);
            }
            else if(AnalogueCluster)
            {
                DialFace(d,246,192,v/60,6,"km/sa",false);
                DialFace(d,906,192,rpm/7000,7,"×1000",true);
                d.Label(gear,576,83,63,gold,Condensed,1);
                d.Label(speed,576,168,103,cream,Condensed,1);
                d.Label("km/sa",576,230,32,faint,Bold,1);
                d.Line(484,268,668,268,4,cream);
            }
            else
            {
                for(int i=0;i<27;i++)
                {
                    float h=24+Abs(i-13)*1.94f;
                    var c=i<rpm/7000*27?(i>21?red:primary):scale;
                    d.Box(97+36*i,89-h,28,h,c,4);
                }
                d.Label(speed,575,183,128,ice,Italic,1);
                d.Label("km/sa",576,250,33,faint,Bold,1);
                d.Label(gear,213,172,96,primary,Italic,1);
                d.Label("OTOMATİK",213,240,31,faint,Bold,1);
                d.Label(RoundToInt(rpm).ToString(),934,172,80,ice,Condensed,1);
                d.Label("DEVİR",934,231,32,faint,Bold,1);
            }
            d.End();

            d=radio;
            d.Begin();
            if(reverse)
            {
                ReverseGrid(d,car,proximity);
                d.End();
                return;
            }
            float distance=Vector2.Distance(guidance,car.Position);
            d.Label(SportsCar.DisplayName(model),37,48,49,model==1?cream:primary,Italic);
            d.Label("KIYI    /    NAV",684,47,32,faint,Bold,2);
            d.Line(35,87,684,87,3,scale);
            d.Label(parking?"PARK":"ROTA",48,149,36,faint,Bold);
            d.Label($"{CeilToInt(distance)} m",46,224,77,ice,Condensed);
            d.Box(44,305,247,10,scale,5);
            d.Box(44,305,247*Clamp01(1-distance/65),10,primary,5);
            Map(d,car,dest,primary,route);
            d.End();
        }

        void Map(Dashboard d,Driving.Vehicle car,Vector2 dest,Color primary,IReadOnlyList<Vector2> route)
        {
            Vector2 Point(Vector2 pt)=>P(518+pt.x*2,226-pt.y*2);
            d.Box(367,98,302,258,C("102136",1),24);
            for(int j=-1;j<=1;j++)
            {
                d.Box(391,218+j*110,254,16,scale,6);
                d.Box(510+j*110,101,16,250,scale,6);
            }
            Vector2 a=Point(car.Position),b=Point(dest);
            if(route==null)d.Line(a,b,5,primary);
            else
            {
                var from=a;
                for(int i=0;i<route.Count;i++)
                {
                    var to=Point(route[i]);
                    d.Line(from,to,5,primary);
                    from=to;
                }
            }
            d.Disc(b.x,b.y,14,mint,16);d.Disc(b.x,b.y,6,shade,14);
            Vector2 axis=Driving.Ahead(car.Yaw);axis.y*=-1;
            Vector2 x=P(-axis.y,axis.x);
            d.Tri(a+axis*24,a-axis*18+x*19,a-axis*18-x*19,shade);
            d.Tri(a+axis*19,a-axis*14+x*14,a-axis*14-x*14,gold);
        }

        void DialFace(Dashboard d,float x,float y,float value,int marks,string unit,bool revs)
        {
            Color dial=model==1?cream:accent;
            d.Arc(x,y,164,140,260,5,scale,56);
            if(revs)d.Arc(x,y,162,358,42,14,red,12);
            for(int i=0;i<=marks*4;i++)
            {
                float a=(140+260*i/(marks*4))*Deg2Rad;
                var p=P(x,y);var q=P(Cos(a),Sin(a));
                d.Line(p+q*157,p+q*(i%4==0?131:146),i%4==0?6:3,dial);
                if(i%4==0)d.Label((revs?i/4:i/4*10).ToString(),x+q.x*105,y+q.y*105,34,dial,Condensed,1);
            }
            d.Label(unit,x,y+68,25,dial,Bold,1);
            float r=(140+260*Clamp01(value))*Deg2Rad;
            var step=P(Cos(r),Sin(r));
            d.Line(P(x,y)-step*32,P(x,y)+step*145,8,red);
            d.Disc(x,y,19,dial,20); d.Disc(x,y,11,scale,20);
        }
    }
}
