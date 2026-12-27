using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Kiyi.Curriculum;
using static Kiyi.Driving;

namespace Kiyi
{
    public sealed partial class KiyiGame
    {
        Dashboard ui;
        enum Action
        {
            None,Play,Free,Settings,Help,Resume,Map,Garage,Quit,Close,Home,Next,Again,Pause,Camera,Horn,
            PreviousCar,NextCar,Sun,Sound,MusicLess,MusicMore,EffectLess,EffectMore,Guide,Exit,
            Left,Right,Gas,Reverse,Brake,Touch,Rear,Route,Inspect,Rewind,Report,TourStops,MotionEffects,Repair,Photo,PhotoCloser,PhotoFarther
        }
        const int PaintBase=100,LiveryBase=120,LevelBase=140,ModelBase=160,TourStopBase=180;
        InputActionMap inputs;
        InputAction accel,steering,space,cameraButton,again,cancel,submit,horn,prevCar,nextCar,garage,menu,lookBack,inside,route,undo;
        InputAction signalLeft,signalRight,hazards,photo;
        float throttle,turn,analogThrottle,analogTurn;
        int tourChoice;
        float photoYaw,photoPitch,photoRadius,photoControlsUntil;
        int photoBackView,photoBackOutside;
        Page photoBack;
        bool CanOpenPhoto=>!rewinding&&(page==Page.Drive||page==Page.Pass||page==Page.Fail);
        bool handbrake,heldBrake;
        public bool TouchControls {get;set;}=Application.isMobilePlatform;

        InputAction Button(string name,string key,string pad)
        {
            var a=inputs.AddAction(name,InputActionType.Button,"<Keyboard>/"+key);
            a.AddBinding("<Gamepad>/"+pad);
            return a;
        }
        void BuildInput()
        {
            inputs=new InputActionMap("Kıyı Park");
            accel=inputs.AddAction("Gaz",InputActionType.Value);
            accel.AddCompositeBinding("1DAxis").With("Positive","<Keyboard>/w").With("Negative","<Keyboard>/s")
                .With("Positive","<Keyboard>/upArrow").With("Negative","<Keyboard>/downArrow");
            accel.AddCompositeBinding("1DAxis").With("Positive","<Gamepad>/rightTrigger").With("Negative","<Gamepad>/leftTrigger");
            steering=inputs.AddAction("Direksiyon",InputActionType.Value);
            steering.AddCompositeBinding("1DAxis").With("Positive","<Keyboard>/d").With("Negative","<Keyboard>/a")
                .With("Positive","<Keyboard>/rightArrow").With("Negative","<Keyboard>/leftArrow");
            steering.AddBinding("<Gamepad>/leftStick/x");
            space=Button("Fren","space","buttonSouth");
            cameraButton=Button("Kamera","c","rightShoulder");
            lookBack=Button("Geri bak","b","leftShoulder");
            inside=Button("Kokpit","v","rightStickPress");
            route=Button("Eğitmen","f","dpad/up");
            undo=Button("Geri sar","z","dpad/down");
            cancel=Button("Menü","escape","start");
            cancel.AddBinding("<Gamepad>/buttonEast");
            submit=Button("Seç","enter","buttonSouth");
            again=Button("Tekrar","r","buttonNorth");
            horn=Button("Korna","h","buttonWest");
            prevCar=Button("Önceki","q","dpad/left");
            nextCar=Button("Sonraki","e","dpad/right");
            garage=Button("Garaj","g","leftShoulder");
            menu=Button("Sınavlar","tab","select");
            signalLeft=inputs.AddAction("Sol sinyal",InputActionType.Button,"<Keyboard>/j");
            signalRight=inputs.AddAction("Sağ sinyal",InputActionType.Button,"<Keyboard>/k");
            hazards=inputs.AddAction("Dörtlü",InputActionType.Button,"<Keyboard>/l");
            photo=inputs.AddAction("Fotoğraf görünümü",InputActionType.Button,"<Keyboard>/p");
        }

