// Deferred lighting: sun with cascaded shadows, image based ambient, local lights,
// ambient occlusion, screen-space reflections and atmosphere.
#include "Common.fxh"

float3 CameraPos;
float3 CameraForward;
float3 RayTL, RayDX, RayDY;          // world ray per unit of view depth across the screen
float4x4 ViewProj;
float2 TexelSize;
float4x4 ShadowMatrix0, ShadowMatrix1, ShadowMatrix2;
float3 CascadeSplits;
float ShadowTexel;
float FogDensity;
float FogHeight;
float FarDepth;
float EnvMips;
float Lightning;

Texture2D GAlbedo, GNormal, GEmissive, GDepth, Shadow0, Shadow1, Shadow2, Occlusion, SceneColor;
TextureCube EnvMap;

#define POINT(name, tex) sampler name = sampler_state { Texture = <tex>; Filter = POINT; AddressU = Clamp; AddressV = Clamp; }
#define LINEAR(name, tex) sampler name = sampler_state { Texture = <tex>; Filter = LINEAR; AddressU = Clamp; AddressV = Clamp; }
POINT(AlbedoS, GAlbedo);
POINT(NormalS, GNormal);
POINT(EmissiveS, GEmissive);
POINT(DepthS, GDepth);
POINT(Shadow0S, Shadow0);
POINT(Shadow1S, Shadow1);
POINT(Shadow2S, Shadow2);
LINEAR(OcclusionS, Occlusion);
LINEAR(SceneS, SceneColor);
samplerCUBE EnvS = sampler_state { Texture = <EnvMap>; Filter = LINEAR; AddressU = Clamp; AddressV = Clamp; };

struct VSOut { float4 Position : SV_POSITION; float2 UV : TEXCOORD0; };

VSOut QuadVS(float4 position : POSITION0, float2 uv : TEXCOORD0)
{
    VSOut o;
    o.Position = float4(position.xy, 0, 1);
    o.UV = uv;
    return o;
}

float Depth(float2 uv) { float z = GDepth.SampleLevel(DepthS, uv, 0).r; return z <= 0 ? 100000 : z; }
float3 Ray(float2 uv) { return RayTL + RayDX * uv.x + RayDY * uv.y; }
float3 WorldAt(float2 uv, float z) { return CameraPos + Ray(uv) * z; }

// ------------------------------------------------------------------ shadows
float Pcf(Texture2D map, sampler s, float3 p, float bias)
{
    float2 texel = p.xy / ShadowTexel - 0.5;
    float2 f = frac(texel);
    float2 basePos = (floor(texel) + 0.5) * ShadowTexel;
    float sum = 0;
    [unroll] for (int y = -1; y <= 2; y++)
    [unroll] for (int x = -1; x <= 2; x++)
    {
        float lit = map.SampleLevel(s, basePos + float2(x, y) * ShadowTexel, 0).r + bias >= p.z ? 1 : 0;
        float wx = x == -1 ? 1 - f.x : (x == 2 ? f.x : 1);
        float wy = y == -1 ? 1 - f.y : (y == 2 ? f.y : 1);
        sum += lit * wx * wy;
    }
    return sum / 9.0;
}

float3 ToShadow(float3 wp, float4x4 m)
{
    float4 c = mul(float4(wp, 1), m);
    return float3(c.x * 0.5 + 0.5, 0.5 - c.y * 0.5, c.z);
}

float SunShadow(float3 wp, float3 n, float z)
{
    if (z < CascadeSplits.x) return Pcf(Shadow0, Shadow0S, ToShadow(wp + n * 0.05, ShadowMatrix0), 0.0006);
    if (z < CascadeSplits.y) return Pcf(Shadow1, Shadow1S, ToShadow(wp + n * 0.14, ShadowMatrix1), 0.0008);
    if (z < CascadeSplits.z) return Pcf(Shadow2, Shadow2S, ToShadow(wp + n * 0.55, ShadowMatrix2), 0.0012);
    return 1;
}

// ------------------------------------------------------------------ BRDF
float3 Brdf(float3 albedo, float metal, float rough, float3 n, float3 v, float3 l, float3 light)
{
    float ndl = saturate(dot(n, l));
    if (ndl <= 0) return 0;
    float3 h = normalize(v + l);
    float ndv = max(dot(n, v), 1e-3), ndh = saturate(dot(n, h)), vdh = saturate(dot(v, h));
    float a = max(rough * rough, 0.012);
    float d = ndh * ndh * (a * a - 1) + 1;
    float D = a * a / (PI * d * d);
    float k = a * 0.5;
    float G = 0.25 / ((ndv * (1 - k) + k) * (ndl * (1 - k) + k));
    float3 f0 = lerp(0.04, albedo, metal);
    float3 F = f0 + (1 - f0) * pow(1 - vdh, 5);
    float3 diffuse = albedo * (1 - metal) * (1 - F) / PI;
    return (diffuse + min(D * G, 60) * F) * light * ndl * PI;
}

