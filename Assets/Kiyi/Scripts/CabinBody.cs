using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static Kiyi.Geo;

namespace Kiyi
{
    public sealed partial class Cockpit
    {
        void Bodywork()
        {
            // The high ridges of the front fenders track the selected exterior finish.
            for(int j=-18;j<18;j++)
            {
                Vector3 Hood(float u,float z) => V(.348f+u*.903f,
                    -.243f-.109f*z+.07f*Pow(Abs(u),5)+.018f*Exp(-Pow((Abs(u)-.62f)*18,2)),
                    .77f+z*1.71f);
                float a=j/18f,b=(j+1)/18f;
                for(int k=0;k<3;k++)
                {
                    float c=k/3f,d=(k+1)/3f;
                    g.Quad(Hood(a,c),Hood(a,d),Hood(b,d),Hood(b,c),paint);
                }
            }

            for(int side=-1;side<=1;side+=2)
            {
                float x=.348f+side*.837f;
                var top=V(x-side*.093f,.318f,.249f);
                var foot=V(x,-.19f,.883f);
                g.Cone(foot,top,.057f,.042f,ink,12);
                g.Cone(foot+back*.027f,top+back*.026f,.052f,.038f,shell,12);
                g.Rod(foot+V(-side*.04f,0,-.057f),top+V(-side*.028f,0,-.046f),.006f,graphite);
                g.Rod(foot+V(side*.049f,0,-.039f),top+V(side*.036f,0,-.026f),.004f,ink);
                g.Rod(top,V(x-side*.064f,.282f,-.76f),.046f,ink);
                g.Rod(V(x,.272f,-.35f),V(x,-.29f,-.45f),.064f,ink);
                // Mirror mount, bodywork, and an actual reflecting face. The right door
                // extends across the passenger seat, so it sits farther from the camera.
                var housing=SidePoint(side);
                var join=housing+V(-side*.046f,-.065f,.054f);
                g.Rod(foot+V(0,0,-.178f),join,.017f,ink);
                g.Rod(join,housing+V(-side*.038f,-.035f,.067f),.016f,ink);
                g.At(housing,SideYaw(side));
                Pad(V(0,.003f,.006f),.24f,.131f,.049f,.078f,paint,.019f);
                Pad(V(0,0,.001f),.227f,.113f,.042f,.028f,ink,.005f);
                Pad(V(0,0,0),.213f,.101f,.034f,.012f,graphite);
                g.At();
                Door(side,x);
            }

            g.Box(.348f,.36f,-.394f,1.594f,.095f,2.15f,ink);
            g.Box(V(.348f,.313f,.368f),V(1.521f,.086f,.103f),shell,Quaternion.Euler(12,0,0));
            for(int side=-1;side<=1;side+=2)
            {
                float x=.348f+.364f*side;
                Pad(V(x,.291f,.303f),.52f,.088f,.027f,.062f,leather);
                Seam(V(x-.22f,.258f,.302f),V(x+.22f,.258f,.302f),graphite);
            }
            g.Box(V(.341f,-.375f,.772f),V(1.66f,.321f,.487f),ink);
            g.Box(V(.344f,-.208f,.833f),V(1.668f,.053f,.536f),shell,Quaternion.Euler(-4,0,0));
            for(int k=-1;k<=1;k+=2)
            {
                var wiper=V(.348f+k*.365f,-.155f,.994f);
                g.Rod(wiper-right*.306f,wiper+right*.32f,.0064f,ink,5);
                g.Rod(wiper+back*.008f,wiper-right*.238f+down*.046f,.008f,ink,5);
                g.Box(wiper+down*.036f,V(.502f,.005f,.032f),graphite);
            }
            LowerCabin();
            Pad(V(.331f,-.238f,.553f),1.615f,.103f,.027f,.107f,shell,.009f);
            Pad(V(.331f,-.254f,.542f),1.609f,.071f,.02f,.054f,trim,.006f);
            Seam(V(-.438f,-.21f,.552f),V(1.105f,-.21f,.552f),piping);
            Pad(V(.34f,-.239f,.538f),1.589f,.008f,.003f,.016f,steel);
            Pad(V(.34f,-.236f,.537f),1.583f,.0034f,.0013f,.015f,piping);
            Pad(V(.334f,-.334f,.548f),1.594f,.105f,.026f,.086f,model==1?chestnut:leather,.009f);
            Pad(V(.334f,-.292f,.541f),1.57f,.009f,.004f,.024f,graphite);
            Pad(V(.866f,-.347f,.542f),.404f,.094f,.023f,.033f,model==1?saddle:rubber,.008f);
            Pad(V(.858f,-.316f,.536f),.136f,.016f,.007f,.027f,ink);
            Pad(V(.858f,-.315f,.532f),.115f,.009f,.004f,.017f,steel);
            for(int k=-1;k<=1;k++)
            {
                g.Box(V(.739f+.017f*k,-.272f,.538f),V(.009f,.022f,.006f),model==1?ivory:bright,Quaternion.Euler(0,0,-20));
            }
            if(model==0)
            {
                AirVent(V(-.31f,-.249f,.501f),.048f,true);
                AirVent(V(.591f,-.25f,.502f),.051f,true);
                AirVent(V(1.032f,-.249f,.513f),.048f,true);
            }
            else if(model==1)
            {
                foreach(float x in new[]{-.312f,.585f,1.022f})AirVent(V(x,-.245f,.505f),.042f,false);
            }
            else
            {
                StripVent(V(-.326f,-.268f,.503f),.166f,.059f);
                StripVent(V(.78f,-.257f,.514f),.466f,.044f);
            }
            // Stalks are fixed to the column, unlike the rotating wheel rim.
            for(int side=-1;side<=1;side+=2)
            {
                g.Rod(V(side*.041f,-.287f,.536f),V(side*.172f,-.231f,.514f),.009f,ink);
                var stalk=V(side*.178f,-.23f,.507f);
                Pad(stalk,.055f,.026f,.012f,.027f,graphite);
                for(int k=-1;k<=1;k++) g.Box(stalk+V(.007f*k,0,-.0007f),V(.0015f,.011f,.0006f),white);
            }
            Pad(mount+forward*.002f,.287f,.088f,.019f,.046f,ink,.005f);
            Pad(mount,.28f,.081f,.016f,.012f,graphite);
            g.Rod(mount+up*.04f,mount+V(0,.175f,.087f),.0115f,ink);
            Pad(mount+V(0,-.044f,.001f),.055f,.01f,.004f,.018f,ink);
            Circle(mount+V(.017f,-.044f,0),.0018f,.004f,accent,12);
        }