        void OnEnable()
        {
            if(inputs==null)return;
            accel.performed+=Gas;accel.canceled+=Gas;
            steering.performed+=Steer;steering.canceled+=Steer;
            space.performed+=Brake; space.canceled+=Brake;
            inputs.Enable();
        }
        void OnDisable()
        {
            if(inputs==null)return;
            inputs.Disable();
            accel.performed-=Gas;accel.canceled-=Gas;
            steering.performed-=Steer;steering.canceled-=Steer;
            space.performed-=Brake;space.canceled-=Brake;
        }
        void OnDestroy()
        {
            inputs?.Dispose();
            if(cockpit!=null && Application.isPlaying)cockpit.Dispose();
        }
        void Gas(InputAction.CallbackContext e)=>analogThrottle=e.ReadValue<float>();
        void Steer(InputAction.CallbackContext e)=>analogTurn=e.ReadValue<float>();
        void Brake(InputAction.CallbackContext e)=>heldBrake=e.ReadValueAsButton();
        void OnApplicationFocus(bool focus)
        {
            if(!focus && ui!=null)
            {
                ui.Cancel();
                if(page==Page.Drive && !Application.isEditor) Go(Page.Paused);
            }
        }

        void UpdateLook()
        {
            var mouse=Mouse.current;
            var stick=Gamepad.current?.rightStick.ReadValue()??Vector2.zero;
            if(mouse!=null&&mouse.rightButton.isPressed)
            {
                var delta=mouse.delta.ReadValue();
                lookYaw=Clamp(lookYaw+delta.x*.18f,-79,100);
                lookPitch=Clamp(lookPitch-delta.y*.14f,-12,33);
            }
            else
            {
                lookYaw=nextCar.IsPressed()?55:prevCar.IsPressed()?-48:stick.x*74;
                lookPitch=-stick.y*12;
            }
            float ease=1-Exp(-Time.unscaledDeltaTime*14);
            head=Lerp(head,lookYaw,ease);
            pitchOffset=Lerp(pitchOffset,lookPitch,ease);
        }

