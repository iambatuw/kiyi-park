// Play mode. Run from Home using Unity Pipeline script eval.
var g=UnityEngine.Object.FindAnyObjectByType<Kiyi.KiyiGame>();
var tp=g.GetType();
var flags=(System.Reflection.BindingFlags)52;
object Get(string name)=>tp.GetField(name,flags).GetValue(g);
void Set(string name,object v)=>tp.GetField(name,flags).SetValue(g,v);
void Call(string name,params object[] args)=>tp.GetMethod(name,flags).Invoke(g,args);

if(Get("page").ToString()!="Home")throw new System.Exception("Start from Home");
int oldLevel=(int)Get("level");
string Screen()=>Get("page").ToString();
var log=new System.Collections.Generic.List<string>();
void Check(string name,bool ok)
{
    if(!ok)throw new System.Exception(name);
    log.Add(name);
}
int action=(int)System.Enum.Parse(tp.GetNestedType("Action",System.Reflection.BindingFlags.NonPublic),"Rewind");
void Move(float seconds,float gas,bool stop=false)
{
    Set("throttle",gas); Set("turn",0f); Set("handbrake",stop);
    for(int i=0;i<Mathf.RoundToInt(seconds*100)&&Screen()=="Drive";i++)Call("Simulate",.01f);
}
Kiyi.Driving.Vehicle Car()=>(Kiyi.Driving.Vehicle)Get("car");
void Undo()
{
    Call("Command",action);
    Check("Rewind animation started",(bool)Get("rewinding"));
    for(int i=0;i<120&&(bool)Get("rewinding");i++)Call("RewindStep",.01f);
    Check("Back in control",!(bool)Get("rewinding")&&Screen()=="Drive");
}
try
{
    g.StartLesson(0);
    Call("Command",action);
    Check("No empty replay",!(bool)Get("rewinding"));
    Set("car",new Kiyi.Driving.Vehicle(15.65f,8,0));Call("ClearHistory");
    var before=Car().Position;
    var traffic=(Kiyi.Traffic)Get("traffic");
    var scene=traffic.Cars.Select(t=>t.Body.Center).ToArray();
    Move(2f,1);
    Check("Contact held once",(int)Get("hits")==1);
    Check("Contact marks the body",((Kiyi.Driving.BodyWear)Get("bodyWear")).Scraped!=Kiyi.Driving.ImpactPanel.None);
    var markedCar=traffic.Cars[0];
    var frontContact=new Kiyi.Driving.Footprint(markedCar.Body.Center+markedCar.Body.Forward*3f,0,2,2);
    markedCar.RecordImpact(frontContact,4);
    Check("Traffic body shows damage and brakes",markedCar.Wear.Scraped!=Kiyi.Driving.ImpactPanel.None&&markedCar.ImpactBrake>0);
    float old=(float)Get("elapsed");
    Undo();
    Check("Original pose and stop",Vector2.Distance(Car().Position,before)<.001f&&Car().Speed==0);
    Check("Contact penalty removed",(int)Get("hits")==0);
    Check("Rewind restores the undamaged body",((Kiyi.Driving.BodyWear)Get("bodyWear")).Scraped==Kiyi.Driving.ImpactPanel.None);
    Check("Rewind restores the traffic body and braking state",markedCar.Wear.Scraped==Kiyi.Driving.ImpactPanel.None&&markedCar.ImpactBrake==0);
    Check("Time charged",Mathf.Abs((float)Get("elapsed")-old-5)<.01f);
    Check("Traffic restored",traffic.Cars.Select((t,i)=>Vector2.Distance(t.Body.Center,scene[i])).All(d=>d<.001f));
    Move(2.3f,1);
    Call("Command",action);
    Check("Once per exam",!(bool)Get("rewinding")&&(int)Get("hits")==1);
    g.StartLesson(0);
    Set("car",new Kiyi.Driving.Vehicle(15.65f,11.5f,0));Call("ClearHistory");
    Move(3,1);
    for(int k=0;k<2;k++){Move(1.1f,-1);Move(.6f,0,true);Move(2,1);}
    Check("Three separate hits fail",Screen()=="Fail"&&(int)Get("hits")==3);
    Undo();
    Check("Rewind restores previous contact tally",(int)Get("hits")<3);
    g.StartLesson(0);
    Move(5f,0,true);Move(2.6f,1);
    Check("Cross checkpoint",(int)Get("gate")==1);
    Undo();
    Check("Checkpoint restored",(int)Get("gate")==0);
    g.StartLesson(-1);
    Move(.5f,-1);Undo();Move(.6f,-1);Undo();
    Check("Free drive has unlimited retries",(int)Get("hits")==0);
}
finally
{
    Call("Command",10);Set("level",oldLevel);Set("throttle",0f);Set("turn",0f);Set("handbrake",false);
}
return log;
