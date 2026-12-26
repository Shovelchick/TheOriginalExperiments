// G-buffer and shadow-map passes for all opaque geometry.
#include "Common.fxh"

float4x4 World;
float4x4 ViewProj;
float4x4 LightViewProj;
float3 CameraPos;
float3 CameraForward;

float4 Tint;              // rgb multiplies albedo
float Roughness;
float Metallic;
float Emissive;
float Wetness;
float AlphaCut;
float WindStrength;

Texture2D AlbedoMap;      // rgb albedo, a roughness (alpha mask for leaves)
Texture2D NormalMap;
sampler AlbedoSampler = sampler_state { Texture = <AlbedoMap>; Filter = ANISOTROPIC; MaxAnisotropy = 8; AddressU = Wrap; AddressV = Wrap; };
sampler NormalSampler = sampler_state { Texture = <NormalMap>; Filter = ANISOTROPIC; MaxAnisotropy = 8; AddressU = Wrap; AddressV = Wrap; };

struct VSIn
{
    float4 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 UV : TEXCOORD0;
    float2 Data : TEXCOORD1;   // facade: style, seed. road: half width, lanes. leaves: sway weight
    float4 Color : COLOR0;
};

struct VSOut
{
    float4 Position : SV_POSITION;
    float3 WorldPos : TEXCOORD0;
    float3 Normal : TEXCOORD1;
    float2 UV : TEXCOORD2;
    float2 Data : TEXCOORD3;
    float4 Color : COLOR0;
};

struct GBuffer
{
    float4 Albedo : SV_TARGET0;    // rgb, ao
    float4 Normal : SV_TARGET1;    // xyz, roughness
    float4 Emissive : SV_TARGET2;  // rgb, metallic
    float4 Depth : SV_TARGET3;     // view-space depth
};

VSOut MainVS(VSIn i)
{
    VSOut o;
    float4 w = mul(float4(i.Position.xyz, 1), World);
    if (WindStrength > 0)
    {
        float sway = i.Data.x * WindStrength;
        w.x += sin(Time * 1.7 + w.x * 0.21 + w.z * 0.17) * sway + sin(Time * 5.3 + w.y * 3) * sway * 0.25;
        w.z += cos(Time * 1.3 + w.z * 0.19) * sway * 0.7;
    }
    o.WorldPos = w.xyz;
    o.Position = mul(w, ViewProj);
    o.Normal = mul(float4(i.Normal, 0), World).xyz;
    o.UV = i.UV;
    o.Data = i.Data;
    o.Color = i.Color;
    return o;
}

// Tangent frame from screen-space derivatives, so meshes need no tangents.
float3 ApplyNormalMap(float3 n, float3 p, float2 uv, float2 sampleUv, float strength)
{
    float3 dp1 = ddx(p), dp2 = ddy(p);
    float2 duv1 = ddx(uv), duv2 = ddy(uv);
    float3 dp2perp = cross(dp2, n), dp1perp = cross(n, dp1);
    float3 t = dp2perp * duv1.x + dp1perp * duv2.x;
    float3 b = dp2perp * duv1.y + dp1perp * duv2.y;
    float invmax = rsqrt(max(max(dot(t, t), dot(b, b)), 1e-12));
    float3 m = NormalMap.Sample(NormalSampler, sampleUv).xyz * 2 - 1;
    m.xy *= strength;
    return normalize(t * invmax * m.x + b * invmax * m.y + n * m.z);
}

GBuffer Pack(float3 albedo, float ao, float3 n, float rough, float3 emissive, float metal, float3 wp)
{
    GBuffer g;
    g.Albedo = float4(saturate(albedo), ao);
    g.Normal = float4(n, clamp(rough, 0.04, 1));
    g.Emissive = float4(emissive, metal);
    g.Depth = float4(dot(wp - CameraPos, CameraForward), 0, 0, 1);
    return g;
}

