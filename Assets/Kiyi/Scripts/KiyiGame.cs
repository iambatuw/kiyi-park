using UnityEngine;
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
        Camera cam;
        Light sun;
        SportsCar hero;
        Transform shadow;
        Volume volume;
        float dusk;
        Vehicle car;
        int model, color, skin;
        float showroomAngle;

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
            var g=new Geo();
            g.Panel(0,.021f,0,1.96f,4.32f,C("243347"));
            shadow=g.Bake(transform,"Araç altı",city.Paint,false).transform;
            RefreshCar();
            Showroom();
        }

        void LightRig()
        {
            sun.transform.rotation=Quaternion.Euler(Lerp(49,23,dusk),Lerp(-37,-143,dusk),0);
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
            if(hero!=null) Destroy(hero.Root.gameObject);
            hero=SportsCar.Create(transform,city.Paint,model,C(City.Paints[color]),skin,true);
        }

        void Showroom()
        {
            car=new Vehicle(-26.5f,-59.1f,105);
            Pose(-12,false);
            var pos=car.Position.Ground();
            var orbit=Quaternion.Euler(0,showroomAngle+Time.unscaledTime*.37f,0);
            Vector3 offset=orbit*new Vector3(5.7f,2.03f,5.92f);
            var rot=Quaternion.LookRotation(-offset+Vector3.up*.88f);
            cam.transform.SetPositionAndRotation(pos+offset,rot*Quaternion.Euler(0,-12,0));
            cam.fieldOfView=31;
        }

        void Pose(float steer,bool brake)
        {
            hero.Root.SetPositionAndRotation(car.Position.Ground(.024f),Quaternion.Euler(0,car.Yaw,0));
            hero.Animate(steer,car.Travel,brake,car.Speed<-.02f,Clamp(-steer*car.Speed*.009f,-1.6f,1.6f));
            shadow.SetPositionAndRotation(car.Position.Ground(),hero.Root.rotation);
        }

        void LateUpdate()
        {
            city.Wheel.Rotate(0,0,5*Time.deltaTime);
            Showroom();
        }
    }
}
