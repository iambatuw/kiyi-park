// Unity Pipeline script eval. Run only from the title screen during Play mode.
var g=UnityEngine.Object.FindAnyObjectByType<Kiyi.KiyiGame>();
var tp=g.GetType();
var flags=(System.Reflection.BindingFlags)52;
object Get(string name)=>tp.GetField(name,flags).GetValue(g);
void Set(string name,object v)=>tp.GetField(name,flags).SetValue(g,v);
void Call(string name,params object[] args)=>tp.GetMethod(name,flags).Invoke(g,args);

if(Get("page").ToString()!="Home")throw new System.Exception("Return to the title screen first.");
int before=(int)Get("level");
var log=new System.Collections.Generic.List<string>();
// Unity updates editor keyboard state separately while Game view lacks focus.
// Scope the player update mode to this synchronous test and restore in finally.
var testSettings=UnityEngine.InputSystem.InputSystem.settings;
var focusRule=testSettings.editorInputBehaviorInPlayMode;
var backgroundRule=testSettings.backgroundBehavior;
try {
  testSettings.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
  testSettings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
var device=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("Test keyboard");
void Check(string name,bool ok){
  if(!ok)throw new System.Exception("Input failed: "+name);
  log.Add(name);
}
void Keys(params UnityEngine.InputSystem.Key[] keys)
{
  var state=new UnityEngine.InputSystem.LowLevel.KeyboardState(keys);
  UnityEngine.InputSystem.InputSystem.QueueStateEvent(device,state);
  UnityEngine.InputSystem.InputSystem.Update();
  Call("ReadInput");
}
void Tap(UnityEngine.InputSystem.Key key){Keys(key);Keys();}
try{
  Tap(UnityEngine.InputSystem.Key.G);
  Check("G opens garage",Get("page").ToString()=="Garage");
  Tap(UnityEngine.InputSystem.Key.V);
  Check("V opens preview",Get("page").ToString()=="Inspect");
  Tap(UnityEngine.InputSystem.Key.Enter);
  Check("Enter starts in cockpit",Get("page").ToString()=="Drive"&&(int)Get("view")==1);
  Keys(UnityEngine.InputSystem.Key.E);Call("UpdateLook");
  Check("E looks right",(float)Get("lookYaw")>0);
  Keys(UnityEngine.InputSystem.Key.Q);Call("UpdateLook");
  Check("Q looks left",(float)Get("lookYaw")<0);
  Keys();
  Keys(UnityEngine.InputSystem.Key.B);
  Check("Hold B to look back",(bool)Get("rearView"));
  Keys();
  Check("Release B to look ahead",!(bool)Get("rearView"));
  Tap(UnityEngine.InputSystem.Key.C);
  Check("C selects parking view",(int)Get("view")==2);
  Tap(UnityEngine.InputSystem.Key.V);
  Check("V enters cockpit from parking view",(int)Get("view")==1);
  Tap(UnityEngine.InputSystem.Key.V);
  Check("V remembers parking view",(int)Get("view")==2);
  Tap(UnityEngine.InputSystem.Key.Escape);
  Check("Escape pauses",Get("page").ToString()=="Paused");
  Tap(UnityEngine.InputSystem.Key.Escape);
  Check("Escape continues",Get("page").ToString()=="Drive");
  Keys(UnityEngine.InputSystem.Key.W,UnityEngine.InputSystem.Key.A);
  Check("W+A",(float)Get("throttle")>.9f&&(float)Get("turn")<-.9f);
  Keys(UnityEngine.InputSystem.Key.DownArrow,UnityEngine.InputSystem.Key.RightArrow);
  Check("Arrow keys",(float)Get("throttle")<-.9f&&(float)Get("turn")>.9f);
  Keys(UnityEngine.InputSystem.Key.S,UnityEngine.InputSystem.Key.D);
  Check("S+D",(float)Get("throttle")<-.9f&&(float)Get("turn")>.9f);
  Keys(UnityEngine.InputSystem.Key.Space);
  Check("Space",(bool)Get("handbrake"));
  Keys();
  Check("Release",(float)Get("throttle")==0&&(float)Get("turn")==0&&!(bool)Get("handbrake"));
  Tap(UnityEngine.InputSystem.Key.R);
  Check("Restart",(int)Get("level")==before&&(float)Get("elapsed")==0);
}
finally{
  UnityEngine.InputSystem.InputSystem.RemoveDevice(device);
  Call("Command",10);
  Set("level",before);
}
return log;
}finally{
  testSettings.backgroundBehavior=backgroundRule;
  testSettings.editorInputBehaviorInPlayMode=focusRule;
}