// ------------------------------------------------------------------ standard textured surface
GBuffer StandardPS(VSOut i)
{
    float4 tex = AlbedoMap.Sample(AlbedoSampler, i.UV);
    float3 n = normalize(i.Normal);
    n = ApplyNormalMap(n, i.WorldPos, i.UV, i.UV, 1);
    float3 albedo = tex.rgb * Tint.rgb * i.Color.rgb;
    float rough = tex.a * Roughness;
    float wet = Wetness * saturate(normalize(i.Normal).y);
    albedo *= 1 - wet * 0.35;
    rough = lerp(rough, 0.12, wet * 0.8);
    return Pack(albedo, i.Color.a, n, rough, albedo * Emissive, Metallic, i.WorldPos);
}

// Alpha-tested foliage.
GBuffer LeafPS(VSOut i)
{
    float4 tex = AlbedoMap.Sample(AlbedoSampler, i.UV);
    clip(tex.a - 0.45);
    float3 n = normalize(i.Normal);    // canopy normals, deliberately not flipped
    float3 albedo = tex.rgb * Tint.rgb * i.Color.rgb;
    // A little emissive stands in for light passing through the leaves.
    float back = pow(saturate(dot(normalize(i.WorldPos - CameraPos), SunDirection)), 3);
    return Pack(albedo, i.Color.a, n, 0.75, albedo * SunColor * back * 0.06, 0, i.WorldPos);
}

// ------------------------------------------------------------------ building facades
// UV = (metres along the wall, metres above the pavement). Data = (style, seed).
struct Style { float bay; float floorH; float winW; float winH; float ground; float rough; float frame; };

Style GetStyle(int s)
{
    Style st;
    st.bay = 2.6; st.floorH = 3.4; st.winW = 0.46; st.winH = 0.58; st.ground = 4.2; st.rough = 0.85; st.frame = 0.09;
    if (s == 1) { st.bay = 3.0; st.floorH = 3.8; st.winW = 0.50; st.winH = 0.62; st.ground = 6.0; st.rough = 0.7; }  // limestone
    if (s == 2) { st.bay = 1.6; st.floorH = 3.9; st.winW = 0.93; st.winH = 0.82; st.ground = 4.5; st.rough = 0.35; st.frame = 0.035; } // glass tower
    if (s == 3) { st.bay = 2.2; st.floorH = 2.9; st.winW = 0.40; st.winH = 0.52; st.ground = 0.6; st.rough = 0.8; st.frame = 0.11; } // clapboard house
    if (s == 4) { st.bay = 3.4; st.floorH = 3.5; st.winW = 0.78; st.winH = 0.45; st.ground = 4.5; st.rough = 0.8; st.frame = 0.05; } // concrete
    if (s == 5) { st.bay = 2.4; st.floorH = 3.9; st.winW = 0.42; st.winH = 0.66; st.ground = 5.5; st.rough = 0.45; st.frame = 0.08; } // granite
    return st;
}

