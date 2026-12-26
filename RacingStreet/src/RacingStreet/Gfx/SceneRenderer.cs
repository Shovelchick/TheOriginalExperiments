using Microsoft.Xna.Framework;
using RacingStreet.Sim;
using RacingStreet.World;

namespace RacingStreet.Gfx;

/// <summary>Draws the pseudo-3D scene (sky, road, scenery, entities, player) in painter's order.</summary>
public sealed class SceneRenderer
{
    private const int N = Cfg.DrawDistance;
    private static readonly Color Water = new(38, 72, 112);
    private static readonly Color WaterB = new(44, 82, 126);

    private readonly float[] _cx = new float[N + 2];
    private readonly float[] _wy = new float[N + 2];
    private readonly float[] _dz = new float[N + 2];
    private readonly float[] _sx = new float[N + 2];
    private readonly float[] _sy = new float[N + 2];
    private readonly float[] _hw = new float[N + 2];
    private readonly float[] _px = new float[N + 2];
    private readonly float[] _py = new float[N + 2];
    private readonly List<DrawItem> _items = new(64);

    private Track? _skylineFor;
    private (float x, float w, float h)[] _far = Array.Empty<(float, float, float)>();
    private (float x, float w, float h)[] _near = Array.Empty<(float, float, float)>();
    private (float x, float y)[] _stars = Array.Empty<(float, float)>();
    private float _scroll;
    private float _time;
    private float _baseZ, _camPos, _shakeX, _shakeY;
    private Palette _pal = Palette.All[0];

    private readonly record struct DrawItem(float Z, int Type, int Index);

    /// <summary>Call once per update with the session being shown.</summary>
    public void Advance(Session s, float dt)
    {
        _time += dt;
        var seg = s.Track.SegmentAt(s.PlayerWorldZ);
        _scroll -= seg.Curve * s.SpeedPercent * dt * 70f;
    }

    private Segment Seg(int i) => _segs[Math.Clamp(i, 0, _segs.Length - 1)];
    private Segment[] _segs = Array.Empty<Segment>();

    private Color Fog(Color c, float f) => Color.Lerp(c, _pal.SkyBottom, f);

    private FancyScene? _art;

