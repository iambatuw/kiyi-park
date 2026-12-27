using System.Collections.Generic;
using UnityEngine;
using static Kiyi.Geo;
using static UnityEngine.Mathf;

namespace Kiyi
{
    public sealed partial class Cockpit : System.IDisposable
    {
        const int CabinLayer=2; // Ignore Raycast. Mirrors only see the street outside.
        readonly Transform root,rim;
        readonly Material finish;
        readonly float eye;
        readonly int model;

        public Cockpit(Transform parent,int model,Color paint)
        {
            this.model=model;this.paint=paint;
            eye=Toros?1.269f:model==SportsCar.SahinModel?1.241f:model==2?1.276f:model==1?1.155f:1.083f;
            accent=Toros?C("C5D59E",1):model==SportsCar.SahinModel?C("E7A34D",1):model==2?C("FF5542",1):model==1?C("EEB171",1):C("29EBDB",1);
            piping=Toros?C("828778",.18f):model==SportsCar.SahinModel?C("716A61",.23f):model==1?C("D89F60",.61f):accent;
            shell=model==1?chestnut:leather;
            trim=model==1?wood:model==2?C("972431",.55f):carbon;
            root=new GameObject("Kabin • "+SportsCar.DisplayName(model)).transform;root.SetParent(parent,false);
            finish=new Material(Resources.Load<Shader>("Cabin")){name="İç döşeme"};
            Bodywork();
            InstrumentPanel();
            MakeSelector();
            rim=Wheel();
            Mirrors();
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=CabinLayer;
            Active=false;
        }

        bool Toros=>model==SportsCar.TorosModel;
        bool AnalogueCluster=>model==1||model==SportsCar.SahinModel||Toros;

        public bool Active
        {
            get=>root.gameObject.activeSelf;
            set{if(Active!=value)root.gameObject.SetActive(value);}
        }

        public void Follow(Driving.Vehicle car,Camera cam,float head,float pitch,bool reverse,
                           Vector2 goal,Vector2 guidance,string gear,float proximity,bool parking,IReadOnlyList<Vector2> route=null)
        {
            Quaternion yaw=Quaternion.Euler(0,car.Yaw,0);
            root.SetPositionAndRotation(new Vector3(car.Position.x,eye,car.Position.y)+yaw*V(-.348f,0,-.316f),yaw);
            cam.transform.SetPositionAndRotation(root.position,yaw*Quaternion.Euler(8+pitch,head,0));
            cam.fieldOfView=71+Abs(car.Speed)*.21f;
            rim.localRotation=Quaternion.Euler(18,0,0)*Quaternion.Euler(0,0,-car.Steering*6.1f);
            centerMirror.Update(cam);
            leftMirror.Update(cam);
            rightMirror.Update(cam);
            parkingLens.Update(cam,reverse);
            Selector(gear);
            Readouts(car,gear,goal,guidance,reverse,proximity,parking,route);
        }

        public void Dispose()
        {
            centerMirror?.Dispose();leftMirror?.Dispose();rightMirror?.Dispose();parkingLens?.Dispose();
            if(finish)Object.Destroy(finish);
            if(!root)return;
            root.gameObject.SetActive(false);
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if(filter.sharedMesh)Object.Destroy(filter.sharedMesh);
            Object.Destroy(root.gameObject);
        }
    }
}
