using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static Kiyi.Driving;

namespace Kiyi
{
    public sealed partial class Cockpit
    {
        // Every feed has a distinct physical origin. Only glass in view requests a render.
        sealed class Feed
        {
            internal readonly Camera Lens;
            internal readonly Material Glass;
            internal readonly RenderTexture Image;
            internal readonly GameObject Surface;

            internal Feed(Cockpit cabin,string label,Transform parent,Vector3 position,Quaternion angle,
                          float w,float h,float r,Vector3 origin,float tilt,float yaw,float fov,int width,int height)
            {
                Image=new RenderTexture(width,height,16,RenderTextureFormat.ARGB32){
                    name=label,antiAliasing=1,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                Image.Create();
                Glass=new Material(Resources.Load<Shader>("Mirror")){mainTexture=Image};
                Lens=new GameObject(label+" • kamera",typeof(Camera)).GetComponent<Camera>();
                Lens.transform.SetParent(cabin.root,false);
                Lens.transform.localPosition=origin;
                Lens.transform.localRotation=Quaternion.Euler(tilt,yaw,0);
                Lens.nearClipPlane=.105f;Lens.farClipPlane=169;Lens.depth=-3;
                Lens.fieldOfView=fov; Lens.targetTexture=Image; Lens.allowMSAA=false;Lens.allowHDR=false;
                Lens.cullingMask=~(1<<CabinLayer);
                var data=Lens.GetUniversalAdditionalCameraData();
                data.renderShadows=false;data.renderPostProcessing=false;
                data.requiresColorOption=CameraOverrideOption.Off;
                data.requiresDepthOption=CameraOverrideOption.Off;
                cabin.g.Screen(zero,w,h,r);
                Surface=cabin.g.Bake(parent,label,Glass,false);
                Surface.transform.localPosition=position; Surface.transform.localRotation=angle;
            }

            internal void Update(Camera eye,bool visible=true)
            {
                if(Surface.activeSelf!=visible)Surface.SetActive(visible);
                var p=eye.WorldToViewportPoint(Surface.transform.position);
                bool on=visible&&p.z>0 && p.x>-.14f&&p.x<1.14f&&p.y>-.15f&&p.y<1.15f;
                if(Lens.enabled!=on)Lens.enabled=on;
            }
            internal void Dispose()
            {
                if(Lens){Lens.enabled=false;Lens.targetTexture=null;}
                if(Image){Image.Release();Object.Destroy(Image);}
                if(Glass)Object.Destroy(Glass);
            }
        }

        Feed centerMirror,leftMirror,rightMirror,parkingLens;
        readonly Vector3 mount=V(.291f,.134f,.606f);
        void Mirrors()
        {
            centerMirror=new Feed(this,"Dikiz",root,mount+back*.0007f,Quaternion.identity,
                .272f,.074f,.012f,V(.348f,.034f,-1.98f),4,180,25,640,176);
            Feed Wing(int side)=>new Feed(this,side<0?"Sol ayna":"Sağ ayna",root,
                SidePoint(side)+back*.0008f,Quaternion.Euler(0,SideYaw(side),0),
                .206f,.095f,.031f,V(.348f+side*.987f,-.078f,.404f),10,180-19*side,34,304,144);
            leftMirror=Wing(-1);rightMirror=Wing(1);
            parkingLens=new Feed(this,"Geri görüş",radio.transform.parent.parent,back*.00065f,Quaternion.identity,
                .239f,.128f,.009f,V(.348f,.88f-eye,-1.884f),31,180,63,480,256);
        }

        // The lines are projected with the backup lens, so steering and lens pitch both
        // affect the overlay. Left and right are mirrored exactly once, like the image.
        void ReverseGrid(Dashboard d,Vehicle car,float proximity)
        {
            var cam=parkingLens.Lens;
            Vector2 Pixel(Vector2 pt)
            {
                var q=cam.WorldToViewportPoint(pt.Ground(.031f));
                return P((1-q.x)*d.W,(1-q.y)*d.H);
            }
            Vehicle future=car;
            future.Speed=-2.8f;
            for(int i=0;i<16;i++)
            {
                var before=future.Body;
                future.Step(-2.8f/4.4f,car.Steering/38,false,.112f);
                var after=future.Body;
                for(int k=-1;k<=1;k+=2)
                {
                    var a=Pixel(before.Corner(k,-1));
                    var b=Pixel(after.Corner(k,-1));
                    if(a.x<3||a.x>d.W-3||b.x<3||b.x>d.W-3||a.y<0||b.y<0||a.y>d.H-6||b.y>d.H-6)continue;
                    var color=i<4?red:i<9?gold:mint;
                    d.Line(a,b,6,color);
                    if(i==3||i==8||i==15)
                        d.Line(b,Vector2.Lerp(b,Pixel(after.Corner(0,-1)),.24f),6,color);
                }
            }
            d.Box(18,18,proximity<1.5f?213:93,53,shade,12);
            d.Disc(43,44,8,red);
            d.Label(proximity<1.5f?$"R    {Dashboard.FormatMetres(proximity)}":"R",63,44,36,ice,Dashboard.Bold);
        }
    }
}