    public void Draw(Canvas c, Session s, FancyScene? art = null)
    {
        var track = s.Track;
        _pal = track.Palette;
        _segs = track.Segments;
        _art = art;
        if (art == null) EnsureSkyline(track);

        _camPos = s.Position;
        int baseIdx = (int)(s.Position / Cfg.SegLen);
        float frac = s.Position - baseIdx * Cfg.SegLen;
        _baseZ = baseIdx * Cfg.SegLen;
        float camY = Cfg.CameraHeight + track.HeightAt(s.PlayerWorldZ);
        float camX = s.PlayerX * Cfg.RoadWidth;
        _shakeX = _shakeY = 0f;
        if (s.ShakeTimer > 0f)
        {
            _shakeX = MathF.Sin(_time * 90f) * 10f * s.ShakeTimer;
            _shakeY = MathF.Cos(_time * 110f) * 8f * s.ShakeTimer;
        }

        if (art == null) DrawSky(c);
        else art.Begin(_scroll);

        // Project every segment boundary once, near to far.
        float x = 0f, dx = -(Seg(baseIdx).Curve * (frac / Cfg.SegLen));
        for (int k = 0; k <= N; k++)
        {
            var seg = Seg(baseIdx + k);
            _cx[k] = x - camX;
            _wy[k] = seg.Y - camY;
            _dz[k] = k * Cfg.SegLen - frac;
            float scale = Cfg.CameraDepth / MathF.Max(_dz[k], 300f);
            _px[k] = scale * Cfg.W * 0.5f;
            _py[k] = scale * Cfg.H * 0.5f;
            _sx[k] = Cfg.W * 0.5f + _cx[k] * _px[k] + _shakeX;
            _sy[k] = Cfg.Horizon - _wy[k] * _py[k] + _shakeY;
            _hw[k] = Cfg.RoadWidth * _px[k];
            x += dx;
            dx += seg.Curve;
        }

        // Collect dynamic entities, sorted far to near.
        _items.Clear();
        float maxZ = _baseZ + (N - 2) * Cfg.SegLen;
        for (int i = 0; i < s.Traffic.Count; i++)
            if (Visible(s.Traffic[i].Z, maxZ)) _items.Add(new DrawItem(s.Traffic[i].Z, 0, i));
        for (int i = 0; i < s.Enemies.Count; i++)
            if (Visible(s.Enemies[i].Z, maxZ)) _items.Add(new DrawItem(s.Enemies[i].Z, 1, i));
        for (int i = 0; i < s.Bullets.Count; i++)
            if (Visible(s.Bullets[i].Z, maxZ)) _items.Add(new DrawItem(s.Bullets[i].Z, 2, i));
        _items.Sort((a, b) => b.Z.CompareTo(a.Z));

        // Ground below the horizon starts as the haze colour; segments paint over it.
        if (art == null) c.Rect(0, Cfg.Horizon + _shakeY, Cfg.W, Cfg.H, _pal.SkyBottom);

        int p = 0;
        for (int k = N - 1; k >= 0; k--)
        {
            var seg = Seg(baseIdx + k);
            float fog = (float)k / N;
            fog = fog * fog * 0.92f;

            DrawSegment(c, seg, k, fog);

            if (seg.Props != null && _dz[k] > 450f)
                foreach (var prop in seg.Props) DrawProp(c, prop, k, fog);

            while (p < _items.Count)
            {
                var it = _items[p];
                if ((int)((it.Z - _baseZ) / Cfg.SegLen) < k) break;
                DrawItemAt(c, s, it, fog);
                p++;
            }
        }

        DrawParticles(c, s);
        DrawPlayer(c, s);
        art?.Flush();
    }

    private bool Visible(float z, float maxZ) => z - _camPos > 450f && z < maxZ;

    // ------------------------------------------------------------------ sky
    private void EnsureSkyline(Track track)
    {
        if (ReferenceEquals(_skylineFor, track)) return;
        _skylineFor = track;
        var rng = new Random(track.Seed);
        float width = Cfg.W * 2f;

        var far = new List<(float, float, float)>();
        float px = 0f;
        while (px < width)
        {
            float w = 18f + (float)rng.NextDouble() * 50f;
            far.Add((px, w, 24f + (float)rng.NextDouble() * 80f));
            px += w * (0.55f + (float)rng.NextDouble() * 0.5f);
        }
        // A tall stepped art-deco tower, a nod to the Providence skyline.
        float tx = width * 0.37f;
        far.Add((tx, 40f, 150f));
        far.Add((tx + 7f, 26f, 190f));
        far.Add((tx + 13f, 14f, 214f));
        far.Add((tx + 17f, 6f, 234f));
        _far = far.ToArray();

        var near = new List<(float, float, float)>();
        px = 0f;
        while (px < width)
        {
            float w = 24f + (float)rng.NextDouble() * 70f;
            near.Add((px, w, 10f + (float)rng.NextDouble() * 55f));
            px += w * (0.7f + (float)rng.NextDouble() * 0.6f);
        }
        _near = near.ToArray();

        _stars = new (float, float)[70];
        for (int i = 0; i < _stars.Length; i++)
            _stars[i] = ((float)rng.NextDouble() * Cfg.W, (float)rng.NextDouble() * Cfg.Horizon * 0.8f);
    }

