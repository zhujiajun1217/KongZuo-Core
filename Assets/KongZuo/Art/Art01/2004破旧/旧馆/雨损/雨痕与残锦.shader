Shader "KongZuo/2004/Rain Damage"
{
 Properties
 {
  [MainTexture] _BaseMap ("原表面", 2D)="white"{}
  [MainColor] _BaseColor ("底色",Color)=(1,1,1,1)
  _Plaster ("受潮灰泥",2D)="white"{}
  _Paint ("剥落朱漆",2D)="white"{}
  [Enum(Plaster,1,Paper,2,Robe,3,Velvet,4,Paint,5,Web,6)] _Wear ("损耗类型",Float)=1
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
   float4 _BaseMap_ST;half4 _BaseColor,_Glow;half _Age,_Kind,_Cull,_Smoothness,_Cutoff,_ZWrite,_Wear;
   CBUFFER_END

  // Coordinates are in theatre metres so the damage continues across separate trims.
  float Seed(float2 cell) {
    float3 v=frac(cell.xyx*float3(.1031,.1030,.0973));
    v+=dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z);
  }
  float Speck(float2 p) {
    float2 a=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(Seed(a),Seed(a+float2(1,0)),f.x),
                lerp(Seed(a+float2(0,1)),Seed(a+1),f.x),f.y);
  }
  // Different garments share a rack mesh. X is across the cloth, Y is above the hem.
  float3 Garment(float3 p) {
    if(p.z<18) return float3(p.x+3.96,p.y-.76,6);
    if(p.z<22) return p.z<19.67 ? float3(p.z-18.92,p.y-.60,4) : float3(p.z-20.45,p.y-.82,5);
    if(p.x< -3.13) return float3(p.x+3.79,p.y-.84,1);
    return p.x< -1.84 ? float3(p.x+2.46,p.y-1,2) : float3(p.x+1.20,p.y-1.06,3);
  }
  float Slit(float2 q,float x,float y,float w,float h,float bias) {
    float2 d=q-float2(x,y);
    return length(float2((d.x+bias*d.y)/w,d.y/h))-1;
  }
  float Tattered(float3 p) {
    if(_Wear!=3) return 1;
    float3 a=Garment(p);
    float2 q=a.xy;
    float2 k=float2(q.x+a.z*2.71,q.y);
    float fibres=Speck(k*float2(235,34));
    float coarse=Speck(k*float2(19,6));
    float grit=(fibres-.5)*.042 + (coarse-.5)*.054;
    float edge=.018+.14*coarse+.06*fibres+.075*sin(29*k.x)*sin(12*k.x);
    float cut=q.y-edge;
    float handed=frac(a.z*.5)>.25?1:-1;
    cut=min(cut,.066*Slit(q,handed*.165,.037,.067,.41+.07*sin(a.z*4),-.18*handed));
    cut=min(cut,.045*Slit(q,-handed*.096,.035,.045,.315,.16*handed));
    float height=a.z==1||a.z==4?.90:(a.z==6?.52:.75);
    cut=min(cut,.054*Slit(q,handed*.433,height-.09,.058,.168,.16));
    if(a.z==1||a.z==5||a.z==6) cut=min(cut,.047*Slit(q,-.123,.64,.058,.125,-.47));
    if(a.z==2||a.z==4) cut=min(cut,.045*Slit(q,.191,1.08,.04,.143,.24));
    cut=min(cut,.079*(.85-coarse*.69-fibres*.31)+.012*saturate(q.y));
    clip(cut+grit*.41);
    return min(cut+grit*.41,q.y-edge);
  }
  float3 Drape(float3 p) {
    if(_Wear!=3)return p;
    float3 a=Garment(p);
    float fall=saturate(1-a.y*.72);
    float wave=sin(a.x*21+a.z*4.1);
    float tug=fall*(.051*wave+.078*sin(9*a.x+2*a.y+a.z));
    p.y-=fall*(.044+.063*wave)+saturate((a.x*.82+.14)*sin(11*a.z))*.37*saturate((2.46-p.y)*2.7);
    if(p.z>18 && p.z<22){p.x+=tug;p.z-=.076*fall;}
    else {p.z+=tug*(p.z<18?.36:1);p.x+=.078*fall*sin(a.z*4.7);}
    return p;
  }
  struct SimpleIn {float4 pos:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
  struct SimpleOut {float4 pos:SV_POSITION; half3 n:TEXCOORD0;float3 fabric:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
  SimpleOut SurfaceVertex(SimpleIn i){
    SimpleOut o=(SimpleOut)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.fabric=TransformObjectToWorld(i.pos.xyz);o.pos=TransformWorldToHClip(Drape(o.fabric));
    o.n=TransformObjectToWorldNormal(i.n);
    return o;
  }
  half4 DepthFragment(SimpleOut i):SV_TARGET{Tattered(i.fabric);return 0;}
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
   struct Var{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;half3 vl:TEXCOORD4;float3 fabric:TEXCOORD5;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
   Var Vert(Attrib i){
    Var o=(Var)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.fabric=TransformObjectToWorld(i.pos.xyz);o.ws=Drape(o.fabric);o.pos=TransformWorldToHClip(o.ws);
    o.n=TransformObjectToWorldNormal(i.normal);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(o.pos.z);o.vl=VertexLighting(o.ws,o.n);return o;
   }
   half grey(half3 v){return dot(v,half3(.263,.657,.08));}
   half4 Frag(Var i):SV_Target {
    UNITY_SETUP_INSTANCE_ID(i);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    if(_Wear==6) return half4(MixFog(_BaseColor.rgb,i.fog),1);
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
    if(k==12){ alb=lerp(baseCol,baseCol*half3(.68,.83,.96),.57);dust*=.46; }
    alb*=lerp(1.0,.43+.68*mask,_Age);
    alb*=lerp(1.0,saturate(.38+l*1.34),_Age*.74);
    alb=lerp(alb,half3(.205,.199,.173)*(.27+1.05*l),_Age*dust*.52);
    alb=lerp(alb,alb*half3(.31,.40,.32),damp*_Age*.87);
    // Weathering builds from leaks in the plaster and patches of missing finish.
    float2 surface=q;
    if(an.y<.63) surface.x+=an.x>an.z ? (p.x>0?1.91:0) : (p.z>0 && p.z<20?2.41:0);
    if(_Wear==3) {
      float edge=Tattered(i.fabric);
      float3 garment=Garment(i.fabric);
      float2 thread=garment.xy+float2(garment.z*3.67,0);
      float mottling=Speck(thread*4.7)*.56+Speck(thread*19)*.32+Speck(thread*68)*.12;
      float dampHem=1-smoothstep(.11,.52,garment.y+.32*(mottling-.5));
      float bleach=smoothstep(.44,.72,mottling);
      half3 ash=half3(.32,.271,.19);
      alb=lerp(alb,grey(alb)*half3(1.12,1.02,.82)+ash*.17,bleach*.84);
      alb=lerp(alb,half3(.049,.048,.026),dampHem*.68);
      alb*=.59+.52*smoothstep(.26,.57,mottling);
      alb=lerp(alb,ash,(1-smoothstep(.002,.013,edge))*.62);
      alb*=.92+.14*Speck(thread*float2(280,14));
    } else {
      float2 dripUV=surface*float2(5.6,.67)+.14*l;
      float streak=Speck(dripUV)*.6+Speck(dripUV*float2(4,1.5))*.4;
      float leak=Speck(surface*float2(1.17,.52)+float2(.39,.88))*.55+.24*streak+.21*l;
      float high=Speck(surface*49)*.37+Speck(surface*14)*.63;
      float erosion=Speck(surface*2.87)*.56+high*.32+streak*.12;
      float run=smoothstep(.50,.73,leak+.21*(streak-.5));
      float fringe=1-smoothstep(.002,.037,abs(leak-.563));
      if(_Wear==1){
        alb*=lerp(half3(1,1,1),half3(.45,.445,.32),run);
        alb*=1-fringe*.15;
        alb=lerp(alb,half3(.051,.062,.039),smoothstep(.61,.72,leak+.15*(high-.5))*.68);
        if(an.y<.55){
          // The cold joints of the running bond show through spalled limewash.
          float depth=-.019+.54*Speck(surface*1.32+float2(8.45,5.91))+.32*erosion+.14*high;
          float2 joint=surface*float2(3.64,11.8)+.048*float2(high,l);
          joint.x+=.5*floor(joint.y);
          float row=Seed(floor(joint));
          float2 r=abs(frac(joint)-.5);
          float edge=min((.49-r.x)*2.93,.48-r.y)+.036*(high-.5);
          half3 brick=lerp(half3(.082,.043,.032),half3(.25,.137,.088),row)*(.63+high*.72);
          brick=lerp(half3(.083,.077,.061),brick,smoothstep(.01,.06,edge));
          brick*=lerp(.45,1,smoothstep(.657,.70,depth));
          alb=lerp(alb,half3(.213,.174,.113)*(.71+.5*high),smoothstep(.617,.635,depth));
          alb=lerp(alb,brick,smoothstep(.648,.66,depth));
        }
      }
      if(_Wear==2){
        float rubbed=smoothstep(.597,.72,erosion+.19*(high-.5));
        alb=lerp(alb,half3(.19,.153,.103)*(.64+.76*l),rubbed*.92);
        alb*=1-.52*run-.12*fringe;
      }
      if(_Wear==4){
        float rot=smoothstep(.52,.78,erosion+.18*(high-.5));
        alb=lerp(alb,half3(.084,.064,.048),.45*rot);
        alb*=1-.4*run;
      }
      if(_Wear==5){
        float chip=smoothstep(.69,.77,.64*erosion+.36*high+.06*damp)*(.92-.55*an.y);
        alb=lerp(alb,half3(.112,.078,.046)*(.49+high),chip);
        alb*=1-.28*run;
      }
    }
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
   #pragma target 3.5
   #pragma vertex ShadowVertex
   #pragma fragment DepthFragment
   #pragma multi_compile_instancing
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection; float3 _LightPosition;
   SimpleOut ShadowVertex(SimpleIn i) {
    SimpleOut o=SurfaceVertex(i);
    float3 p=Drape(o.fabric);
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
   #pragma target 3.5
   #pragma vertex SurfaceVertex
   #pragma fragment DepthFragment
   #pragma multi_compile_instancing
   ENDHLSL
  }
  Pass
  {
   Name "DepthNormals" Tags{"LightMode"="DepthNormalsOnly"} ZWrite On Cull [_Cull]
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex SurfaceVertex
   #pragma fragment NormalsFrag
   #pragma multi_compile_instancing
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   half4 NormalsFrag(SimpleOut i):SV_Target{
    half3 n=normalize(i.n);
    #if defined(_GBUFFER_NORMALS_OCT)
     Tattered(i.fabric);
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
