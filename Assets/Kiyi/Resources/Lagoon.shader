Shader "Kiyi/Lagoon"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _CoastHaze;
            float _Sunset;
            struct Vary {float4 pos:SV_POSITION; float3 ws:TEXCOORD0;};
            Vary vert(float4 pos:POSITION)
            {
                Vary o; o.ws=TransformObjectToWorld(pos.xyz); o.pos=TransformWorldToHClip(o.ws);return o;
            }
            half4 frag(Vary i):SV_Target
            {
                float x=i.ws.x,z=i.ws.z,t=_Time.y;
                float d=distance(i.ws,GetCameraPositionWS());
                half wave=sin(x*2.1+z*.59+t+sin(z*1.4+t*.3))+sin(z*6.1+x*.8+t*1.2+sin(x*1.21))+sin(x*.67-z*3.5+t*.4);
                half3 sea=lerp(half3(.028,.74,.65),half3(.012,.29,.53),smoothstep(0,52,d+wave*1.8));
                sea=lerp(sea,half3(.15,.24,.47),_Sunset*.62);
                sea+=smoothstep(2.1,2.4,wave)*half3(.65,.86,.85)*saturate(1-d/85);
                return half4(lerp(sea,_CoastHaze.rgb,smoothstep(34,200,d)*.91),1);
            }
            ENDHLSL
        }
    }
}