    private void DrawSky(Canvas c)
    {
        const int bands = 28;
        float skyH = Cfg.Horizon + 70f;
        float bh = skyH / bands;
        for (int b = 0; b < bands; b++)
        {
            float t = b / (float)(bands - 1);
            c.Rect(0, b * bh, Cfg.W, bh + 1f, Color.Lerp(_pal.SkyTop, _pal.SkyBottom, MathF.Pow(t, 1.4f)));
        }

        if (_pal.Stars)
            foreach (var (sx, sy) in _stars)
                c.Rect(sx, sy, 2f, 2f, new Color(230, 230, 255, 200));

        float sunX = Cfg.W * 0.66f + _scroll * 0.12f;
        sunX = ((sunX % Cfg.W) + Cfg.W) % Cfg.W;
        float sunY = Cfg.Horizon - 60f + _shakeY;
        c.Disc(sunX, sunY, 130f, new Color((int)_pal.Sun.R, (int)_pal.Sun.G, (int)_pal.Sun.B, 28), 20);
        c.Disc(sunX, sunY, 98f, new Color((int)_pal.Sun.R, (int)_pal.Sun.G, (int)_pal.Sun.B, 60), 20);
        c.Disc(sunX, sunY, 66f, _pal.Sun, 20);

        DrawSkylineLayer(c, _far, _pal.Skyline, _scroll * 0.35f);
        DrawSkylineLayer(c, _near, _pal.SkylineNear, _scroll * 0.8f);
    }

    private void DrawSkylineLayer(Canvas c, (float x, float w, float h)[] layer, Color color, float offset)
    {
        float width = Cfg.W * 2f;
        float baseY = Cfg.Horizon + 12f + _shakeY;
        foreach (var (x, w, h) in layer)
        {
            float rx = (((x + offset) % width) + width) % width - Cfg.W * 0.5f;
            if (rx > Cfg.W || rx + w < 0) continue;
            c.Rect(rx, baseY - h, w, h, color);
            if (_pal.WindowLit > 0.3f && w > 20f)
                for (float wy = baseY - h + 6f; wy < baseY - 6f; wy += 11f)
                    c.Rect(rx + w * 0.3f, wy, 3f, 4f, new Color(255, 214, 120, 150));
        }
    }

    // ------------------------------------------------------------------ road
    private void DrawSegment(Canvas c, Segment seg, int k, float fog)
    {
        float yN = _sy[k], yF = _sy[k + 1];
        if (yF >= yN) return; // hidden behind a crest

        float xN = _sx[k], xF = _sx[k + 1], wN = _hw[k], wF = _hw[k + 1];
        if (_art != null)
        {
            _art.Road(seg.Index, xF, yF, wF, xN, yN, wN);
            return;
        }
        bool alt = ((seg.Index / 3) & 1) == 0;

        Color ground = seg.Bridge ? (alt ? Water : WaterB) : (alt ? _pal.GroundA : _pal.GroundB);
        c.Rect(0, yF, Cfg.W, yN - yF + 1f, Fog(ground, fog));

        var rum = Fog(alt ? _pal.RumbleA : _pal.RumbleB, fog);
        float rN = wN * 0.12f, rF = wF * 0.12f;
        c.Quad(xF - wF - rF, yF, xF - wF, yF, xN - wN, yN, xN - wN - rN, yN, rum);
        c.Quad(xF + wF, yF, xF + wF + rF, yF, xN + wN + rN, yN, xN + wN, yN, rum);

        c.Strip(yF, xF, wF, yN, xN, wN, Fog(alt ? _pal.RoadA : _pal.RoadB, fog));

        if (alt)
        {
            var lane = Fog(_pal.Lane, fog);
            float lwN = wN * 0.014f, lwF = wF * 0.014f;
            c.Strip(yF, xF - wF / 3f, lwF, yN, xN - wN / 3f, lwN, lane);
            c.Strip(yF, xF + wF / 3f, lwF, yN, xN + wN / 3f, lwN, lane);
        }
        // Solid edge lines.
        var edge = Fog(_pal.Lane, fog);
        float ewN = wN * 0.012f, ewF = wF * 0.012f;
        c.Strip(yF, xF - wF * 0.95f, ewF, yN, xN - wN * 0.95f, ewN, edge);
        c.Strip(yF, xF + wF * 0.95f, ewF, yN, xN + wN * 0.95f, ewN, edge);
    }

