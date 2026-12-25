Shader "KongZuo/2004/Direct Ink"
{
 Properties
 {
  [MainTexture] _BaseMap("原模型纹理", 2D) = "white" {}
  [NoScaleOffset] _Paper("字迹蒙版", 2D) = "black" {}
  [NoScaleOffset] _Plaster("积灰", 2D) = "gray" {}
  [MainColor] _BaseColor("底色", Color) = (1,1,1,1)
  _Age("旧化", Range(0,1)) = .55
  _Strength("墨色", Range(0,1)) = .96
  [ToggleUI] _IsTicket("票根排版", Float) = 0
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
   Name "InkForward"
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
    half _Age, _Strength, _IsTicket, _Cull;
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
   // Stable in object space, even with the ticket held up for inspection.
   float grain(float2 p) {
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
   }
   float fibre(float2 p) {
    float2 u=frac(p), cell=floor(p);
    u=u*u*(3-2*u);
    return lerp(lerp(grain(cell),grain(cell+float2(1,0)),u.x),
                lerp(grain(cell+float2(0,1)),grain(cell+1),u.x),u.y);
   }
   half4 Frag(Varyings i):SV_Target {
    float3 n=NormalizeNormalPerPixel(i.normal);
    half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb*_BaseColor.rgb;
    float2 uv=i.uv.zw;
    bool ticket=_IsTicket>.5;
    // Mesh projection is normalised to each physical sheet. The mask contains
    // only type and handwriting, with no new paper colour or borders.
    float2 p=float2(uv.x,1-uv.y);
    float2 mm=p*(ticket ? float2(290,104.4) : float2(350,246));
    float2 footprint=fwidth(mm);
    half detail=1-smoothstep(.55,2.3,max(footprint.x,footprint.y));
    half face=smoothstep(.38,.79,dot(n,TransformObjectToWorldNormal(_Face.xyz)));
    half raw=grey(base);
    half fine=fibre(mm*float2(1.34,2.6));
    half tooth=lerp(.50,fine,detail);
    half pressure=fibre(mm*.113);
    half patina=grey(SAMPLE_TEXTURE2D(_Plaster,sampler_Plaster,mm*.0061).rgb);
    float2 shift=float2(pressure-.5,patina-.34)*.0023;
    shift+=(tooth-.5)*float2(.00135,.00185);
    half glyph=SAMPLE_TEXTURE2D_BIAS(_Paper,sampler_Paper,uv+shift,-.24).r;
    // Dark fibres darken both the substrate and its ink. Raised areas
    // interrupt the print. Worn stamp edges absorb less than the pen strokes.
    half3 ink;
    half density=1;
    if(ticket) {
     bool seal=p.y>.357;
     ink=seal ? half3(.36,.024,.017) : half3(.074,.057,.035);
     half dry=smoothstep(.62,.87,tooth+.24*(pressure-.5));
     density=seal ? .805+.24*(pressure-.5)-.41*dry : .78+.16*(pressure-.5)-.27*dry;
    } else {
     float row=p.y+.084*(p.x-.5);
     ink=row<.31 ? half3(.32,.054,.025) :
         (row<.437 ? half3(.095,.077,.054) : half3(.058,.152,.206));
     density=.77+.17*(pressure-.5)-.22*smoothstep(.64,.91,tooth);
     // The twine sits above the printing and the space for seat 07.
     density*=smoothstep(.079,.23,raw);
    }
    density+=.17*(tooth-.5)+.16*(patina-.32);
    half3 albedo=base*.95;
    if(ticket && p.x<.102) {
     // Re-ink the old calendar tab without changing the underlying atlas.
     half band=(1-smoothstep(.078,.082,p.x))*face;
     // Keep the chipped corners and edge of the existing navy band. Only
     // suppress the old light lettering inside the imprint area.
     half inner=smoothstep(.004,.012,p.x)*(1-smoothstep(.068,.079,p.x))
               *smoothstep(.073,.14,p.y)*(1-smoothstep(.78,.87,p.y));
     half scuff=smoothstep(.67,.93,tooth+.38*(pressure-.48));
     half3 ground=half3(.043,.052,.058)*(.61+.43*pressure+.29*tooth+.32*patina);
     ground=lerp(ground,half3(.29,.255,.21),scuff*.42);
     ground=lerp(albedo,ground,inner);
     half3 tab=lerp(ground,half3(.51,.436,.31),glyph*(.79+.23*(tooth-.5)-.22*scuff));
     albedo=lerp(albedo,tab,band);
    } else {
     albedo*=lerp(half3(1,1,1),ink,saturate(glyph*density*face*_Strength));
    }
    half wear=grey(SAMPLE_TEXTURE2D(_Plaster,sampler_Plaster,i.ws.xz*.393+float2(.12,.31)).rgb);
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
