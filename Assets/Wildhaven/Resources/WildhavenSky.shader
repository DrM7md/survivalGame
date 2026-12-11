// The sky dome: a horizon-to-zenith gradient, the sun, the moon with its markings and its
// phases, stars that turn with the night, and a layer of drifting clouds lit by whichever of
// the two is up.
// All colours come from DayNightLighting, and the horizon colour is also the fog colour, so the
// far sea and the sky meet without a seam.
Shader "Wildhaven/Sky"
{
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WildhavenCommon.hlsl"

            // Angular radius of the moon in radians. Larger than life, as the eye remembers it.
            static const float MoonRadius = 0.034;
            static const float StarCells = 210.0;
            // How bright the unlit part of the moon is at night, next to the lit part.
            // Barely there, as in life: the dark side must not show as a disc against the sky.
            static const float Earthshine = 0.0012;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vertex(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.direction = positionOS.xyz;
                return output;
            }

            float Hash(float3 cell)
            {
                return frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half3 color = WildSky(direction);
                half night = _WildSkyZenith.a;

                // The sun and moon circle one axis. The moon is a ball lit by the sun, looked at
                // along its own direction: x and y place a point on its disc, and from them
                // follows which way that point of its surface faces.
                float3 axis = _WildSkyAxis.xyz;
                float3 moon = _WildMoonDirection.xyz;
                float3 moonSide = cross(axis, moon);
                float towardsMoon = dot(direction, moon);
                float2 onDisc = float2(dot(direction, axis), dot(direction, moonSide)) / MoonRadius;
                float fromCentre = length(onDisc);
                float moonDisc = smoothstep(1.0, 0.94, fromCentre) * step(0.0, towardsMoon);
                float3 moonFacing = axis * onDisc.x + moonSide * onDisc.y - moon * sqrt(saturate(1.0 - fromCentre * fromCentre));
                // The part of the disc the sun reaches: a crescent, a half, or all of it.
                half moonLit = smoothstep(-0.03, 0.1, dot(moonFacing, _WildSunDirection.xyz));

                // ---- Stars: one possible star per cell, round, each twinkling at its own pace.
                // They are fixed to the sky opposite the sun, so they wheel overhead through the
                // night while the moon slips a little further back among them every day.
                float3 midnight = -_WildSunDirection.xyz;
                float3 turned = float3(dot(direction, axis), dot(direction, cross(axis, midnight)), dot(direction, midnight));
                float3 scaled = turned * StarCells;
                float3 cell = floor(scaled);
                float chance = Hash(cell);
                float3 within = frac(scaled) - 0.5 - (float3(Hash(cell + 3.0), Hash(cell + 5.0), Hash(cell + 9.0)) - 0.5) * 0.5;
                float twinkle = 0.72 + 0.28 * sin(_Time.y * (1.5 + chance * 900.0 % 4.0) + chance * 500.0);
                float star = step(0.988, chance) * smoothstep(0.2, 0.0, length(within)) * (0.35 + 0.65 * Hash(cell + 7.0)) * twinkle;
                // The moon hides the stars behind it, its dark side included.
                color += star * 1.6 * night * night * night * saturate(direction.y * 5.0) * (1.0 - moonDisc);

                // ---- Sun: a hard disc, a tight glow and a wide soft one.
                float toSun = saturate(dot(direction, _WildSunDirection.xyz));
                float disc = smoothstep(0.99935, 0.9997, toSun);
                float glow = pow(toSun, 180.0) * 0.5 + pow(toSun, 12.0) * 0.14;
                color += _WildSunColor.rgb * (disc * 3.0 + glow);

                // ---- Moon: dark seas on its face, dimmer towards its edge, and a halo.
                half seas = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, onDisc * 0.12 + 0.31).r;
                half3 moonSurface = half3(0.93, 0.95, 1.0) * lerp(0.5, 1.05, smoothstep(0.38, 0.6, seas)) * sqrt(saturate(1.0 - fromCentre * fromCentre * 0.55));
                // Faint in the evening twilight, full strength once it is dark.
                half moonShows = saturate(night * 1.4 + 0.12);
                color = lerp(color, moonSurface * 1.5, moonDisc * moonShows * moonLit);
                // Its dark side is not quite black at night: the Earth lights it faintly.
                color += moonSurface * (Earthshine * moonDisc * (1.0 - moonLit) * night);
                // The halo is as strong as the moon is full.
                color += half3(0.55, 0.66, 0.95) * (pow(saturate(towardsMoon), 90.0) * 0.22 + pow(saturate(towardsMoon), 9.0) * 0.05) * (night * _WildMoonDirection.w);

                return half4(WildCloudLayer(color, _WorldSpaceCameraPos, direction, true), 1);
            }
            ENDHLSL
        }
    }
}
