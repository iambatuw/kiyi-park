Shader "Kiyi/Sunlit"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        struct Vertex { float4 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; };
        struct Surface { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; half4 color:COLOR; };
        float4 _CoastHaze;
        float _Sunset;
        ENDHLSL
        Pass
        {
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            Surface vert(Vertex i)
            {
                Surface o;
                o.ws=TransformObjectToWorld(i.pos.xyz);
                o.pos=TransformWorldToHClip(o.ws);
                o.n=TransformObjectToWorldNormal(i.normal);
                o.color=half4(SRGBToLinear(i.color.rgb),i.color.a);
                return o;
            }
            half4 frag(Surface i):SV_Target
            {
                half3 n=normalize(i.n);
                float3 v=GetCameraPositionWS()-i.ws;
                float dist=length(v); v/=max(.0001,dist);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half shade=lerp(sun.shadowAttenuation,1.0h,smoothstep(35,49,dist));
                half sky=saturate(n.y*.5+.5);
                half3 ambient=lerp(half3(.24,.20,.235),half3(.56,.68,.86),sky);
                ambient*=lerp(half3(1,1,1),half3(.88,.70,.91),_Sunset);
                half direct=saturate(dot(n,sun.direction)*.96+.04)*shade;
                half3 irradiance=ambient+sun.color*direct;
                half3 col=i.color.rgb*irradiance;
                if(abs(i.ws.y)<.002 && i.n.y>.99)
                {
                    float2 grid = floor(i.ws.xz*63);
                    float3 p = frac(grid.xyx*.1031);
                    p+=dot(p,p.yzx+33.33);
                    float grain = frac((p.x+p.y)*p.z)-.5;
                    float bands = .018*cos(i.ws.x*.87)+.016*sin(i.ws.z*.76);
                    col*=1+grain*.153*saturate(1-dist*.034)+bands;
                }
                half gloss=i.color.a;
                half fresnel=pow(1-saturate(dot(n,v)),3);
                half3 r=reflect(-v,n);
                half horizon=smoothstep(-.09,.06,r.y);
                half3 refColor=lerp(half3(.052,.072,.11),lerp(_CoastHaze.rgb,half3(.09,.48,.85),saturate(r.y*1.7)),horizon);
                half hot=pow(saturate(dot(normalize(v+sun.direction),n)),lerp(15,128,gloss))*shade;
                col+=hot*sun.color*gloss*gloss*1.55;
                col=lerp(col,refColor,gloss*gloss*(.13+.51*fresnel));
                col+=.022*fresnel*sky;
                // A little contact darkening helps small details meet the roadway.
                col*=lerp(.79,1,smoothstep(.01,.68,i.ws.y)+step(i.ws.y,.038)*(1-smoothstep(.01,.68,i.ws.y)));
                if(i.color.a>.999) col+=i.color.rgb*1.8;
                col=lerp(col,_CoastHaze.rgb,smoothstep(35,230,dist)*.80);
                return half4(col,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags {"LightMode"="ShadowCaster"}
            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex shadow
            #pragma fragment depth
            float3 _LightDirection;
            float4 shadow(Vertex i):SV_POSITION
            {
                float3 p=TransformObjectToWorld(i.pos.xyz);
                float3 n=TransformObjectToWorldNormal(i.normal);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection)));
            }
            half4 depth():SV_Target {return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags {"LightMode"="DepthOnly"}
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex dep
            #pragma fragment depth
            float4 dep(Vertex i):SV_POSITION {return TransformObjectToHClip(i.pos.xyz);}
            half4 depth():SV_Target {return 0;}
            ENDHLSL
        }
    }
}
