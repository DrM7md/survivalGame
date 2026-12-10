// Shared by every Wildhaven shader: the globals the game sets, the wind, the sky and the lighting.
// Include after URP's Core.hlsl and Lighting.hlsl.
#ifndef WILDHAVEN_COMMON_INCLUDED
#define WILDHAVEN_COMMON_INCLUDED

// Set by DayNightLighting. Colours are linear.
half4 _WildAmbientSky;      // light arriving from above
half4 _WildAmbientGround;   // light bounced up from the ground
half4 _WildSkyZenith;       // a = how much night there is (stars)
half4 _WildSkyHorizon;
half4 _WildSunColor;        // rgb * intensity of the sun disc
float4 _WildSunDirection;   // towards the sun
float4 _WildMoonDirection;  // towards the moon
// Set by IslandWorld: xy = direction the wind blows towards, z = strength.
float4 _WildWind;
// Set by DetailTextures. Noise: r coarse, g medium, b fine. Water normal: ripple slopes in rg.
TEXTURE2D(_WildNoise);        SAMPLER(sampler_WildNoise);
TEXTURE2D(_WildWaterNormal);  SAMPLER(sampler_WildWaterNormal);

half3 WildAmbient(half3 normalWS)
{
    return lerp(_WildAmbientGround.rgb, _WildAmbientSky.rgb, normalWS.y * 0.5 + 0.5);
}

// The colour of the sky in a direction, without the sun disc. Used by the sky dome itself and
// by the sea, which reflects it.
half3 WildSky(float3 direction)
{
    return lerp(_WildSkyHorizon.rgb, _WildSkyZenith.rgb, pow(saturate(direction.y), 0.55));
}

// Bends a vertex in the wind. sway.x = how many metres this vertex may move, sway.y = phase,
// so neighbouring leaves do not move in step. Meshes without sway data get 0 and stay still.
float3 WildWind(float3 positionWS, float2 sway)
{
    float time = _Time.y;
    float phase = dot(positionWS.xz, float2(0.13, 0.11)) + sway.y;
    // A slow gust front travelling across the island, then two faster swings on top of it.
    float gust = sin(time * 0.55 + positionWS.x * 0.035 + positionWS.z * 0.027) * 0.5 + 0.5;
    float swing = sin(time * 1.7 + phase) + 0.5 * sin(time * 3.1 + phase * 1.9);
    float amount = sway.x * _WildWind.z * (0.3 + 0.7 * gust) * (0.55 + 0.45 * swing);
    positionWS.xz += _WildWind.xy * amount;
    positionWS.y -= abs(amount) * 0.12;
    return positionWS;
}

// All the light falling on an opaque surface: sky and ground ambient, the sun or moon with its
// shadow, and any campfires. Also hands back the sun for shaders that add their own highlights.
half3 WildLight(half3 normalWS, float3 positionWS, out Light sun)
{
    sun = GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, half4(1, 1, 1, 1));
    // A little wrap keeps faces turned away from the sun from going flat black.
    half facing = saturate(dot(normalWS, sun.direction) * 0.85 + 0.15);
    half3 light = WildAmbient(normalWS) + sun.color * (facing * sun.shadowAttenuation);

    #if defined(_ADDITIONAL_LIGHTS)
    uint lightCount = GetAdditionalLightsCount();
    for (uint index = 0u; index < lightCount; ++index)
    {
        Light extra = GetAdditionalLight(index, positionWS);
        light += extra.color * (extra.distanceAttenuation * saturate(dot(normalWS, extra.direction)));
    }
    #endif
    return light;
}

#endif