float3 ApplyFog(float3 col, float3 ray, float dist)
{
    float3 d = normalize(ray);
    float h0 = max(CameraPos.y, 0);
    float dy = d.y * dist;
    float slope = abs(dy) > 0.01 ? (1 - exp(-dy / FogHeight)) / (dy / FogHeight) : 1;
    float amount = 1 - exp(-FogDensity * dist * exp(-h0 / FogHeight) * max(slope, 0));
    float3 fogCol = lerp(SkyHorizon * 0.92, SunColor * 0.42, pow(saturate(dot(d, SunDirection)), 6) * (1 - Night));
    return lerp(col, fogCol, saturate(amount));
}

// ------------------------------------------------------------------ main lighting pass
float4 SunPS(VSOut i) : SV_TARGET0
{
    float z = Depth(i.UV);
    float3 ray = Ray(i.UV);
    if (z >= FarDepth)
    {
        float3 sky = SkyColor(normalize(ray), true);
        sky += Lightning * float3(0.5, 0.55, 0.75);
        return float4(sky, 1);
    }
    float3 wp = CameraPos + ray * z;
    float4 al = GAlbedo.SampleLevel(AlbedoS, i.UV, 0);
    float4 nr = GNormal.SampleLevel(NormalS, i.UV, 0);
    float4 em = GEmissive.SampleLevel(EmissiveS, i.UV, 0);
    float3 albedo = pow(al.rgb, 2.2);
    float3 n = normalize(nr.xyz);
    float rough = nr.a, metal = em.a;
    float3 v = normalize(CameraPos - wp);
    float ao = al.a * Occlusion.SampleLevel(OcclusionS, i.UV, 0).r;

    float shadow = SunShadow(wp, n, z);
    float3 col = Brdf(albedo, metal, rough, n, v, SunDirection, SunColor) * shadow;

    // Ambient: sky irradiance above, warm ground bounce below.
    float3 irradiance = lerp(GroundBounce, (SkyZenith + SkyHorizon) * 0.55, n.y * 0.5 + 0.5);
    irradiance += SunColor * 0.05 * saturate(0.6 - dot(n, SunDirection) * 0.4);
    irradiance += Lightning * 0.6;
    col += albedo * (1 - metal) * irradiance * ao;

    float3 refl = reflect(-v, n);
    float ndv = saturate(dot(n, v));
    float3 f0 = lerp(0.04, albedo, metal);
    float3 F = f0 + (max(1 - rough, f0) - f0) * pow(1 - ndv, 5);
    float3 env = texCUBElod(EnvS, float4(refl, rough * EnvMips)).rgb;
    // Street canyons occlude reflections that point downwards or graze the ground.
    float horizon = saturate(refl.y * 4 + 0.7);
    col += env * F * ao * lerp(0.35, 1.0, horizon) * (1 - rough * 0.55);

    col += em.rgb * 3.0;
    col = ApplyFog(col, ray, z * length(ray));
    return float4(col, 1);
}

// ------------------------------------------------------------------ street lamps and headlights
struct LightIn
{
    float3 Corner : POSITION0;       // NDC corner of the light's screen rectangle
    float4 PosRadius : TEXCOORD0;
    float4 Color : TEXCOORD1;
    float4 DirCone : TEXCOORD2;      // xyz direction, w cosine of the outer cone (-1 for point)
};
struct LightOut
{
    float4 Position : SV_POSITION;
    float4 Clip : TEXCOORD3;
    float4 PosRadius : TEXCOORD0;
    float4 Color : TEXCOORD1;
    float4 DirCone : TEXCOORD2;
};

LightOut LightVS(LightIn i)
{
    LightOut o;
    o.Position = float4(i.Corner.xy, 0, 1);
    o.Clip = o.Position;
    o.PosRadius = i.PosRadius;
    o.Color = i.Color;
    o.DirCone = i.DirCone;
    return o;
}

float4 LightPS(LightOut i) : SV_TARGET0
{
    float2 uv = float2(i.Clip.x * 0.5 + 0.5, 0.5 - i.Clip.y * 0.5);
    float z = Depth(uv);
    if (z >= FarDepth) discard;
    float3 wp = WorldAt(uv, z);
    float3 to = i.PosRadius.xyz - wp;
    float dist = length(to);
    float radius = i.PosRadius.w;
    if (dist > radius) discard;
    float3 l = to / dist;
    float window = saturate(1 - pow(dist / radius, 4));
    float att = window * window / (1 + dist * dist * 0.06);
    if (i.DirCone.w > -0.99)
        att *= smoothstep(i.DirCone.w, lerp(i.DirCone.w, 1.0, 0.5), dot(-l, i.DirCone.xyz));
    if (att <= 0) discard;
    float4 al = GAlbedo.SampleLevel(AlbedoS, uv, 0);
    float4 nr = GNormal.SampleLevel(NormalS, uv, 0);
    float metal = GEmissive.SampleLevel(EmissiveS, uv, 0).a;
    float3 n = normalize(nr.xyz);
    float3 v = normalize(CameraPos - wp);
    float3 col = Brdf(pow(al.rgb, 2.2), metal, nr.a, n, v, l, i.Color.rgb * att);
    float fog = exp(-FogDensity * length(wp - CameraPos));
    return float4(col * fog, 0);
}

