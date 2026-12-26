// Renders one face of the environment cube used for reflections.
#include "Common.fxh"

float3 FaceForward, FaceRight, FaceUp;

struct VSOut { float4 Position : SV_POSITION; float2 P : TEXCOORD0; };

VSOut FaceVS(float4 position : POSITION0, float2 uv : TEXCOORD0)
{
    VSOut o;
    o.Position = float4(position.xy, 0, 1);
    o.P = position.xy;
    return o;
}

float4 FacePS(VSOut i) : SV_TARGET0
{
    float3 d = normalize(FaceForward + FaceRight * i.P.x + FaceUp * i.P.y);
    float3 col = SkyColor(d, false);
    // A simple city silhouette so wet streets and paintwork reflect more than bare sky.
    float a = atan2(d.z, d.x) * 28;
    float cell = floor(a);
    float h = 0.03 + 0.2 * pow(Hash21(float2(cell, 3)), 2);
    if (d.y < h && d.y > -0.03)
    {
        float3 b = GroundBounce * 0.7;
        float2 w = float2(a * 3, d.y * 90);
        float lit = step(0.72, Hash21(floor(w))) * step(0.3, frac(w.x)) * step(0.35, frac(w.y));
        b += float3(1.0, 0.68, 0.36) * lit * Night * 0.9;
        col = b;
    }
    return float4(col, 1);
}

technique Face { pass P0 { VertexShader = compile VS_MODEL FaceVS(); PixelShader = compile PS_MODEL FacePS(); } }
