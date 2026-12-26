// Shared constants and helpers for the Racing Street! 2 shaders.
#define VS_MODEL vs_5_0
#define PS_MODEL ps_5_0
static const float PI = 3.14159265;

float3 SunDirection;      // towards the sun (or moon)
float3 SunColor;
float3 SkyZenith;
float3 SkyHorizon;
float3 GroundBounce;
float CloudCover;
float Night;              // 0 day .. 1 night
float Time;

float Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float Noise2(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float a = Hash21(i), b = Hash21(i + float2(1, 0));
    float c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float Fbm(float2 p)
{
    float v = 0, a = 0.5;
    [unroll] for (int i = 0; i < 5; i++)
    {
        v += a * Noise2(p);
        p = p * 2.03 + 17.1;
        a *= 0.5;
    }
    return v;
}

// Physically motivated analytic sky: gradient, sun halo, clouds, stars and city glow.
float3 SkyColor(float3 d, bool withSun)
{
    float up = saturate(d.y);
    float3 col = lerp(SkyHorizon, SkyZenith, pow(up, 0.45));
    float sd = saturate(dot(d, SunDirection));
    // Mie scattering around the sun, strongest near the horizon.
    col += SunColor * (pow(sd, 8) * 0.10 + pow(sd, 64) * 0.22) * (1 - 0.6 * up) * (1 - Night * 0.8);
    if (Night > 0.5)
    {
        float2 st = d.xz / (abs(d.y) + 0.25) * 190;
        float star = step(0.9965, Hash21(floor(st))) * saturate(d.y * 3);
        col += star * (0.5 + 0.5 * sin(Time * 2 + Hash21(floor(st) + 7) * 40)) * 0.55 * (1 - CloudCover);
        col += float3(0.10, 0.055, 0.025) * pow(1 - up, 6); // sodium glow of the city
    }
    if (d.y > 0.0)
    {
        float2 cp = d.xz / (d.y + 0.12) * 1.35 + float2(Time * 0.006, Time * 0.002);
        float base = Fbm(cp);
        float cov = smoothstep(1.02 - CloudCover, 1.32 - CloudCover, base + Fbm(cp * 3.1) * 0.35);
        float thick = smoothstep(0.35, 0.85, base);
        float towardSun = Fbm(cp + SunDirection.xz * 0.12);
        float lit = saturate((base - towardSun) * 3 + 0.55);
        float3 cloud = lerp(SkyHorizon * 0.65 + SkyZenith * 0.25,
                            SunColor * 0.33 + SkyHorizon * 0.8, lit * (1 - thick * 0.6));
        cloud += SunColor * pow(sd, 12) * 0.5 * (1 - thick);
        col = lerp(col, cloud, cov * saturate(d.y * 5));
    }
    else
    {
        col = lerp(col, GroundBounce, saturate(-d.y * 6));
    }
    if (withSun)
    {
        float disc = smoothstep(0.99985, 0.99993, dot(d, SunDirection));
        col += SunColor * disc * (Night > 0.5 ? 2.2 : 18.0) * (1 - CloudCover * 0.85);
    }
    return col;
}
