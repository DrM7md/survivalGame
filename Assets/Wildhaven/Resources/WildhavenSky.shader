// The sky dome: a horizon-to-zenith gradient, the sun, the moon with its markings, stars that
// turn with the night, and a layer of drifting clouds lit by whichever of the two is up.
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

                // The sun and moon circle one axis. Seen along it, the moon and the stars
                // stand still relative to each other, so the stars cross the sky with the moon.
                float3 axis = _WildSkyAxis.xyz;
                float3 moon = _WildMoonDirection.xyz;
                float3 side = cross(axis, moon);
                float3 turned = float3(dot(direction, axis), dot(direction, side), dot(direction, moon));

                // ---- Stars: one possible star per cell, round, each twinkling at its own pace.
                float3 scaled = turned * StarCells;
                float3 cell = floor(scaled);
                float chance = Hash(cell);
                float3 within = frac(scaled) - 0.5 - (float3(Hash(cell + 3.0), Hash(cell + 5.0), Hash(cell + 9.0)) - 0.5) * 0.5;
                float twinkle = 0.72 + 0.28 * sin(_Time.y * (1.5 + chance * 900.0 % 4.0) + chance * 500.0);
                float star = step(0.988, chance) * smoothstep(0.2, 0.0, length(within)) * (0.35 + 0.65 * Hash(cell + 7.0)) * twinkle;
                color += star * 1.6 * night * night * night * saturate(direction.y * 5.0);

                // ---- Sun: a hard disc, a tight glow and a wide soft one.
                float toSun = saturate(dot(direction, _WildSunDirection.xyz));
                float disc = smoothstep(0.99935, 0.9997, toSun);
                float glow = pow(toSun, 180.0) * 0.5 + pow(toSun, 12.0) * 0.14;
                color += _WildSunColor.rgb * (disc * 3.0 + glow);

                // ---- Moon: a disc with dark seas, dimmer towards its edge, and a halo.
                float2 onDisc = turned.xy / MoonRadius;
                float fromCentre = length(onDisc);
                float moonDisc = smoothstep(1.0, 0.94, fromCentre) * step(0.0, turned.z);
                half seas = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, onDisc * 0.12 + 0.31).r;
                half3 moonSurface = half3(0.93, 0.95, 1.0) * lerp(0.5, 1.05, smoothstep(0.38, 0.6, seas)) * sqrt(saturate(1.0 - fromCentre * fromCentre * 0.55));
                // Faint in the evening twilight, full strength once it is dark.
                half moonShows = saturate(night * 1.4 + 0.12);
                color = lerp(color, moonSurface * 1.5, moonDisc * moonShows);
                color += half3(0.55, 0.66, 0.95) * (pow(saturate(turned.z), 90.0) * 0.22 + pow(saturate(turned.z), 9.0) * 0.05) * night;

                // ---- Clouds: a flat layer high above, seen in perspective.
                float2 above = _WorldSpaceCameraPos.xz + direction.xz * (_WildClouds.y / max(direction.y, 0.03));
                half density = WildCloudDensity(above) * smoothstep(0.012, 0.17, direction.y);
                // Looking a little way towards the light: thick cloud there means this bit is in shade.
                half towardsLight = WildCloudDensity(above + _MainLightPosition.xz * 110.0);
                half lit = saturate(1.0 - towardsLight * 0.85 + (1.0 - density) * 0.35);
                half3 cloud = _WildAmbientSky.rgb * 1.25 + _MainLightColor.rgb * (0.22 + 0.62 * lit);
                // Thin edges glow when the sun is right behind them.
                cloud += _WildSunColor.rgb * (pow(toSun, 10.0) * (1.0 - density) * 0.6);
                // Far clouds take on the colour of the haze.
                cloud = lerp(_WildSkyHorizon.rgb, cloud, smoothstep(0.0, 0.3, direction.y));
                color = lerp(color, cloud, density * 0.94);

                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
