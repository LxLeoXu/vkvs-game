Shader "Breakwater/OceanURP" {
 Properties { _BaseColor("Deep water",Color)=(0.025,0.22,0.29,1) _Shallow("Wave light",Color)=(0.09,0.44,0.49,1) }
 SubShader { Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
 Pass { Name "OceanForward" Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Attributes {float4 positionOS:POSITION;};struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;};
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;half4 _Shallow;
 CBUFFER_END
 Varyings vert(Attributes v){Varyings o;float3 w=TransformObjectToWorld(v.positionOS.xyz);w.y+=sin(w.x*.28+_Time.y*.7)*.12+cos(w.z*.37+_Time.y*.6)*.1;o.positionWS=w;o.positionCS=TransformWorldToHClip(w);return o;}
 half4 frag(Varyings i):SV_Target {float wave=sin(i.positionWS.x*.8+i.positionWS.z*.35+_Time.y*.9)*sin(i.positionWS.z*.63-_Time.y*.6);float broad=sin(i.positionWS.x*.1+i.positionWS.z*.08)*.5+.5;half3 c=lerp(_BaseColor.rgb,_Shallow.rgb,.19+broad*.25+wave*.07);float glint=pow(saturate(wave),18)*.15;return half4(c+glint,1);}
 ENDHLSL
 } }
}
