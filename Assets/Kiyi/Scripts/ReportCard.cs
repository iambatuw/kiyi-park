using UnityEngine;
using static Kiyi.Curriculum;
using static Kiyi.Dashboard;

namespace Kiyi
{
    public sealed partial class KiyiGame
    {
        void ReportCard()
        {
            int done=0,perfect=0;
            float seconds=0;
            foreach(var s in records){if(s>0)done++;if(s==3)perfect++;}
            foreach(var t in times)seconds+=t;
            bool passed=done==Exams.Length;
            Color grade=passed?gold:sea;
            ui.Box(0,0,W,H,Alpha(ink,.84f));
            BackButton(57,44);
            float cx=W*.5f,x=cx-523,y=Top+157;
            ui.Label("SÜRÜŞ KARNEM",cx,Top+87,63,white,Italic,1);
            ui.Box(x,y+8,1046,485,Alpha(ink,.65f),30);
            ui.Box(x,y,1046,485,glass,30);
            ui.Box(x,y,451,485,Tint("1B4057"),30);
            ui.Box(x+420,y,31,485,Tint("1B4057"));
            ui.Box(x+451,y,4,485,grade);
            for(int i=0;i<8;i++)
            {
                float r=26+21*i;
                ui.Arc(x+336,y+146,r,-135,180,3,Alpha(sea,.052f),36);
            }
            Logo(x+67,y+59);
            ui.Label("K O R D O N    /    K I Y I   P A R K",x+111,y+58,17,white);
            ui.Label(passed?perfect==8?"PARK USTASI":"MEZUN":"EĞİTİMDE",x+43,y+144,69,grade,Italic);
            ui.Label(passed?"Sekiz sınavı da tamamladın.":"Ehliyet için tüm sınavları geç.",x+45,y+206,24,white,Regular);
            for(int i=0;i<8;i++)
            {
                float a=x+46+i*45;
                ui.Box(a,y+247,38,10,records[i]>0?grade:Alpha(soft,.19f),5);
            }
            ui.Label("SINAV",x+44,y+307,17,soft);
            ui.Label("YILDIZ",x+172,y+307,17,soft);
            ui.Label("TAM PUAN",x+303,y+307,17,soft);
            ui.Label($"{done} / 8",x+43,y+347,39,white,Italic);
            ui.Label($"{Total} / 24",x+171,y+347,39,white,Italic);
            ui.Label($"{perfect} / 8",x+302,y+347,39,white,Italic);
            ui.Line(x+44,y+391,x+398,y+391,2,Alpha(soft,.22f));
            string best=done==0?"Henüz kayıt yok":$"En iyi sürelerin toplamı    {FormatSeconds(seconds)}";
            ui.Label(best,x+44,y+434,21,soft,Regular);
            float left=x+491;
            ui.Label("SINAV",left,y+43,17,soft);
            ui.Label("EN İYİ",left+338,y+43,17,soft,Bold,2);
            ui.Label("YILDIZ",left+490,y+43,17,soft,Bold,2);
            for(int i=0;i<Exams.Length;i++)
            {
                float yy=y+91+i*48;
                bool open=i<=unlocked;
                bool hot=open&&ui.Target(new Rect(left-13,yy-22,537,44),LevelBase+i);
                if(hot)ui.Box(left-13,yy-22,537,44,hover,10);
                ui.Label((i+1).ToString("00"),left,yy,20,open?sea:soft);
                ui.Label(Exams[i].Name,left+49,yy,22,open?white:soft);
                ui.Label(times[i]>0?FormatSeconds(times[i]):"—",left+338,yy,21,soft,Regular,2);
                for(int j=0;j<3;j++)ui.Star(left+390+36*j,yy,12,j<records[i]?gold:line);
                if(open)Chevron(left+506,yy,8,1,hot?gold:soft,3);
            }
            Button(cx-312,Top+687,295,65,"Ana menü",Action.Home);
            Button(cx+13,Top+687,295,65,passed?"Serbest sürüş":"Sınavlar",passed?Action.Free:Action.Map,true);
        }
    }
}