    // ------------------------------------------------------------------ props
    private void DrawProp(Canvas c, Prop p, int k, float fog)
    {
        float px = _px[k], py = _py[k];
        float x = _sx[k] + p.Offset * Cfg.RoadWidth * px;
        float y = _sy[k];
        float w = p.Width * px, h = p.Height * py;
        if (w < 1.5f || y < Cfg.Horizon - 40f) return;

        if (_art != null)
        {
            _art.Scenery(p, x, y, w, h, fog);
            return;
        }

        switch (p.Kind)
        {
            case PropKind.Building:
                DrawBuilding(c, p, x, y, w, h, fog);
                break;

            case PropKind.Tree:
                c.Rect(x - w * 0.06f, y - h * 0.42f, w * 0.12f, h * 0.42f, Fog(new Color(78, 54, 36), fog));
                c.Disc(x, y - h * 0.62f, w * 0.55f, Fog(p.Color, fog), 10);
                c.Disc(x - w * 0.18f, y - h * 0.5f, w * 0.34f, Fog(Dim(p.Color, 0.8f), fog), 8);
                break;

            case PropKind.LampPost:
            {
                var col = Fog(p.Color, fog);
                c.Rect(x - w * 0.5f, y - h, w, h, col);
                float side = p.Offset < 0 ? 1f : -1f;
                float arm = 380f * px * side;
                c.Rect(Math.Min(x, x + arm), y - h, Math.Abs(arm), w * 0.8f, col);
                float hx = x + arm;
                c.Rect(hx - 110f * px * 0.5f, y - h, 110f * px, 60f * py, Fog(new Color(255, 230, 160), fog * 0.5f));
                if (_pal.WindowLit > 0.3f)
                    c.Disc(hx, y - h + 60f * py, 260f * px * 0.5f, new Color(255, 225, 140, 46), 10);
                break;
            }

            case PropKind.StreetSign:
            {
                var post = Fog(new Color(120, 120, 128), fog);
                c.Rect(x - w * 0.42f, y - h, w * 0.04f + 1f, h, post);
                c.Rect(x + w * 0.38f, y - h, w * 0.04f + 1f, h, post);
                float bh = h * 0.5f;
                c.Rect(x - w * 0.5f, y - h, w, bh, Fog(new Color(235, 235, 235), fog));
                c.Rect(x - w * 0.47f, y - h + bh * 0.08f, w * 0.94f, bh * 0.84f, Fog(p.Color, fog));
                if (p.Text != null)
                {
                    float sc = w * 0.86f / (p.Text.Length * PixelFont.Advance);
                    if (sc >= 1f && fog < 0.6f)
                        c.TextCentered(p.Text, x, y - h + bh * 0.5f - 3.5f * sc, sc, Color.White, shadow: false);
                }
                break;
            }

            case PropKind.Rail:
            case PropKind.Barrier:
                c.Rect(x - w * 0.5f, y - h, w, h, Fog(p.Color, fog));
                c.Rect(x - w * 0.5f, y - h, w, Math.Max(1f, h * 0.12f), Fog(Dim(p.Color, 1.25f), fog));
                break;

            case PropKind.Gantry:
            {
                var post = Fog(new Color(90, 90, 100), fog);
                float pw = Math.Max(2f, w * 0.022f);
                c.Rect(x - w * 0.5f, y - h, pw, h, post);
                c.Rect(x + w * 0.5f - pw, y - h, pw, h, post);
                float bh = h * 0.3f;
                c.Rect(x - w * 0.5f, y - h, w, bh, Fog(p.Color, fog * 0.6f));
                if (p.Text != null)
                {
                    float sc = w * 0.5f / (p.Text.Length * PixelFont.Advance);
                    if (sc >= 1f)
                        c.TextCentered(p.Text, x, y - h + bh * 0.5f - 3.5f * sc, sc, new Color(20, 20, 30), shadow: false);
                }
                break;
            }
        }
    }

