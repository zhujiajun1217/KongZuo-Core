Shader "KongZuo/CourtyardRain"
{
    Properties
    {
        _Shape ("Drop / Ripple / Bolt", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Shape;
            CBUFFER_END
            float4 _KZStorm;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(position.xyz);
                o.uv = uv * 2 - 1;
                o.color = color;
                o.color.a *= smoothstep(.35, 1.35, o.positionCS.w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Shape > 1.5)
                {
                    float core = saturate(1 - abs(i.uv.y));
                    float fadeIn = smoothstep(0, .42, i.uv.x + 1);
                    return half4(1.45, 1.7, 2, _KZStorm.y * fadeIn * core * core);
                }
                float radius = length(i.uv);
                float mask = _Shape > .5 ? .65 * saturate(1 - abs(radius - .78) * 7)
                                          : saturate(1 - radius * radius);
                return half4(i.color.rgb * (.72 + _KZStorm.y), mask * i.color.a);
            }
            ENDHLSL
        }
    }
}
