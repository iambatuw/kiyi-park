Shader "Kiyi/Mirror"
{
    Properties { _MainTex ("Arka görüş", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            V vert(float4 pos:POSITION,float2 uv:TEXCOORD0)
            {
                V o; o.pos=TransformObjectToHClip(pos.xyz);
                o.uv=float2(1-uv.x,uv.y);return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                float2 edge=smoothstep(0,.045,min(i.uv,1-i.uv));
                return half4((c*half3(.85,.92,1.0)+.013)*lerp(.5,1,edge.x*edge.y),1);
            }
            ENDHLSL
        }
    }
}
