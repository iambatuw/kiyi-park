// Play Mode from Home. Read the Console result after 60 rendered frames.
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
var camera=(Camera)Get("cam");
System.Collections.IEnumerator Measure(){
    try{
        Set("unlocked",7);g.StartLesson(7);
        Set("car",new Kiyi.Driving.Vehicle(15.65f,11.5f,0));Call("ClearHistory");
        Set("hits",2);Set("throttle",1f);Set("turn",0f);Set("handbrake",false);
        for(int i=0;i<300&&Page()=="Drive";i++)Call("Simulate",.01f);
        if(Page()!="Fail"||(int)Get("hits")!=3)throw new System.Exception("Missing third impact");
        yield return null;
        yield return null;
        var start=camera.transform.position;
        var rotation=camera.transform.rotation;
        float drift=0,turn=0;
        for(int i=0;i<60;i++){
            yield return null;
            if(Page()!="Fail")throw new System.Exception("Interrupted");
            drift=Mathf.Max(drift,Vector3.Distance(start,camera.transform.position));
            turn=Mathf.Max(turn,Quaternion.Angle(rotation,camera.transform.rotation));
        }
        string result=$"MarinaCamera 60 frames: {drift:F6} m, {turn:F5} deg, jolt={Get("jolt")}";
        if(drift>.00001f||turn>.001f||(float)Get("jolt")!=0)Debug.LogError(result);
        else Debug.Log(result);
    }finally{
        Set("unlocked",oldUnlocked);Set("level",oldLevel);Set("throttle",0f);
        Call("Go",System.Enum.Parse(tp.GetNestedType("Page",System.Reflection.BindingFlags.NonPublic),"Home"));
    }
}
g.StartCoroutine(Measure());
return Page();