// The see-through preview of a piece about to be built: one flat colour (green where it may
// stand, red where it may not), a little brighter along its outline and on its upward faces so
// its shape still reads. Unlit, so it shows at night too. Written for URP.
Shader "Wildhaven/Ghost"
{
    Properties
    {
        [MainColor] _Color ("Color", Color) = (0.4, 1, 0.5, 0.45)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(positionWS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS + half3(0, 1e-4, 0));
                half facing = saturate(dot(normal, normalize(input.viewWS)));
                half rim = 1.0 - facing;
                half shade = 0.75 + 0.25 * normal.y;
                return half4(_Color.rgb * shade + rim * 0.25, saturate(_Color.a + rim * 0.35));
            }
            ENDHLSL
        }
    }
}