// ------------------------------------------------------------------ ambient occlusion
float4 OcclusionPS(VSOut i) : SV_TARGET0
{
    float z = Depth(i.UV);
    if (z >= FarDepth || z > 140) return 1;
    float3 wp = WorldAt(i.UV, z);
    float3 n = normalize(GNormal.SampleLevel(NormalS, i.UV, 0).xyz);
    float spin = Hash21(i.UV * 4000 + frac(Time * 7)) * 6.283;
    float occ = 0;
    const int N = 14;
    float radius = 1.1;
    [unroll] for (int k = 0; k < N; k++)
    {
        float a = spin + k * 2.39996;
        float t = (k + 0.5) / N;
        float3 dir = float3(cos(a), sin(a * 1.7), sin(a));
        dir = normalize(dir);
        if (dot(dir, n) < 0) dir = -dir;
        float3 s = wp + n * 0.05 + dir * radius * t;
        float4 c = mul(float4(s, 1), ViewProj);
        float2 uv = float2(c.x / c.w * 0.5 + 0.5, 0.5 - c.y / c.w * 0.5);
        float sz = dot(s - CameraPos, CameraForward);
        float diff = sz - Depth(uv);
        occ += (diff > 0.04 && diff < radius) ? 1 : 0;
    }
    return 1 - occ / N * 0.9;
}

// ------------------------------------------------------------------ screen space reflections
float4 ReflectPS(VSOut i) : SV_TARGET0
{
    float4 base = SceneColor.SampleLevel(SceneS, i.UV, 0);
    float z = Depth(i.UV);
    if (z >= FarDepth) return base;
    float4 nr = GNormal.SampleLevel(NormalS, i.UV, 0);
    float rough = nr.a;
    float metal = GEmissive.SampleLevel(EmissiveS, i.UV, 0).a;
    if (rough > 0.32) return base;
    float3 n = normalize(nr.xyz);
    float3 wp = WorldAt(i.UV, z);
    float3 v = normalize(CameraPos - wp);
    float3 r = reflect(-v, n);
    float step = 0.35 + z * 0.012;
    float3 p = wp + n * 0.08 + r * step * Hash21(i.UV * 3000 + frac(Time * 3));
    float2 hitUv = 0; float found = 0;
    [loop] for (int k = 0; k < 40; k++)
    {
        p += r * step;
        step *= 1.085;
        float4 c = mul(float4(p, 1), ViewProj);
        if (c.w <= 0) break;
        float2 uv = float2(c.x / c.w * 0.5 + 0.5, 0.5 - c.y / c.w * 0.5);
        if (any(uv < 0) || any(uv > 1)) break;
        float pz = dot(p - CameraPos, CameraForward);
        float diff = pz - Depth(uv);
        if (diff > 0 && diff < step * 1.6 + 0.4)
        {
            hitUv = uv; found = 1; break;
        }
    }
    if (found < 0.5) return base;
    float2 e = smoothstep(0, 0.12, hitUv) * (1 - smoothstep(0.88, 1, hitUv));
    float fade = e.x * e.y * saturate((0.32 - rough) * 7);
    float spread = rough * 0.03;
    float3 refl = 0;
    refl += SceneColor.SampleLevel(SceneS, hitUv, 0).rgb * 0.36;
    refl += SceneColor.SampleLevel(SceneS, hitUv + float2(0, spread), 0).rgb * 0.22;
    refl += SceneColor.SampleLevel(SceneS, hitUv - float2(0, spread), 0).rgb * 0.22;
    refl += SceneColor.SampleLevel(SceneS, hitUv + float2(spread * 0.5, spread * 2), 0).rgb * 0.10;
    refl += SceneColor.SampleLevel(SceneS, hitUv - float2(spread * 0.5, spread * 2), 0).rgb * 0.10;
    float3 albedo = pow(GAlbedo.SampleLevel(AlbedoS, i.UV, 0).rgb, 2.2);
    float3 f0 = lerp(0.04, albedo, metal);
    float3 F = f0 + (1 - f0) * pow(1 - saturate(dot(n, v)), 5);
    F = saturate(F * 1.6 + 0.04 * (1 - metal));
    return float4(lerp(base.rgb, base.rgb * (1 - F) + refl * F, fade), 1);
}

#define TECH(name, vs, ps) technique name { pass P0 { VertexShader = compile VS_MODEL vs(); PixelShader = compile PS_MODEL ps(); } }
TECH(Sun, QuadVS, SunPS)
TECH(Lights, LightVS, LightPS)
TECH(Occlude, QuadVS, OcclusionPS)
TECH(Reflect, QuadVS, ReflectPS)
