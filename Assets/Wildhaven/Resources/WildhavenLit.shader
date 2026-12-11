// The opaque shader for everything but the ground: material colour x vertex colour, broken up
// by a little grain, with sun and shadows, sky and ground ambient, campfire light, fog and wind.
// Vertex alpha 0 marks foliage, which is dappled and glows when the sun is behind it.
// Three kinds of material switch on extra behaviour: boulders take the mountain's rock for their
// colour and are lit as part of its slope, the grass carpet stands its tufts on the ground map
// (see GrassCarpet), and all grass is tucked away where something built covers the ground
// (see GroundClearing).
// Written for URP.
Shader "Wildhaven/Lit"
{
    Properties
    {
        [MainColor] _Color ("Color", Color) = (1,1,1,1)
        _Rock ("How much of the mountain's rock shows in its colour", Range(0, 1)) = 0
        [Toggle] _Carpet ("Grass carpet: stands on the ground map", Float) = 0
        _CarpetFade ("Grass carpet: distance where it starts to thin, and where it ends", Vector) = (18, 32, 0, 0)
        [Toggle] _Clearable ("Grass: tucked away under built pieces", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "WildhavenCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float4 _CarpetFade;
            half _Rock;
            half _Carpet;
            half _Clearable;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 sway : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // Where a vertex is in the world once the wind has moved it. Every pass uses this, so
        // the picture, the shadows and the depth always agree.
        float3 PlacedWS(Attributes input)
        {
            float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
            float2 sway = input.sway;
            if (_Carpet > 0.5)
            {
                // A carpet tile is flat. Each tuft is stood on the ground under it and grown as far as
                // the place allows: fully where grass is thick and near, not at all where there is none.
                float2 ground = SAMPLE_TEXTURE2D_LOD(_WildGroundMap, sampler_WildGroundMap, (positionWS.xz - _WildGroundMapArea.xy) * _WildGroundMapArea.z, 0).rg;
                float near = 1.0 - smoothstep(_CarpetFade.x, _CarpetFade.y, distance(positionWS.xz, _WorldSpaceCameraPos.xz));
                // The wind phase of a carpet tuft, 0 to a full turn, is also its rank: where there is
                // less grass the highest ranks go first, so the carpet thins instead of ending in a line.
                float rank = sway.y / 6.2831853;
                float grown = saturate((ground.g * near * (1.0 - WildCleared(positionWS.xz)) - rank) * 5.0);
                // What has not grown is tucked under the ground, out of sight.
                positionWS.y = ground.r + input.positionOS.y * grown - (1.0 - grown) * 0.25;
                sway.x *= grown;
            }
            else if (_Clearable > 0.5)
            {
                // Grass baked into the ground's own height: where something is built on it, it sinks out of sight.
                float cleared = WildCleared(positionWS.xz);
                positionWS.y -= cleared * 1.3;
                sway.x *= 1.0 - cleared;
            }
            return WildWind(positionWS, sway);
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 albedo : TEXCOORD2;   // a = how much this is foliage
                half fogFactor : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = PlacedWS(input);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.albedo = half4(_Color.rgb * input.color.rgb, 1 - input.color.a);
                output.positionOS = input.positionOS.xyz;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                // A zero-length normal must not turn into a broken pixel.
                half3 normal = normalize(input.normalWS + half3(0, 1e-4, 0));

                // Grain is looked up where the surface is on the object, so it stays put when the
                // object sways. One slanted flat lookup is enough for noise.
                half leaf = input.albedo.a;
                float2 grainUV = input.positionOS.xz + input.positionOS.y * float2(0.61, 0.37);
                half3 grain = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, grainUV * 0.8).rgb;
                half fine = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, grainUV * 2.9).b;
                half3 albedo = input.albedo.rgb * lerp(1, lerp(0.66, 1.24, grain.g), lerp(0.3, 1, leaf)) * lerp(0.93, 1.07, fine);
                half rock = step(0.001, _Rock);
                if (_Rock > 0.0)
                {
                    // Blended in as the ground blends it in on a slope, so a boulder matches the rock around it,
                    // and leaning towards the way the slope under it faces, so that it catches the light as
                    // the mountainside does instead of standing out as a dark lump.
                    half2 relief;
                    albedo = lerp(albedo, WildRock(input.positionWS, relief), _Rock);
                    normal = normalize(lerp(normal, WildGroundNormal(input.positionWS.xz), 0.6) + half3(relief.x, 0, relief.y) * 0.7);
                }

                Light sun;
                half3 light = WildLight(normal, input.positionWS, sun);
                // A boulder's own shadow on its far side is softened for the same reason.
                light += sun.color * (saturate(dot(normal, sun.direction) * 0.85 + 0.15) * (1.0 - sun.shadowAttenuation) * 0.45 * rock);

                half3 lit = albedo * light;
                // Leaves let some sunlight through, tinted by the leaf.
                lit += albedo * sun.color * (saturate(-dot(normal, sun.direction)) * 0.22 * leaf);

                half3 color = MixFog(lit, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            float3 _LightDirection;
            float3 _LightPosition;

            float4 Vertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = PlacedWS(input);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirection = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 Fragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            float4 Vertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(PlacedWS(input));
            }

            half4 Fragment(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
