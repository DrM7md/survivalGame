// The survivor: skin, hair and eyes from the character pack's pictures, lit by the same sun,
// moon, cloud shadows, sky light and campfires as the rest of the island (WildLight), with fog.
// The pack's body comes in underwear only, so the clothes are painted here: a worn short-sleeved
// shirt, knee-length shorts with a rolled hem and leather sandals. Where they go is worked out
// from each vertex's place on the body at rest, which the importer stores in TEXCOORD2
// (metres for a 1.81 m man: x across, y up from the soles, z towards the face; see
// CharacterImport). Cloth stands a few millimetres off the skin so it does not hug every muscle.
// _Part: 0 the body, 1 hair (eyebrows, hair, beard), 2 the eyes. Written for URP.
Shader "Wildhaven/Character"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        [Normal] _NormalMap ("Normal map", 2D) = "bump" {}
        _RoughMap ("Roughness", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Part ("0 body, 1 hair, 2 eyes", Float) = 0
        _Shirt ("Shirt", Color) = (0.5, 0.6, 0.65, 1)
        _Shorts ("Shorts", Color) = (0.5, 0.45, 0.35, 1)
        _Leather ("Sandal straps", Color) = (0.35, 0.22, 0.13, 1)
        _Sole ("Sandal soles", Color) = (0.17, 0.14, 0.12, 1)
        _Dirt ("Dirt", Color) = (0.36, 0.29, 0.21, 1)
        // x = shirt hem height, y = how far along the arm the sleeves reach, z = shorts hem height, w = how dirty
        _Cut ("Cut", Vector) = (0.97, 0.37, 0.47, 0.5)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "WildhavenCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Tint;
            half4 _Shirt;
            half4 _Shorts;
            half4 _Leather;
            half4 _Sole;
            half4 _Dirt;
            float4 _Cut;
            half _Part;
        CBUFFER_END
        TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
        TEXTURE2D(_NormalMap);  SAMPLER(sampler_NormalMap);
        TEXTURE2D(_RoughMap);   SAMPLER(sampler_RoughMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            float2 uv : TEXCOORD0;
            float4 rest : TEXCOORD2;
        };

        // Where the garments are on a body at rest: x = shirt, y = shorts, z = sandals (0..1).
        // Hard-edged and cheap, for the vertex stage; the fragment stage adds frayed hems.
        half3 Garments(float3 rest, float wobble)
        {
            float across = abs(rest.x);
            float y = rest.y;
            // The neck stands in a ring; the shirt stops just below it and opens in a short,
            // modest V at the front: a buttoned-up work shirt, not one open down the chest.
            float neckRing = length(rest.xz - float2(0.0, -0.03));
            float collar = (y < 1.49 || (neckRing > 0.08 && y < 1.56)) ? 1.0 : 0.0;
            float vDepth = saturate((1.5 - y) / 0.035);
            float vee = (rest.z > 0.0 && across < 0.03 * (1.0 - vDepth) && y < 1.515) ? 0.0 : 1.0;
            // At rest the arms reach out sideways, so the distance across is the distance along the arm.
            float sleeve = across < _Cut.y + wobble * 0.012 ? 1.0 : 0.0;
            float shirt = step(_Cut.x + wobble * 0.012, y) * collar * vee * sleeve * step(y, 1.6);
            float shorts = step(_Cut.z + wobble * 0.01, y) * step(y, 1.12) * step(across, 0.3);
            float sandals = step(y, 0.13) * step(across, 0.3);
            return half3(shirt, shorts * (1.0 - shirt), sandals);
        }

        // How much the pack's bodybuilder is slimmed towards an ordinary man, in metres pulled
        // in along the surface: most on the upper arms and shoulders, a little on the chest.
        float Slimming(float3 rest)
        {
            float across = abs(rest.x);
            float y = rest.y;
            float arms = smoothstep(0.15, 0.2, across) * (1.0 - smoothstep(0.42, 0.5, across)) * smoothstep(1.2, 1.3, y) * step(y, 1.62);
            float chest = (1.0 - smoothstep(0.12, 0.19, across)) * smoothstep(1.12, 1.22, y) * (1.0 - smoothstep(1.4, 1.46, y)) * smoothstep(0.02, 0.07, rest.z);
            return arms * 0.011 + chest * 0.008;
        }

        // The vertex in object space, slimmed a little, cloth lifted off the skin and sandal soles
        // thickened. Every pass uses this.
        float3 Dressed(Attributes input)
        {
            float3 position = input.positionOS.xyz;
            if (_Part < 0.5)
            {
                half3 worn = Garments(input.rest.xyz, 0.0);
                float sole = worn.z * (1.0 - smoothstep(0.015, 0.025, input.rest.y));
                position += input.normalOS * (worn.x * 0.016 + worn.y * 0.013 + worn.z * 0.004 + sole * 0.006 - Slimming(input.rest.xyz));
            }
            return position;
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float3 rest : TEXCOORD4;
                half fogFactor : TEXCOORD5;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(Dressed(input));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.normalWS = normals.normalWS;
                output.tangentWS = half4(normals.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = input.uv;
                output.rest = input.rest.xyz;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // A fine woven grain on cloth, faded out where it would shimmer in the distance.
            half Weave(float3 rest, float threadsPerMetre)
            {
                float2 uv = float2(rest.x + rest.z * 0.7, rest.y) * threadsPerMetre;
                float fade = saturate(1.0 - max(fwidth(uv.x), fwidth(uv.y)) * 0.9);
                return 1.0 + (sin(uv.x * 6.2831853) * sin(uv.y * 6.2831853)) * 0.06 * fade;
            }

            // A thin darker line where two panels of cloth are stitched, distance in metres.
            // A zero width means no seam there.
            half Seam(float distanceToSeam, float width)
            {
                return 1.0 - 0.28 * step(1e-5, width) * (1.0 - smoothstep(0.0, max(width, 1e-5), abs(distanceToSeam)));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 rest = input.rest;
                half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 tangentNormal = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
                half rough = SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, input.uv).r;
                half3 albedo = picture.rgb * _Tint.rgb;
                half shine = (1.0 - rough) * 0.35;
                half bumpiness = 1.0;
                half sheen = 0.0;

                if (_Part < 0.5)
                {
                    // Noise looked up on the body at rest, so wear and dirt stay put as he moves.
                    half3 grain = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, rest.xy * 1.7 + rest.z * 0.9).rgb;
                    half fine = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, rest.xy * 9.0 + rest.zx * 4.0).b;
                    half wobble = grain.g * 2.0 - 1.0;
                    half3 worn = Garments(rest, wobble);
                    float across = abs(rest.x);
                    float y = rest.y;
                    half dirt = saturate((grain.r - 0.5) * 2.2 + (0.6 - y) * 0.5) * _Cut.w;

                    // Sun-browned, weathered skin; a little grime on the legs and feet.
                    albedo *= lerp(1.0, 0.8, saturate((0.45 - y) * 2.5) * _Cut.w);

                    if (worn.x > 0.5)
                    {
                        // The shirt: faded where the sun and wear have been at it, with side and
                        // shoulder seams, a button placket, a turned hem and rolled sleeves.
                        half3 cloth = _Shirt.rgb * lerp(0.86, 1.12, grain.b) * Weave(rest, 260.0);
                        cloth *= Seam(rest.z + 0.01, 0.004 * step(across, 0.2) * step(y, 1.4));
                        cloth *= Seam(y - 1.47, 0.004 * step(0.12, across) * step(across, 0.21));
                        cloth *= Seam(across - 0.205, 0.004 * step(1.3, y));
                        half front = step(0.0, rest.z);
                        cloth *= lerp(1.0, Seam(rest.x - 0.012, 0.0035), front * step(y, 1.42));
                        half button = front * step(y, 1.4) * step(abs(rest.x), 0.022) * (1.0 - smoothstep(0.004, 0.007, length(float2(rest.x, frac(y / 0.085) * 0.085 - 0.04))));
                        cloth = lerp(cloth, half3(0.78, 0.74, 0.66), button);
                        half hem = 1.0 - smoothstep(0.0, 0.022, y - (_Cut.x + wobble * 0.012));
                        half cuff = 1.0 - smoothstep(0.0, 0.03, (_Cut.y + wobble * 0.012) - across);
                        cloth *= 1.0 - 0.18 * max(hem, cuff * step(1.3, y));
                        // Sweat and grime gather low on the shirt and under the arms.
                        cloth = lerp(cloth, cloth * _Dirt.rgb * 2.2, saturate(dirt * 0.6 + hem * 0.25));
                        albedo = cloth;
                        bumpiness = 0.07;
                        shine = 0.02;
                        sheen = 0.06;
                    }
                    else if (worn.y > 0.5)
                    {
                        // The shorts: sturdy twill, a waistband, side seams and a rolled-up hem.
                        half3 cloth = _Shorts.rgb * lerp(0.85, 1.1, grain.b) * Weave(rest, 330.0) * lerp(0.94, 1.04, fine);
                        cloth *= Seam(rest.z + 0.015, 0.004 * step(0.06, across));
                        cloth *= Seam(rest.x, 0.004 * step(y, 0.92) * step(0.8, y) * step(0.0, rest.z));
                        half roll = 1.0 - smoothstep(0.035, 0.045, y - (_Cut.z + wobble * 0.01));
                        half fold = abs(frac((y - _Cut.z) / 0.02) - 0.5) * 2.0;
                        cloth *= lerp(1.0, lerp(0.82, 1.08, fold), roll);
                        cloth = lerp(cloth, cloth * _Dirt.rgb * 2.4, saturate(dirt * 0.9 + roll * 0.2));
                        albedo = cloth;
                        bumpiness = 0.2;
                        shine = 0.02;
                        sheen = 0.04;
                    }
                    else if (worn.z > 0.5)
                    {
                        // Leather sandals: a thick sole, a broad strap across the instep, a thong
                        // strap from between the toes and a strap around the heel. The leather is a
                        // sun-bleached tan, lighter than his skin, so the sandals read from afar.
                        float side = rest.x - sign(rest.x) * 0.114;
                        half sole = step(y, 0.022);
                        half instep = step(-0.015, rest.z) * step(rest.z, 0.06) * step(y, 0.115);
                        half heel = step(0.045, y) * step(y, 0.08) * step(rest.z, -0.02);
                        // The thong runs from the big toe back to the instep strap on either side.
                        half thong = step(abs(abs(side) - (0.11 - rest.z) * 0.32), 0.009) * step(0.055, rest.z) * step(rest.z, 0.12) * step(y, 0.075);
                        half strap = saturate(instep + heel + thong) * (1.0 - sole);
                        // A darker stitched edge along every strap.
                        half edge = saturate(step(abs(rest.z + 0.015), 0.004) + step(abs(rest.z - 0.06), 0.004)) * instep;
                        half3 leather = _Leather.rgb * lerp(0.82, 1.12, grain.b) * lerp(0.92, 1.05, fine) * (1.0 - 0.35 * edge);
                        albedo = lerp(albedo * lerp(1.0, 0.82, _Cut.w), leather, strap);
                        albedo = lerp(albedo, _Sole.rgb * lerp(0.85, 1.1, fine), sole);
                        bumpiness = lerp(1.0, 0.2, max(strap, sole));
                        shine = lerp(shine, 0.1, strap);
                    }
                }
                else if (_Part < 1.5)
                {
                    shine = 0.12;
                }
                else
                {
                    shine = 0.9;
                }

                half3 bumped = TransformTangentToWorld(tangentNormal * half3(bumpiness, bumpiness, 1.0), half3x3(input.tangentWS.xyz, cross(input.normalWS, input.tangentWS.xyz) * input.tangentWS.w, input.normalWS));
                half3 normal = normalize(bumped + half3(0, 1e-4, 0));

                Light sun;
                half3 light = WildLight(normal, input.positionWS, sun);
                half3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half3 lit = albedo * light;
                // A soft highlight where skin, eyes and leather catch the sun or the moon.
                half3 halfway = normalize(sun.direction + view);
                half power = lerp(12.0, 90.0, shine);
                lit += sun.color * (pow(saturate(dot(normal, halfway)), power) * shine * 0.6 * sun.shadowAttenuation * saturate(dot(normal, sun.direction) * 4.0));
                // Cloth glows faintly at its edges in the sky light.
                lit += WildAmbient(normal) * albedo * (pow(1.0 - saturate(dot(normal, view)), 3.0) * sheen * 4.0);

                return half4(MixFog(lit, input.fogFactor), 1);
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

            float4 Vertex(Attributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(Dressed(input));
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

            float4 Vertex(Attributes input) : SV_POSITION
            {
                return TransformWorldToHClip(TransformObjectToWorld(Dressed(input)));
            }

            half4 Fragment(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
