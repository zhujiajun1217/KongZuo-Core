Shader "KongZuo/Backstage/SilveredGlass"
{
    Properties
    {
        _Room ("Dressing room", Cube) = "grey" {}
        _Tint ("Silver", Color) = (0.72, 0.83, 0.88, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURECUBE(_Room);
            SAMPLER(sampler_Room);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };
            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(pos);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normal);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 n = normalize(i.normalWS);
                float3 ray = reflect(-view, n);
                half3 reflected = SAMPLE_TEXTURECUBE_LOD(_Room, sampler_Room, ray, 0.25).rgb;
                half edge = smoothstep(0.4, 0.5, length(i.uv - 0.5));
                half sheen = 0.087 + 0.12 * pow(1.0 - saturate(dot(view, n)), 3.0);
                return half4((reflected * 1.32 + sheen) * _Tint.rgb * (1.0 - 0.27 * edge), 1);
            }
            ENDHLSL
        }
    }
}
