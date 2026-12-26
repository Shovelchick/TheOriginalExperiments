using Microsoft.Xna.Framework.Graphics;
using static SanctumOfAshesII.Graphics.Shaders.UniformKind;

namespace SanctumOfAshesII.Graphics.Shaders;

/// <summary>GLSL 1.10 programs for the sequel's renderer.</summary>
public static class GameShaders
{
    public const int MaxLights = 16;
    public const int MaxShockwaves = 4;

    private static readonly (string, VertexElementUsage, int)[] MeshAttributes =
    [
        ("a_pos", VertexElementUsage.Position, 0),
        ("a_normal", VertexElementUsage.Normal, 0),
        ("a_uv", VertexElementUsage.TextureCoordinate, 0)
    ];

    private static readonly (string, VertexElementUsage, int)[] SpriteAttributes =
    [
        ("a_pos", VertexElementUsage.Position, 0),
        ("a_color", VertexElementUsage.Color, 0),
        ("a_uv", VertexElementUsage.TextureCoordinate, 0)
    ];

    private static readonly (string, VertexElementUsage, int)[] ScreenAttributes =
    [
        ("a_pos", VertexElementUsage.Position, 0),
        ("a_uv", VertexElementUsage.TextureCoordinate, 0)
    ];

    // MonoGame supplies posFixup to flip render targets; clip z is remapped from D3D to GL range.
    private const string Fixup = """
        uniform vec4 posFixup;
        vec4 fixup(vec4 p) {
            p.y = p.y * posFixup.y;
            p.xy += posFixup.zw * p.ww;
            p.z = p.z * 2.0 - p.w;
            return p;
        }

        """;