    private void DrawBuilding(Canvas c, Prop p, float x, float y, float w, float h, float fog)
    {
        float left = x - w * 0.5f;
        c.Rect(left, y - h, w, h, Fog(p.Color, fog));
        c.Rect(left - w * 0.02f, y - h, w * 1.04f, Math.Max(1f, h * 0.035f), Fog(Dim(p.Color, 0.6f), fog));

        int cols = Math.Max(2, (int)(p.Width / 280f));
        int rows = Math.Max(2, (int)(p.Height / 460f));
        float cw = w / cols, ch = h / rows;
        if (cw < 4f) return;

        var dark = Fog(Dim(p.Color, 0.45f), fog);
        for (int r = 0; r < rows - 1; r++)
        {
            for (int col = 0; col < cols; col++)
            {
                int hash = unchecked((p.Seed * 73856093) ^ (r * 19349663) ^ (col * 83492791));
                float rnd = ((hash >> 8) & 255) / 255f;
                var wc = rnd < _pal.WindowLit ? Fog(new Color(255, 214, 120), fog * 0.5f) : dark;
                c.Rect(left + col * cw + cw * 0.22f, y - h + r * ch + ch * 0.2f, cw * 0.56f, ch * 0.5f, wc);
            }
        }
        c.Rect(x - cw * 0.3f, y - ch * 0.62f, cw * 0.6f, ch * 0.62f, dark);
    }

    private static Color Dim(Color c, float k) =>
        new(Math.Min(255, (int)(c.R * k)), Math.Min(255, (int)(c.G * k)), Math.Min(255, (int)(c.B * k)), c.A);

    // ------------------------------------------------------------------ entities
    private void Place(float z, float offset, out float x, out float y, out float px, out float py)
    {
        float rel = (z - _baseZ) / Cfg.SegLen;
        int k = Math.Clamp((int)rel, 0, N - 1);
        float t = rel - k;
        float cx = MathHelper.Lerp(_cx[k], _cx[k + 1], t) + offset * Cfg.RoadWidth;
        float wy = MathHelper.Lerp(_wy[k], _wy[k + 1], t);
        float scale = Cfg.CameraDepth / MathF.Max(z - _camPos, 300f);
        px = scale * Cfg.W * 0.5f;
        py = scale * Cfg.H * 0.5f;
        x = Cfg.W * 0.5f + cx * px + _shakeX;
        y = Cfg.Horizon - wy * py + _shakeY;
    }

    private void DrawItemAt(Canvas c, Session s, DrawItem it, float fog)
    {
        switch (it.Type)
        {
            case 0:
            {
                var car = s.Traffic[it.Index];
                Place(car.Z, car.Offset, out float x, out float y, out float px, out _);
                if (_art != null) _art.Car(it.Index % 2 == 0 ? 1 : 3, x, y, Cfg.CarWidth * px, fog);
                else CarSprite.DrawRear(c, x, y, Cfg.CarWidth * px, car.Body, false, 0f, false, -1f, _pal.SkyBottom, fog);
                break;
            }
            case 1:
            {
                var e = s.Enemies[it.Index];
                Place(e.Z, e.Offset, out float x, out float y, out float px, out float py);
                if (_art == null) DrawEnemy(c, e, x, y, px, py, fog);
                else if (e.Kind == EnemyKind.Interceptor) _art.Car(2, x, y, Cfg.CarWidth * px, fog);
                else if (e.Kind == EnemyKind.Mine) _art.Object(6, x, y, 240 * px, fog);
                else _art.Object(7, x, y, 350 * px, fog);
                break;
            }
            default:
            {
                var b = s.Bullets[it.Index];
                Place(b.Z, b.X, out float x, out float y, out float px, out float py);
                float by = y - 260f * py;
                if (_art != null) _art.Object(8, x, by, Math.Max(5, 120 * px), fog);
                else if (b.Friendly)
                {
                    c.Rect(x - 35f * px, by - 260f * py, 70f * px, 260f * py, new Color(255, 245, 160));
                    c.Rect(x - 70f * px, by - 260f * py, 140f * px, 260f * py, new Color(255, 200, 60, 70));
                }
                else
                {
                    c.Disc(x, by, Math.Max(2f, 90f * px), new Color(255, 90, 40), 8);
                    c.Disc(x, by, Math.Max(1f, 45f * px), new Color(255, 240, 180), 6);
                }
                break;
            }
        }
    }

