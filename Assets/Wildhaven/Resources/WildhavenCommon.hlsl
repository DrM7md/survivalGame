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
float4 _WildMoonDirection;  // towards the moon; w = the share of its face that is lit
float4 _WildSkyAxis;        // the axis the sun and moon circle
// x = how much of the sky is cloud, y = height of the layer (m), z = 1 / size (m), w = drift speed (m/s)
float4 _WildClouds;
// Set by IslandWorld: xy = direction the wind blows towards, z = strength.
float4 _WildWind;
// Set by DetailTextures. Noise: r coarse, g medium, b fine. Water normal: ripple slopes in rg.
TEXTURE2D(_WildNoise);        SAMPLER(sampler_WildNoise);
TEXTURE2D(_WildWaterNormal);  SAMPLER(sampler_WildWaterNormal);
// Set by GrassCarpet. r = height of the ground, g = how thickly grass grows there.
TEXTURE2D(_WildGroundMap);    SAMPLER(sampler_WildGroundMap);
float4 _WildGroundMapArea;  // xy = world position of the map's corner, z = 1 / its width in metres, w = metres per texel
float4 _WildCarpetReach;    // x = distance from the camera where the thick grass starts to thin, y = where it ends
// Set by GroundClearing. r = 1 where something built covers the ground, so no grass shows there.
TEXTURE2D(_WildClearMap);     SAMPLER(sampler_WildClearMap);
float4 _WildClearMapArea;   // xy = world position of the map's corner, z = 1 / its width in metres

// How much cloud there is above a point of the map. The sky draws its clouds from this and
// the ground takes their shadows from it, so the two always agree.
half WildCloudDensity(float2 worldXZ)
{
    float2 uv = (worldXZ + _WildWind.xy * (_Time.y * _WildClouds.w)) * _WildClouds.z;
    half broad = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, uv).r;
    // A finer layer drifting slightly differently makes the shapes churn as they travel.
    half detail = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, uv * 3.1 + _Time.y * 0.0016).g;
    half clear = 1.0 - _WildClouds.x;
    return smoothstep(clear, clear + 0.2, broad * 0.72 + detail * 0.28);
}

// How much direct light gets through the clouds to a point on the ground.
half WildCloudShadow(float3 positionWS, float3 towardsLight)
{
    float2 above = positionWS.xz + towardsLight.xz * (_WildClouds.y / max(towardsLight.y, 0.3));
    return 1.0 - WildCloudDensity(above) * 0.55;
}

half3 WildAmbient(half3 normalWS)
{
    return lerp(_WildAmbientGround.rgb, _WildAmbientSky.rgb, normalWS.y * 0.5 + 0.5);
}

// The colour of the sky in a direction, without the sun disc. Used by the sky dome itself and
// by the sea, which reflects it.
half3 WildSky(float3 direction)
{
    half3 color = lerp(_WildSkyHorizon.rgb, _WildSkyZenith.rgb, pow(saturate(direction.y), 0.55));
    // When the sun is low, the sky on its side burns warmer than the sky opposite.
    float low = saturate(1.0 - abs(_WildSunDirection.y) * 3.5);
    return color + _WildSunColor.rgb * (pow(saturate(dot(direction, _WildSunDirection.xyz)), 5.0) * 0.1 * low);
}

// The cloud layer seen from a point when looking in a direction, laid over whatever is behind
// it (sky, sun, stars). The sky dome draws its clouds with this and the sea reflects them with
// it. selfShadowed spends two more texture reads on shading the clouds by their neighbours.
half3 WildCloudLayer(half3 behind, float3 from, float3 direction, bool selfShadowed)
{
    // A flat layer high above, seen in perspective.
    float2 above = from.xz + direction.xz * (_WildClouds.y / max(direction.y, 0.03));
    half density = WildCloudDensity(above) * smoothstep(0.012, 0.17, direction.y);
    // Looking a little way towards the light: thick cloud there means this bit is in shade.
    half towardsLight = selfShadowed ? WildCloudDensity(above + _MainLightPosition.xz * 110.0) : density;
    half lit = saturate(1.0 - towardsLight * 0.85 + (1.0 - density) * 0.35);
    half3 cloud = _WildAmbientSky.rgb * 1.25 + _MainLightColor.rgb * (0.22 + 0.62 * lit);
    // Thin edges glow when the sun is right behind them.
    cloud += _WildSunColor.rgb * (pow(saturate(dot(direction, _WildSunDirection.xyz)), 10.0) * (1.0 - density) * 0.6);
    // Far clouds take on the colour of the haze.
    cloud = lerp(_WildSkyHorizon.rgb, cloud, smoothstep(0.0, 0.3, direction.y));
    return lerp(behind, cloud, density * 0.94);
}

// How much of the ground at a point is covered by something built, 0 to 1. For vertex shaders.
float WildCleared(float2 worldXZ)
{
    return SAMPLE_TEXTURE2D_LOD(_WildClearMap, sampler_WildClearMap, (worldXZ - _WildClearMapArea.xy) * _WildClearMapArea.z, 0).r;
}

// Which way the ground faces at a point of the map, from the heights in the ground map.
half3 WildGroundNormal(float2 worldXZ)
{
    float2 uv = (worldXZ - _WildGroundMapArea.xy) * _WildGroundMapArea.z;
    float2 step = float2(_WildGroundMapArea.w * _WildGroundMapArea.z, 0);
    float riseX = SAMPLE_TEXTURE2D(_WildGroundMap, sampler_WildGroundMap, uv + step.xy).r - SAMPLE_TEXTURE2D(_WildGroundMap, sampler_WildGroundMap, uv - step.xy).r;
    float riseZ = SAMPLE_TEXTURE2D(_WildGroundMap, sampler_WildGroundMap, uv + step.yx).r - SAMPLE_TEXTURE2D(_WildGroundMap, sampler_WildGroundMap, uv - step.yx).r;
    return normalize(half3(-riseX, 2.0 * _WildGroundMapArea.w, -riseZ));
}

// Bare rock at a point in the world: layers stacked by height, split by darker cracks. The
// mountain's steep faces and the boulders lying on them both take their colour from here, so
// they read as one stone. relief = how the cracks and layers tilt the surface (x, z).
half3 WildRock(float3 position, out half2 relief)
{
    half lumps = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, position.xz * 0.03).r;
    half layers = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, float2(position.y * 0.22 + lumps * 0.9, dot(position.xz, float2(0.013, 0.017)))).g;
    half cracks = SAMPLE_TEXTURE2D(_WildNoise, sampler_WildNoise, position.xz * 0.045 + position.y * 0.03).g;
    relief = half2(cracks, layers) - 0.5;
    return lerp(half3(0.115, 0.105, 0.095), half3(0.30, 0.285, 0.26), layers) * lerp(0.72, 1.12, cracks);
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
    sun.shadowAttenuation *= WildCloudShadow(positionWS, sun.direction);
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
