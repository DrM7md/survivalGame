// The sky dome: a horizon-to-zenith gradient, the sun and moon, and stars at night. All colours
// come from DayNightLighting, and the horizon colour is also the fog colour, so the far sea and
// the sky meet without a seam.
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

                // Sun: a hard disc, a tight glow and a wide soft one near the horizon.
                float toSun = saturate(dot(direction, _WildSunDirection.xyz));
                float disc = smoothstep(0.9994, 0.9997, toSun);
                float glow = pow(toSun, 180.0) * 0.5 + pow(toSun, 12.0) * 0.14;
                color += _WildSunColor.rgb * (disc * 3.0 + glow);

                half night = _WildSkyZenith.a;
                float toMoon = saturate(dot(direction, _WildMoonDirection.xyz));
                color += half3(0.85, 0.9, 1.0) * (smoothstep(0.9990, 0.9993, toMoon) * 1.6 + pow(toMoon, 60.0) * 0.12) * night;

                // Stars only come out once it is properly dark.
                float3 cell = floor(direction * 300.0);
                float star = step(0.9975, Hash(cell)) * (0.4 + 0.6 * Hash(cell + 7.0));
                color += star * night * night * night * saturate(direction.y * 5.0);

                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
