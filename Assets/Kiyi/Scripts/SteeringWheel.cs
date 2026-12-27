using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static Kiyi.Geo;

namespace Kiyi
{
    public sealed partial class Cockpit
    {
        Transform Wheel()
        {
            if(model==SportsCar.SahinModel||Toros)return ClassicWheel();
            const int segments=144, rings=18;
            float radius=model==0?.147f:model==1?.151f:.145f;
            float N(float a)=>Exp(-Pow((Abs(Cos(a))-.325f)/.164f,2));
            Vector3 Center(float a)
            {
                float x=Sin(a),y=Cos(a);
                float flat=model==0?-.794f:model==1?-1.02f:-.884f;
                y=Max(flat,y);
                if(model==0) y=Min(.939f,y);
                return V(radius*x*(1-.018f*N(a)),radius*y,-.005f*N(a));
            }
            Vector3 Normal(float a,float b)
            {
                var t=(Center(a+.026f)-Center(a-.026f)).normalized;
                return V(-t.y*Cos(b),t.x*Cos(b),Sin(b));
            }
            Vector3 Grip(float a,float b,float margin=0)
            {
                float thickness=(model==1?.0157f:.0193f)+margin;
                if(model!=1)thickness+=.0033f*N(a)+Max(0,-Cos(b))*.0026f*N(a);
                return Center(a)+Normal(a,b)*thickness;
            }
            for(int i=0;i<segments;i++)
            {
                float a=2*PI*i/segments,b=2*PI*(i+1)/segments;
                bool side=Abs(Sin(a+.02f))>.73f;
                Color mat=model==1?(side?chestnut:wood):side?rubber:model==0?carbon:leather;
                if(model!=1 && (i<2||i>=segments-2))mat=accent;
                else if(model!=1 && (i==2||i==segments-3))mat=steel;
                for(int j=0;j<rings;j++)
                {
                    float c=j*2*PI/rings,d=(j+1)*2*PI/rings;
                    g.SmoothQuad(Grip(a,c),Grip(a,d),Grip(b,d),Grip(b,c),
                        Normal(a,c),Normal(a,d),Normal(b,d),Normal(b,c),mat);
                }
                if(model==1&&!side)continue;
                float t=PI*1.192f;
                Color thread=model==1?ivory:piping;
                g.Rod(Grip(a,t,.0001f),Grip(a+.027f,t+.098f,.0001f),.00081f,thread,4);
                if(i%2==0)g.Rod(Grip(a,t+.103f),Grip(a+.024f,t),.00072f,thread,4);
            }
            g.Rod(forward*.105f,zero,.045f,ink,36);
            g.Cone(forward*.025f,back*.014f,.066f,.057f,model==1?chestnut:leather,48);
            for(int side=-1;side<=1;side+=2)
            {
                if(model==1)
                {
                    g.Rod(V(.035f*side,-.002f),V(.145f*side,.014f),.0176f,ivory,10);
                    for(int j=0;j<3;j++)
                    {
                        var p=V((.071f+j*.022f)*side,.003f+j*.003f,-.0176f);
                        Circle(p,.0079f-j*.001f,.002f,graphite,18);
                        Circle(p+back*.0004f,.0062f-j*.001f,.001f,ink,18);
                    }
                    g.Rod(V(.014f*side,-.029f),V(.026f*side,-.143f),.0101f,ivory);
                }
                else
                {
                    var arm=V(.094f*side,.002f,-.006f);
                    g.Rod(V(.033f*side,-.011f),V(.148f*side,.018f),.023f,graphite,12);
                    g.Rod(V(.048f*side,-.025f,-.015f),V(.143f*side,-.005f,-.014f),.0043f,steel);
                    g.Rod(V(.046f*side,-.0234f,-.019f),V(.139f*side,-.005f,-.019f),.0016f,piping);
                    Pad(arm+back*.012f,.082f,.043f,.015f,.023f,carbon,.004f);
                    Pad(arm+back*.014f,.069f,.035f,.012f,.016f,ink,.003f);
                    var pad=arm+V(.011f*side,.002f,-.019f);
                    Circle(pad,.0139f,.0055f,steel,28);
                    Circle(pad+back*.001f,.0123f,.0018f,graphite,28);
                    Circle(pad+back*.0018f,.0081f,.0012f,ink,24);
                    g.Box(pad+back*.0026f,V(.008f,.0013f,.001f),white);
                    if(side>0)g.Box(pad+V(0,0,-.0028f),V(.0013f,.008f,.001f),white);
                    for(int j=-1;j<=1;j+=2)
                    {
                        var rocker=arm+V(-side*.016f,j*.008f,-.016f);
                        Pad(rocker,.018f,.013f,.003f,.004f,graphite);
                        g.Rod(rocker+V(-.0035f,-.0015f*j,-.0006f),rocker+V(0,.0015f*j,-.0006f),.00073f,white,5);
                        g.Rod(rocker+V(.0035f,-.0015f*j,-.0006f),rocker+V(0,.0015f*j,-.0006f),.00073f,white,5);
                    }
                    g.Rod(V(.019f*side,-.035f,-.004f),V(.044f*side,-.12f,.003f),.0137f,graphite);
                    g.Rod(V(.016f*side,-.035f,-.017f),V(.039f*side,-.116f,-.01f),.0032f,steel);
                    var paddle=V(.104f*side,.062f,.033f);
                    Pad(paddle,.024f,.09f,.008f,.009f,steel);
                    Pad(paddle+back*.0014f,.019f,.076f,.006f,.004f,graphite);
                    g.Box(paddle+V(0,.026f,-.0022f),V(.011f,.002f,.0009f),white);
                    if(side>0)g.Box(paddle+V(0,.026f,-.0024f),V(.002f,.011f,.0009f),white);
                    Bolt(V(side*.051f,-.029f,-.019f),.0035f);
                }
            }
            if(model==1)
            {
                Circle(back*.016f,.055f,.006f,ivory);
                Circle(back*.019f,.052f,.004f,wood);
                Circle(back*.022f,.047f,.004f,chestnut);
                for(int k=0;k<6;k++)Bolt(V(.039f*Cos(k*PI/3),.039f*Sin(k*PI/3),-.023f),.0037f);
            }
            else
            {
                Pad(V(0,-.003f,-.017f),.115f,.1f,.04f,.028f,model==0?ink:graphite,.007f);
                Pad(V(0,-.003f,-.022f),.108f,.092f,.035f,.019f,leather,.005f);
                for(int k=-1;k<=1;k++)g.Box(V(0,-.033f-.002f*k,-.0224f),V(.021f-Abs(k)*.005f,.00083f,.0006f),graphite);
                var button=V(.04f,-.049f,-.021f);
                Circle(button,.0132f,.013f,steel,28);
                Circle(button+back*.002f,.011f,.003f,red,24);
                Circle(button+back*.003f,.0087f,.002f,C("981D20",.45f),24);
                Hoop(button+back*.0036f,.005f,.0012f,white,29,302,24);
                g.Box(button+V(0,.0029f,-.0037f),V(.0011f,.0055f,.0007f),white);
                Pad(V(0,-.108f,-.012f),.078f,.018f,.007f,.02f,carbon);
                g.Box(0,-.108f,-.0127f,.043f,.0024f,.0008f,piping);
            }
            Vector3 center=V(0,.004f,-.024f);
            Circle(center,.028f,.006f,model==1?ivory:steel);
            Circle(center+back*.0016f,.026f,.003f,ink);
            Hoop(center+back*.002f,.0235f,.0011f,model==1?ivory:graphite);
            for(int k=-1;k<=1;k++)
                g.Box(center+V(.009f*k,0,-.0025f),V(.005f,.023f,.0015f),model==1?ivory:accent,Quaternion.Euler(0,0,-19));
            Transform wheel=g.Bake(root,"Direksiyon simidi",finish,false).transform;
            wheel.localPosition=V(0,-.309f,.50f);
            return wheel;
        }