GBuffer FacadePS(VSOut i)
{
    int s = (int)(i.Data.x + 0.5);
    float seed = round(abs(i.Data.y) * 997) / 997;   // hashes must not vary across a wall
    bool civic = i.Data.y < 0;
    Style st = GetStyle(s);
    float3 n = normalize(i.Normal);
    float2 uv = i.UV;
    float2 texUv = uv / 2.4;
    float4 tex = AlbedoMap.Sample(AlbedoSampler, texUv);
    float3 wall = tex.rgb * i.Color.rgb;
    float rough = st.rough;
    float3 wn = ApplyNormalMap(n, i.WorldPos, uv, texUv, s == 2 ? 0.0 : 0.8);
    float metal = 0;
    float3 emissive = 0;
    float ao = i.Color.a * lerp(0.62, 1.0, saturate(uv.y / 5.0));

    float2 fw = max(fwidth(uv), 1e-4);
    bool isGround = uv.y < st.ground && !civic;
    float bay = isGround && st.ground > 2 ? st.bay * 1.8 : st.bay;
    float floorH = isGround && st.ground > 2 ? st.ground : st.floorH;
    float y = civic ? uv.y : (isGround && st.ground > 2 ? uv.y : uv.y - st.ground);
    float2 cell = float2(uv.x / bay, y / floorH);
    float2 id = floor(cell);
    float2 f = frac(cell);
    float2 half = float2(st.winW, st.winH) * 0.5;
    float2 centre = float2(0.5, 0.48);
    if (isGround && st.ground > 2) { half = float2(0.42, 0.34); centre = float2(0.5, 0.40); }
    float2 d = (abs(f - centre) - half) * float2(bay, floorH);   // metres outside the glass
    float2 aa = fw * 0.75;
    float2 g2 = 1 - smoothstep(-aa, aa, d);
    float glass = g2.x * g2.y;
    float2 fr2 = 1 - smoothstep(-aa, aa, d - st.frame);
    float frameMask = fr2.x * fr2.y - glass;

    // Far away the window grid turns into its average, which avoids shimmer.
    float far = saturate((max(fw.x / bay, fw.y / floorH) - 0.18) * 5);

    float r = Hash21(id + seed * 37.0);
    if (isGround && st.ground > 2) r = Hash21(float2(id.x, 91) + seed * 11);

    float3 frameCol = s == 2 ? float3(0.05, 0.06, 0.07) : (s == 3 ? float3(0.72, 0.70, 0.66) : lerp(float3(0.55, 0.52, 0.47), float3(0.09, 0.08, 0.08), step(0.55, frac(seed * 7.3))));
    // Stone lintel and sill.
    if (s == 0 || s == 5 || s == 1)
    {
        float lintel = (abs(f.x - centre.x) < half.x + 0.05 && f.y > centre.y + half.y && f.y < centre.y + half.y + 0.07) ? 1 : 0;
        float sill = (abs(f.x - centre.x) < half.x + 0.06 && f.y < centre.y - half.y && f.y > centre.y - half.y - 0.045) ? 1 : 0;
        if (!isGround) wall = lerp(wall, float3(0.60, 0.56, 0.48), max(lintel, sill) * (1 - far));
    }
    if (s == 3) wall *= 0.86 + 0.14 * smoothstep(0.0, 0.25, frac(uv.y / 0.19)); // clapboards
    // Belt courses and storefront fascia.
    if (s != 2 && s != 3 && isGround) wall = lerp(wall, float3(0.33, 0.31, 0.29), 0.55);
    if (s != 2 && s != 3 && abs(uv.y - st.ground) < 0.28) wall = float3(0.55, 0.51, 0.44);

    // Interior mapping: trace the view ray into a box room behind the window.
    float3 T = normalize(cross(float3(0, 1, 0), n));
    float3 view = normalize(i.WorldPos - CameraPos);
    float3 rd = float3(dot(view, T), view.y, max(dot(view, -n), 0.02));
    float3 room = float3(bay, floorH, 4.0);
    float3 ro = float3(f.x * room.x, f.y * room.y, 0);
    float3 tMax = ((step(0, rd) * room) - ro) / (rd + 1e-5);
    float t = min(min(tMax.x, tMax.y), tMax.z);
    float3 hit = ro + rd * t;
    float surf = t == tMax.y ? (rd.y > 0 ? 1.25 : 0.45) : (t == tMax.z ? 0.85 : 0.65);
    float3 warm = lerp(float3(1.0, 0.66, 0.34), float3(0.75, 0.86, 1.0), step(0.72, frac(r * 13.7)));
    float furn = 1 - 0.55 * step(hit.y, room.y * 0.32) * step(0.5, Noise2(hit.xz * 1.7 + id * 3));
    float3 interior = warm * surf * furn * (0.75 + 0.25 * Noise2(hit.xy * 2 + id));
    float blind = step(1 - frac(r * 5.1) * 0.7, (f.y - (centre.y - half.y)) / (half.y * 2));
    if (!(isGround && st.ground > 2)) interior = lerp(interior, warm * 0.7, blind);
    float litChance = civic ? 0.16 : (isGround ? 0.85 : (s == 2 ? 0.34 : 0.42));
    float lit = step(1 - litChance, frac(r * 3.17)) * saturate(Night * 1.3 - 0.12);
    float3 roomLight = interior * lit * (isGround ? 1.5 : 0.85);
    float3 roomAverage = warm * litChance * saturate(Night * 1.3 - 0.12) * 0.55;

    float3 glassAlbedo = s == 2 ? i.Color.rgb * 0.45 : float3(0.035, 0.045, 0.055) + interior * 0.035 * (1 - Night);
    float glassRough = 0.06 + 0.05 * frac(r * 9);
    float3 gn = normalize(n + T * (frac(r * 17) - 0.5) * 0.035 + float3(0, (frac(r * 23) - 0.5) * 0.035, 0));

    float coverage = glass;
    float avgCover = st.winW * st.winH;
    coverage = lerp(coverage, avgCover, far);
    frameMask *= 1 - far;

    float3 albedo = lerp(wall, frameCol, frameMask);
    albedo = lerp(albedo, glassAlbedo, coverage);
    rough = lerp(rough, glassRough, coverage);
    metal = coverage * (s == 2 ? 0.85 : 0.45);
    float3 outN = normalize(lerp(wn, gn, coverage));
    emissive = lerp(roomLight * glass, roomAverage * avgCover, far);

    // Awnings and shop signs on street level.
    if (isGround && st.ground > 3 && s != 2 && f.x > 0.06 && f.x < 0.94 && uv.y > st.ground * 0.76 && uv.y < st.ground * 0.9)
    {
        float h = Hash21(float2(id.x, seed * 57));
        float3 sign = 0.5 + 0.5 * cos(6.283 * (h + float3(0, 0.33, 0.67)));
        albedo = sign * 0.22; rough = 0.6; metal = 0; outN = n;
        float letters = step(0.45, Noise2(float2(uv.x * 5.5, uv.y * 9))) * step(abs(uv.y - st.ground * 0.83), 0.17) * step(abs(f.x - 0.5), 0.3);
        albedo = lerp(albedo, float3(0.75, 0.72, 0.62), letters);
        emissive = (sign * 0.35 + letters * 1.6) * Night * step(0.45, h);
    }
    return Pack(albedo, ao, outN, rough, emissive, metal, i.WorldPos);
}

