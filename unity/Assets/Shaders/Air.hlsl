// The air: the colour of the sky in every direction, the haze over far things, the clouds and their shadows.
#ifndef WESTWARD_AIR
#define WESTWARD_AIR
half4 _SkyTop, _SkyLow, _SkyWarm;
/// The lamp by the door, only at night: place and power.
float4 _LampAt;
/// The street lamps of the town: places, how many of them and how bright they burn.
float4 _Lanterns[40]; float _LanternCount, _LanternPower;
half3 Lamp(float3 world, half3 n)
{
    if (world.z > 300)
    {
        half sum = 0;
        if (_LanternPower > 0.01)
            for (int i = 0; i < (int)_LanternCount; i++)
            {
                float3 way = _Lanterns[i].xyz - world; float d2 = dot(way, way); if (d2 > 110) continue;
                sum += _Lanterns[i].w * saturate(dot(n, way) * rsqrt(d2 + 1e-3) * 0.75 + 0.25) / (1 + d2 * 0.16) * saturate(1 - d2 / 110);
            }
        return half3(1, 0.56, 0.24) * sum * _LanternPower;
    }
    float3 to = _LampAt.xyz - world; float far2 = dot(to, to);
    return half3(1, 0.52, 0.2) * _LampAt.w * saturate(dot(n, to) / sqrt(far2 + 1e-3) * 0.7 + 0.3) / (1 + far2 * 0.22) * saturate(1 - far2 / 400);
}

float Hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
float Puff(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}
float Clouds(float2 p) { return Puff(p) * 0.52 + Puff(p * 2.1 + 7) * 0.27 + Puff(p * 4.3 + 3) * 0.14 + Puff(p * 9.1) * 0.07; }

half3 Air(float3 dir, float3 sun)
{
    half up = saturate(dir.y), near = saturate(dot(dir, sun) * 0.5 + 0.5);
    half3 low = lerp(_SkyLow.rgb, _SkyWarm.rgb, pow(near, 5) * 0.85);
    return lerp(low, _SkyTop.rgb, 1 - pow(1 - up, 2.6));
}

/// Far things turn into the colour of the sky behind them.
half3 Haze(half3 c, float3 world, float3 sun)
{
    float3 way = world - _WorldSpaceCameraPos; float far = length(way); way /= far; way.y = max(way.y, 0) * 0.5;
    return lerp(c, Air(way, sun), (1 - exp(-max(0, far - 70 - _WorldSpaceCameraPos.y * 0.6 - max(0, _WorldSpaceCameraPos.y - 45) * 0.9) / 130)) * 0.9);
}

/// Soft shadows of the clouds slide over the land.
half CloudShade(float3 world, float3 sun)
{
    float2 p = world.xz - sun.xz / max(sun.y, 0.25) * world.y;
    return lerp(1, 0.82, smoothstep(0.5, 0.68, Clouds(p / 34 + float2(_Time.y * 0.022, _Time.y * 0.009) + 2.3)));
}
#endif
