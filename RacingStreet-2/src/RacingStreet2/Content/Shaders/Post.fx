// Temporal anti-aliasing, motion blur, bloom, glints and filmic tone mapping.
#include "Common.fxh"

float2 TexelSize;
float3 CameraPos;
float3 RayTL, RayDX, RayDY;
float4x4 PrevViewProj;
float3 FocusPos;          // the player's car, excluded from motion blur
float BlurAmount;
float HistoryWeight;
float Threshold;
float BloomStrength;
float Exposure;
float Speed;
float Damage;
float Fade;
float Saturation;
float3 Grade;
float RainOnLens;

Texture2D Source, History, GDepth, Bloom;
sampler SourceS = sampler_state { Texture = <Source>; Filter = LINEAR; AddressU = Clamp; AddressV = Clamp; };
sampler HistoryS = sampler_state { Texture = <History>; Filter = LINEAR; AddressU = Clamp; AddressV = Clamp; };
sampler DepthS = sampler_state { Texture = <GDepth>; Filter = POINT; AddressU = Clamp; AddressV = Clamp; };
sampler BloomS = sampler_state { Texture = <Bloom>; Filter = LINEAR; AddressU = Clamp; AddressV = Clamp; };

struct VSOut { float4 Position : SV_POSITION; float2 UV : TEXCOORD0; };
VSOut QuadVS(float4 position : POSITION0, float2 uv : TEXCOORD0)
{
    VSOut o;
    o.Position = float4(position.xy, 0, 1);
    o.UV = uv;
    return o;
}

// Pixels of the player's car: near its centre and above the road surface.
bool OnCar(float3 wp) { return distance(wp, FocusPos) < 2.8 && wp.y > FocusPos.y - 0.62; }

float SceneDepth(float2 uv) { float z = GDepth.SampleLevel(DepthS, uv, 0).r; return z <= 0 ? 2000 : z; }

float2 Reproject(float2 uv, out float3 wp)
{
    float z = SceneDepth(uv);
    wp = CameraPos + (RayTL + RayDX * uv.x + RayDY * uv.y) * z;
    float4 c = mul(float4(wp, 1), PrevViewProj);
    return float2(c.x / c.w * 0.5 + 0.5, 0.5 - c.y / c.w * 0.5);
}

float3 Compress(float3 c) { return c / (1 + dot(c, float3(0.299, 0.587, 0.114))); }
float3 Expand(float3 c) { return c / max(1 - dot(c, float3(0.299, 0.587, 0.114)), 1e-4); }

float4 TemporalPS(VSOut i) : SV_TARGET0
{
    float3 cur = Compress(Source.SampleLevel(SourceS, i.UV, 0).rgb);
    float3 mn = cur, mx = cur;
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++)
    {
        float3 c = Compress(Source.SampleLevel(SourceS, i.UV + float2(x, y) * TexelSize, 0).rgb);
        mn = min(mn, c); mx = max(mx, c);
    }
    float3 wp;
    float2 prev = Reproject(i.UV, wp);
    // The player's car moves with the camera, so its pixels do not move on screen.
    if (OnCar(wp)) prev = i.UV;
    float3 hist = Compress(History.SampleLevel(HistoryS, prev, 0).rgb);
    hist = clamp(hist, mn, mx);
    float w = HistoryWeight;
    if (any(prev < 0) || any(prev > 1)) w = 0;
    return float4(Expand(lerp(cur, hist, w)), 1);
}

float4 MotionBlurPS(VSOut i) : SV_TARGET0
{
    float3 wp;
    float2 prev = Reproject(i.UV, wp);
    float2 vel = (i.UV - prev) * BlurAmount;
    float len = length(vel);
    if (len > 0.045) vel *= 0.045 / len;
    if (OnCar(wp)) vel = 0;
    float3 sum = 0; float total = 0;
    float jitter = Hash21(i.UV * 2000) - 0.5;
    [unroll] for (int k = 0; k < 10; k++)
    {
        float2 uv = i.UV - vel * ((k + jitter) / 9.0 - 0.5);
        float3 sw = CameraPos + (RayTL + RayDX * uv.x + RayDY * uv.y) * SceneDepth(uv);
        float weight = OnCar(sw) ? 0.02 : 1;
        sum += Source.SampleLevel(SourceS, uv, 0).rgb * weight;
        total += weight;
    }
    return float4(sum / total, 1);
}