    public static Effect CreateLit(GraphicsDevice device) => GlslEffect.Create(
        device,
        "Lit",
        Fixup + """
        attribute vec4 a_pos;
        attribute vec4 a_normal;
        attribute vec4 a_uv;
        varying vec3 v_world;
        varying vec3 v_normal;
        varying vec2 v_uv;
        varying vec3 v_local;
        void main() {
            vec4 world = World(vec4(a_pos.xyz, 1.0));
            v_world = world.xyz;
            v_normal = NormalMatrix(vec4(a_normal.xyz, 0.0)).xyz;
            v_uv = a_uv.xy;
            v_local = a_pos.xyz;
            gl_Position = fixup(ViewProjection(world));
        }
        """,
        [new("World", Matrix), new("NormalMatrix", Matrix), new("ViewProjection", Matrix)],
        MeshAttributes,
        """
        varying vec3 v_world;
        varying vec3 v_normal;
        varying vec2 v_uv;
        varying vec3 v_local;
        uniform sampler2D ps_s0;
        uniform sampler2D ps_s1;

        float hash(vec3 p) {
            return fract(sin(dot(p, vec3(12.9898, 78.233, 37.719))) * 43758.5453);
        }

        float shadowSample(vec2 uv, float depth) {
            return step(depth, texture2D(ps_s1, uv).r);
        }

        float shadow(vec3 world) {
            vec4 p = LightViewProjection(vec4(world, 1.0));
            vec2 uv = vec2(p.x * 0.5 + 0.5, 0.5 - p.y * 0.5);
            if (uv.x <= 0.0 || uv.x >= 1.0 || uv.y <= 0.0 || uv.y >= 1.0 || p.z >= 1.0) return 1.0;
            float d = p.z - ShadowParams.y;
            float t = ShadowParams.x;
            float s = shadowSample(uv + vec2(-t, -t), d) + shadowSample(uv + vec2(t, -t), d)
                    + shadowSample(uv + vec2(-t, t), d) + shadowSample(uv + vec2(t, t), d)
                    + shadowSample(uv, d) * 2.0
                    + shadowSample(uv + vec2(2.0 * t, 0.0), d) + shadowSample(uv - vec2(2.0 * t, 0.0), d)
                    + shadowSample(uv + vec2(0.0, 2.0 * t), d) + shadowSample(uv - vec2(0.0, 2.0 * t), d);
            return mix(1.0, s / 10.0, ShadowParams.z);
        }

        void main() {
            vec4 albedoSample = texture2D(ps_s0, v_uv * UvTransform.xy + UvTransform.zw);
            if (albedoSample.a < 0.4) discard;
            vec3 albedo = albedoSample.rgb * Diffuse.rgb;

            // Death dissolve with a burning edge.
            vec3 burn = vec3(0.0);
            if (Dissolve.x > 0.0) {
                float n = hash(floor(v_local * 22.0));
                if (n < Dissolve.x) discard;
                burn = Dissolve.yzw * step(n, Dissolve.x + 0.12) * 3.0;
            }

            vec3 N = normalize(v_normal);
            vec3 V = normalize(CameraPosition - v_world);
            float ndl = max(dot(N, -SunDirection), 0.0);
            float lit = ndl > 0.0 ? shadow(v_world + N * 0.06) : 0.0;
            float hemi = N.y * 0.5 + 0.5;
            vec3 light = mix(GroundAmbient, SkyAmbient, hemi) + SunColor * ndl * lit;
            vec3 H = normalize(V - SunDirection);
            vec3 spec = SunColor * pow(max(dot(N, H), 0.0), Material.x) * Material.y * lit;

            for (int i = 0; i < 16; i++) {
                vec4 lp = LightPosition(i);
                if (lp.w <= 0.0) continue;
                vec3 L = lp.xyz - v_world;
                float dist = length(L);
                float atten = clamp(1.0 - dist / lp.w, 0.0, 1.0);
                if (atten <= 0.0) continue;
                L /= max(dist, 0.001);
                atten *= atten;
                float diff = max(dot(N, L), 0.0) * 0.85 + 0.15;
                vec3 c = LightColor(i).rgb * atten;
                light += c * diff;
                spec += c * pow(max(dot(N, normalize(L + V)), 0.0), Material.x) * Material.y;
            }

            float rim = pow(1.0 - max(dot(N, V), 0.0), 3.0) * Material.z;
            vec3 color = albedo * light + spec + RimColor * rim + Emissive * albedoSample.rgb + burn;
            color = mix(color, vec3(1.6, 1.5, 1.4), Material.w);

            float dist = length(CameraPosition - v_world);
            float fog = clamp((dist - FogParams.x) / (FogParams.y - FogParams.x), 0.0, 1.0);
            float mist = clamp(1.0 - v_world.y / 2.2, 0.0, 1.0) * FogParams.z
                * (0.6 + 0.4 * sin(v_world.x * 0.23 + FogParams.w) * sin(v_world.z * 0.19 - FogParams.w * 0.7));
            fog = clamp(fog + mist * clamp((dist - 14.0) / 26.0, 0.0, 1.0), 0.0, 1.0);
            gl_FragColor = vec4(mix(color, FogColor, fog), Diffuse.a);
        }
        """,
        [
            new("LightViewProjection", Matrix),
            new("Diffuse", Vector4),
            new("Emissive", Vector3),
            new("UvTransform", Vector4),
            new("Material", Vector4),
            new("Dissolve", Vector4),
            new("CameraPosition", Vector3),
            new("SunDirection", Vector3),
            new("SunColor", Vector3),
            new("SkyAmbient", Vector3),
            new("GroundAmbient", Vector3),
            new("RimColor", Vector3),
            new("FogColor", Vector3),
            new("FogParams", Vector4),
            new("ShadowParams", Vector4),
            new("LightPosition", Vector4, MaxLights),
            new("LightColor", Vector4, MaxLights)
        ],
        ["ps_s0", "ps_s1"]);

    public static Effect CreateShadowDepth(GraphicsDevice device) => GlslEffect.Create(
        device,
        "ShadowDepth",
        Fixup + """
        attribute vec4 a_pos;
        attribute vec4 a_normal;
        attribute vec4 a_uv;
        varying float v_depth;
        void main() {
            vec4 p = LightViewProjection(World(vec4(a_pos.xyz, 1.0)));
            v_depth = p.z / p.w;
            gl_Position = fixup(p);
        }
        """,
        [new("World", Matrix), new("LightViewProjection", Matrix)],
        MeshAttributes,
        """
        varying float v_depth;
        void main() { gl_FragColor = vec4(v_depth, 0.0, 0.0, 1.0); }
        """,
        [],
        []);

