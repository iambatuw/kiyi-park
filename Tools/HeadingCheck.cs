// Unity Play Mode from Home. Temporarily stage both orientations at the same parking bay.
var g=UnityEngine.Object.FindAnyObjectByType<Kiyi.KiyiGame>();
if(!g||!UnityEngine.Application.isPlaying)throw new System.Exception("Not playing");
var flags=(System.Reflection.BindingFlags)52;
var tp=g.GetType();
object Get(string name)=>tp.GetField(name,flags).GetValue(g);
void Set(string name,object v)=>tp.GetField(name,flags).SetValue(g,v);
void Call(string name,params object[] args)=>tp.GetMethod(name,flags).Invoke(g,args);
string Page()=>Get("page").ToString();
if(Page()!="Home")throw new System.Exception("Start from Home");
int oldLevel=(int)Get("level"),oldUnlocked=(int)Get("unlocked");
int[] stars=(int[])Get("records");float[] times=(float[])Get("times");
const int n=6;
string starKey="KP.stars."+n,timeKey="KP.best."+n;
bool hadStars=PlayerPrefs.HasKey(starKey),hadTime=PlayerPrefs.HasKey(timeKey);
int oldStars=stars[n];float oldTime=times[n];
var trial=Kiyi.Curriculum.Exams[n];
var b=trial.Bay;
var log=new System.Collections.Generic.List<string>();
void Check(bool ok,string name){if(!ok)throw new System.Exception("Failed: "+name+"\n"+string.Join("\n",log));log.Add(name);}
void Pose(float yaw){
    Set("car",new Kiyi.Driving.Vehicle(b.Center.x,b.Center.y,yaw));
    Set("throttle",0f);Set("turn",0f);Set("handbrake",false);
}
void Step(int ticks){for(int i=0;i<ticks&&Page()=="Drive";i++)Call("Simulate",.01f);}
string Hud(){
    Call("LateUpdate");
    return string.Join(" | ",((Kiyi.Dashboard)Get("ui")).GetComponentsInChildren<UnityEngine.UI.Text>().Where(x=>x.enabled).Select(x=>x.text));
}
try{
    Set("unlocked",System.Math.Max(n,oldUnlocked));
    g.StartLesson(n);
    Pose(b.Yaw);
    Step(130);
    Check(Page()=="Drive" && (float)Get("parked")==0,"No finish before all checkpoints");
    Set("gate",trial.Route.Length);Call("MarkRoute");
    Pose(b.Yaw+180);
    Step(160);
    string wrong=Hud();log.Add(wrong);
    Check(b.Contains(((Kiyi.Driving.Vehicle)Get("car")).Body),"Four corners inside");
    Check(Page()=="Drive" && (float)Get("parked")==0,"Wrong direction rejected after 1.60 s");
    Check(wrong.Contains("Ters yön") && wrong.Contains("geri viteste"),"HUD offers reverse entry");
    Pose(b.Yaw+10);
    Step(160);
    Check(Page()=="Drive" && Hud().Contains("Hizala"),"Ten-degree misalignment rejected");
    Pose(b.Yaw);
    Step(110);
    Check(Page()=="Drive" && (float)Get("parked")>1f && Hud().Contains("Konumunu koru"),"Aligned car must finish dwell");
    Pose(b.Yaw+180);
    Step(10);
    Check((float)Get("parked")==0,"Turning away clears progress");
    Pose(b.Yaw);
    Step(117);
    Check(Page()=="Pass" && (int)Get("stars")==3 && (int)Get("hits")==0,"Road-facing car passes after dwell");
    Check(wrong.Contains("yola") && wrong.ToLowerInvariant().Contains("burnu"),"Exact wrong-way cue mentions vehicle nose facing road");
}
finally{
    if(hadStars)PlayerPrefs.SetInt(starKey,oldStars);else PlayerPrefs.DeleteKey(starKey);
    if(hadTime)PlayerPrefs.SetFloat(timeKey,oldTime);else PlayerPrefs.DeleteKey(timeKey);
    PlayerPrefs.Save();stars[n]=oldStars;times[n]=oldTime;
    Set("unlocked",oldUnlocked);Set("level",oldLevel);Set("handbrake",false);Set("throttle",0f);Set("turn",0f);
    Call("Go",System.Enum.Parse(tp.GetNestedType("Page",System.Reflection.BindingFlags.NonPublic),"Home"));
}
return log;
