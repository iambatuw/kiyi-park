using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Kiyi.Driving;
using static Kiyi.Geo;
using static UnityEngine.Mathf;

namespace Kiyi
{
    [DisallowMultipleComponent]
    public sealed partial class KiyiGame : MonoBehaviour
    {
        City city;
        Promenade coast;
        Camera cam;
        Light sun;
        SportsCar hero;
        Transform shadow;
        Volume volume;
        float dusk;
        Vehicle car;
        int model, color, skin;
        float showroomAngle;

        // The player must not rely on a serialized script reference to a partial class.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterStartup()
        {
            SceneManager.sceneLoaded -= StartCity;
            SceneManager.sceneLoaded += StartCity;
        }

        static void StartCity(Scene scene, LoadSceneMode mode)
        {
            if(scene.path!="Assets/Kiyi/KiyiPark.unity")return;
            foreach(var root in scene.GetRootGameObjects())
            {
                if(root.name!="Kıyı Park")continue;
                if(!root.TryGetComponent<KiyiGame>(out _))root.AddComponent<KiyiGame>();
                return;
            }
            var host=new GameObject("Kıyı Park");
            SceneManager.MoveGameObjectToScene(host,scene);
            host.AddComponent<KiyiGame>();
        }

        void Awake()
        {
            Application.targetFrameRate=60;
            cam=Camera.main;
            cam.nearClipPlane=.13f; cam.farClipPlane=285;
            cam.clearFlags=CameraClearFlags.Skybox;
            var data=cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            sun=RenderSettings.sun;
            if (!sun) sun=FindAnyObjectByType<Light>();
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.87f;
            sun.shadowNormalBias=.32f;
            sun.shadowBias=.19f;
            RenderSettings.skybox=new Material(Resources.Load<Shader>("Horizon"));
            RenderSettings.fog=false;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true; volume.priority=10;
            var bloom=volume.profile.Add<Bloom>();
            bloom.intensity.Override(.12f); bloom.threshold.Override(1.04f);
            var tone=volume.profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.Neutral);
            var grade=volume.profile.Add<ColorAdjustments>();
            grade.saturation.Override(9); grade.contrast.Override(6);
            var edge=volume.profile.Add<Vignette>();
            edge.intensity.Override(.145f); edge.smoothness.Override(.52f);
            LightRig();
            city=new City(transform);
            coast=new Promenade(city);
            var g=new Geo();
            g.Panel(0,.022f,0,2.61f,5.08f,C("243347"));
            shadow=g.Bake(transform,"Araç altı",city.Shade,false).transform;
            SetUpGame();
            RefreshCar();
            Showroom();
            Debug.Log($"Kiyi Park {Application.version} ready: {traffic.Cars.Count} traffic cars, {Curriculum.Exams.Length} levels.");
        }

        void LightRig()
        {
            sun.transform.rotation=Quaternion.Euler(Lerp(47,22,dusk),Lerp(120,204,dusk),0);
            sun.color=Color.Lerp(C("FFF1CB"),C("FFA272"),dusk);
            sun.intensity=Lerp(1.18f,1.5f,dusk);
            RenderSettings.ambientSkyColor=C("8BD7FF");
            RenderSettings.ambientEquatorColor=C("FAD8CC");
            RenderSettings.ambientGroundColor=C("566FA1");
            Shader.SetGlobalVector("_SunDir",-sun.transform.forward);
            Shader.SetGlobalVector("_CoastHaze",Color.Lerp(C("B2ECFF"),C("FFB290"),dusk).linear);
            Shader.SetGlobalFloat("_Sunset",dusk);
        }

        void RefreshCar()
        {
            cockpit?.Dispose();cockpit=null;
            if(hero!=null) Destroy(hero.Root.gameObject);
            hero=SportsCar.Create(transform,city.Paint,model,C(City.Paints[color]),skin,true);
            audioBus.UseSedanEngine(model==SportsCar.SahinModel);
        }

        void Showroom()
        {
            car=new Vehicle(-32,-55.1f,239-showroomAngle);
            Pose(-12,false);
            var pos=car.Position.Ground();
            float angle=Sin(Time.unscaledTime*.22f)*4.8f;
            var orbit=Quaternion.Euler(0,angle,0);
            float factor=Max(1,1.68f/cam.aspect);
            Vector3 offset=orbit*new Vector3(-7.85f*factor,1.65f+Abs(Sin(showroomAngle*Deg2Rad))*.84f,1.7f*factor);
            var rot=Quaternion.LookRotation(-offset+Vector3.up*1.1f);
            cam.transform.SetPositionAndRotation(pos+offset,rot*Quaternion.Euler(0,-Min(13,5.44f*cam.aspect),0));
            cam.fieldOfView=34;
        }

        void Pose(float steer,bool brake)
        {
            hero.Root.SetPositionAndRotation(car.Position.Ground(.024f),Quaternion.Euler(0,car.Yaw,0));
            var lights=InWorld?LitIndicators(indicator,indicatorClock):Indicator.Off;
            hero.Animate(steer,car.Travel,brake,car.Gear<0,Clamp(-steer*car.Speed*.009f,-1.6f,1.6f),lights,InWorld?bodyWear:default);
            shadow.SetPositionAndRotation(car.Position.Ground(),hero.Root.rotation);
        }

        void LateUpdate()
        {
            traffic.Present();
            bool animateCity=!InWorld||page==Page.Drive;
            if(animateCity)
            {
                city.Wheel.Rotate(0,0,5*Time.deltaTime);
                coast.Step(Time.deltaTime);
            }
            city.TickClock(dusk,animateCity?Time.deltaTime:0);
            if(InWorld) DriveView();
            else if(page==Page.Inspect)PreviewInterior();
            else Showroom();
            Draw();
        }
    }
}