// ------------------------------------------------------------------ road surface
// UV = (metres across from the centre line, metres along). Data = (half width, kind).
GBuffer RoadPS(VSOut i)
{
    float2 uv = i.UV;
    float2 tuv = uv / 4.0;
    float4 tex = AlbedoMap.Sample(AlbedoSampler, tuv);
    float3 n = ApplyNormalMap(normalize(i.Normal), i.WorldPos, uv, tuv, 1.0);
    float half = i.Data.x;
    int kind = (int)(i.Data.y + 0.5);       // 0 street, 1 highway, 2 side street
    float3 albedo = tex.rgb * i.Color.rgb;
    float rough = tex.a;

    // Tyre wear tracks, patches and cracks.
    float lane = abs(frac(uv.x / 3.6 + 0.5) - 0.5) * 3.6;
    float wear = exp(-pow((abs(lane) - 0.85) * 2.6, 2));
    albedo *= 1 - wear * 0.16;
    rough -= wear * 0.1;
    float patch = smoothstep(0.66, 0.70, Fbm(uv * float2(0.23, 0.09)));
    albedo *= 1 - patch * 0.3;

    float aax = max(fwidth(uv.x), 1e-3), aay = max(fwidth(uv.y), 1e-3);
    float paint = 0; float3 paintCol = float3(0.72, 0.72, 0.68);
    if (kind != 2)
    {
        float edge = 1 - smoothstep(0.08 - aax, 0.08 + aax, abs(abs(uv.x) - (half - 0.45)));
        float m = fmod(uv.y, 9.0);
        float dash = smoothstep(0, aay, m) * (1 - smoothstep(3.0 - aay, 3.0 + aay, m));
        dash = lerp(dash, 0.33, saturate(aay / 3 - 0.3));
        float lines = 1 - smoothstep(0.075 - aax, 0.075 + aax, abs(abs(uv.x) - 1.85));
        if (half > 8) lines = max(lines, 1 - smoothstep(0.075 - aax, 0.075 + aax, abs(abs(uv.x) - 5.55)));
        paint = max(edge, lines * dash);
        if (kind == 1 && uv.x < 0) paintCol = lerp(paintCol, float3(0.78, 0.55, 0.08), edge);
    }
    else
    {
        paint = 1 - smoothstep(0.06 - aax, 0.06 + aax, abs(abs(uv.x) - 0.14));
        paintCol = float3(0.75, 0.52, 0.06);
    }
    paint *= 0.6 + 0.4 * smoothstep(0.2, 0.6, Noise2(uv * 9));
    albedo = lerp(albedo, paintCol, paint);
    rough = lerp(rough, 0.5, paint);

    // Manholes.
    float2 mh = float2(uv.x - 1.3, fmod(uv.y + 11, 47.0) - 23.5);
    float md = length(mh);
    if (md < 0.42) { albedo = float3(0.07, 0.065, 0.06) * (0.8 + 0.5 * step(0.5, frac(md * 14))); rough = 0.45; }

    float puddle = smoothstep(0.50, 0.66, Fbm(uv * 0.17 + 3.7) + wear * 0.08) * Wetness;
    albedo *= 1 - Wetness * 0.45;
    rough = lerp(rough, 0.16, Wetness * 0.85);
    rough = lerp(rough, 0.035, puddle);
    n = normalize(lerp(n, float3(0, 1, 0), puddle));
    if (puddle > 0.3 && Wetness > 0.9)
    {
        // Rain ripples.
        float2 c = uv * 2.1; float2 cid = floor(c);
        float ph = frac(Time * 1.4 + Hash21(cid));
        float2 off = frac(c) - 0.5 - (float2(Hash21(cid + 3), Hash21(cid + 9)) - 0.5) * 0.4;
        float l = length(off);
        float ring = sin((l - ph * 0.5) * 40) * smoothstep(0.08, 0, abs(l - ph * 0.5)) * (1 - ph);
        n = normalize(n + float3(off.x, 0, off.y) * ring * 1.6);
    }
    return Pack(albedo, i.Color.a, n, rough, 0, 0, i.WorldPos);
}

