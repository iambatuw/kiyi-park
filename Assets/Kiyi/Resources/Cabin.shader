Shader "Kiyi/Interior"
{
    SubShader
    {
        Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
        Pass
        {
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _Sunset;
            struct In {float4 p:POSITION;float3 n:NORMAL;half4 c:COLOR;};
            struct Vary {float4 pos:SV_POSITION;float3 local:TEXCOORD0;half3 n:TEXCOORD1;
                         half4 c:TEXCOORD2;float3 view:TEXCOORD3;};
            Vary vert(In i)
            {
                Vary o;
                o.pos=TransformObjectToHClip(i.p.xyz);
                o.local=i.p.xyz;
                o.n=TransformObjectToWorldNormal(i.n);
                o.c=half4(SRGBToLinear(i.c.rgb),i.c.a);
                o.view=GetCameraPositionWS()-TransformObjectToWorld(i.p.xyz);
                return o;
            }
            float grain(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            half4 frag(Vary i):SV_Target
            {
                half3 n=normalize(i.n),v=normalize(i.view);
                half3 albedo=i.c.rgb;
                half finish=i.c.a;
                half satin=finish;
                float2 uv=i.local.xy+i.local.z*float2(.46,.17);
                // The material code in vertex alpha lets an entire dashboard share one draw call.
                float f=max(fwidth(uv.x),fwidth(uv.y));
                if(finish<.18)
                {
                    float speck=grain(floor(uv*1180));
                    albedo*=.87+.27*speck;
                    if(finish<.05)
                    {
                        float2 q=mul(float2x2(.707,.707,-.707,.707),uv)*240;
                        float hole=1-smoothstep(.13,.29,length(frac(q)-.5));
                        albedo*=1-.61*hole*saturate(1-145*f);
                    }
                    satin=.18;
                }
                else if(finish<.27)
                {
                    float2 q=mul(float2x2(.82,.572,-.572,.82),uv)*float2(170,334);
                    float warp=step(.5,frac(.5*(floor(q.x)+floor(q.y))));
                    albedo*=1+(.28*warp-.15+.08*cos(q.y*9))*saturate(1-f*240);
                    satin=.41;
                }
                else if(finish<.32)
                {
                    float y=uv.y*650+sin(uv.x*22+sin(uv.y*82))*1.6+sin(uv.x*82+uv.y*44)*.34;
                    albedo*=.95+.15*sin(y)+.085*sin(y*2.47)+.04*grain(floor(uv*870));
                    satin=.47;
                }
                else if(finish>.99) return half4(albedo*2.35+.007,1);
                half3 l=GetMainLight().direction;
                half3 key=normalize(half3(.32,.87,-.36)+l*.24);
                half sky=saturate(n.y*.5+.5);
                half diffuse=.76+sky*.36+saturate(dot(n,key))*.27+saturate(dot(n,l))*.19;
                half3 light=lerp(half3(.95,1,1.09),half3(1,.83,.78),_Sunset);
                half3 rgb=albedo*diffuse*light;
                half3 r=reflect(-v,n);
                half window=smoothstep(.05,.30,r.y)*(1-smoothstep(.75,.99,r.y));
                half3 env=lerp(half3(.012,.016,.028),half3(.42,.63,.80),window*.6);
                env+=half3(.22,.28,.35)*pow(saturate(1-abs(r.y-.31)),23);
                half fres=pow(1-saturate(dot(n,v)),3);
                half spec=pow(saturate(dot(normalize(v+key),n)),lerp(21,112,satin));
                rgb+=env*(satin*satin*.42+.10*fres)+spec*satin*satin*.52;
                rgb+=.019*fres*sky;
                return half4(rgb,1);
            }
            ENDHLSL
        }
    }
}