    /// <summary>Flowing water, lava and poison surfaces.</summary>
    public static Effect CreateLiquid(GraphicsDevice device) => GlslEffect.Create(
        device,
        "Liquid",
        Fixup + """
        attribute vec4 a_pos;
        attribute vec4 a_normal;
        attribute vec4 a_uv;
        varying vec3 v_world;
        varying vec2 v_disc;
        void main() {
            vec4 world = World(vec4(a_pos.xyz, 1.0));
            v_world = world.xyz;
            v_disc = a_uv.xy - 0.5;
            gl_Position = fixup(ViewProjection(world));
        }
        """,
        [new("World", Matrix), new("ViewProjection", Matrix)],
        MeshAttributes,
        """
        varying vec3 v_world;
        varying vec2 v_disc;

        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 i = floor(p);
            vec2 f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
                       mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
        }

        void main() {
            float r = length(v_disc) * 2.0;
            float edgeNoise = noise(v_world.xz * 0.8) * 0.22;
            if (r + edgeNoise > 1.0) discard;
            vec2 p = v_world.xz * Params.y;
            float t = Params.x;
            float a = noise(p + vec2(t * 0.21, t * 0.13));
            float b = noise(p * 2.3 - vec2(t * 0.17, t * 0.31));
            float flow = noise(p + vec2(a, b) * 1.8);
            float vein = 1.0 - smoothstep(0.0, 0.16, abs(flow - 0.5));
            vec3 color = mix(DeepColor, CrestColor, flow * flow) + CrestColor * vein * Params.z;
            float rimEdge = smoothstep(0.82, 1.0, r + edgeNoise);
            color = mix(color, DeepColor * 0.35, rimEdge);
            float dist = length(CameraPosition - v_world);
            float fog = clamp((dist - FogParams.x) / (FogParams.y - FogParams.x), 0.0, 1.0);
            gl_FragColor = vec4(mix(color, FogColor, fog), Params.w);
        }
        """,
        [
            new("DeepColor", Vector3),
            new("CrestColor", Vector3),
            new("Params", Vector4),
            new("CameraPosition", Vector3),
            new("FogColor", Vector3),
            new("FogParams", Vector4)
        ],
        []);

    /// <summary>Vertex-colored billboards and ribbons with HDR intensity so they bloom.</summary>
    public static Effect CreateParticle(GraphicsDevice device) => GlslEffect.Create(
        device,
        "Particle",
        Fixup + """
        attribute vec4 a_pos;
        attribute vec4 a_color;
        attribute vec4 a_uv;
        varying vec4 v_color;
        varying vec2 v_uv;
        void main() {
            v_color = a_color;
            v_uv = a_uv.xy;
            gl_Position = fixup(ViewProjection(vec4(a_pos.xyz, 1.0)));
        }
        """,
        [new("ViewProjection", Matrix)],
        SpriteAttributes,
        """
        varying vec4 v_color;
        varying vec2 v_uv;
        uniform sampler2D ps_s0;
        void main() {
            vec4 t = texture2D(ps_s0, v_uv);
            gl_FragColor = vec4(t.rgb * v_color.rgb * Intensity, t.a * v_color.a);
        }
        """,
        [new("Intensity", Float)],
        ["ps_s0"]);

    private const string ScreenVertex = """
        attribute vec4 a_pos;
        attribute vec4 a_uv;
        varying vec2 v_uv;
        void main() {
            v_uv = a_uv.xy;
            gl_Position = fixup(vec4(a_pos.xyz, 1.0));
        }
        """;

    /// <summary>Downsample with a soft threshold (first mip) or a plain 4-tap filter.</summary>
    public static Effect CreateDownsample(GraphicsDevice device) => GlslEffect.Create(
        device,
        "Downsample",
        Fixup + ScreenVertex,
        [],
        ScreenAttributes,
        """
        varying vec2 v_uv;
        uniform sampler2D ps_s0;
        void main() {
            vec2 o = Texel.xy;
            vec3 c = (texture2D(ps_s0, v_uv + vec2(-o.x, -o.y)).rgb + texture2D(ps_s0, v_uv + vec2(o.x, -o.y)).rgb
                    + texture2D(ps_s0, v_uv + vec2(-o.x, o.y)).rgb + texture2D(ps_s0, v_uv + vec2(o.x, o.y)).rgb) * 0.25;
            float peak = max(c.r, max(c.g, c.b));
            float keep = Texel.z > 0.0 ? clamp((peak - Texel.z) / max(peak, 0.001), 0.0, 1.0) : 1.0;
            gl_FragColor = vec4(min(c * keep, vec3(6.0)), 1.0);
        }
        """,
        [new("Texel", Vector3)],
        ["ps_s0"]);