        void ReadInput()
        {
            bool Held(Action a)=>ui.Held((int)a);
            throttle=Held(Action.Gas)?1:Held(Action.Reverse)?-1:analogThrottle;
            turn=Held(Action.Left)?-1:Held(Action.Right)?1:analogTurn;
            handbrake=heldBrake||Held(Action.Brake);
            if(page==Page.Photo)
            {
                if(photo.WasPressedThisFrame()||cancel.WasPressedThisFrame())Command((int)Action.Photo);
                else
                {
                    int photoCommand=ui.Take();
                    if(photoCommand>0)Command(photoCommand);
                    if(page!=Page.Photo)return;
                    if(cameraButton.WasPressedThisFrame())Command((int)Action.Camera);
                    var mouse=Mouse.current;
                    if(TouchControls&&view!=1)OrbitPhoto(ui.Swipe());
                    if(mouse!=null&&view!=1)
                    {
                        if(mouse.rightButton.isPressed&&!TouchControls)OrbitPhoto(mouse.delta.ReadValue());
                        photoRadius=Clamp(photoRadius-mouse.scroll.ReadValue().y*.001f,.55f,1.65f);
                    }
                }
                return;
            }
            if(CanOpenPhoto&&photo.WasPressedThisFrame())
            {
                Command((int)Action.Photo);
                return;
            }
            int id=ui.Take();
            if(id>0) Command(id);
            else if(cancel.WasPressedThisFrame())
                Command((int)(page==Page.Drive?Action.Pause:page==Page.Paused?Action.Resume:
                    page==Page.Home?Action.Quit:Action.Close));
            else if((page==Page.Drive||page==Page.Fail)&&undo.WasPressedThisFrame()&&CanRewind)
                Command((int)Action.Rewind);
            else if(page==Page.Drive&&free&&!rewinding&&menu.WasPressedThisFrame())
                Command((int)Action.TourStops);
            else if(page==Page.Drive&&!rewinding)
            {
                rearView=lookBack.IsPressed()||Held(Action.Rear);
                if(cameraButton.WasPressedThisFrame())Command((int)Action.Camera);
                if(!free && route.WasPressedThisFrame())Command((int)Action.Route);
                if(inside.WasPressedThisFrame())
                {
                    if(view!=1)outsideView=view;
                    view=view==1?(outsideView+3)%4:0;
                    Command((int)Action.Camera);
                }
                if(again.WasPressedThisFrame())Command((int)Action.Again);
                if(horn.WasPressedThisFrame())Command((int)Action.Horn);
                if(hazards.WasPressedThisFrame())SetIndicator(Indicator.Hazards);
                else if(signalLeft.WasPressedThisFrame())SetIndicator(Indicator.Left);
                else if(signalRight.WasPressedThisFrame())SetIndicator(Indicator.Right);
            }
            else if(page==Page.TourStops)
            {
                if(menu.WasPressedThisFrame())Command((int)Action.Close);
                else if(submit.WasPressedThisFrame())Command(TourStopBase+tourChoice);
                else if(prevCar.WasPressedThisFrame()||route.WasPressedThisFrame())
                    tourChoice=(tourChoice+TourStopCount-1)%TourStopCount;
                else if(nextCar.WasPressedThisFrame()||undo.WasPressedThisFrame())
                    tourChoice=(tourChoice+1)%TourStopCount;
            }
            else if(submit.WasPressedThisFrame())
            {
                if(page==Page.Paused)Command((int)Action.Resume);
                else if(page==Page.Pass)Command((int)Action.Next);
                else if(page==Page.Fail)Command((int)Action.Again);
                else if(page==Page.Home||page==Page.Map||page==Page.Garage||page==Page.Inspect)Command((int)Action.Play);
                else Command((int)Action.Close);
            }
            else if(page==Page.Pass)
            {
                if(menu.WasPressedThisFrame())Command((int)Action.Map);
                else if(!free&&again.WasPressedThisFrame())Command((int)Action.Again);
            }
            else if(page==Page.Inspect)
            {
                if(inside.WasPressedThisFrame()||garage.WasPressedThisFrame())Command((int)Action.Garage);
                else if(cameraButton.WasPressedThisFrame())Command((int)Action.NextCar);
            }
            else if(page==Page.Home||page==Page.Garage)
            {
                if(inside.WasPressedThisFrame())Command((int)Action.Inspect);
                if(prevCar.WasPressedThisFrame())Command((int)Action.PreviousCar);
                if(nextCar.WasPressedThisFrame())Command((int)Action.NextCar);
                if(garage.WasPressedThisFrame())Command((int)(page==Page.Garage?Action.Home:Action.Garage));
                if(menu.WasPressedThisFrame())Command((int)Action.Map);
            }
            else if(page==Page.Map)
            {
                if(prevCar.WasPressedThisFrame())level=Max(0,level-1);
                if(nextCar.WasPressedThisFrame())level=Min(unlocked,level+1);
            }
        }

        void OrbitPhoto(Vector2 delta)
        {
            photoYaw=Repeat(photoYaw+delta.x*.24f,360);
            photoPitch=Clamp(photoPitch-delta.y*.19f,-60,60);
        }

