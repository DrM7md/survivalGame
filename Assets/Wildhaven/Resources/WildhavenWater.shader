// The sea. It is drawn after the land, and reads what is already on screen behind it (colour
// and depth), which is what makes it look like water rather than a blue sheet:
//  - you see the seabed through it, bent by the ripples and dancing with caustics;
//  - light is absorbed with distance travelled through the water, red first, so shallows over
//    sand come out turquoise and deep water dark blue without any colours being painted in;
//  - the surface reflects the sky and its clouds, more strongly at grazing angles, and glitters
//    towards the sun or the moon;
//  - foam gathers where the water is thin against the shore and rides in on the surf.
// Each vertex also carries the depth of the seabed under it (uv.x), used to calm the waves in
// the shallows and to time the surf.
Shader "Wildhaven/Water"
{
    Properties
    {
        _Scatter ("Colour of light scattered back by deep water", Color) = (0.03, 0.28, 0.36, 1)
        _Absorption ("Light lost per metre (r, g, b)", Vector) = (0.42, 0.085, 0.06, 0)
        _Foam ("Foam colour", Color) = (1, 1, 1, 1)
        _RippleStrength ("Ripple strength", Float) = 0.22
        _Refraction ("Refraction strength", Float) = 0.035
        _SurfDepth ("Depth where surf lines start", Float) = 2.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "WildhavenCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Scatter;
                float4 _Absorption;
                half4 _Foam;
                float _RippleStrength;
                float _Refraction;
                float _SurfDepth;
            CBUFFER_END

            // Phones reflect the clouds without their self-shadowing, which saves two texture reads a pixel.
            #if defined(SHADER_API_MOBILE)
            static const bool ShadedCloudReflection = false;
            #else
            static const bool ShadedCloudReflection = true;
            #endif

            // Set by Sea: per wave xy = direction, z = steepness, w = wavelength in metres.
            float4 _WildWaveA;
            float4 _WildWaveB;
            float4 _WildWaveC;
            float4 _WildWaveD;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                // xy = where this point of water rests, z = seabed depth there, w = distance from the eye.
                float4 restAndDepths : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            // One Gerstner wave: points move in circles, which gives sharper crests than a sine.
            // Adds its movement to offset and its tilt to the two surface tangents.
            void AddWave(float4 wave, float2 at, float calm, inout float3 offset, inout float3 alongX, inout float3 alongZ)
            {
                float number = 6.2831853 / wave.w;
                float speed = sqrt(9.8 / number);
                float2 direction = normalize(wave.xy);
                float phase = number * (dot(direction, at) - speed * _Time.y);
                float steepness = wave.z * calm;
                float amplitude = steepness / number;
                float sine = sin(phase), cosine = cos(phase);

                offset += float3(direction.x * amplitude * cosine, amplitude * sine, direction.y * amplitude * cosine);
                alongX += float3(-direction.x * direction.x * steepness * sine, direction.x * steepness * cosine, -direction.x * direction.y * steepness * sine);
                alongZ += float3(-direction.x * direction.y * steepness * sine, direction.y * steepness * cosine, -direction.y * direction.y * steepness * sine);
            }

            void Waves(float2 at, float seabedDepth, out float3 offset, out float3 normal)
            {
                // Waves are full size in open water and shrink to a gentle lap at the beach.
                float calm = lerp(0.16, 1.0, saturate(seabedDepth / 6.0));
                offset = 0;
                float3 alongX = float3(1, 0, 0), alongZ = float3(0, 0, 1);
                AddWave(_WildWaveA, at, calm, offset, alongX, alongZ);
                AddWave(_WildWaveB, at, calm, offset, alongX, alongZ);
                AddWave(_WildWaveC, at, calm, offset, alongX, alongZ);
                AddWave(_WildWaveD, at, calm, offset, alongX, alongZ);
                normal = normalize(cross(alongZ, alongX));
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 rest = TransformObjectToWorld(input.positionOS.xyz);
                float3 offset, normal;
                Waves(rest.xz, input.uv.x, offset, normal);

                output.positionWS = rest + offset;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.restAndDepths = float4(rest.xz, input.uv.x, -TransformWorldToView(output.positionWS).z);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float3 SeabedPosition(float2 screenUV, float rawDepth)
            {
                #if !UNITY_REVERSED_Z
                rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                #endif
                return ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float time = _Time.y;
                float2 rest = input.restAndDepths.xy;
                float seabedDepth = input.restAndDepths.z;
                float eyeDistance = input.restAndDepths.w;

                // ---- Surface shape: the big waves, then two layers of ripples sliding across each other.
                float3 offset, normal;
                Waves(rest, seabedDepth, offset, normal);
                float2 wind = _WildWind.xy;
                float2 rippleA = SAMPLE_TEXTURE2D(_WildWaterNormal, sampler_WildWaterNormal, rest * 0.11 + wind * time * 0.035).rg * 2 - 1;
                float2 rippleB = SAMPLE_TEXTURE2D(_WildWaterNormal, sampler_WildWaterNormal, rest * 0.27 - wind.yx * time * 0.05 + 0.37).rg * 2 - 1;
                // Far away the ripples are smaller than a pixel and would only sparkle, so they fade.
                float rippleFade = saturate(1.0 - eyeDistance / 260.0);
                normal = normalize(normal + float3(rippleA.x + rippleB.x, 0, rippleA.y + rippleB.y) * (_RippleStrength * rippleFade));

                float3 toEye = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1, 1, 1, 1));
                half3 daylight = WildAmbient(half3(0, 1, 0)) + sun.color * sun.shadowAttenuation;

                // ---- What lies behind the surface, seen through it.
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float behind = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams) - eyeDistance;
                float2 bentUV = screenUV + normal.xz * (_Refraction * saturate(behind));
                float bentRaw = SampleSceneDepth(bentUV);
                float bentBehind = LinearEyeDepth(bentRaw, _ZBufferParams) - eyeDistance;
                // Never bend the view onto something that is in front of the water.
                if (bentBehind < 0) { bentUV = screenUV; bentRaw = SampleSceneDepth(screenUV); bentBehind = behind; }
                float throughWater = max(bentBehind, 0);
                float3 seabed = SeabedPosition(bentUV, bentRaw);
                float column = max(input.positionWS.y - seabed.y, 0);

                half3 scene = SampleSceneColor(bentUV);
                // Caustics: bright wandering lines where the waves focus sunlight on the bottom.
                float causticA = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, seabed.xz * 0.16 + wind * time * 0.03).g;
                float causticB = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, seabed.xz * 0.13 - wind.yx * time * 0.025 + 0.5).g;
                float caustic = pow(saturate(1.0 - abs(causticA - causticB) * 5.0), 6.0);
                scene += scene * sun.color * (caustic * 0.42 * saturate(column * 1.5) * exp(-column * 0.35) * sun.shadowAttenuation);

                half3 transmitted = exp(-_Absorption.rgb * throughWater);
                half3 body = scene * transmitted + _Scatter.rgb * daylight * (1 - transmitted);
                // Sunlight glowing through the thin top of a wave.
                body += _Scatter.rgb * sun.color * (saturate(offset.y * 1.4) * 0.35 * saturate(seabedDepth / 4.0));

                // ---- What the surface reflects.
                half fresnel = 0.02 + 0.98 * pow(1.0 - saturate(dot(normal, toEye)), 5.0);
                float3 mirrored = reflect(-toEye, normal);
                mirrored.y = abs(mirrored.y);
                half3 reflection = WildCloudLayer(WildSky(mirrored), input.positionWS, mirrored, ShadedCloudReflection);
                half3 color = lerp(body, reflection, fresnel);
                float3 halfway = normalize(sun.direction + toEye);
                color += sun.color * sun.shadowAttenuation * (pow(saturate(dot(normal, halfway)), 420.0) * 2.2);

                // ---- Foam, broken up by noise so it never forms a clean band.
                float breakup = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, rest * 0.22 + wind * time * 0.02).b;
                float lace = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, rest * 0.07 - wind * time * 0.012).g;
                float shoreline = saturate(1.0 - column / 0.22);
                float wash = saturate(1.0 - column / 0.38) * smoothstep(0.5, 0.68, breakup);
                // Lines of surf rolling in over the shallows, each one fading as it nears the sand.
                float surfPhase = seabedDepth * 4.2 + time * 1.3 + lace * 2.5;
                float surf = smoothstep(0.82, 1.0, sin(surfPhase)) * saturate(1.0 - seabedDepth / _SurfDepth) * step(0.05, seabedDepth) * smoothstep(0.3, 0.6, breakup + lace * 0.4);
                float crest = smoothstep(0.42, 0.62, offset.y) * smoothstep(0.58, 0.8, breakup) * saturate(seabedDepth / 6.0);
                half foam = saturate(max(max(shoreline, wash), max(surf, crest * 0.8)));
                color = lerp(color, _Foam.rgb * daylight * 0.9, foam);

                // The very edge of the water thins out to nothing instead of ending in a hard line.
                half alpha = saturate(column * 14.0 + foam * 0.5) * saturate(behind * 30.0 + 0.2);

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
