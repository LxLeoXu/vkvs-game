Shader "Breakwater/HarborWater" {
 Properties { _BaseColor("Deep water",Color)=(0.018,0.075,0.115,1) _Shallow("Shallows",Color)=(0.045,0.25,0.25,1) }
 SubShader { Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
 Pass { Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 p:POSITION;}; struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;};
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;half4 _Shallow;
 CBUFFER_END
 V vert(A v){V o;o.w=TransformObjectToWorld(v.p.xyz);o.p=TransformWorldToHClip(o.w);return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 half4 frag(V i):SV_Target{
 float2 p=i.w.xz;float t=_Time.y;
 float n=noise(p*.055+float2(t*.012,0))*.6+noise(p*.16-float2(0,t*.025))*.28+noise(p*.4+t*.015)*.12;
 float coast=1-smoothstep(0,65,abs(length((p-float2(0,65))/float2(235,155))-1)*160);
 float wave=sin(p.x*.38+p.y*.63+noise(p*.1)*5+t*.65)*.5+.5;
 float foam=smoothstep(.78,.95,n)*coast*.12;
 half3 c=lerp(_BaseColor.rgb,_Shallow.rgb,saturate(coast*.5+n*.35));
 c+=wave*.003+foam;
 return half4(c,1);
 }
 ENDHLSL
 }}
}
