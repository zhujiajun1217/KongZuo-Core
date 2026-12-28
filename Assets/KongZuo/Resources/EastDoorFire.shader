Shader "KongZuo/EastDoorFire"
{
    Properties
    {
        _Turbulence ("Flow", 3D) = "white" {}
        _FireClock ("Time, growth and lamp variation", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-25" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE3D(_Turbulence);
            SAMPLER(sampler_Turbulence);
            CBUFFER_START(UnityPerMaterial)
                float4 _FireClock;
            CBUFFER_END

            struct Varying
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 spark : TEXCOORD1;
            };

            // +x goes into the dressing room, +z points back down the corridor.
            float3 Room(float3 ws) { return TransformWorldToObject(ws) * float3(-1,1,1); }
            float random(float id) { return frac(sin(id * 34.78) * 3674.23); }
            Varying Vert(float3 position : POSITION, float3 uv : TEXCOORD0)
            {
                Varying o;
                o.spark = 0;
                if (uv.z > 0)
                {
                    float id = uv.z, speed = random(id + 7);
                    float age = frac(_FireClock.x * (.34 + .39 * speed) + random(id));
                    float side = frac(id * .5) < .25 ? -1 : 1;
                    float3 p = float3(side * (1.74 - age * (.32 + random(id * 2))),
                        .23 + (3.25 + speed) * age, .18 + 4.7 * random(id + 71));
                    float phase = 12 * age + id;
                    p.xz += .14 * float2(sin(phase),cos(phase * .73));
                    p.xy += float2(uv.x * .005 + uv.y * .007 * cos(phase), uv.y * (.011 + speed * .018));
                    position = p * float3(-1,1,1);
                    o.spark = float3(uv.xy, .001 + sin(PI * age) * (.4 + speed));
                }
                o.positionWS = TransformObjectToWorld(position);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float4 flow(float3 p)
            {
                return SAMPLE_TEXTURE3D_LOD(_Turbulence, sampler_Turbulence, (p + .5) / 48, 0) - .5;
            }

            // Distance to a continuous strip of fuel, with short breaks between burning sections.
            float fuel(float2 p, float growth)
            {
                float d = abs(p.x - (p.x < 0 ? -1.89 : 1.88));
                float wave = p.y * 3.3 + (p.x < 0 ? .45 : 2.7);
                float reach = .205 + .135 * sin(wave) + .084 * sin(wave * 2.31) + .064 * growth;
                float fractures = .067 * sin(11.6*p.y + p.x) + .045 * sin(18*p.y - 4*p.x);
                reach += fractures;
                float sides = reach - .92*d - max(0, max(-p.y, p.y-5.3));
                float jamb = .22 - length(float2(abs(p.x) - 1.14, p.y - .31));
                float sill = .18 - abs(p.y - .32) - max(0, 2.38 - p.x);
                return max(max(sides, jamb), sill);
            }

            half4 Frag(Varying i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float raw = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                float3 wall = Room(ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP));
                float3 eye = Room(GetCameraPositionWS());
                float distanceToWall = length(wall-eye);
                if (i.spark.z > 0)
                {
                    float edge = saturate(1 - dot(i.spark.xy, i.spark.xy));
                    float fade = saturate(12 * (distanceToWall - length(Room(i.positionWS) - eye)));
                    return half4(float3(4,.87,.075) * edge * edge * fade * i.spark.z, 0);
                }

                float t = _FireClock.x, growth = _FireClock.y;
                float3 ray = normalize(wall-eye);
                float range = min(distanceToWall, 8.0);
                // Denser sampling along short sight lines keeps the near flames smooth.
                int steps = (int)clamp(48 + 5 * range, 54, 76);
                float stepSize = range / steps;
                float3 seed = frac(i.positionCS.xyx * .1031);
                seed += dot(seed, seed.yzx + 33.33);
                float jitter = .34 + .32 * frac((seed.x + seed.y) * seed.z);
                float3 p = eye + ray * (stepSize * jitter);
                float transmittance = 1;
                float3 radiance = 0;
                float ceiling = 2.44 - .39 * growth;
                [loop]
                for (int k = 0; k < steps; ++k, p += ray * stepSize)
                {
                    if (transmittance < .022) break;
                    if (p.z < -.35 || p.y < -.05) continue;
                    float3 q = p * float3(1.84,1.9,1.65);
                    // The rising plumes spread inward along the underside of the beams.
                    float spread = smoothstep(2.24,3.34,p.y);
                    q += float3(sign(p.x) * spread * t * .46, -t * (1.24 - .99 * spread), t * .23);
                    float4 eddy = flow(q);
                    float4 roll = flow(q * 2.41 + eddy.xyz * 1.78 + float3(.27*t,-.88*t,0));
                    float n = eddy.x + .65 * roll.y;
                    float layer = smoothstep(ceiling-.19, ceiling+.76, p.y + 1.13*n);
                    float source = fuel(p.xz, growth);
                    float floorHeight = p.x < -1.23 && p.z < 3.35 ? .33 : -.03;
                    float h = max(0,p.y - floorHeight);
                    float plume = saturate(.98 + source * 1.45 + .36*n);
                    float soot = (.014 + growth*.021) + layer * (1.65 + growth) + plume * smoothstep(.48,1.84,h) * .89;
                    soot *= max(.08, .78 + n * 2.63 + roll.z * .84);
                    float heat = 0;
                    if (source > -.64 && h < 3.45)
                    {
                        float3 rising = p * float3(8.9,3.1,8.6) - float3(0, t * 4.65, 0);
                        float4 flicker = flow(rising + 2.55 * eddy.xyz + 1.51 * roll.zxy);
                        float detail = flow(rising * 2.84 + flicker.xyz * 2.72 - t * float3(0,2.2,.5)).x;
                        float turbulence = .32 * eddy.y + .24 * roll.x + .35 * flicker.z + .127 * detail;
                        float flame = source - h * (.263 - growth * .039) + turbulence * (.63 + .67 * saturate(h));
                        // A wrinkled reaction front wraps cooler gaps in the rising fuel.
                        flame -= .13 * abs(flicker.x + .65 * roll.z);
                        heat = smoothstep(-.038,.31,flame) * (1 - smoothstep(1.48 + .74*growth, 2.38 + .62*growth, h)) * smoothstep(-.08,.055,p.y-floorHeight);
                    }
                    // Self-absorption leaves a luminous core and red/orange filaments at the edges.
                    float pulse = p.x < 0 ? _FireClock.z : _FireClock.w;
                    float glow = exp2(min(0, 2.45 * source - 1.28 * h)) * pulse;
                    float3 smokeColor = float3(.013,.013,.015) + float3(.218,.048,.013) * glow;
                    smokeColor += float3(.091,.039,.019) * saturate(.30 + roll.x + eddy.z) * layer;
                    float3 flameColor = float3(2.56 + heat * 1.27, .055 + 1.57 * pow(heat,2.15), .005 + .42 * pow(heat,5));
                    float opacity = 1 - exp2(-(soot + heat * 9) * stepSize);
                    float3 light = lerp(smokeColor, flameColor * pulse, saturate(heat * 3.2));
                    radiance += transmittance * (light * opacity + float3(.104,.018,.0015) * glow * glow * stepSize);
                    transmittance *= 1 - opacity;
                }
                // The theatre materials include baked lighting. Add a little reflected
                // amber locally to their surfaces as well as lighting the skinned actor.
                float bounce = exp2(min(0,2.3 * fuel(wall.xz,growth) - 1.45 * wall.y));
                radiance += transmittance * float3(.36,.076,.01) * bounce * (wall.x < 0 ? _FireClock.z : _FireClock.w);
                return half4(radiance, 1 - transmittance);
            }
            ENDHLSL
        }
    }
}
