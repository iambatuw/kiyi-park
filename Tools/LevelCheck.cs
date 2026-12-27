// Run from Home in Play Mode. Restore the original player profile even on failure.
var g=UnityEngine.Object.FindAnyObjectByType<Kiyi.KiyiGame>();
if(!g||!UnityEngine.Application.isPlaying)throw new System.Exception("Not playing");
var flags=(System.Reflection.BindingFlags)52;
var tp=g.GetType();
var targetBay=tp.GetProperty("TargetBay",flags);
object Get(string name)=>tp.GetField(name,flags).GetValue(g);
void Set(string name,object v)=>tp.GetField(name,flags).SetValue(g,v);
void Call(string name,params object[] args)=>tp.GetMethod(name,flags).Invoke(g,args);
string Page()=>Get("page").ToString();
if(Page()!="Home")throw new System.Exception("Start from Home");
int oldLevel=(int)Get("level"),oldUnlocked=(int)Get("unlocked");
int[] stars=(int[])Get("records");float[] times=(float[])Get("times");
var exams=Kiyi.Curriculum.Exams;
var previous=(int[])stars.Clone();var best=(float[])times.Clone();
var saved=Enumerable.Range(0,exams.Length).Select(i=>new {s=PlayerPrefs.GetInt("KP.stars."+i,-1),t=PlayerPrefs.GetFloat("KP.best."+i,-1)}).ToArray();
string tourKey=$"KP.tour.{Kiyi.Curriculum.TourStopCount}.";
float savedTourTime=PlayerPrefs.GetFloat(tourKey+"time",-1),oldTourTime=(float)Get("tourBestTime");
int savedTourHits=PlayerPrefs.GetInt(tourKey+"hits",-1),oldTourHits=(int)Get("tourBestHits");
var log=new System.Collections.Generic.List<string>();
void Check(bool ok,string label){if(!ok)throw new System.Exception(label+" failed. "+string.Join(" / ",log));log.Add(label);}
void Click(string name)=>Call("Command",(int)System.Enum.Parse(tp.GetNestedType("Action",System.Reflection.BindingFlags.NonPublic),name));
string Park(int n){
    var b=(Kiyi.Driving.Footprint)targetBay.GetValue(g);
    if(!(bool)Get("free"))Set("gate",exams[n].Route.Length);
    Call("MarkRoute");
    Set("car",new Kiyi.Driving.Vehicle(b.Center.x,b.Center.y,b.Yaw));
    Set("throttle",0f);Set("turn",0f);Set("handbrake",false);
    for(int i=0;i<120&&Page()=="Drive";i++)Call("Simulate",.01f);
    Call("LateUpdate");
    return string.Join(" | ",((Kiyi.Dashboard)Get("ui")).GetComponentsInChildren<UnityEngine.UI.Text>().Where(x=>x.enabled).Select(x=>x.text));
}
try{
    System.Array.Clear(stars,0,stars.Length);System.Array.Clear(times,0,times.Length);Set("unlocked",0);
    g.StartLesson(5);Check((int)Get("level")==0,"Locked stages inaccessible");
    for(int n=0;n<exams.Length;n++){
        var hud=Park(n);
        int next=System.Math.Min(n+1,exams.Length-1);
        Check(Page()=="Pass"&&(int)Get("level")==n&&(int)Get("unlocked")==next&&stars[n]>0,"Park "+(n+1)+" waits for selection");
        if(n==0)
        {
            log.Add(hud);
            Click("Photo");Check(Page()=="Photo","Photo view opens from the result");
            Click("Photo");Check(Page()=="Pass"&&stars[n]>0,"Photo view returns to the same result");
        }
        if(n==0){Click("Again");Check((int)Get("level")==0&&Page()=="Drive","Retry");Park(0);Click("Map");Check(Page()=="Map"&&(int)Get("level")==1,"Map selects next");g.StartLesson(0);Park(0);}
        Check(next==n?hud.Contains("Sürüş karnem"):hud.Contains(exams[next].Name)&&hud.Contains(exams[next].Hint),"Preview or diploma");
        Click("Next");
        Check(next==n?Page()=="Report":Page()=="Drive"&&(int)Get("level")==next&&(int)Get("gate")==0&&(float)Get("elapsed")==0,"Advance");
    }
    Set("tourBestTime",0f);Set("tourBestHits",0);
    g.StartLesson(-1);
    int lastExam=(int)Get("level");
    int stops=Kiyi.Curriculum.TourStopCount;
    for(int n=0;n<stops;n++){
        int next=(n+1)%stops;
        var hud=Park(0);
        Check(Page()=="Pass"&&(int)Get("tourStop")==n&&hud.Contains(Kiyi.Curriculum.TourStop(next).Name),"Free drive waits and previews the next bay");
        Check(hud.Contains($"{n+1} / {stops} durakta park ettin")&&(hud.Contains("TUR TAMAM!")== (n==stops-1)),
            "Tour progress counts each bay and celebrates the final new stop");
        Check(hud.Contains("YENİ REKOR")== (n==stops-1),"Only the complete tour sets a record");
        Click("Next");
        Check(Page()=="Drive"&&(int)Get("tourStop")==next&&(int)Get("tourCount")==n+1&&
            (int)Get("level")==lastExam,"Free drive follows order without changing the exam");
    }
    float recordTime=(float)Get("tourBestTime");
    Check(recordTime>0&&PlayerPrefs.GetFloat(tourKey+"time")==recordTime&&PlayerPrefs.GetInt(tourKey+"hits",-1)==0,
        "A clean completed tour saves its record to the profile");
    var position=((Kiyi.Driving.Vehicle)Get("car")).Position;
    var elapsed=(float)Get("elapsed");
    Click("TourStops");
    Check(Page()=="TourStops","Tour picker opens during free drive");
    Click("Close");
    Check(Page()=="Drive"&&(int)Get("tourStop")==0,"Closing the picker keeps the current bay");
    Click("TourStops");
    int tourBase=(int)tp.GetField("TourStopBase",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetRawConstantValue();
    int service=Enumerable.Range(0,stops).Single(i=>Kiyi.Curriculum.TourStop(i).Bay.Center.Equals(Kiyi.Curriculum.ServiceBay.Center));
    Call("Command",tourBase+service);
    Check(Page()=="Drive"&&(int)Get("tourStop")==service&&(int)Get("tourCount")==stops&&
        ((Kiyi.Driving.Vehicle)Get("car")).Position==position&&(float)Get("elapsed")==elapsed,
        "Choosing a bay changes only the destination");
    var repeatHud=Park(0);
    Check(repeatHud.Contains($"{stops} / {stops} durakta park ettin")&&!repeatHud.Contains("TUR TAMAM!")&&
        !repeatHud.Contains("YENİ REKOR")&&(float)Get("tourBestTime")==recordTime,
        "Parking again at a visited bay does not award a second tour completion");
    var wear=new Kiyi.Driving.BodyWear();
    wear.Record(new Kiyi.Driving.Vehicle(0,0,0).Body,new Kiyi.Driving.Vehicle(0,4,0).Body,4);
    Set("bodyWear",wear);
    int parks=(int)Get("tourCount"),hits=(int)Get("hits");
    float serviceTime=(float)Get("elapsed");
    Click("Repair");
    Check(Page()=="Pass"&&((Kiyi.Driving.BodyWear)Get("bodyWear")).Scraped==Kiyi.Driving.ImpactPanel.None&&
        (int)Get("tourCount")==parks&&(int)Get("hits")==hits&&(float)Get("elapsed")==serviceTime,
        "Marina service repairs wear and keeps the tour statistics");
    g.StartLesson(-1);
    Check((float)Get("tourBestTime")==recordTime,"Starting a new tour keeps the saved record");
}finally{
    for(int i=0;i<stars.Length;i++){
        if(saved[i].s<0)PlayerPrefs.DeleteKey("KP.stars."+i);else PlayerPrefs.SetInt("KP.stars."+i,saved[i].s);
        if(saved[i].t<0)PlayerPrefs.DeleteKey("KP.best."+i);else PlayerPrefs.SetFloat("KP.best."+i,saved[i].t);
        stars[i]=previous[i];times[i]=best[i];
    }
    if(savedTourTime<0)PlayerPrefs.DeleteKey(tourKey+"time");else PlayerPrefs.SetFloat(tourKey+"time",savedTourTime);
    if(savedTourHits<0)PlayerPrefs.DeleteKey(tourKey+"hits");else PlayerPrefs.SetInt(tourKey+"hits",savedTourHits);
    Set("tourBestTime",oldTourTime);Set("tourBestHits",oldTourHits);
    PlayerPrefs.Save();Set("free",false);Set("unlocked",oldUnlocked);Set("level",oldLevel);
    Call("Go",System.Enum.Parse(tp.GetNestedType("Page",System.Reflection.BindingFlags.NonPublic),"Home"));
}
return log;
