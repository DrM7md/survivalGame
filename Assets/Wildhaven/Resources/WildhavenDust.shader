// Puffs of sand kicked up by footsteps: soft, see-through clouds that face the camera, broken up
// by the island's noise so no two look alike, and lit by the sky and the sun or moon like the
// ground they come from. The puff's fade arrives in the vertex alpha (see DustPuffs).
// Written for URP.
Shader "Wildhaven/Dust"
{
    Properties
    {
        [MainColor] _Color ("Sand colour", Color) = (0.85, 0.77, 0.6, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WildhavenCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // uv runs -1..1 across the puff; the colour's red channel carries a per-puff seed.
                float2 uv = input.uv;
                half radial = saturate(1.0 - dot(uv, uv));
                half wisps = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, uv * 0.35 + input.color.r * 7.0).r;
                half alpha = radial * radial * lerp(0.55, 1.25, wisps) * input.color.a;
                Light sun = GetMainLight();
                half3 light = WildAmbient(half3(0, 1, 0)) + sun.color * 0.55;
                half3 color = _Color.rgb * light;
                return half4(MixFog(color, input.fogFactor), saturate(alpha));
            }
            ENDHLSL
        }
    }
}
