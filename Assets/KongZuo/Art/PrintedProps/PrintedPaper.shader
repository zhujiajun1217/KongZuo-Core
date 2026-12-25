Shader "KongZuo/2004/Printed Paper"
{
 Properties
 {
  [MainTexture] _BaseMap("原模型纹理", 2D) = "white" {}
  [NoScaleOffset] _Paper("印刷图面", 2D) = "white" {}
  [NoScaleOffset] _Plaster("积灰", 2D) = "gray" {}
  [MainColor] _BaseColor("底色", Color) = (1,1,1,1)
  _Age("旧化", Range(0,1)) = .55
  _Strength("墨色", Range(0,1)) = .96
  _Tone("纸面明度", Range(.2,1.2)) = .86
  _U("横向投影", Vector) = (1,0,0,0)
  _V("纵向投影", Vector) = (0,0,1,0)
  _Face("印刷面法线", Vector) = (0,1,0,0)
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("剔除", Float) = 0
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass
  {
   Name "PaperForward"
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull [_Cull]
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    float4 _BaseMap_ST, _U, _V, _Face;
    half _Age, _Strength, _Tone, _Cull;
   CBUFFER_END
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_Paper); SAMPLER(sampler_Paper);
   TEXTURE2D(_Plaster); SAMPLER(sampler_Plaster);
   struct Input { float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
   struct Varyings {
    float4 clip:SV_POSITION;
    float3 ws:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float4 uv:TEXCOORD2;
    half4 lightFog:TEXCOORD3;
   };
   Varyings Vert(Input i) {
    Varyings o;
    o.ws=TransformObjectToWorld(i.pos.xyz);
    o.clip=TransformWorldToHClip(o.ws);
    o.normal=TransformObjectToWorldNormal(i.normal);
    o.uv.xy=TRANSFORM_TEX(i.uv,_BaseMap);
    // Project in model space so the print follows the prop during inspection.
    o.uv.zw=float2(dot(i.pos,_U),dot(i.pos,_V));
    o.lightFog=half4(VertexLighting(o.ws,o.normal),ComputeFogFactor(o.clip.z));
    return o;
   }
   half grey(half3 v) { return dot(v,half3(.263,.657,.08)); }
   half4 Frag(Varyings i):SV_Target {
    float3 n=NormalizeNormalPerPixel(i.normal);
    half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb*_BaseColor.rgb;
    float2 uv=i.uv.zw;
    float2 edge=min(uv,1-uv);
    half face=smoothstep(.38,.78,dot(n,TransformObjectToWorldNormal(_Face.xyz)));
    half mask=face*smoothstep(0,.009,min(edge.x,edge.y));
    half3 ink=SAMPLE_TEXTURE2D(_Paper,sampler_Paper,uv).rgb;
    half3 paper=lerp(ink,grey(ink)*half3(1.03,1,.90),.19)*_Tone;
    half wear=grey(SAMPLE_TEXTURE2D(_Plaster,sampler_Plaster,i.ws.xz*.393+float2(.12,.31)).rgb);
    half3 albedo=lerp(base*.95,paper*(.90+.2*grey(base)),mask*_Strength);
    albedo*=lerp(1,saturate(.33+1.2*wear),_Age);
    albedo=lerp(albedo,half3(.205,.199,.173)*(.27+wear),_Age*.12*saturate(n.y));
    InputData data=(InputData)0;
    data.positionWS=i.ws; data.positionCS=i.clip; data.normalWS=n;
    data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.ws);
    data.bakedGI=SampleSH(n); data.shadowCoord=TransformWorldToShadowCoord(i.ws);
    data.vertexLighting=i.lightFog.xyz; data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
    data.shadowMask=half4(1,1,1,1);
    SurfaceData surface=(SurfaceData)0;
    surface.albedo=albedo; surface.occlusion=1; surface.alpha=1;
    surface.normalTS=half3(0,0,1); surface.smoothness=.043;
    half4 color=UniversalFragmentPBR(data,surface);
    color.rgb=MixFog(color.rgb,i.lightFog.w);
    return color;
   }
   ENDHLSL
  }
  UsePass "KongZuo/2004/Weathered Theatre/SHADOWCASTER"
  UsePass "KongZuo/2004/Weathered Theatre/DEPTHONLY"
  UsePass "KongZuo/2004/Weathered Theatre/DEPTHNORMALS"
 }
}
