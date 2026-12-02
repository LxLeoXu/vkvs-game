Shader "Breakwater/FogOfWar"
{
    Properties { _MainTex("Vision mask",2D)="white" {} _MapRadius("Playable map radius",Float)=900 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _MapRadius;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;float3 world=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(world);o.uv=(world.xz+_MapRadius)/(2*_MapRadius);return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                // Never stretch a revealed edge texel across the out-of-bounds ocean.
                if(any(i.uv<0)||any(i.uv>1))return half4(5.0/255,12.0/255,22.0/255,175.0/255);
                return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
            }
            ENDHLSL
        }
    }
}