        void Door(int side,float x)
        {
            g.At(V(x,0,.236f),90*side);
            Pad(V(0,-.414f,-.025f),1.423f,.472f,.03f,.097f,leather,.013f);
            Pad(V(0,-.216f,-.038f),1.393f,.093f,.027f,.09f,shell,.012f);
            Pad(V(0,-.239f,-.048f),1.251f,.044f,.019f,.068f,trim,.005f);
            Pad(V(0,-.222f,-.049f),1.221f,.005f,.002f,.02f,piping);
            Seam(V(-.62f,-.199f,-.039f),V(.62f,-.199f,-.039f),steel);
            Pad(V(0,-.34f,-.044f),.772f,.132f,.04f,.043f,rubber);
            Pad(V(-side*.155f,-.285f,-.051f),.212f,.073f,.023f,.037f,ink);
            Pad(V(-side*.162f,-.282f,-.061f),.127f,.024f,.012f,.026f,steel,.005f);
            Pad(V(0,-.402f,-.09f),.705f,.07f,.028f,.105f,trim,.009f);
            for(int k=-1;k<=1;k++)
                Pad(V(k*.047f,-.358f,-.068f),.035f,.025f,.008f,.045f,graphite);
            g.At();
        }

        static float SideYaw(int side)=>side>0?30:-19;
        static Vector3 SidePoint(int side)=>V(.348f+.979f*side,-.109f,.67f);
    }
}
