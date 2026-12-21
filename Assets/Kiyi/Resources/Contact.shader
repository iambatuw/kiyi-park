Shader "Kiyi/Contact"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct O {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            O vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                O o; o.pos=TransformObjectToHClip(p.xyz); o.uv=uv; return o;
            }
            half4 frag(O i):SV_Target
            {
                float2 box=abs(i.uv-.5)*2;
                float2 d=max(0,box-float2(.44,.6));
                float a=1-smoothstep(.13,.48,length(d));
                return half4(.005,.012,.038,a*.76);
            }
            ENDHLSL
        }
    }
}
