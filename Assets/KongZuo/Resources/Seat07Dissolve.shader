Shader "KongZuo/Seat07Dissolve"
{
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Still);
            SAMPLER(sampler_Still);
            TEXTURE2D(_Year);
            SAMPLER(sampler_Year);
            CBUFFER_START(UnityPerMaterial)
                float4 _Origin;
                float _Progress;
                float _ShowYear;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                o.positionCS = float4(p.x, p.y * _ProjectionParams.x, 0, 1);
                o.uv = p.xy * .5 + .5;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 d = (i.uv - _Origin.xy) * float2(_Origin.z, 1);
                float delay = lerp(.43 * saturate(length(d)), .15 * (1 - i.uv.y), _Origin.w);
                float t = smoothstep(delay, delay + lerp(.57, .85, _Origin.w), _Progress);
                half3 old = SAMPLE_TEXTURE2D(_Still, sampler_Still, i.uv).rgb;
                old += half3(.065, .031, .009) * (4*t*(1-t)) * (1-_Origin.w);
                float2 type = (i.uv - float2(.066, .095)) * float2(_Origin.z, 5.5) / .29;
                float ink = SAMPLE_TEXTURE2D(_Year, sampler_Year, saturate(type)).a;
                ink *= _ShowYear * smoothstep(.12, .37, _Progress) * (1 - smoothstep(.75, .98, _Progress));
                float bg = (1-t) * (1-ink);
                return half4((old * bg + half3(1,.84,.57) * ink) / max(.0001, bg+ink), bg+ink);
            }
            ENDHLSL
        }
    }
}
