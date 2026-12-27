using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Kiyi.Geo;

namespace Kiyi
{
    public sealed partial class Cockpit
    {
        Transform selector,indicator;
        const float Tunnel=.365f;
        void LowerCabin()
        {
            // Cover the entire footwell, rear quarters and pillars, including at maximum head yaw.
            g.Box(.348f,-.811f,-.02f,1.777f,.12f,2.63f,rubber);
            g.Box(.348f,-.617f,.784f,1.77f,.412f,.113f,leather);
            g.Box(.348f,-.409f,-1.226f,1.771f,.872f,.145f,shell);
            g.Box(.348f,.158f,-1.318f,1.768f,.426f,.068f,ink);
            for(int k=-1;k<=1;k+=2)
            {
                float x=.348f+.837f*k;
                g.Box(x,-.635f,.007f,.098f,.304f,2.412f,leather);
                g.Box(x,-.404f,-.838f,.112f,.492f,.846f,leather);
                g.Box(x,.042f,-.874f,.121f,.635f,.873f,shell);
                g.Box(x,.294f,-.22f,.128f,.086f,1.174f,ink);
                g.Box(.348f+k*.66f,.309f,-.065f,.236f,.066f,1.22f,leather);
                g.Rod(V(x-k*.051f,.224f,-.365f),V(x-k*.051f,.05f,-.402f),.012f,steel);
                g.Box(V(x-k*.073f,-.18f,-.342f),V(.013f,.728f,.046f),rubber,Quaternion.Euler(8,0,0));
                var speaker=V(x-k*.052f,-.518f,.464f);
                g.At(speaker,k*90);
                Circle(zero,.072f,.012f,graphite);
                Circle(back*.002f,.069f,.005f,rubber);
                Hoop(back*.0025f,.062f,.0016f,steel);
                Circle(back*.004f,.026f,.004f,ink,28);
                for(int j=0;j<9;j++)
                {
                    var d=V(Sin(j*PI/4.5f),Cos(j*PI/4.5f));
                    g.Rod(d*.028f+back*.004f,d*.06f+back*.004f,.002f,leather,5);
                }
                g.At();
            }
            g.Box(.002f,-.708f,.523f,.525f,.029f,.618f,rubber);
            g.Box(.754f,-.708f,.523f,.51f,.029f,.618f,rubber);
            for(int k=0;k<2;k++)
            {
                float x=k==0?-.078f:.091f;
                float y=k==0?-.579f:-.603f;
                g.Rod(V(x,y,.643f),V(x,-.399f,.714f),.012f,graphite);
                Pad(V(x,y,.633f),k==0?.094f:.061f,k==0?.076f:.129f,.01f,.012f,steel);
                for(int j=0;j<(k==0?4:7);j++)
                    Pad(V(x,y+(k==0?-.024f:-.048f)+j*.016f,.631f),
                        k==0?.071f:.041f,.007f,.003f,.004f,ink);
            }
            // Steering shaft, under-dash knee pad and footwell lighting.
            g.Rod(V(0,-.308f,.512f),V(0,-.325f,.712f),.063f,graphite,32);
            Pad(V(0,-.346f,.532f),.217f,.1f,.039f,.096f,ink,.011f);
            for(int j=0;j<4;j++)Pad(V(0,-.369f+.009f*j,.529f),.182f,.004f,.0017f,.006f,leather);
            for(int j=0;j<2;j++)
            {
                float x=j==0?0:.75f;
                g.Box(x,-.407f,.566f,.421f,.003f,.011f,piping);
                g.Box(x,-.415f,.582f,.489f,.011f,.023f,graphite);
            }
            Seat(.766f);
            g.Box(0,-.671f,-.033f,.522f,.181f,.606f,leather);
            CenterTunnel();
        }

