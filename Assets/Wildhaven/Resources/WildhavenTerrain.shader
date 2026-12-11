// The ground. Colours come from the mesh (one per vertex, blended smoothly between biomes) and
// the shader adds what makes it read as real material up close: grain and soft blotches
// everywhere, and on sand (vertex alpha) wind ripples, a dark glistening band where the waves
// have just been, and a few glints from the grains; and on steep ground bare layered rock.
// Away from the camera, where the thick grass carpet has thinned out, grassy ground takes on
// the colour of that grass seen from afar, so no edge shows where the carpet ends.
Shader "Wildhaven/Terrain"
{
    Properties
    {
        _WetColor ("Wet sand tint", Color) = (0.62, 0.55, 0.43, 1)
        _SwardColor ("Grass seen from afar", Color) = (0.33, 0.50, 0.21, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "WildhavenCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _WetColor;
            half4 _SwardColor;
        CBUFFER_END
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 position = input.positionWS;
                half3 normal = normalize(input.normalWS);
                half sand = input.color.a;
                float distanceFade = saturate(1.0 - distance(position, _WorldSpaceCameraPos) / 70.0);

                // Large soft blotches and fine grain, so no stretch of ground is one flat colour.
                half3 blotch = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, position.xz * 0.021).rgb;
                half grain = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, position.xz * 0.9).b;
                half3 albedo = input.color.rgb * lerp(0.86, 1.12, blotch.r) * lerp(0.93, 1.07, grain * distanceFade + 0.5 * (1 - distanceFade));

                // Steep ground is bare rock.
                half rock = (1 - sand) * smoothstep(0.84, 0.64, normal.y);
                half2 relief;
                half3 stone = WildRock(position, relief);
                albedo = lerp(albedo, stone * lerp(0.9, 1.1, grain), rock * 0.9);
                normal = normalize(normal + half3(relief.x, 0, relief.y) * (0.7 * rock));
                // Grass is patchy: lusher in places, drier in others.
                half patches = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, position.xz * 0.11).g;
                albedo *= lerp(1.0, lerp(0.84, 1.14, patches), (1 - sand) * (1 - rock));

                // Grass seen from afar: as thick as the ground map says grass grows here, streaked
                // along the wind and coming in over the stretch where the carpet thins out.
                half cover = SAMPLE_TEXTURE2D(_WildGroundMap, sampler_WildGroundMap, (position.xz - _WildGroundMapArea.xy) * _WildGroundMapArea.z).g;
                half afar = smoothstep(_WildCarpetReach.x * 0.35, _WildCarpetReach.y * 0.9, distance(position.xz, _WorldSpaceCameraPos.xz));
                half streaks = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, position.xz * float2(0.37, 0.19)).g;
                half sward = saturate(cover * 1.25) * afar * (1 - sand) * (1 - rock);
                albedo = lerp(albedo, _SwardColor.rgb * lerp(0.8, 1.2, streaks) * lerp(0.9, 1.1, patches), sward * 0.9);

                // Wind ripples in dry sand: wavy parallel ridges, lit as if they had height.
                float warp = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, position.xz * 0.05).g;
                float2 across = normalize(float2(0.8, 0.6));
                float ridge = dot(position.xz, across) * 7.0 + warp * 9.0;
                float rippleAmount = sand * distanceFade * smoothstep(0.35, 0.9, blotch.g + 0.25);
                normal = normalize(normal + half3(across.x, 0, across.y) * (cos(ridge) * 0.22 * rippleAmount));

                // Wet band: the sand the last wave reached, a little above the still waterline.
                float lap = sin(_Time.y * 0.7 + position.x * 0.045 + position.z * 0.03) * 0.07;
                half wet = sand * smoothstep(0.42 + lap, 0.06 + lap, position.y);
                albedo = lerp(albedo, albedo * _WetColor.rgb, wet);

                Light sun;
                half3 light = WildLight(normal, position, sun);
                half3 color = albedo * light;

                float3 toEye = normalize(GetWorldSpaceViewDir(position));
                float3 halfway = normalize(sun.direction + toEye);
                half highlight = pow(saturate(dot(normal, halfway)), 48.0);
                // Wet sand shines and mirrors a little sky; dry sand only glints grain by grain.
                color += sun.color * sun.shadowAttenuation * highlight * (wet * 0.55 + sand * (1 - wet) * step(0.93, grain) * 0.5 * distanceFade);
                half fresnel = pow(1.0 - saturate(dot(normal, toEye)), 4.0);
                color = lerp(color, WildSky(reflect(-toEye, normal)), wet * fresnel * 0.45);

                return half4(MixFog(color, input.fogFactor), 1);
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

            float3 _LightDirection;
            float3 _LightPosition;

            float4 Vertex(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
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

            float4 Vertex(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Fragment(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
