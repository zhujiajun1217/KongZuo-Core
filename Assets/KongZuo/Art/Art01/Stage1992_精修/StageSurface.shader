Shader "KongZuo/1992/Stage Surface"
{
    Properties
    {
        [MainTexture] _BaseMap ("表面", 2D) = "white" {}
        [MainColor] _BaseColor ("染色", Color) = (1,1,1,1)
        [Normal] _BumpMap ("织纹", 2D) = "bump" {}
        _BumpScale ("纹理强度", Range(0,1)) = 0
        _RoughMap ("粗糙度", 2D) = "gray" {}
        _Silk ("绒面光泽", Range(0,1)) = 0
        _Lustre ("反射强度", Range(0,1)) = 0.1
        _Fill ("台口补光", Range(0,3)) = 0.5
        _Glow ("灯纸透光", Range(0,4)) = 0
        [HideInInspector] _Cull ("Cull", Float) = 0
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0
        [HideInInspector] _Smoothness ("Smoothness", Float) = 0.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale, _Silk, _Lustre, _Fill, _Glow, _Cull, _Cutoff, _Smoothness;
            CBUFFER_END
            float4 DepthVert(float3 pos : POSITION) : SV_POSITION { return TransformObjectToHClip(pos); }
            half4 DepthFrag() : SV_Target { return 0; }
        ENDHLSL
        Pass
        {
            Name "StageForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_RoughMap); SAMPLER(sampler_RoughMap);

            struct Input
            {
                float3 position : POSITION;
                half3 normal : NORMAL;
                half4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Output
            {
                float4 clip : SV_POSITION;
                float3 ws : TEXCOORD0;
                half3 n : TEXCOORD1;
                half4 t : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half4 color : COLOR;
                half4 indirect : TEXCOORD4;
            };
            Output Vert(Input v)
            {
                Output o;
                o.ws = TransformObjectToWorld(v.position);
                o.clip = TransformWorldToHClip(o.ws);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.color = v.color;
                o.n = TransformObjectToWorldNormal(v.normal);
                o.t = half4(TransformObjectToWorldDir(v.tangent.xyz), v.tangent.w * GetOddNegativeScale());
                o.indirect = half4(VertexLighting(o.ws,o.n), ComputeFogFactor(o.clip.z));
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                half3 n = normalize(i.n);
                half3 t = normalize(i.t.xyz);
                half3 b = cross(n,t)*i.t.w;
                half3 fibre = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
                n = normalize(n*fibre.z + t*fibre.x + b*fibre.y);
                if(dot(view,n)<0) n = -n;
                half3 base = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb * _BaseColor.rgb;
                half rough = SAMPLE_TEXTURE2D(_RoughMap,sampler_RoughMap,i.uv).r;
                Light sun = GetMainLight();
                half3 venue = max(0,SampleSH(n)) + i.indirect.rgb + sun.color*saturate(dot(n,sun.direction));
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.ws;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex,i.ws);
                        venue += l.color * l.distanceAttenuation * saturate(dot(n,l.direction));
                    LIGHT_LOOP_END
                #endif
                // Broad warm stage key and a softer return along the nap of the cloth.
                half3 key = normalize(half3(-0.47,0.68,-0.79));
                half3 h = normalize(key+view);
                half keyLight = saturate(dot(n,key)*0.78+0.22);
                half spec = pow(saturate(dot(n,h)),lerp(68,12,rough));
                half rim = pow(1-saturate(dot(view,n)),2.2);
                half sheen = pow(saturate(1-abs(dot(t,h))),3.0)*keyLight;
                half3 lit = base * (min(venue*0.38,1.4) + _Glow +
                    _Fill * half3(1,.83,.69) * (.235+1.04*keyLight));
                lit += _Fill * (base+.13) * _Lustre * spec * (1.2-rough*.65);
                // Falloff at the top and bottom of the lantern silk.
                lit *= lerp(1, .36 + .64 * sin(PI * saturate(i.uv.y)), saturate(_Glow));
                lit += _Fill * _Silk * half3(1,.35,.27) * (.078*sheen+.14*rim*(.25+keyLight)) * (1.28-rough*.6);
                return half4(MixFog(lit*i.color.rgb,i.indirect.w),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            ENDHLSL
        }
    }
}
