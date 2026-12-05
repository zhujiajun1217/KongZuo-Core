Shader "KongZuo/Skybox/OvercastDusk"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.604,0.651,0.682,1)
        _Zenith ("Zenith", Color) = (0.412,0.467,0.525,1)
        _Cloud ("Dense Clouds", Color) = (0.275,0.329,0.376,1)
        _Ground ("Below Horizon", Color) = (0.275,0.302,0.329,1)
        _CloudScale ("Cloud Scale", Range(1,12)) = 4.2
        _CloudDensity ("Cloud Density", Range(0,1)) = 0.72
        _Exposure ("Sky Exposure", Range(0.1,2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Horizon, _Zenith, _Cloud, _Ground;
            float _CloudScale, _CloudDensity, _Exposure;
            struct AppData { float4 vertex : POSITION; };
            struct Varyings { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert(AppData v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            float valueNoise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f*f*(3.0-2.0*f);
                float a = lerp(hash31(i), hash31(i+float3(1,0,0)), f.x);
                float b = lerp(hash31(i+float3(0,1,0)), hash31(i+float3(1,1,0)), f.x);
                float c = lerp(hash31(i+float3(0,0,1)), hash31(i+float3(1,0,1)), f.x);
                float d = lerp(hash31(i+float3(0,1,1)), hash31(i+float3(1,1,1)), f.x);
                return lerp(lerp(a,b,f.y),lerp(c,d,f.y),f.z);
            }
            float fbm(float3 p)
            {
                float s = 0.53*valueNoise(p);
                p = p*2.03 + float3(7.1,3.7,11.6);
                s += 0.27*valueNoise(p);
                p = p*2.11 + float3(1.2,8.7,5.5);
                s += 0.13*valueNoise(p);
                p = p*2.02 + float3(4.2,2.3,7.1);
                s += 0.07*valueNoise(p);
                return s;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = saturate(d.y);
                float3 p = d * _CloudScale * float3(1.0,1.75,1.0) + float3(8.2,3.5,15.6);
                float n = fbm(p);
                float broad = valueNoise(p*0.39 + float3(2.2,6.8,4.1));
                float cover = smoothstep(0.20,0.77,n*0.78+broad*0.22+_CloudDensity*0.16);
                float3 col = lerp(_Horizon.rgb,_Zenith.rgb,pow(h,0.62));
                col = lerp(col,_Cloud.rgb,cover*lerp(0.12,0.76,smoothstep(0.01,0.6,h)));
                col = lerp(_Ground.rgb,col,smoothstep(-0.20,0.015,d.y));
                return half4(col*_Exposure,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
