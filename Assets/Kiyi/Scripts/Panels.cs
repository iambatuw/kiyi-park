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
                Frame("MOLA",540,free?656:581,false);
                float start=cy-(free?188:151);
                Button(cx-212,start,424,72,"Devam et",Action.Resume,true,true);
                Button(cx-212,start+88,424,61,"Yeniden başla",Action.Again,false,true);
                if(free)Button(cx-212,start+163,424,61,"Park durakları",Action.TourStops,false,true);
                float controls=start+(free?238:163);
                Button(cx-212,controls,424,61,"Kontroller",Action.Help,false,true);
                Button(cx-212,controls+75,424,61,"Ayarlar",Action.Settings,false,true);
                Button(cx-212,controls+150,424,61,"Ana menü",Action.Home,false,true);
                return;
            }
            if(page==Page.TourStops)
            {
                Frame("PARK DURAKLARI",906,620,true);
                ui.Label($"{tourVisited.Count} / {TourStopCount} durakta park ettin",cx,cy-198,18,sea,Regular,1);
                int rows=(TourStopCount+1)/2;
                float spacing=Min(59,350f/rows),height=spacing-11;
                for(int i=0;i<TourStopCount;i++)
                {
                    float x=cx-405+i/rows*416,y=cy-178+i%rows*spacing;
                    float middle=y+height*.5f;
                    bool current=i==tourStop;
                    bool hot=ui.Target(new Rect(x,y,394,height),TourStopBase+i)||tourChoice==i;
                    ui.Box(x,y,394,height,hot?gold:current?hover:Alpha(soft,.11f),10);
                    ui.Label((i+1).ToString("00"),x+16,middle,17,hot?ink:sea);
                    ui.Label(TourStop(i).Name,x+57,middle,22,hot?ink:white);
                    if(tourVisited.Contains(i))
                    {
                        Color check=hot?ink:sea;
                        ui.Line(P(x+333,middle),P(x+339,middle+5),2.6f,check);
                        ui.Line(P(x+339,middle+5),P(x+348,middle-5),2.6f,check);
                    }
                    if(current)ui.Disc(x+369,middle,4,hot?ink:sea);
                }
                ui.Label("Q / E veya yön pedi ile seç. Enter ile hedefle.",cx,cy+204,19,soft,Regular,1);
                if(tourBestTime>0)ui.Label(TourRecordText(),cx,cy+243,19,sea,Regular,1);
                return;
            }
            if(page==Page.Controls)
            {
                Frame("KONTROLLER",906,770,true);
                void Row(int i,string input,string response)
                {
                    float y=cy-244+49*i;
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
                Row(8,"J  /  K  /  L","Sol sinyal  /  sağ sinyal  /  dörtlü");
                Row(9,"P","Fotoğraf görünümünü aç / kapat");
                ui.Label("Oyun kolu   •   Sol çubuk, RT / LT, A, RB ve Menü",cx,cy+245,22,sea,Regular,1);
                ui.Label("Üçüncü temasta sınav biter. Park ederken çizgiler içinde dur.",cx,cy+293,22,gold,Regular,1);
                return;
            }
            Frame("AYARLAR",730,686,true);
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
            VolumeRow(cy-186,"Müzik",music,Action.MusicLess,Action.MusicMore);
            VolumeRow(cy-112,"Efektler",effects,Action.EffectLess,Action.EffectMore);
            Choice(cy-38,"Ses",soundOff?"Kapalı":"Açık",Action.Sound,!soundOff);
            Choice(cy+36,"Günün saati",dusk>.5f?"Gün batımı":"Öğle",Action.Sun,true);
            Choice(cy+110,"Park asistanı",assist?"Açık":"Kapalı",Action.Guide,assist);
            Choice(cy+184,"Dokunmatik",TouchControls?"Açık":"Kapalı",Action.Touch,TouchControls);
            Choice(cy+258,"Hareket efektleri",motionEffects?"Açık":"Kapalı",Action.MotionEffects,motionEffects);
        }

        void Results()
        {
            float cx=W/2,cy=H/2;
            if(page==Page.Fail)
            {
                Frame("SINAV BİTTİ",700,558,false);
                ui.Label($"SEVİYE {level+1:00}    •    {Lesson.Name}",cx,cy-150,25,danger,Bold,1);
                ui.Label("Üç temas yaptın. Biraz daha yavaş dene.",cx,cy-64,26,white,Regular,1);
                ui.Label($"Süre   {FormatSeconds(elapsed)}     /     Hedef   {Lesson.Par:0} sn     /     Temas   {hits}",cx,cy+35,22,white,Regular,1);
                Button(cx-133,cy+60,266,43,TouchControls?"Hasarı incele":"P   Hasarı incele",Action.Photo);
                Button(cx-291,cy+124,276,65,"Ana menü",Action.Home);
                Button(cx+12,cy+124,276,65,"Tekrar dene",Action.Again,true);
                if(CanRewind)
                {
                    bool hot=ui.Target(new Rect(cx-205,cy+201,410,57),(int)Action.Rewind);
                    ui.Label("Z    Geri sar ve devam et    •    +5 sn",cx,cy+228,22,hot?white:sea,Bold,1);
                }
                return;
            }

            bool final=!free&&NextLevel==0;
            var next=Exams[NextLevel];
            ui.Box(0,0,W,H,Alpha(ink,.56f));
            for(int i=0;motionEffects&&i<68;i++)
            {
                float t=Repeat(Time.unscaledTime*(.14f+i%5*.025f)+i*.827f,1);
                float x=W*Repeat(.618f*i+.05f*Sin(t*8+i),1);
                ui.Line(x,t*H,x+Sin(15*t+i)*10,t*H+12,6,i%3==0?sea:i%3==1?gold:danger);
            }
            ui.Box(cx-424,cy-334,848,684,Alpha(ink,.48f),30);
            ui.Box(cx-424,cy-342,848,684,Tint("10243C"),30);
            ui.Label(free?$"SERBEST SÜRÜŞ    /    {tourCount}. PARK":$"SEVİYE  {level+1:00} / {Exams.Length:00}    •    {Lesson.Name}",cx,cy-295,22,sea,Bold,1);
            if(newBest)ui.Label("YENİ REKOR",cx+389,cy-295,16,gold,Bold,2);
            ui.Label(final?"EHLİYET SENİN!":free&&tourJustCompleted?"TUR TAMAM!":"PARK TAMAM!",cx,cy-235,64,white,Italic,1);
            if(free)
            {
                ui.Label(TourStop(tourStop).Name,cx,cy-146,40,gold,Italic,1);
                int legHits=hits-tourLegHits;
                string contact=legHits==0?"Temassız":$"{legHits} temas";
                ui.Label($"Bu durak    {FormatSeconds(elapsed-tourLegStart)}    •    {contact}",cx,cy-103,20,
                    legHits==0?sea:soft,Regular,1);
            }
            else
            {
                for(int i=0;i<3;i++)ui.Star(cx+(i-1)*90,cy-144+(i==1?-8:0),i==1?46:35,i<stars?gold:line);
                bool late=elapsed>Lesson.Par;
                string feedback=hits==0
                    ? late?$"Temassız park. Hedefi {FormatSeconds(elapsed-Lesson.Par)} aştın.":"Temassız park. Hedef süreyi tutturdun."
                    : late?"Temas ettin ve hedef süreyi aştın.":"Hedef süreyi tutturdun. Bir sonraki denemede temastan kaçın.";
                ui.Label(feedback,cx,cy-103,20,hits==0&&!late?sea:soft,Regular,1);
            }
            ui.Label(free?$"Tur süresi   {TourDuration(elapsed)}     /     Temas   {hits}":
                $"Süre   {FormatSeconds(elapsed)}      /      Hedef   {Lesson.Par:0} sn      /      Temas   {hits}      /      Rekor   {FormatSeconds(times[level])}",
                cx,cy-66,22,white,Regular,1);
            if(!free)
                for(int i=0;i<Exams.Length;i++)
                    ui.Box(cx-372+i*93,cy-29,87,7,records[i]>0?sea:i==NextLevel?gold:line,3);
            ui.Box(cx-375,cy-2,750,138,hover,18);
            ui.Label(final?"SÜRÜŞ OKULU":free?"SIRADAKİ CEP":$"SIRADAKİ SEVİYE    /    {NextLevel+1:00}",cx,cy+25,18,sea,Bold,1);
            ui.Label(final?$"{Total} / {Exams.Length*3} yıldız":free?TourStop(NextTourStop).Name:next.Name,cx,cy+63,36,white,Italic,1);
            ui.Label(final?"Tüm seviyeleri geçtin. Sürelerini karnende inceleyebilirsin.":
                free?$"{tourVisited.Count} / {TourStopCount} durakta park ettin."+(tourJustCompleted?"   •   "+TourRecordText():""):
                next.Hint,cx,cy+106,21,white,Regular,1);
            Button(cx-375,cy+154,750,74,final?"Sürüş karnem":free?"Sıradaki cebe git":$"{NextLevel+1}. seviyeye geç",Action.Next,true,true);
            ui.Label("ENTER",cx+274,cy+191,18,ink,Bold,1);
            bool service=AtService;
            float width=free&&!service?364:236;
            if(!free)Button(cx-375,cy+248,width,58,"Tekrar dene",Action.Again,false,true);
            if(service)
            {
                if(bodyWear.Scraped!=Kiyi.Driving.ImpactPanel.None)
                    Button(cx-375,cy+248,width,58,"Gövdeyi onar",Action.Repair);
                else
                {
                    ui.Box(cx-375,cy+248,width,58,Alpha(soft,.11f),15);
                    ui.Label("Gövde sağlam",cx-257,cy+277,21,sea,Bold,1);
                }
            }
            Button(free&&!service?cx-375:cx-118,cy+248,width,58,"Seviyeler",Action.Map,false,true);
            Button(cx+375-width,cy+248,width,58,"Ana menü",Action.Home,false,true);
            if(bodyWear.Scraped!=Kiyi.Driving.ImpactPanel.None)
                Button(cx-123,cy+309,246,36,TouchControls?"Hasarı incele":"P   Hasarı incele",Action.Photo);
        }

        void PhotoControls()
        {
            var mouse=UnityEngine.InputSystem.Mouse.current;
            Vector2 at=mouse==null?Vector2.one*-1:mouse.position.ReadValue();
            bool byBack=at.x>=0&&at.x<230*Screen.width/W&&at.y>Screen.height-108*Screen.height/H;
            if(!TouchControls&&Time.unscaledTime>=photoControlsUntil&&!byBack)return;
            Button(29,28,174,58,"Geri dön",Action.Photo);
            if(view==1)return;
            if(TouchControls)
            {
                Button(W-161,28,59,58,"−",Action.PhotoFarther);
                Button(W-88,28,59,58,"+",Action.PhotoCloser);
            }
            ui.Label(TouchControls?"Döndürmek için sürükle":"Sağ tuşla döndür   •   Tekerlekle yakınlaş",W*.5f,H-47,19,white,Regular,1);
        }

        string TourRecordText()=>$"Tur rekoru  •  {TourDuration(tourBestTime)}  •  "+
            (tourBestHits==0?"Temassız":$"{tourBestHits} temas");

        static string TourDuration(float seconds)
        {
            seconds=Round(seconds*10)/10;
            int minutes=FloorToInt(seconds/60);
            return minutes==0?FormatSeconds(seconds):$"{minutes} dk {FormatSeconds(seconds-minutes*60)}";
        }
    }
}