    /// <summary>Additive tent upsample used to accumulate the bloom chain.</summary>
    public static Effect CreateUpsample(GraphicsDevice device) => GlslEffect.Create(
        device,
        "Upsample",
        Fixup + ScreenVertex,
        [],
        ScreenAttributes,
        """
        varying vec2 v_uv;
        uniform sampler2D ps_s0;
        void main() {
            vec2 o = Texel.xy;
            vec3 c = texture2D(ps_s0, v_uv).rgb * 4.0;
            c += (texture2D(ps_s0, v_uv + vec2(o.x, 0.0)).rgb + texture2D(ps_s0, v_uv - vec2(o.x, 0.0)).rgb
                + texture2D(ps_s0, v_uv + vec2(0.0, o.y)).rgb + texture2D(ps_s0, v_uv - vec2(0.0, o.y)).rgb) * 2.0;
            c += texture2D(ps_s0, v_uv + o).rgb + texture2D(ps_s0, v_uv - o).rgb
               + texture2D(ps_s0, v_uv + vec2(o.x, -o.y)).rgb + texture2D(ps_s0, v_uv + vec2(-o.x, o.y)).rgb;
            gl_FragColor = vec4(c / 16.0 * Texel.z, 1.0);
        }
        """,
        [new("Texel", Vector3)],
        ["ps_s0"]);

    /// <summary>Final grade: shockwave distortion, aberration, bloom, filmic shoulder, vignette and flash.</summary>
    public static Effect CreateComposite(GraphicsDevice device) => GlslEffect.Create(
        device,
        "Composite",
        Fixup + ScreenVertex,
        [],
        ScreenAttributes,
        """
        varying vec2 v_uv;
        uniform sampler2D ps_s0;
        uniform sampler2D ps_s1;
        void main() {
            vec2 uv = v_uv;
            for (int i = 0; i < 4; i++) {
                vec4 w = Shockwave(i);
                if (w.w <= 0.0) continue;
                vec2 d = uv - w.xy;
                d.x *= Grade.w;
                float dist = length(d);
                float band = 1.0 - clamp(abs(dist - w.z) / 0.06, 0.0, 1.0);
                uv -= (d / max(dist, 0.001)) * band * band * w.w;
            }

            vec2 fromCenter = uv - 0.5;
            vec2 shift = fromCenter * Effects.x;
            vec3 c;
            c.r = texture2D(ps_s0, uv + shift).r;
            c.g = texture2D(ps_s0, uv).g;
            c.b = texture2D(ps_s0, uv - shift).b;
            c += texture2D(ps_s1, uv).rgb * Effects.y;

            // Filmic shoulder that leaves midtones untouched.
            vec3 over = max(c - 0.75, 0.0);
            c = min(c, vec3(0.75)) + 0.25 * over / (over + 0.25);

            float lum = dot(c, vec3(0.299, 0.587, 0.114));
            c = mix(vec3(lum), c, Grade.x);
            c = (c - 0.5) * Grade.y + 0.5;
            c *= Tint * Grade.z;

            float edge = dot(fromCenter, fromCenter);
            c *= 1.0 - edge * Effects.z;
            c = mix(c, Danger.rgb, clamp(edge * 2.2, 0.0, 1.0) * Danger.a);
            c += Flash.rgb * Flash.a;
            gl_FragColor = vec4(c, 1.0);
        }
        """,
        [
            new("Shockwave", Vector4, MaxShockwaves),
            new("Grade", Vector4),
            new("Effects", Vector3),
            new("Tint", Vector3),
            new("Danger", Vector4),
            new("Flash", Vector4)
        ],
        ["ps_s0", "ps_s1"]);
}
