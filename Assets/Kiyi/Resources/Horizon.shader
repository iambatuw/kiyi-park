Shader "Kiyi/Horizon"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _CoastHaze;
            float _Sunset;
            float4 _SunDir;
            struct Vary {float4 pos:SV_POSITION; float3 dir:TEXCOORD0;};
            Vary vert(float4 pos:POSITION)
            {
                Vary o; o.pos=TransformObjectToHClip(pos.xyz); o.dir=pos.xyz; return o;
            }
            half4 frag(Vary i):SV_Target
            {
                float3 dir=normalize(i.dir);
                float h=pow(saturate(dir.y*1.5),.55);
                half3 sky=lerp(_CoastHaze.rgb,lerp(half3(.045,.46,1.0),half3(.26,.19,.63),_Sunset),h);
                float sp=saturate(dot(dir,_SunDir.xyz));
                sky+=half3(1,.82,.52)*(pow(sp,24)*.35+pow(sp,330)*.58+smoothstep(.9987,.9989,sp)*2.9);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
