using Microsoft.Xna.Framework;

namespace RacingStreet.Gfx;

/// <summary>Procedural rear-view car drawn from polygons. Original artwork, no external assets.</summary>
public static class CarSprite
{
    private static Color Dark(Color c, float k) => new((int)(c.R * k), (int)(c.G * k), (int)(c.B * k), c.A);

    /// <param name="cx">Horizontal centre in pixels.</param>
    /// <param name="by">Ground contact line in pixels.</param>
    /// <param name="w">Car width in pixels.</param>
    /// <param name="fogColor">Colour to blend toward with distance.</param>
    /// <param name="fog">0 = no fog, 1 = fully fogged.</param>
    public static void DrawRear(Canvas c, float cx, float by, float w, Color body, bool brake, float lean,
        bool spoiler, float lightBarPhase, Color fogColor, float fog)
    {
        Color F(Color col) => Color.Lerp(col, fogColor, fog);
        float l = lean * 0.05f * w;

        c.Rect(cx - 0.56f * w, by - 0.05f * w, 1.12f * w, 0.1f * w, new Color(0, 0, 0, 90));

        var tire = F(new Color(18, 18, 20));
        c.Rect(cx - 0.52f * w, by - 0.30f * w, 0.17f * w, 0.30f * w, tire);
        c.Rect(cx + 0.35f * w, by - 0.30f * w, 0.17f * w, 0.30f * w, tire);

        c.Quad(cx - 0.50f * w, by - 0.12f * w, cx + 0.50f * w, by - 0.12f * w, cx + 0.46f * w, by - 0.46f * w, cx - 0.46f * w, by - 0.46f * w, F(body));
        c.Rect(cx - 0.50f * w, by - 0.20f * w, w, 0.07f * w, F(Dark(body, 0.55f)));

        c.Quad(cx - 0.40f * w + l * 0.5f, by - 0.46f * w, cx + 0.40f * w + l * 0.5f, by - 0.46f * w,
               cx + 0.28f * w + l, by - 0.76f * w, cx - 0.28f * w + l, by - 0.76f * w, F(Dark(body, 0.82f)));
        c.Quad(cx - 0.34f * w + l * 0.55f, by - 0.49f * w, cx + 0.34f * w + l * 0.55f, by - 0.49f * w,
               cx + 0.24f * w + l * 0.9f, by - 0.72f * w, cx - 0.24f * w + l * 0.9f, by - 0.72f * w, F(new Color(24, 34, 52)));

        var tail = brake ? new Color(255, 70, 56) : new Color(176, 30, 30);
        if (brake)
        {
            var glow = F(new Color(255, 60, 50, 90));
            c.Rect(cx - 0.52f * w, by - 0.44f * w, 0.3f * w, 0.17f * w, glow);
            c.Rect(cx + 0.22f * w, by - 0.44f * w, 0.3f * w, 0.17f * w, glow);
        }
        c.Rect(cx - 0.47f * w, by - 0.41f * w, 0.2f * w, 0.09f * w, F(tail));
        c.Rect(cx + 0.27f * w, by - 0.41f * w, 0.2f * w, 0.09f * w, F(tail));

        c.Rect(cx - 0.09f * w, by - 0.31f * w, 0.18f * w, 0.07f * w, F(new Color(235, 235, 225)));

        if (spoiler)
        {
            c.Rect(cx - 0.44f * w, by - 0.55f * w, 0.88f * w, 0.05f * w, F(Dark(body, 0.45f)));
            c.Rect(cx - 0.40f * w, by - 0.50f * w, 0.05f * w, 0.05f * w, F(Dark(body, 0.45f)));
            c.Rect(cx + 0.35f * w, by - 0.50f * w, 0.05f * w, 0.05f * w, F(Dark(body, 0.45f)));
        }

        if (lightBarPhase >= 0f)
        {
            bool red = MathF.Sin(lightBarPhase * 14f) > 0f;
            c.Rect(cx - 0.22f * w + l, by - 0.82f * w, 0.22f * w, 0.07f * w, F(red ? new Color(255, 40, 40) : new Color(60, 20, 20)));
            c.Rect(cx + 0.00f * w + l, by - 0.82f * w, 0.22f * w, 0.07f * w, F(red ? new Color(30, 20, 60) : new Color(70, 120, 255)));
        }
    }
}