// ------------------------------------------------------------------ paint, glass, chrome, lamps
GBuffer SolidPS(VSOut i)
{
    float3 n = normalize(i.Normal);
    float3 albedo = Tint.rgb * i.Color.rgb;
    float rough = Roughness;
    if (Metallic > 0.5 && Roughness > 0.2)
    {
        // Metallic flake sparkle in car paint.
        float flake = Hash21(floor(i.UV * 900));
        n = normalize(n + (float3(Hash21(floor(i.UV * 900) + 1), flake, Hash21(floor(i.UV * 900) + 2)) - 0.5) * 0.05);
    }
    return Pack(albedo, i.Color.a, n, rough, albedo * Emissive, Metallic, i.WorldPos);
}

// ------------------------------------------------------------------ shadow casters
struct ShadowOut { float4 Position : SV_POSITION; float Depth : TEXCOORD0; float2 UV : TEXCOORD1; };

ShadowOut ShadowVS(VSIn i)
{
    ShadowOut o;
    float4 w = mul(float4(i.Position.xyz, 1), World);
    if (WindStrength > 0) w.x += sin(Time * 1.7 + w.x * 0.21 + w.z * 0.17) * i.Data.x * WindStrength;
    o.Position = mul(w, LightViewProj);
    o.Position.z = max(o.Position.z, 0);   // pancake casters behind the near plane
    o.Depth = o.Position.z / o.Position.w;
    o.UV = i.UV;
    return o;
}

float4 ShadowPS(ShadowOut i) : SV_TARGET0
{
    if (AlphaCut > 0) clip(AlbedoMap.Sample(AlbedoSampler, i.UV).a - AlphaCut);
    return float4(i.Depth, 0, 0, 1);
}

#define TECH(name, ps) technique name { pass P0 { VertexShader = compile VS_MODEL MainVS(); PixelShader = compile PS_MODEL ps(); } }
TECH(Standard, StandardPS)
TECH(Leaf, LeafPS)
TECH(Facade, FacadePS)
TECH(Road, RoadPS)
TECH(Solid, SolidPS)
technique Shadow { pass P0 { VertexShader = compile VS_MODEL ShadowVS(); PixelShader = compile PS_MODEL ShadowPS(); } }
