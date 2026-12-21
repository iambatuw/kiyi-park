using UnityEngine;
using static Kiyi.Dashboard;
using static Kiyi.Curriculum;
using static UnityEngine.Mathf;

namespace Kiyi
{
    public sealed partial class KiyiGame
    {
        void Frame(string title,float width,float height,bool close)
        {
            float cx=W/2,y=(H-height)/2;
            ui.Box(0,0,W,H,Alpha(ink,.63f));
            ui.Box(cx-width/2,y+7,width,height,Alpha(ink,.44f),26);
            ui.Box(cx-width/2,y,width,height,glass,26);
            ui.Label(title,cx,y+67,55,white,Italic,1);
            if(close)Tool(cx+width/2-50,y+50,Action.Close);
        }

        void Modal()
        {
            float cx=W/2,cy=H/2;
            if(page==Page.Quit)
            {
                Frame("OYUNDAN ÇIKILSIN MI?",690,254,false);
                Button(cx-301,cy+13,286,66,"Vazgeç",Action.Close);
                Button(cx+15,cy+13,286,66,"Çıkış",Action.Exit,true);
                return;
            }
            if(page==Page.Paused)
            {
                Frame("MOLA",540,581,false);
                Button(cx-212,cy-151,424,72,"Devam et",Action.Resume,true,true);
                Button(cx-212,cy-63,424,61,"Yeniden başla",Action.Again,false,true);
                Button(cx-212,cy+12,424,61,"Kontroller",Action.Help,false,true);
                Button(cx-212,cy+87,424,61,"Ayarlar",Action.Settings,false,true);
                Button(cx-212,cy+162,424,61,"Ana menü",Action.Home,false,true);
                return;
            }
            if(page==Page.Controls)
            {
                Frame("KONTROLLER",906,720,true);
                void Row(int i,string input,string response)
                {
                    float y=cy-215+54*i;
                    ui.Box(cx-360,y-23,267,46,hover,10);
                    ui.Label(input,cx-226,y,22,white,Bold,1);
                    ui.Label(response,cx-57,y,23,white,Regular);
                }
                Row(0,"W / S    •    Yukarı / Aşağı","Gaz ve fren. Geri için S’yi basılı tut.");
                Row(1,"A / D    •    Sol / Sağ","Direksiyonu çevir");
                Row(2,"Boşluk    •    F","El freni  •  Eğitmen izini aç / kapat");
                Row(3,"C   •   V   •   B   •   H","Kamera  •  Kokpit  •  Geri bak  •  Korna");
                Row(4,"R    •    Esc","Yeniden başla  •  Duraklat");
                Row(5,"Q / E    •    G","Yanlara bak / araç değiştir  •  Garaj");
                Row(6,"Sağ fare tuşu + sürükle","Kokpitte serbestçe etrafa bak");
                Row(7,"Z    •    D-pad aşağı","4 sn geri sar. Sınavda bir hak, +5 sn.");
                ui.Label("Oyun kolu   •   Sol çubuk, RT / LT, A, RB ve Menü",cx,cy+228,22,sea,Regular,1);
                ui.Label("Üçüncü temasta sınav biter. Park ederken çizgiler içinde dur.",cx,cy+278,22,gold,Regular,1);
                return;
            }
            Frame("AYARLAR",730,620,true);
            void VolumeRow(float y,string title,float v,Action lower,Action raise)
            {
                ui.Label(title,cx-286,y,25,white);
                Button(cx-47,y-24,56,48,"−",lower);
                ui.Box(cx+26,y-4,180,8,line,4);
                if(v>0)ui.Box(cx+26,y-4,180*v,8,sea,4);
                ui.Disc(cx+26+180*v,y,9,white);
                Button(cx+223,y-24,56,48,"+",raise);
            }
            void Choice(float y,string label,string value,Action action,bool enabled)
            {
                ui.Label(label,cx-286,y,25,white);
                bool hot=ui.Target(new Rect(cx-47,y-26,326,52),(int)action);
                ui.Box(cx-47,y-26,326,52,hot?hover:Alpha(soft,.12f),14);
                ui.Label(value,cx+116,y,23,enabled?sea:soft,Bold,1);
            }
            VolumeRow(cy-151,"Müzik",music,Action.MusicLess,Action.MusicMore);
            VolumeRow(cy-74,"Efektler",effects,Action.EffectLess,Action.EffectMore);
            Choice(cy+3,"Ses",soundOff?"Kapalı":"Açık",Action.Sound,!soundOff);
            Choice(cy+80,"Günün saati",dusk>.5f?"Gün batımı":"Öğle",Action.Sun,true);
            Choice(cy+157,"Park asistanı",assist?"Açık":"Kapalı",Action.Guide,assist);
            Choice(cy+234,"Dokunmatik",TouchControls?"Açık":"Kapalı",Action.Touch,TouchControls);
        }

        void Results()
        {
            float cx=W/2,cy=H/2;
            bool pass=page==Page.Pass, final=level==Exams.Length-1 && pass;
            if(pass)
                for(int i=0;i<62;i++)
                {
                    float t=Repeat(Time.unscaledTime*(.14f+i%5*.025f)+i*.827f,1);
                    float x=W*Repeat(.618f*i+.05f*Sin(t*8+i),1);
                    ui.Line(x,t*H,x+Sin(15*t+i)*10,t*H+12,6,i%3==0?sea:i%3==1?gold:danger);
                }
            Frame(pass?final?"EHLİYET SENİN!":"PARK TAMAM!":"SINAV BİTTİ",700,558,false);
            Color accent=pass?sea:danger;
            ui.Label($"SINAV {level+1:00}    •    {Lesson.Name}",cx,cy-150,25,accent,Bold,1);
            if(pass)
                for(int i=0;i<3;i++)ui.Star(cx+(i-1)*109,cy-55+(i==1?-12:0),i==1?64:48,i<stars?gold:line);
            else ui.Label("Üç temas yaptın. Biraz daha yavaş dene.",cx,cy-64,26,white,Regular,1);
            ui.Label($"Süre   {elapsed:0.0} sn     /     Hedef   {Lesson.Par:0} sn     /     Temas   {hits}",cx,cy+35,22,white,Regular,1);
            ui.Label(pass?(final?"Sekiz sınavı da geçtin. Kordon artık senin!":$"Kişisel rekor   {times[level]:0.0} sn"):"Yakın manevralarda C ile üst kameraya geç.",cx,cy+82,22,soft,Regular,1);
            Button(cx-291,cy+124,276,65,"Ana menü",Action.Home);
            Button(cx+12,cy+124,276,65,pass?(final?"Sürüş karnem":"Sonraki sınav"):"Tekrar dene",pass?Action.Next:Action.Again,true);
            if(pass)
            {
                bool hot=ui.Target(new Rect(cx-147,cy+201,294,57),(int)Action.Again);
                ui.Label("Yeniden başla",cx,cy+228,22,hot?white:sea,Bold,1);
            }
            else if(CanRewind)
            {
                bool hot=ui.Target(new Rect(cx-205,cy+201,410,57),(int)Action.Rewind);
                ui.Label("Z    Geri sar ve devam et    •    +5 sn",cx,cy+228,22,hot?white:sea,Bold,1);
            }
        }
    }
}
