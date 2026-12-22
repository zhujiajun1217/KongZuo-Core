Shader "KongZuo/2004/Weathered Theatre"
{
 Properties
 {
  [MainTexture] _BaseMap ("原表面", 2D)="white"{}
  [MainColor] _BaseColor ("底色",Color)=(1,1,1,1)
  _Plaster ("受潮灰泥",2D)="white"{}
  _Paint ("剥落朱漆",2D)="white"{}
  _Age ("积灰",Range(0,1))=.7
  _Kind ("表面类型",Float)=0
  _Glow ("透光",Color)=(0,0,0,0)
  [Enum(UnityEngine.Rendering.CullMode)] _Cull ("剔除",Float)=2
  [HideInInspector] _Cutoff("Cutoff",Float)=.5
  [HideInInspector] _Smoothness("Smoothness",Float)=.08
  [HideInInspector] _ZWrite("ZWrite",Float)=1
 }
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseMap_ST;half4 _BaseColor,_Glow;half _Age,_Kind,_Cull,_Smoothness,_Cutoff,_ZWrite;
   CBUFFER_END

  struct SimpleIn {float4 pos:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
  struct SimpleOut {float4 pos:SV_POSITION; half3 n:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
  SimpleOut SurfaceVertex(SimpleIn i){
    SimpleOut o=(SimpleOut)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=TransformObjectToHClip(i.pos.xyz);
    o.n=TransformObjectToWorldNormal(i.n);
    return o;
  }
  half4 DepthFragment(SimpleOut i):SV_TARGET{return 0;}
  ENDHLSL
  Pass
  {
   Name "WeatheredForward"
   Tags{"LightMode"="UniversalForwardOnly"}
   Cull [_Cull]
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_Plaster); SAMPLER(sampler_Plaster);
   TEXTURE2D(_Paint); SAMPLER(sampler_Paint);
   struct Attrib{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Var{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;half3 vl:TEXCOORD4;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
   Var Vert(Attrib i){
    Var o=(Var)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.ws=TransformObjectToWorld(i.pos.xyz);o.pos=TransformWorldToHClip(o.ws);
    o.n=TransformObjectToWorldNormal(i.normal);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(o.pos.z);o.vl=VertexLighting(o.ws,o.n);return o;
   }
   half grey(half3 v){return dot(v,half3(.263,.657,.08));}
   half4 Frag(Var i):SV_Target {
    UNITY_SETUP_INSTANCE_ID(i);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 n=NormalizeNormalPerPixel(i.n);float3 p=i.ws;float3 an=abs(n);
    float2 q=an.y>.63?p.xz:(an.x>an.z?p.zy:p.xy);
    float2 large=q*float2(.113,.157) + float2(p.y*.018,.132);
    float2 wallUV=q*float2(.214,.231)+float2(.12,.31);
    half3 baseCol=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
    half3 big=SAMPLE_TEXTURE2D(_Plaster,sampler_Plaster,large).rgb;
    float2 distorted = wallUV + .0065*(big.rg-.4);
    half3 grime=SAMPLE_TEXTURE2D(_Plaster,sampler_Plaster,_Kind==2?distorted:(q*.393+float2(.12,.31))).rgb;
    if(_Kind==2){
     half3 flakes=SAMPLE_TEXTURE2D(_Plaster,sampler_Plaster,q*float2(.103,.122)+float2(.493,.175)).rgb;
     half3 broadStains=SAMPLE_TEXTURE2D(_Plaster,sampler_Plaster,q*float2(.046,.081)+float2(.27,.82)).rgb;
     half w=smoothstep(.226,.63,grey(broadStains));
     grime=lerp(grime,flakes,.13+.74*w);
     big=lerp(big,broadStains,.66);
    }
    half3 paint=SAMPLE_TEXTURE2D(_Paint,sampler_Paint,q*float2(.87,.59)).rgb;
    half k=_Kind;
    float l=grey(grime), broad=grey(big);
    half rough=saturate((l-.22)*1.53);
    float rise=p.y>7.95?p.y-8.2:p.y-.2;
    half damp=(1-smoothstep(-.1,1.25,rise+l*.36))*(1-saturate(broad*.76));
    half dust=saturate((n.y-.25)*1.36)*saturate(.1+.76*l+.45*broad);
    half mask=saturate(.40+.8*l+.60*broad-.42*damp);
    half3 alb=lerp(baseCol,grey(baseCol)*half3(1.03,1,.89),.59*_Age);
    half3 emission=_Glow.rgb;
    if(k==1) { alb=paint*.83+baseCol*.09; }
    if(k==2) { alb=lerp(alb,grime*.66,saturate(.335+.35*rough+.17*damp));alb*=lerp(.57,1.24,saturate(broad*1.86)); }
    if(k==3) { alb=alb*.84+paint*.17; }
    if(k==4) { alb=lerp(alb,grime*.61,smoothstep(.48,.69,l)*.35); }
    if(k==5) { alb=lerp(paint*.49,baseCol*.6,.35); }
    if(k==6) { alb=alb*.86+grime*.065;dust*=.63; }
    if(k==7) { alb=half3(.42,.49,.46)*grime*.96;emission*=saturate(.11+1.18*l+.25*broad)*(.44+.56*smoothstep(.12,.36,broad)); }
    if(k==8) { alb=lerp(baseCol,half3(.076,.102,.073),saturate((.5-l)*1.71))*.8; }
    if(k==9) { alb=baseCol;emission*=baseCol; }
    if(k==10){ alb=baseCol*.95; }
    if(k==11){ alb=lerp(baseCol*half3(.56,.51,.42),grime*.17,.32); }
    if(k==12){
     alb=lerp(baseCol,baseCol*half3(.68,.83,.96),.57);
     dust*=.46;
     // The upper tea room shares this wood. Fade only the ground-floor seats.
     if(p.y<=7.95){
      half fade=_Age*(.20+.10*saturate(l)+.075*saturate(n.y));
      half3 wornOak=grey(alb)*half3(1.32,1.15,.94)+half3(.024,.021,.017);
      alb=lerp(alb,wornOak,fade);
     }
    }
    alb*=lerp(1.0,.43+.68*mask,_Age);
    alb*=lerp(1.0,saturate(.38+l*1.34),_Age*.74);
    alb=lerp(alb,half3(.205,.199,.173)*(.27+1.05*l),_Age*dust*.52);
    alb=lerp(alb,alb*half3(.31,.40,.32),damp*_Age*.87);
    InputData data=(InputData)0;
    data.positionWS=p;data.positionCS=i.pos; data.normalWS=n;data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(p);
    data.bakedGI=SampleSH(n);data.shadowCoord=TransformWorldToShadowCoord(p);data.vertexLighting=i.vl;
    data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);data.shadowMask=half4(1,1,1,1);
    SurfaceData surf=(SurfaceData)0;surf.albedo=alb;surf.metallic=k==8?.28:0;surf.smoothness=_Smoothness;surf.normalTS=half3(0,0,1);surf.occlusion=1;surf.alpha=1;surf.emission=emission;
    half4 outColor=UniversalFragmentPBR(data,surf);
    outColor.rgb=MixFog(outColor.rgb,i.fog);return outColor;
   }
   ENDHLSL
  }
  Pass
  {
   Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"}
   ZWrite On ColorMask 0 Cull [_Cull]
   HLSLPROGRAM
   #pragma vertex ShadowVertex
   #pragma fragment DepthFragment
   #pragma multi_compile_instancing
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection; float3 _LightPosition;
   SimpleOut ShadowVertex(SimpleIn i) {
    SimpleOut o=SurfaceVertex(i);
    float3 p=TransformObjectToWorld(i.pos.xyz);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
     float3 ld=normalize(_LightPosition-p);
    #else
     float3 ld=_LightDirection;
    #endif
    o.pos=TransformWorldToHClip(ApplyShadowBias(p,o.n,ld));
    #if UNITY_REVERSED_Z
     o.pos.z=min(o.pos.z,o.pos.w*UNITY_NEAR_CLIP_VALUE);
    #else
     o.pos.z=max(o.pos.z,o.pos.w*UNITY_NEAR_CLIP_VALUE);
    #endif
    return o;
   }
   ENDHLSL
  }
  Pass
  {
   Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ZWrite On ColorMask R Cull [_Cull]
   HLSLPROGRAM
   #pragma vertex SurfaceVertex
   #pragma fragment DepthFragment
   #pragma multi_compile_instancing
   ENDHLSL
  }
  Pass
  {
   Name "DepthNormals" Tags{"LightMode"="DepthNormalsOnly"} ZWrite On Cull [_Cull]
   HLSLPROGRAM
   #pragma vertex SurfaceVertex
   #pragma fragment NormalsFrag
   #pragma multi_compile_instancing
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   half4 NormalsFrag(SimpleOut i):SV_Target{
    half3 n=normalize(i.n);
    #if defined(_GBUFFER_NORMALS_OCT)
     float2 oct=PackNormalOctQuadEncode(n);
     return half4(PackFloat2To888(saturate(oct*.5+.5)),0);
    #else
     return half4(n,0);
    #endif
   }
   ENDHLSL
  }
 }
}