        void Command(int id)
        {
            var action=(Action)id;
            if(action==Action.Horn){audioBus.Cue("horn");return;}
            audioBus.Cue("tap");
            if(id>=TourStopBase)
            {
                if(page==Page.TourStops && id-TourStopBase<TourStopCount)SelectTourStop(id-TourStopBase);
                return;
            }
            if(id>=LevelBase&&id<LevelBase+Exams.Length)
            {
                if(id-LevelBase<=unlocked)StartLesson(id-LevelBase);
                return;
            }
            if(id>=PaintBase)
            {
                if(id>=ModelBase)
                {
                    if(id>=ModelBase+SportsCar.ModelCount)return;
                    model=id-ModelBase;
                }
                else if(id>=LiveryBase) skin=id-LiveryBase;
                else color=id-PaintBase;
                SaveOptions();RefreshCar();return;
            }
            switch(action)
            {
                case Action.Play:
                    bool fromCabin=page==Page.Inspect;
                    StartLesson(level);
                    if(fromCabin)view=1;
                    break;
                case Action.Free:StartLesson(-1);break;
                case Action.Map:
                    if(page==Page.Pass)level=free?unlocked:Min(level+1,unlocked);
                    Go(Page.Map);break;
                case Action.Garage:Go(Page.Garage);break;
                case Action.Inspect:Go(Page.Inspect);break;
                case Action.Rewind:BeginRewind();break;
                case Action.Pause:Go(Page.Paused);break;
                case Action.Resume:Go(Page.Drive);break;
                case Action.TourStops:
                    if(free&&(page==Page.Drive||page==Page.Paused))
                    {
                        tourChoice=tourStop;
                        Go(Page.TourStops);
                    }
                    break;
                case Action.Help:Go(Page.Controls);break;
                case Action.Settings:Go(Page.Settings);break;
                case Action.Quit:Go(Page.Quit);break;
                case Action.Close:
                    if(page==Page.Pass||page==Page.Fail)level=unlocked;
                    Go(page==Page.Settings||page==Page.Controls||page==Page.TourStops?back:page==Page.Inspect?Page.Garage:
                        page==Page.Report?Page.Map:Page.Home);
                    break;
                case Action.Home:level=unlocked;Go(Page.Home);break;
                case Action.Again:StartLesson(free?-1:level);break;
                case Action.Next:Advance();break;
                case Action.Report:Go(Page.Report);break;
                case Action.Camera:
                    view=(view+1)%4; snap=true;head=pitchOffset=lookYaw=lookPitch=0;
                    if(view!=1)outsideView=view;
                    Flash(view==0?"Otomatik kamera":view==1?"Kokpit    •    Q / E  veya sağ fare ile bak    •    B  Geri bak":
                        view==2?"Park kamerası":"Takip kamerası",2.4f);
                    break;
                case Action.PreviousCar:case Action.NextCar:
                    model=(model+(action==Action.NextCar?1:SportsCar.ModelCount-1))%SportsCar.ModelCount;
                    SaveOptions();RefreshCar();break;
                case Action.Sun:dusk=1-dusk;LightRig();SaveOptions();break;
                case Action.Sound:soundOff=!soundOff;SaveOptions();break;
                case Action.Guide:assist=!assist;SaveOptions();break;
                case Action.Route:
                    if(free)break;
                    showTrace=!showTrace;
                    PlayerPrefs.SetInt("KP.trace",showTrace?1:0);PlayerPrefs.Save();
                    routeArt.SetActive(showTrace);
                    Flash(showTrace?"Turkuaz oklar ileri, sarı oklar geri manevrayı gösterir.":"Eğitmen izi kapalı",3.8f);
                    break;
                case Action.MusicLess:case Action.MusicMore:
                    music=Clamp01(Round(music*10+(action==Action.MusicMore?1:-1))/10);
                    soundOff=false;SaveOptions();break;
                case Action.EffectLess:case Action.EffectMore:
                    effects=Clamp01(Round(effects*10+(action==Action.EffectMore?1:-1))/10);
                    soundOff=false;SaveOptions();break;
                case Action.Touch:TouchControls=!TouchControls;SaveOptions();break;
                case Action.MotionEffects:motionEffects=!motionEffects;SaveOptions();break;
                case Action.Repair:
                    if(page==Page.Pass&&AtService&&bodyWear.Scraped!=ImpactPanel.None)
                    {
                        bodyWear=default;
                        audioBus.Cue("unlock");
                    }
                    break;
                case Action.Photo:
                    if(page==Page.Photo)
                    {
                        view=photoBackView;outsideView=photoBackOutside;snap=true;
                        Go(photoBack);
                    }
                    else if(CanOpenPhoto)
                    {
                        photoBack=page;
                        photoBackView=view;photoBackOutside=outsideView;
                        if(view==1){view=2;snap=true;}
                        photoYaw=photoPitch=0;
                        photoRadius=1;
                        photoControlsUntil=Time.unscaledTime+2.8f;
                        rearView=false;
                        Go(Page.Photo);
                    }
                    break;
                case Action.PhotoCloser:case Action.PhotoFarther:
                    if(page==Page.Photo)photoRadius=Clamp(photoRadius+(action==Action.PhotoCloser?-.18f:.18f),.55f,1.65f);
                    break;
                case Action.Exit:
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                    break;
            }
        }
    }
}