        Transform ClassicWheel()
        {
            float radius=Toros?.161f:.156f,thickness=Toros?.012f:.0134f;
            const int segments=72,rings=12;
            Vector3 Normal(float a,float b)=>V(Sin(a)*Cos(b),Cos(a)*Cos(b),Sin(b));
            Vector3 Rim(float a,float b)=>V(Sin(a),Cos(a))*radius+Normal(a,b)*thickness;
            for(int i=0;i<segments;i++)
            {
                float a=i*2*PI/segments,b=(i+1)*2*PI/segments;
                for(int j=0;j<rings;j++)
                {
                    float c=j*2*PI/rings,d=(j+1)*2*PI/rings;
                    g.SmoothQuad(Rim(a,c),Rim(a,d),Rim(b,d),Rim(b,c),
                        Normal(a,c),Normal(a,d),Normal(b,d),Normal(b,c),rubber);
                }
            }
            g.Rod(forward*.105f,zero,.043f,ink,28);
            if(Toros)
            {
                for(int side=-1;side<=1;side+=2)
                    g.Rod(V(0,.005f,-.009f),V(side*.154f,-.046f,-.001f),.018f,graphite,8);
                Pad(V(0,0,-.02f),.117f,.084f,.018f,.024f,ink,.005f);
                g.Box(V(0,0,-.036f),V(.023f,.023f,.003f),steel,Quaternion.Euler(0,0,45));
                g.Box(V(0,0,-.038f),V(.012f,.012f,.003f),ink,Quaternion.Euler(0,0,45));
            }
            else
            {
                Pad(V(0,-.004f,-.009f),.297f,.047f,.012f,.025f,graphite,.005f);
                Pad(V(0,-.006f,-.023f),.133f,.071f,.015f,.025f,ink,.005f);
                Pad(V(0,-.006f,-.025f),.112f,.05f,.011f,.018f,rubber,.003f);
                for(int i=-1;i<=1;i++)
                    g.Box(V(i*.008f,-.006f,-.026f),V(.003f,.018f,.0012f),steel);
            }
            Transform wheel=g.Bake(root,Toros?"Toros direksiyon simidi":"Şahin direksiyon simidi",finish,false).transform;
            wheel.localPosition=V(0,-.309f,.50f);
            return wheel;
        }
    }
}
