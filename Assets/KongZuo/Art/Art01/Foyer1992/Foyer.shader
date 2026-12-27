Shader "KongZuo/1992/Foyer" {
Properties{
 [MainTexture] _BaseMap ("表面",2D)="white"{}
 [MainColor] _BaseColor ("颜色",Color)=(1,1,1,1)
 _AO ("环境遮蔽",2D)="white"{}
 [Normal] _BumpMap ("法线",2D)="bump"{}
 _Strength ("起伏",Range(0,1))=0
 _RoughMap ("粗糙",2D)="gray"{}
 _Shine ("光泽",Range(0,1))=.1
 _Glow ("透光",Range(0,3))=0
}
SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;
 half _Strength,_Shine,_Glow;
 CBUFFER_END
 ENDHLSL
 Pass{
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 TEXTURE2D(_AO);SAMPLER(sampler_AO);
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
 TEXTURE2D(_RoughMap);SAMPLER(sampler_RoughMap);
 struct V{float3 p:POSITION;half3 n:NORMAL;half4 t:TANGENT;float2 uv:TEXCOORD0;half4 c:COLOR;float2 atlas:TEXCOORD1;};
 struct F{float4 p:SV_POSITION;float3 pos:TEXCOORD0;half3 n:TEXCOORD1;half4 t:TEXCOORD2;float2 uv:TEXCOORD3;half2 a:TEXCOORD4;float2 atlas:TEXCOORD5;};
 F vert(V v){F o;o.p=TransformObjectToHClip(v.p);o.pos=v.p;o.n=v.n;o.t=v.t;o.uv=v.uv;o.atlas=v.atlas;o.a=half2(v.c.r,ComputeFogFactor(o.p.z));return o;}
 half3 lamp(half3 delta,half3 n,half3 view,half3 base,half r){
 half d=dot(delta,delta);half3 l=normalize(delta);
 half fres=pow(1-saturate(dot(view,n)),4);
 half spec=pow(saturate(dot(n,normalize(l+view))),lerp(96,14,r));
 return (base*(.14+.86*saturate(dot(l,n)))+(_Shine*spec*(1.5-r)+.12*fres*_Shine)*(.55+base))*half3(1,.72,.46)/(1+d*.57);
 }
 half3 shade(half3 q,half3 n,half3 v,half3 base,half r){
 half3 a=half3(abs(q.x),q.y,q.z);
 half3 rgb=half3(.191,.192,.215)*base*(1+.28*n.y);
 rgb+=lamp(half3(7.42,3,-15.1)-a,n*half3(sign(q.x),1,1),v*half3(sign(q.x),1,1),base,r)*2.02;
 rgb+=lamp(half3(2.64,3.31,-14.46)-a,n*half3(sign(q.x),1,1),v*half3(sign(q.x),1,1),base,r)*1.62;
 rgb+=lamp(half3(3.07,3.06,-11.15)-a,n*half3(sign(q.x),1,1),v*half3(sign(q.x),1,1),base,r)*1.09;
 rgb+=lamp(half3(-7.35,1.48,-15.82)-q,n,v,base,r)*.65;
 return rgb;
 }
 half4 frag(F i):SV_Target{
 half3 view=normalize(TransformWorldToObjectDir(GetCameraPositionWS()-TransformObjectToWorld(i.pos),false));
 half3 n=normalize(i.n);half3 t=normalize(i.t.xyz);half3 b=cross(n,t)*i.t.w;
 half3 bump=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_Strength);
 n=normalize(n*bump.z+t*bump.x+b*bump.y);if(dot(n,view)<0)n=-n;
 half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
 half r=SAMPLE_TEXTURE2D(_RoughMap,sampler_RoughMap,i.uv).r;
 half3 c=shade(i.pos,n,view,base,r);
 half occlusion=SAMPLE_TEXTURE2D(_AO,sampler_AO,i.atlas).r;
 c*=i.a.x*occlusion;
 if(_Glow>.5){
 half silk=.7+.3*abs(dot(n,view));
 half ribs=.96+.04*cos(i.uv.x*75.398);
 c*=.16;
 base*=silk*ribs;
 }
 c+=_Glow*base*(.29+.85*sin(PI*saturate(i.uv.y)));
 return half4(MixFog(c,i.a.y),1);}
 ENDHLSL
 }
 Pass{
 Tags{"LightMode"="DepthOnly"}
 ColorMask R
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 float4 vert(float3 p:POSITION):SV_POSITION{return TransformObjectToHClip(p);}
 half4 frag():SV_Target{return 0;}
 ENDHLSL
 }
}
}