float4 BrightPS(VSOut i) : SV_TARGET0
{
    float3 c = 0;
    [unroll] for (int k = 0; k < 4; k++)
    {
        float2 o = float2((k & 1) ? 1 : -1, (k & 2) ? 1 : -1) * TexelSize;
        float3 s = min(Source.SampleLevel(SourceS, i.UV + o, 0).rgb, 60);
        float l = max(s.r, max(s.g, s.b));
        c += s * (max(l - Threshold, 0) / max(l, 1e-3)) / (1 + l * 0.05);
    }
    return float4(c * 0.25, 1);
}

float4 DownPS(VSOut i) : SV_TARGET0
{
    float3 c = Source.SampleLevel(SourceS, i.UV, 0).rgb * 4;
    [unroll] for (int k = 0; k < 4; k++)
    {
        float2 o = float2((k & 1) ? 1 : -1, (k & 2) ? 1 : -1) * TexelSize;
        c += Source.SampleLevel(SourceS, i.UV + o, 0).rgb;
    }
    return float4(c / 8, 1);
}

float4 UpPS(VSOut i) : SV_TARGET0
{
    float3 c = 0;
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++)
        c += Source.SampleLevel(SourceS, i.UV + float2(x, y) * TexelSize, 0).rgb * ((2 - abs(x)) * (2 - abs(y)));
    return float4(c / 16, 1);
}

// Four-point star glints on the brightest lights.
float4 GlintPS(VSOut i) : SV_TARGET0
{
    float3 c = 0;
    float2 dirs[2] = { float2(1, 0.32), float2(-0.32, 1) };
    [unroll] for (int d = 0; d < 2; d++)
    [unroll] for (int k = -10; k <= 10; k++)
    {
        float w = exp(-abs(k) * 0.32);
        float3 s = Source.SampleLevel(SourceS, i.UV + dirs[d] * TexelSize * k * 2.2, 0).rgb;
        c += max(s - 1.4, 0) * w;
    }
    return float4(c * 0.085, 1);
}

float3 Aces(float3 x)
{
    return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
}

float4 CompositePS(VSOut i) : SV_TARGET0
{
    float2 uv = i.UV;
    float2 c = uv - 0.5;
    if (RainOnLens > 0)
    {
        float2 g = uv * float2(22, 13);
        float2 id = floor(g);
        float life = frac(Time * 0.22 + Hash21(id));
        float2 off = frac(g) - 0.5 - (float2(Hash21(id + 5), Hash21(id + 11)) - 0.5) * 0.6;
        float r = 0.17 * Hash21(id + 2);
        float drop = smoothstep(r, r * 0.4, length(off)) * step(0.86, Hash21(id + 17)) * (1 - life) * RainOnLens;
        uv -= off * drop * 0.05;
    }
    float ca = dot(c, c) * (0.004 + Speed * 0.006 + Damage * 0.03);
    float3 col;
    col.r = Source.SampleLevel(SourceS, uv - c * ca, 0).r;
    col.g = Source.SampleLevel(SourceS, uv, 0).g;
    col.b = Source.SampleLevel(SourceS, uv + c * ca, 0).b;
    col += Bloom.SampleLevel(BloomS, uv, 0).rgb * BloomStrength;
    col *= Exposure * Grade;
    col = Aces(col);
    col = pow(col, 1 / 2.2);
    float l = dot(col, float3(0.299, 0.587, 0.114));
    col = lerp(l, col, Saturation);
    col *= 1 - dot(c, c) * 0.55;
    col = lerp(col, float3(0.5, 0.02, 0.0), saturate(Damage * dot(c, c) * 2.6));
    col += (Hash21(uv * 1700 + frac(Time)) - 0.5) * 0.022;
    return float4(col * Fade, 1);
}

#define TECH(name, ps) technique name { pass P0 { VertexShader = compile VS_MODEL QuadVS(); PixelShader = compile PS_MODEL ps(); } }
TECH(Temporal, TemporalPS)
TECH(MotionBlur, MotionBlurPS)
TECH(Bright, BrightPS)
TECH(Down, DownPS)
TECH(Up, UpPS)
TECH(Glint, GlintPS)
TECH(Composite, CompositePS)
