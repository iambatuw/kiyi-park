// Run inside Unity Play mode using Pipeline's script eval --file option.
// Simulates the same throttle, brake and steering inputs as the keyboard.
// The score slots are restored in finally. Run from the main menu.
const string prefix="KP.";
var g=UnityEngine.Object.FindAnyObjectByType<Kiyi.KiyiGame>();
if(!g||!UnityEngine.Application.isPlaying)throw new System.Exception("Not playing");
var flags=(System.Reflection.BindingFlags)52;
var tp=g.GetType();
object Get(string name)=>tp.GetField(name,flags).GetValue(g);
void Set(string name,object v)=>tp.GetField(name,flags).SetValue(g,v);
void Call(string name,params object[] args)=>tp.GetMethod(name,flags).Invoke(g,args);
if(Get("page").ToString()!="Home")throw new System.Exception("Start from Home");
var records=(int[])Get("records");var times=(float[])Get("times");
int unlocked=(int)Get("unlocked"),orig=(int)Get("level");
var report=new System.Collections.Generic.List<string>();
bool passed=true;
var data=Kiyi.Curriculum.Exams;

var oldRecords=(int[])records.Clone();var oldTimes=(float[])times.Clone();
var existing=new bool[16];
for(int n=0;n<8;n++){
existing[n]=UnityEngine.PlayerPrefs.HasKey(prefix+"stars."+n);
existing[n+8]=UnityEngine.PlayerPrefs.HasKey(prefix+"best."+n);
}
try{
for(int n=0;n<8;n++)
{
 Set("unlocked",7);
 g.StartLesson(n);
 Kiyi.Driving.Vehicle Car()=> (Kiyi.Driving.Vehicle)Get("car");
 int ticks=0;
 float near=100;
 var ty=tp.GetMethod("Simulate",flags);
 var run=(System.Action<float>)System.Delegate.CreateDelegate(typeof(System.Action<float>),g,ty);
 var traffic=(Kiyi.Traffic)Get("traffic");
 string issue="";
 string state()=>Get("page").ToString();
 void Tick(float gas,float turn,bool brake)
 {
  if(ticks++>15000)throw new System.Exception("Test timeout");
  if(state()!="Drive") throw new System.Exception("Unexpected "+state());
  Set("throttle",gas);Set("turn",turn);Set("handbrake",brake);
  run(.01f);
  var car=Car();
  if((int)Get("hits")>0)throw new System.Exception("Touch at "+car.Position+" time "+Get("elapsed"));

  foreach(var agent in traffic.Cars)
  {
   float d=UnityEngine.Vector2.Distance(car.Position,agent.Body.Center);
   near=System.Math.Min(near,d);
   if(agent.Body.Touches(car.Body))throw new System.Exception("Traffic overlap");
  }
 }
 try{
 int number=0;
 foreach(var leg in Kiyi.Instructor.Lessons[n])
 {
   float steer=leg.Steer;
   if(n==5 && number==0)for(int i=0;i<300;i++)Tick(0,0,true);
   if(n==7 && number==1)for(int i=0;i<100;i++)Tick(0,0,true);
   number++;
   for(int i=0;i<85;i++) Tick(0,steer,true);
   float start=Car().Travel;
   float remaining=System.Math.Abs(leg.Metres);
   while(remaining>.001f)
   {
    float v=System.Math.Min(2.95f,remaining/.01f);
    Tick(leg.Metres>0?v/15.25f:-v/4.4f,steer,false);
    remaining=System.Math.Abs(leg.Metres)-System.Math.Abs(Car().Travel-start);
    if(remaining<.51f)break;
   }
   while(System.Math.Abs(Car().Speed)>.001f)
   {
     float stop=System.Math.Abs(Car().Speed)*(System.Math.Abs(Car().Speed)/27f-.005f);
     Tick(leg.Metres>0?.156f:-.54f,steer,stop>=remaining-.003f);
     remaining=System.Math.Abs(leg.Metres)-System.Math.Abs(Car().Travel-start);
   }
 }
 for(int i=0;i<140&&state()=="Drive";i++)Tick(0,0,true);
 }
 catch(System.Exception e){issue=e.Message;}
 passed&=issue.Length==0 && state()=="Pass" && (int)Get("gate")==data[n].Route.Length
     && (int)Get("stars")==3 && (int)Get("hits")==0;
 report.Add((data[n].Name+"  "+state()+" "+Get("gate")+"/"+data[n].Route.Length+" stars="+Get("stars")+" hits="+Get("hits")+" sec="+((float)Get("elapsed")).ToString("0.00")+" traffic="+near.ToString("0.00")+" "+issue).TrimEnd());
}
}
finally{
 for(int n=0;n<8;n++){
    if(existing[n])UnityEngine.PlayerPrefs.SetInt(prefix+"stars."+n,oldRecords[n]);else UnityEngine.PlayerPrefs.DeleteKey(prefix+"stars."+n);
    if(existing[n+8])UnityEngine.PlayerPrefs.SetFloat(prefix+"best."+n,oldTimes[n]);else UnityEngine.PlayerPrefs.DeleteKey(prefix+"best."+n);
    records[n]=oldRecords[n];times[n]=oldTimes[n];
 }
 UnityEngine.PlayerPrefs.Save();
 Set("unlocked",unlocked);Set("level",orig);Set("handbrake",false);Set("throttle",0f);Set("turn",0f);
 Call("Go",System.Enum.Parse(tp.GetNestedType("Page",System.Reflection.BindingFlags.NonPublic),"Home"));
}
if(report.Count!=8||!passed)
    throw new System.Exception(string.Join("\n",report));
return report;