    private void DrawEnemy(Canvas c, Enemy e, float x, float y, float px, float py, float fog)
    {
        switch (e.Kind)
        {
            case EnemyKind.Interceptor:
                CarSprite.DrawRear(c, x, y, Cfg.CarWidth * px, new Color(36, 36, 44), false, 0f, true, _time, _pal.SkyBottom, fog);
                break;

            case EnemyKind.Mine:
            {
                float r = 150f * px;
                c.Disc(x, y - r * 0.6f, r, Fog(new Color(250, 200, 30), fog), 10);
                c.Disc(x, y - r * 0.6f, r * 0.72f, Fog(new Color(40, 40, 46), fog), 10);
                bool blink = MathF.Sin(_time * 10f) > 0f;
                c.Disc(x, y - r * 0.6f, r * 0.3f, Fog(blink ? new Color(255, 50, 40) : new Color(120, 20, 20), fog), 8);
                break;
            }

            case EnemyKind.Turret:
            {
                float w = 380f * px, h = 520f * py;
                c.Rect(x - w * 0.5f, y - h * 0.5f, w, h * 0.5f, Fog(new Color(90, 94, 104), fog));
                c.Rect(x - w * 0.3f, y - h, w * 0.6f, h * 0.55f, Fog(new Color(130, 134, 146), fog));
                c.Rect(x - w * 0.06f, y - h * 1.1f, w * 0.12f, h * 0.4f, Fog(new Color(50, 52, 60), fog));
                bool blink = MathF.Sin(_time * 8f) > 0f;
                c.Rect(x - w * 0.18f, y - h * 0.8f, w * 0.36f, h * 0.12f, Fog(blink ? new Color(255, 60, 50) : new Color(120, 20, 20), fog));
                break;
            }
        }
    }

    private void DrawParticles(Canvas c, Session s)
    {
        foreach (var p in s.Particles)
        {
            if (p.Z - _camPos < 450f) continue;
            Place(p.Z, p.X, out float x, out float y, out float px, out float py);
            float size = Math.Max(2f, p.Size * px);
            float a = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
            if (_art != null)
            {
                _art.Object(8, x, y - p.Y * py, size * 2, 1 - a);
                continue;
            }
            var col = new Color(p.Color.R, p.Color.G, p.Color.B, (int)(255 * a));
            c.Rect(x - size * 0.5f, y - p.Y * py - size * 0.5f, size, size, col);
        }
    }

    private void DrawPlayer(Canvas c, Session s)
    {
        if (s.Failed && s.FailReason != "TIME UP") return;
        float scale = Cfg.CameraDepth / Cfg.PlayerZ;
        float px = scale * Cfg.W * 0.5f, py = scale * Cfg.H * 0.5f;
        float groundY = Cfg.Horizon + Cfg.CameraHeight * py + _shakeY;
        if (_art != null)
        {
            _art.Car(0, Cfg.W * 0.5f + _shakeX, groundY, Cfg.CarWidth * px, 0, s.Steer);
            return;
        }
        float bounce = s.Speed > 100f ? MathF.Sin(_time * 38f) * 1.4f * s.SpeedPercent : 0f;
        CarSprite.DrawRear(c, Cfg.W * 0.5f + _shakeX, groundY + bounce, Cfg.CarWidth * px,
            new Color(230, 38, 52), s.Braking, s.Steer, true, -1f, _pal.SkyBottom, 0f);
    }
}