        void Seat(float x)
        {
            var cushion=Toros?C("74776C",.03f):model==SportsCar.SahinModel?C("5F5D58",.035f):model==1?saddle:rubber;
            var wing=Toros?C("454940",.055f):model==SportsCar.SahinModel?C("444340",.06f):model==1?chestnut:leather;
            g.Box(x,-.681f,-.026f,.453f,.153f,.475f,ink);
            // Seat pad, raised bolsters and a slightly reclined back.
            Pad(V(x,-.57f,-.268f),.518f,.138f,.056f,.544f,wing,.022f);
            g.Ball(V(x,-.515f,.022f),V(.44f,.096f,.54f),cushion,24,14);
            for(int side=-1;side<=1;side+=2)
            {
                float bx=x+side*.206f;
                g.Ball(V(bx,-.486f,.018f),V(.136f,.166f,.554f),wing,24,12);
                g.Rod(V(bx,-.466f,-.14f),V(bx,-.445f,.21f),.003f,piping);
                g.Rod(V(bx,-.445f,.21f),V(bx,-.483f,.265f),.0027f,piping);
            }
            // The visible faces of the backrest and head restraint point toward the windshield.
            g.At(V(x,-.273f,-.171f),180);
            Pad(V(0,0,.033f),.506f,.694f,.094f,.13f,wing,.032f);
            Pad(V(0,.005f,.005f),.342f,.57f,.052f,.107f,cushion,.018f);
            for(int side=-1;side<=1;side+=2)
            {
                float sx=side*.202f;
                g.Ball(V(sx,-.008f,-.003f),V(.157f,.652f,.217f),wing,24,16);
                g.Rod(V(sx*.776f,.226f,-.042f),V(sx*.74f,.061f,-.074f),.0034f,piping);
                g.Rod(V(sx*.74f,.061f,-.074f),V(sx*.78f,-.216f,-.052f),.0034f,piping);
                g.Rod(V(.081f*side,.268f,.077f),V(.081f*side,.396f,.077f),.009f,steel);
                Seam(V(side*.106f,.18f,.002f),V(side*.106f,-.22f,.002f),piping);
            }
            for(int j=0;j<8;j++)
                Pad(V(0,-.208f+.048f*j,.001f),.207f,.039f,.014f,.019f,Toros&&j%2==0?C("686D61",.03f):cushion,.007f);
            Pad(V(0,.404f,.005f),.29f,.192f,.061f,.14f,wing,.02f);
            Pad(V(0,.408f,.001f),.227f,.134f,.039f,.077f,cushion);
            for(int k=-1;k<=1;k++)
                g.Box(V(.012f*k,.41f,-.0006f),V(.007f,.037f,.002f),piping,Quaternion.Euler(0,0,-19));
            g.At();
            Pad(V(x-.312f,-.491f,.012f),.054f,.081f,.012f,.054f,ink);
            g.Box(x-.312f,-.448f,.036f,.044f,.009f,.036f,C("AC2224"));
        }

        void CenterTunnel()
        {
            float x=Tunnel;
            Pad(V(x,-.578f,-.486f),.276f,.315f,.031f,1.194f,leather,.009f);
            Pad(V(x,-.413f,.415f),.259f,.175f,.025f,.236f,trim,.006f);
            Pad(V(x,-.378f,.409f),.216f,.039f,.011f,.05f,ink);
            Pad(V(x,-.376f,.408f),.131f,.005f,.002f,.007f,graphite);
            for(int side=-1;side<=1;side+=2)
            {
                g.Rod(V(x+side*.126f,-.432f,-.027f),V(x+side*.126f,-.432f,.419f),.01f,steel);
                g.Rod(V(x+side*.119f,-.43f,-.027f),V(x+side*.119f,-.43f,.418f),.005f,piping);
            }
            g.Box(x,-.422f,.212f,.218f,.014f,.416f,trim);
            g.Box(x,-.414f,.292f,.13f,.012f,.21f,steel);
            g.Box(x,-.41f,.292f,.119f,.012f,.201f,ink);
            for(int j=0;j<4;j++)
            {
                float z=.351f-.039f*j;
                g.Box(x-.045f,-.403f,z,.016f,.002f,.004f,steel);
                g.Box(x+.083f,-.407f,z,.032f,.018f,.028f,graphite);
                g.Box(x+.083f,-.397f,z,.014f,.003f,.002f,j%2==0?piping:steel);
            }
            Pad(V(x,-.42f,-.317f),.231f,.099f,.035f,.391f,shell,.01f);
            for(int s=-1;s<=1;s+=2)Seam(V(x+s*.08f,-.368f,-.269f),V(x+s*.08f,-.368f,.059f),piping);
            var at=V(x,-.416f,.126f);
            g.Rod(at,at+up*.023f,.044f,steel,40);
            g.Rod(at+up*.023f,at+up*.027f,.038f,ink,40);
            g.Rod(at+up*.027f,at+up*.028f,.032f,graphite,40);
            for(int i=0;i<36;i++)
            {
                var k=at+V(Cos(i*PI/18),0,Sin(i*PI/18))*.044f;
                g.Rod(k,k+up*.021f,.0016f,graphite,6);
            }
        }

        void MakeSelector()
        {
            g.Cone(zero,up*.052f,.037f,.013f,leather,24);
            g.Rod(up*.049f,up*.093f,.012f,steel,20);
            Pad(V(0,.086f,-.026f),.039f,.051f,.015f,.075f,model==1?wood:trim,.007f);
            Pad(V(0,.09f,-.029f),.042f,.025f,.011f,.075f,steel,.004f);
            Pad(V(0,.094f,-.032f),.042f,.021f,.01f,.077f,ink,.003f);
            g.Box(0,.094f,-.0326f,.02f,.003f,.001f,piping);
            selector=g.Bake(root,"Otomatik vites seçici",finish,false).transform;
            selector.localPosition=V(Tunnel,-.403f,.297f);
            g.Box(0,0,0,.022f,.002f,.008f,accent);
            indicator=g.Bake(root,"Vites konumu",finish,false).transform;
        }

        void Selector(string gear)
        {
            int pos=gear=="P"?0:gear=="R"?1:3;
            indicator.localPosition=V(Tunnel-.045f,-.401f,.351f-.039f*pos);
            selector.localRotation=Quaternion.Slerp(selector.localRotation,Quaternion.Euler(19-pos*12,0,0),
                1-Exp(-18*Time.unscaledDeltaTime));
        }
    }
}
