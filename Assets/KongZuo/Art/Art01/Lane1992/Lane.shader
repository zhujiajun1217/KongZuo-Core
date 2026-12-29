Shader "KongZuo/1992/Lane" {
Properties{
 [MainTexture] _BaseMap ("表面",2D)="white"{}
 [MainColor] _BaseColor ("颜色",Color)=(1,1,1,1)
 [Normal] _BumpMap ("法线",2D)="bump"{}
 _Strength ("起伏",Range(0,1))=0
 _RoughMap ("粗糙",2D)="gray"{}
 _Mode ("表面类型",Float)=0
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
 half _Strength,_Shine,_Glow,_Mode;
 CBUFFER_END
 // x: 2004 weather active, y: lightning strength, z: strike direction
 float4 _KZStorm;
 ENDHLSL
 Pass{
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
 TEXTURE2D(_RoughMap);SAMPLER(sampler_RoughMap);
 struct V{float3 p:POSITION;half3 n:NORMAL;half4 t:TANGENT;float2 uv:TEXCOORD0;half4 c:COLOR;};
 struct F{float4 p:SV_POSITION;float3 pos:TEXCOORD0;half3 n:TEXCOORD1;half4 t:TEXCOORD2;float2 uv:TEXCOORD3;half2 a:TEXCOORD4;};
 F vert(V v){F o;o.p=TransformObjectToHClip(v.p);o.pos=v.p;o.n=v.n;o.t=v.t;o.uv=v.uv;o.a=half2(v.c.r,ComputeFogFactor(o.p.z));return o;}
 half3 lamp(half3 delta,half3 n,half3 view,half3 base,half r){
 half d=dot(delta,delta);half3 l=normalize(delta);
 half fres=pow(1-saturate(dot(view,n)),4);
 half spec=pow(saturate(dot(n,normalize(l+view))),lerp(96,14,r));
 return (base*(.14+.86*saturate(dot(l,n)))+(_Shine*spec*(1.5-r)+.12*fres*_Shine)*(.55+base))*half3(1,.72,.46)/(1+d*.57);
 }
 half3 shade(half3 q,half3 n,half3 v,half3 base,half r){
 half3 rgb=base*half3(.305,.276,.254)*(1+.24*n.y);
 if(_Mode==1){
   rgb+=lamp(half3(-1.3,2.25,1.1)-q,n,v,base,r)*2.62;
   rgb+=lamp(half3(1.22,2.05,-1.25)-q,n,v,base,r)*2.1;
   return rgb;
 }
 half3 a=half3(abs(q.x),q.y,q.z);
 half3 nn=half3(n.x*sign(q.x),n.yz);
 half3 vv=half3(v.x*sign(q.x),v.yz);
 if(q.z < -11.9){
   half3 light=normalize(half3(-.51,.78,-.64));
   rgb+=base*half3(.77,.57,.36)*saturate(dot(n,light));
   rgb+=base*half3(.28,.28,.35)*(.75+n.y*.28);
   if(q.z<-26) {
    half3 refl=base*half3(.32,.24,.18);
    rgb=rgb*.83+refl*max(0,n.z);
    rgb*=.72+.28*smoothstep(0,1.9,q.y);
    if(q.y<.2)rgb*=.83+.17*smoothstep(.5,2.8,abs(q.z+34));
   }
   if(q.y<.1 && q.z>-26){
    half2 c=half2(abs(q.x),-q.z);
    half d=min(length(max(abs(c-half2(5.57,26.294))-half2(1.45,.96),0)),
               length(max(abs(c-half2(10.89,23.295))-half2(1.45,.96),0)));
    d=min(d,length(max(abs(c-half2(8.59,20.95))-half2(1.1,.32),0)));
    half shade=smoothstep(19.1,22.3,c.y+.28*sin(1.4*c.x));
    rgb*= (.47+.53*smoothstep(0,.77,d))*(.54+.46*shade);
    rgb*= .73+.27*smoothstep(.05,.36,abs(c.x-1.85)+max(0,c.y-20));
   }
   return rgb;
 }
 if(q.z < -5.4){
   rgb+=lamp(half3(3.4,4.3,-8.95)-a,nn,vv,base,r)*2.4;
   rgb+=lamp(half3(7.08,3.22,-8.36)-a,nn,vv,base,r)*2.3;
   rgb+=lamp(half3(1.95,2.6,-9.2)-a,nn,vv,base,r)*1.42;
   rgb+=base*half3(.21,.179,.138)*(.92+.38*n.y);
   return rgb;
 }
 if(q.z>15.47 && q.x>-4.95 && q.x<-.07 && q.y<4.38){
    rgb+=lamp(half3(-2.52,3.01,clamp(q.z-.95,16.16,21.44))-q,n,v,base,r)*2.2;
    rgb+=lamp(half3(-4.21,2.36,clamp(q.z-.65,16.47,21.89))-q,n,v,base,r)*.85;
    rgb+=lamp(half3(-.79,2.43,clamp(q.z-.75,16.53,21.78))-q,n,v,base,r)*.92;
    rgb+=base*half3(.12,.103,.089);
    if(q.z>23.37 || (q.x>-.4 && q.z>18.3 && q.z<21.58)){
       half x=q.z>23.37 ? abs(frac((q.x+2.5)/1.31+.5)-.5)*1.31 : min(abs(q.z-20.45),abs(q.z-18.97));
       half dh=q.y-(q.z>23.37?1.47:1.27);
       half w=.36+.16*smoothstep(0,.41,dh);
       half2 d=max(half2(x-w,abs(dh)-.757),0);
       rgb*=1-.63*exp(-22*dot(d,d));
    }
    return rgb*(.56+.44*smoothstep(0,.92,q.y))*(1-.35*smoothstep(3.29,4.34,q.y));
 }
 if(q.z>10.8){
    half x=clamp(floor(q.x*.20)*5+2.5,-7.5,7.5);
    rgb+=lamp(half3(x,2.99,14.49)-q,n,v,base,r)*1.35;
    rgb+=lamp(half3(x+2.5*sign(q.x-x),2.52,12.14)-q,n,v,base,r)*1.72;
    rgb+=base*half3(.18,.139,.096)*saturate(1-abs(a.z-13.2)*.4);
 }else{
    rgb+=lamp(half3(8.91,3.16,7.92)-a,nn,vv,base,r)*1.76;
    rgb+=lamp(half3(8.65,3.46,3.1)-a,nn,vv,base,r)*1.52;
    rgb+=lamp(half3(8.76,3.46,-.55)-a,nn,vv,base,r)*1.12;
    rgb+=lamp(half3(8.76,3.46,-4.45)-a,nn,vv,base,r)*1.12;
    rgb+=lamp(half3(8.76,3.46,-8.35)-a,nn,vv,base,r)*1.12;
    rgb+=base*half3(.21,.175,.142)*saturate(.55+.55*n.y);
 }
 return rgb*(.72+.28*smoothstep(0,1.1,a.y));
 }
 half4 frag(F i):SV_Target{
 if(_Mode==4){
   half3 sky=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*half3(1.08,.96,.91);
   if(_KZStorm.x>0){
     float3 ray=normalize(TransformObjectToWorld(i.pos)-GetCameraPositionWS());
     float3 strike=normalize(float3(_KZStorm.z,.82,-1));
     half glow=pow(saturate(dot(ray,strike)),12);
     half gray=dot(sky,half3(.21,.72,.07));
     sky=lerp(sky,gray.xxx,.7)*half3(.32,.41,.53);
     sky+=_KZStorm.y*(.08+glow*.74)*half3(.62,.79,1)*(.4+gray);
   }
   return half4(sky,1);
 }
 half3 view=normalize(TransformWorldToObjectDir(GetCameraPositionWS()-TransformObjectToWorld(i.pos),false));
 half3 n=normalize(i.n);half3 t=normalize(i.t.xyz);half3 b=cross(n,t)*i.t.w;
 half3 bump=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_Strength);
 n=normalize(n*bump.z+t*bump.x+b*bump.y);if(dot(n,view)<0)n=-n;
 half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
 half3 arm=SAMPLE_TEXTURE2D(_RoughMap,sampler_RoughMap,i.uv).rgb;
 half r=(_Mode==1||_Mode==2)?arm.g:arm.r;
 if(_Mode==1||_Mode==2)base*=arm.r;
 if(_Mode==3){
    base*=.74+.26*smoothstep(.7,1.91,i.pos.y);
 }
 half3 c=shade(i.pos,n,view,base,r);
 if(_Mode==3)c+=base*(.035+.36*pow(1-saturate(dot(n,view)),3));
 if(i.pos.z<-27)c=lerp(c,half3(.49,.40,.34),.48*smoothstep(22,61,distance(i.pos,TransformWorldToObject(GetCameraPositionWS()))));
 c*=i.a.x;
 if(_Glow>.5){
 half silk=.7+.3*abs(dot(n,view));
 half ribs=.96+.04*cos(i.uv.x*75.398);
 c*=.16;
 base*=silk*ribs;
 }
 c+=i.a.x*_Glow*base*(.29+.85*sin(PI*saturate(i.uv.y)));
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


