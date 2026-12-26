// Particles, rain, lamp glows and water, drawn over the lit scene with soft depth testing.
#include "Common.fxh"

float4x4 ViewProj;
float3 CameraPos;
float3 CameraForward;
float2 TargetSize;
float FogDensity;
float EnvMips;

Texture2D GDepth;
Texture2D Sprite;
Texture2D SceneColor;
sampler SceneS = sampler_state { Texture = <SceneColor>; Filter = LINEAR; AddressU = Clamp; AddressV = Clamp; };
TextureCube EnvMap;
sampler DepthS = sampler_state { Texture = <GDepth>; Filter = POINT; AddressU = Clamp; AddressV = Clamp; };
sampler SpriteS = sampler_state { Texture = <Sprite>; Filter = LINEAR; AddressU = Clamp; AddressV = Clamp; };
samplerCUBE EnvS = sampler_state { Texture = <EnvMap>; Filter = LINEAR; AddressU = Clamp; AddressV = Clamp; };

struct VSIn { float4 Position : POSITION0; float4 Color : COLOR0; float2 UV : TEXCOORD0; float2 Data : TEXCOORD1; };
struct VSOut { float4 Position : SV_POSITION; float4 Color : COLOR0; float2 UV : TEXCOORD0; float2 Data : TEXCOORD1; float3 WorldPos : TEXCOORD2; };

VSOut MainVS(VSIn i)
{
    VSOut o;
    o.Position = mul(float4(i.Position.xyz, 1), ViewProj);
    o.Color = i.Color;
    o.UV = i.UV;
    o.Data = i.Data;
    o.WorldPos = i.Position.xyz;
    return o;
}

float SceneDepth(float2 uv) { float z = GDepth.SampleLevel(DepthS, uv, 0).r; return z <= 0 ? 100000 : z; }

float SoftDepth(VSOut i, float softness)
{
    float2 uv = i.Position.xy / TargetSize;
    float scene = SceneDepth(uv);
    float mine = dot(i.WorldPos - CameraPos, CameraForward);
    return saturate((scene - mine) / softness);
}

// Data.x = HDR intensity, Data.y = softness in metres. Output is premultiplied alpha:
// Color.a = 0 makes the sprite additive, Color.a > 0 makes it occlude (smoke).
float4 SpritePS(VSOut i) : SV_TARGET0
{
    float4 s = Sprite.Sample(SpriteS, i.UV);
    float fade = SoftDepth(i, max(i.Data.y, 0.05));
    float fog = exp(-FogDensity * length(i.WorldPos - CameraPos));
    float a = i.Color.a;
    float3 rgb = i.Color.rgb * s.rgb * i.Data.x * s.a;
    return float4(rgb, a * s.a) * fade * fog;
}

float4 WaterPS(VSOut i) : SV_TARGET0
{
    float fade = SoftDepth(i, 0.4);
    clip(fade - 0.001);
    float2 p = i.WorldPos.xz;
    float2 g = 0;
    float2 q1 = p * 0.35 + float2(Time * 0.32, Time * 0.19);
    float2 q2 = p * 1.1 - float2(Time * 0.21, Time * 0.43);
    float e = 0.15;
    g.x = (Fbm(q1 + float2(e, 0)) - Fbm(q1 - float2(e, 0))) + 0.5 * (Fbm(q2 + float2(e, 0)) - Fbm(q2 - float2(e, 0)));
    g.y = (Fbm(q1 + float2(0, e)) - Fbm(q1 - float2(0, e))) + 0.5 * (Fbm(q2 + float2(0, e)) - Fbm(q2 - float2(0, e)));
    float3 n = normalize(float3(-g.x * 0.9, 1, -g.y * 0.9));
    float3 v = normalize(CameraPos - i.WorldPos);
    float3 r = reflect(-v, n);
    r.y = abs(r.y);
    float3 refl = texCUBElod(EnvS, float4(r, 0.6)).rgb;
    // March the reflected ray so quays, buildings and braziers show in the river.
    float step = 0.8;
    float3 q = i.WorldPos + r * step * Hash21(i.Position.xy + Time);
    [loop] for (int k = 0; k < 44; k++)
    {
        q += r * step;
        step *= 1.09;
        float4 c = mul(float4(q, 1), ViewProj);
        if (c.w <= 0) break;
        float2 uv = float2(c.x / c.w * 0.5 + 0.5, 0.5 - c.y / c.w * 0.5);
        if (any(uv < 0) || any(uv > 1)) break;
        float diff = dot(q - CameraPos, CameraForward) - SceneDepth(uv);
        if (diff > 0 && diff < step * 2 + 1)
        {
            float2 e = smoothstep(0, 0.08, uv) * (1 - smoothstep(0.92, 1, uv));
            refl = lerp(refl, SceneColor.SampleLevel(SceneS, uv, 0).rgb, e.x * e.y);
            break;
        }
    }
    float F = 0.03 + 0.97 * pow(1 - saturate(dot(n, v)), 5);
    float3 deep = float3(0.012, 0.022, 0.024) * (1 - Night * 0.8);
    float3 col = lerp(deep, refl, saturate(F * 1.5 + 0.12));
    float3 h = normalize(v + SunDirection);
    col += SunColor * pow(saturate(dot(n, h)), 380) * 3;
    float fog = 1 - exp(-FogDensity * length(i.WorldPos - CameraPos));
    col = lerp(col, SkyHorizon * 0.92, fog);
    return float4(col, 1);
}

technique Sprites { pass P0 { VertexShader = compile VS_MODEL MainVS(); PixelShader = compile PS_MODEL SpritePS(); } }
technique Water { pass P0 { VertexShader = compile VS_MODEL MainVS(); PixelShader = compile PS_MODEL WaterPS(); } }
