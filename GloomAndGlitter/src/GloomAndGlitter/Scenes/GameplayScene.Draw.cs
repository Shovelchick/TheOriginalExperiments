using GloomAndGlitter.Art;
using GloomAndGlitter.Core;
using GloomAndGlitter.Entities;
using GloomAndGlitter.Items;
using GloomAndGlitter.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter.Scenes;

public sealed partial class GameplayScene
{
    private const int VW = GlitterGame.VirtualWidth, VH = GlitterGame.VirtualHeight;

    public override void Draw(SpriteBatch sb)
    {
        var gd = Game.GraphicsDevice;
        var a = Game.Assets;
        var fancy = a.Fancy;
        var presentation = Game.RenderTransform;
        var view = fancy is null ? Cam.View() : Cam.SmoothView() * presentation;
        var sampler = fancy is null ? SamplerState.PointClamp : SamplerState.LinearClamp;
        EnsureTargets();
        _lights.Clear();

        // ---- 1. the scene itself
        gd.SetRenderTarget(_sceneRt);
        gd.Clear(Area.SkyBottom);
        Texture2D tiles;
        if (fancy is null)
        {
            var area = a.Area(Area.Id);
            tiles = area.tiles;
            sb.Begin(samplerState: SamplerState.PointWrap);
            DrawParallax(sb, area.far, 0.12f, new Color(150, 140, 160));
            DrawParallax(sb, area.mid, 0.35f, new Color(170, 160, 180));
        }
        else
        {
            tiles = fancy.Tiles(Area);
            sb.Begin(samplerState: sampler, transformMatrix: presentation);
            fancy.DrawBackdrop(sb, Area.Id, Cam.Position, Time);
        }
        sb.End();

        sb.Begin(samplerState: sampler, transformMatrix: view);
        DrawTiles(sb, tiles, fancy is not null);
        DrawProps(sb, a);
        if (fancy is not null && Pickups.Count > 0)
        {
            // Inventory art is pixel-aligned even when the world uses filtered photo textures.
            sb.End();
            sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: view);
            foreach (var pickup in Pickups) pickup.Draw(sb, a, Time);
            sb.End();
            sb.Begin(samplerState: sampler, transformMatrix: view);
        }
        else
        {
            foreach (var pickup in Pickups) pickup.Draw(sb, a, Time);
        }
        foreach (var e in Enemies) e.Draw(sb, a, Time);
        Boss?.Draw(sb, a, Time);
        DrawAttack(sb, a);
        Player.Draw(sb, a, Time);
        foreach (var p in Projectiles) p.Draw(sb, a, Time);
        Fx.Draw(sb, a, Time, additivePass: false);
        sb.End();

        // ---- 2. light map
        CollectLights();
        gd.SetRenderTarget(_lightRt);
        var ambient = Game.Settings.Lighting ? ColorUtil.Mul(Area.Ambient, 1.25f) : Color.White;
        if (fancy is not null && Game.Settings.Lighting)
            ambient = ColorUtil.Lerp(ambient, new Color(174, 171, 192), 0.62f);
        gd.Clear(ambient);
        if (Game.Settings.Lighting)
        {
            sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: view);
            foreach (var (pos, radius, color) in _lights)
            {
                sb.Draw(a.Light, pos, null, color, 0, new Vector2(64), radius / 64f, SpriteEffects.None, 0);
                if (fancy is not null)
                    FancyArt.Disc(sb, a.Light, pos, new Vector2(radius * 0.88f, radius * 1.18f), color * 0.64f);
            }
            sb.End();
        }

        // ---- 3. compose
        gd.SetRenderTarget(Game.Final);
        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(_sceneRt, Vector2.Zero, Color.White);
        sb.End();
        sb.Begin(blendState: Multiply, samplerState: SamplerState.PointClamp);
        sb.Draw(_lightRt, Vector2.Zero, Color.White);
        sb.End();

        sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: view);
        Fx.Draw(sb, a, Time, additivePass: true);
        if (Player.Motor.IsDashing || Player.PoseTime > 0)
            sb.Draw(a.Light, Player.Center, null, ColorUtil.Rainbow(Time * 2) * 0.35f, 0, new Vector2(64), 0.5f, SpriteEffects.None, 0);
        sb.End();

        sb.Begin(samplerState: sampler, transformMatrix: presentation);
        if (fancy is not null) fancy.DrawAtmosphere(sb, a, Area, Cam.Position, Time, Game.Settings.Lighting);
        else
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (Time * (6 + i * 4) - Cam.Position.X * (0.5f + i * 0.2f)) % 256;
                sb.Draw(a.Light, new Rectangle((int)x - 256 + i * 90, VH - 80 + i * 14, 520, 90), Area.Fog * 0.10f);
                sb.Draw(a.Light, new Rectangle((int)x + 256 + i * 90 - 260, VH - 90 + i * 10, 520, 90), Area.Fog * 0.08f);
            }
        }
        sb.Draw(a.Vignette, Vector2.Zero, Color.White);
        sb.End();

        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: view);
        foreach (var t in _texts)
        {
            var size = a.Font.Measure(t.Text);
            var pos = new Vector2(MathF.Round(t.Pos.X - size.X / 2), MathF.Round(t.Pos.Y));
            if (t.Rainbow) a.Font.DrawRainbow(sb, t.Text, pos, Time);
            else a.Font.DrawShadow(sb, t.Text, pos, t.Color * MathF.Min(1, t.Life * 2));
        }
        DrawPrompts(sb, a);
        sb.End();

        // ---- 4. HUD and overlays
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: presentation);
        DrawHud(sb, a);
        _overlay?.Draw(sb);
        if (_fade > 0) Ui.Rect(sb, a, new Rectangle(0, 0, VW, VH), Color.Black * _fade);
        sb.End();
    }

    private void EnsureTargets()
    {
        int width = Game.Final.Width, height = Game.Final.Height;
        if (_sceneRt.Width == width && _sceneRt.Height == height) return;
        var gd = Game.GraphicsDevice;
        var scene = new RenderTarget2D(gd, width, height);
        RenderTarget2D light;
        try { light = new RenderTarget2D(gd, width, height); }
        catch
        {
            scene.Dispose();
            throw;
        }
        _sceneRt.Dispose();
        _lightRt.Dispose();
        _sceneRt = scene;
        _lightRt = light;
    }

    private void DrawParallax(SpriteBatch sb, Texture2D tex, float factor, Color tint)
    {
        int ox = (int)(Cam.Position.X * factor) % tex.Width;
        float maxCamY = MathF.Max(1, Level.PixelHeight - VH);
        int oy = (int)(-(tex.Height - VH) * (Cam.Position.Y / maxCamY));
        sb.Draw(tex, new Rectangle(0, oy, VW, tex.Height), new Rectangle(ox, 0, VW, tex.Height), tint);
    }

    private void DrawTiles(SpriteBatch sb, Texture2D tiles, bool fancy)
    {
        int x0 = Math.Max(0, (int)(Cam.Position.X / 16) - 1), x1 = Math.Min(Level.Width - 1, (int)((Cam.Position.X + VW) / 16) + 1);
        int y0 = Math.Max(0, (int)(Cam.Position.Y / 16) - 1), y1 = Math.Min(Level.Height - 1, (int)((Cam.Position.Y + VH) / 16) + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var raw = Level.Raw(x, y);
                var t = Level.GetTile(x, y);
                var dest = new Rectangle(x * 16, y * 16, 16, 16);
                TileArt.Id? id = t switch
                {
                    TileType.Solid => SolidVariant(x, y),
                    TileType.Platform => TileArt.Id.Platform,
                    TileType.Spikes => TileArt.Id.Spikes,
                    TileType.Cracked => TileArt.Id.Cracked,
                    TileType.Veil => (int)(Time * 6 + y) % 2 == 0 ? TileArt.Id.VeilA : TileArt.Id.VeilB,
                    TileType.Barrier => TileArt.Id.Barrier,
                    _ => null,
                };
                if (id is { } tid)
                {
                    if (fancy && t == TileType.Veil)
                    {
                        float pulse = 0.37f + 0.20f * MathF.Sin(Time * 3.5f - y * 0.64f);
                        sb.Draw(tiles, dest, FancyArt.TileSource(TileArt.Id.VeilA), Color.White * (0.78f + pulse * 0.22f));
                        FancyArt.Disc(sb, Game.Assets.Light, dest.Center.ToVector2(), new Vector2(25, 22), new Color(192, 119, 244, 0) * pulse);
                    }
                    else sb.Draw(tiles, dest, fancy ? FancyArt.TileSource(tid) : TileArt.Source(tid), Color.White);
                }
                else if (raw == TileType.Barrier)
                    sb.Draw(tiles, dest, fancy ? FancyArt.TileSource(TileArt.Id.Barrier) : TileArt.Source(TileArt.Id.Barrier), Color.White * 0.15f);
            }
    }

    private TileArt.Id SolidVariant(int x, int y)
    {
        bool Open(int tx, int ty) => tx >= 0 && ty >= 0 && tx < Level.Width && ty < Level.Height && Level.GetTile(tx, ty) is not (TileType.Solid or TileType.Cracked);
        bool alt = ((x * 7 + y * 13) & 3) == 0;
        if (Open(x, y - 1)) return alt ? TileArt.Id.BrickTopB : TileArt.Id.BrickTop;
        if (Open(x - 1, y) || Open(x + 1, y) || Open(x, y + 1) || Open(x - 1, y - 1) || Open(x + 1, y - 1) || Open(x - 1, y + 1) || Open(x + 1, y + 1))
            return alt ? TileArt.Id.BrickB : TileArt.Id.BrickA;
        return TileArt.Id.Deep;
    }

    private void DrawProps(SpriteBatch sb, Assets a)
    {
        if (a.Fancy is { } fancy)
        {
            foreach (var m in Level.Markers)
            {
                float wave = MathF.Sin(Time * 5.5f + m.X);
                switch (m.Code)
                {
                    case 't':
                        var torch = m.Feet - new Vector2(0, 2);
                        fancy.DrawProp(sb, FancyArt.Prop.Torch, torch, 19 + wave * 0.65f, Color.White, wave * 0.038f);
                        if (Game.Settings.Lighting)
                            FancyArt.Disc(sb, a.Light, torch - new Vector2(0, 15), new Vector2(26, 30),
                                new Color(255, 128, 57, 0) * (0.26f + wave * 0.05f));
                        break;
                    case 'S':
                        fancy.DrawProp(sb, FancyArt.Prop.Mirror, m.Feet, 37, Color.White);
                        FancyArt.Disc(sb, a.Light, m.Feet - new Vector2(0, 23), new Vector2(18, 25),
                            new Color(181, 128, 255, 0) * (0.22f + wave * 0.08f));
                        break;
                    case 'V':
                        fancy.DrawProp(sb, FancyArt.Prop.Hemlock, m.Feet, 31 + wave * 0.28f, Color.White);
                        break;
                    case >= '1' and <= '9':
                        fancy.DrawProp(sb, FancyArt.Prop.Door, m.Feet, 34, Color.White);
                        FancyArt.Disc(sb, a.Light, m.Feet - new Vector2(0, 3), new Vector2(19, 6), ColorUtil.Rainbow(Time) * 0.48f);
                        break;
                }
            }
            foreach (var c in _chests)
                fancy.DrawProp(sb, c.Open ? FancyArt.Prop.OpenChest : FancyArt.Prop.Chest, c.M.Feet, 14, Color.White);
            return;
        }
        foreach (var m in Level.Markers)
        {
            var f = m.Feet;
            switch (m.Code)
            {
                case 't':
                    sb.Draw(a.Torch[(int)(Time * 8 + m.X) % 3], new Vector2(f.X - 6, f.Y - 20), Color.White);
                    break;
                case 'S':
                    sb.Draw(a.Mirror[(int)(Time * 3) % 4], new Vector2(f.X - 16, f.Y - 40), Color.White);
                    break;
                case 'V':
                    sb.Draw(a.Hemlock[(int)(Time * 2) % 2], new Vector2(f.X - 16, f.Y - 32), Color.White);
                    break;
                case >= '1' and <= '9':
                    DrawDoor(sb, a, f);
                    break;
            }
        }
        foreach (var c in _chests)
            sb.Draw(c.Open ? a.ChestOpen : a.ChestClosed, new Vector2(c.M.Feet.X - 10, c.M.Feet.Y - 16), Color.White);
    }

    private void DrawDoor(SpriteBatch sb, Assets a, Vector2 feet)
    {
        var frame = new Color(110, 84, 40);
        var dark = new Color(10, 6, 12);
        int x = (int)feet.X - 10, y = (int)feet.Y - 34;
        Ui.Rect(sb, a, new Rectangle(x, y + 6, 20, 28), frame);
        Ui.Rect(sb, a, new Rectangle(x + 2, y + 8, 16, 26), dark);
        for (int i = 0; i < 8; i++) Ui.Rect(sb, a, new Rectangle(x + 2 + i, y + 6 - i / 2, 16 - i * 2, 2), i < 7 ? frame : dark);
        // a faint rainbow shimmer marks doors Lux can use
        Ui.Rect(sb, a, new Rectangle(x + 4, y + 30, 12, 1), ColorUtil.Rainbow(Time) * 0.7f);
    }

    private void DrawAttack(SpriteBatch sb, Assets a)
    {
        if (Player.AttackTime <= 0) return;
        var w = Player.Weapon(this);
        var id = State.Inventory.Equipped[EquipSlot.Weapon] ?? "crop";
        var icon = a.Icons[id];
        float t = 1 - Player.AttackTime / 0.22f;
        var c = Player.Center + new Vector2(0, -3);
        int f = Player.Facing;
        if (w.Style == WeaponStyle.Shot)
        {
            sb.Draw(icon, c + new Vector2(f * 9, 0), null, Color.White, 0, new Vector2(8), 1, f > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 0);
            return;
        }
        var box = Player.MeleeBox(this);
        if (a.Fancy is not null)
        {
            var aim = Player.AttackUp ? -Vector2.UnitY : new Vector2(f, 0);
            float centerAngle = MathF.Atan2(aim.Y, aim.X);
            if (w.Style is WeaponStyle.Whip or WeaponStyle.Thrust)
            {
                var position = c + aim * (7 + w.Reach * t * 0.48f);
                FancyArt.Disc(sb, a.Light, position, new Vector2(12 + t * w.Reach, 4.5f),
                    ColorUtil.Rainbow(Time * 2) * ((1 - t) * 0.85f), centerAngle);
                return;
            }
            float arc = w.Style == WeaponStyle.Spin ? MathHelper.TwoPi : 2.2f;
            for (int segment = 0; segment < 11; segment++)
            {
                float along = Math.Clamp(t * 1.48f - segment * 0.044f, 0, 1);
                float angle = centerAngle + (along - 0.5f) * arc * f;
                var orbit = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                var point = c + orbit * (w.Reach * (0.89f - segment * 0.017f));
                var sheen = ColorUtil.Rainbow(Time * 1.7f + segment / 18f) * ((1 - t) * (1 - segment / 12f));
                FancyArt.Disc(sb, a.Light, point, new Vector2(12, 5), sheen, angle + MathHelper.PiOver2);
            }
            return;
        }
        // rainbow swoosh
        int bands = 6;
        for (int i = 0; i < bands; i++)
        {
            float arcT = Math.Clamp(t * 1.3f - i * 0.04f, 0, 1);
            var col = ColorUtil.Pride[i] * (1 - t) * 0.85f;
            if (w.Style == WeaponStyle.Spin)
            {
                float ang = arcT * MathHelper.TwoPi * f;
                var p = c + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (w.Reach - i * 2);
                sb.Draw(a.Pixel, p, null, col, ang, new Vector2(0.5f), new Vector2(8, 2), SpriteEffects.None, 0);
            }
            else if (Player.AttackUp)
                sb.Draw(a.Pixel, new Rectangle(box.X + i * box.Width / bands, box.Y + (int)((1 - arcT) * box.Height), Math.Max(1, box.Width / bands), (int)(arcT * box.Height)), col);
            else if (w.Style is WeaponStyle.Thrust or WeaponStyle.Whip)
                sb.Draw(a.Pixel, new Rectangle(f > 0 ? box.X : box.Right - (int)(box.Width * arcT), box.Center.Y - 3 + i, (int)(box.Width * arcT), 1), col);
            else
            {
                for (int s = 0; s < 10; s++)
                {
                    float ang = (-1.3f + arcT * 2.4f * s / 9f);
                    var p = c + new Vector2(MathF.Cos(ang) * f, MathF.Sin(ang)) * (box.Width - i * 2);
                    sb.Draw(a.Pixel, new Rectangle((int)p.X, (int)p.Y, 2, 2), col);
                }
            }
        }
        float rot = Player.AttackUp ? -MathHelper.PiOver2 : (-1.2f + t * 2f);
        var hand = Player.AttackUp ? c + new Vector2(f * 2, -10) : c + new Vector2(f * 8, -2 + t * 4);
        sb.Draw(icon, hand, null, Color.White, f > 0 ? rot + MathHelper.PiOver4 : -rot - MathHelper.PiOver4, new Vector2(3, 13), 1.1f,
            f > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 0);
    }

    private void CollectLights()
    {
        // Lux is her own disco ball.
        _lights.Add((Player.Center, 120, ColorUtil.Lerp(Color.White, ColorUtil.Rainbow(Time * 0.25f), 0.35f) * 0.95f));
        foreach (var m in Level.Markers)
        {
            float flicker = 1 + MathF.Sin(Time * 9 + m.X * 3) * 0.06f + MathF.Sin(Time * 23 + m.Y) * 0.04f;
            switch (m.Code)
            {
                case 't': _lights.Add((m.Feet + new Vector2(0, -16), 90 * flicker, Area.TorchLight * 0.9f)); break;
                case 'S': _lights.Add((m.Feet + new Vector2(0, -20), 70, new Color(200, 140, 255) * 0.8f)); break;
                case 'V': _lights.Add((m.Feet + new Vector2(8, -10), 60 * flicker, new Color(160, 255, 140) * 0.7f)); break;
                case >= '1' and <= '9': _lights.Add((m.Feet + new Vector2(0, -16), 50, new Color(255, 180, 230) * 0.5f)); break;
            }
        }
        foreach (var c in _chests) if (!c.Open) _lights.Add((c.M.Feet + new Vector2(0, -8), 36, new Color(255, 200, 120) * 0.5f));
        foreach (var p in Projectiles)
            _lights.Add((p.Pos, p.IsBomb ? 40 : 28, p.FromPlayer ? ColorUtil.Rainbow(Time * 2 + p.Pos.X * 0.02f) * 0.8f : p.Look switch
            {
                ProjectileLook.Fire => new Color(255, 120, 40),
                ProjectileLook.Blood => new Color(220, 20, 40),
                ProjectileLook.Moon => new Color(170, 190, 255),
                _ => new Color(160, 150, 140) * 0.6f,
            }));
        foreach (var e in Enemies)
            if (e.Kind is EnemyKind.Imp or EnemyKind.Wraith) _lights.Add((e.Center, 40, e.Kind == EnemyKind.Imp ? new Color(255, 150, 60) : new Color(120, 200, 255) * 0.6f));
        if (Boss != null) _lights.Add((Boss.Center, 80, (Boss.Enraged ? new Color(255, 40, 60) : new Color(180, 120, 200)) * 0.6f));
        foreach (var pk in Pickups) _lights.Add((pk.Pos, 16, new Color(255, 220, 255) * 0.6f));
    }

    private void DrawPrompts(SpriteBatch sb, Assets a)
    {
        if (_overlay != null || !Player.Motor.OnGround) return;
        var feet = Player.Motor.Feet;
        string? prompt = null;
        Vector2 at = Vector2.Zero;
        foreach (var c in _chests)
            if (!c.Open && MathF.Abs(c.M.Feet.X - feet.X) < 16 && MathF.Abs(c.M.Feet.Y - feet.Y) < 20) { prompt = "Up: Open"; at = c.M.Feet; }
        foreach (var m in Level.Markers)
        {
            if (MathF.Abs(m.Feet.X - feet.X) > 18 || MathF.Abs(m.Feet.Y - feet.Y) > 20) continue;
            if (m.Code == 'S') { prompt = "Up: Save & Heal"; at = m.Feet + new Vector2(0, -26); }
            else if (m.Code == 'V') { prompt = "Up: Shop"; at = m.Feet + new Vector2(0, -16); }
            else if (m.Code is >= '1' and <= '9' && (Level.Def.Doors?.ContainsKey(m.Code) ?? false)) { prompt = "Up: Enter"; at = m.Feet + new Vector2(0, -20); }
        }
        if (prompt == null) return;
        var size = a.Font.Measure(prompt);
        var p = new Vector2(MathF.Round(at.X - size.X / 2), MathF.Round(at.Y - 30 + MathF.Sin(Time * 4) * 1.5f));
        Ui.Rect(sb, a, new Rectangle((int)p.X - 3, (int)p.Y - 2, (int)size.X + 6, 11), new Color(10, 4, 14) * 0.85f);
        a.Font.Draw(sb, prompt, p, Color.White);
    }

    private void DrawHud(SpriteBatch sb, Assets a)
    {
        int maxHp = Player.MaxHp(this), maxMana = Player.MaxMana(this);
        Ui.Rect(sb, a, new Rectangle(4, 4, 130, 36), new Color(10, 4, 14) * 0.7f);
        Ui.Frame(sb, a, new Rectangle(4, 4, 130, 36), Ui.Gold * 0.6f);
        sb.Draw(a.HeartPickup, new Vector2(8, 9), Color.White);
        Ui.Bar(sb, a, new Rectangle(20, 10, 80, 6), Player.Hp / (float)maxHp, Color.Red, Color.Red, rainbow: true, Time);
        a.Font.DrawShadow(sb, $"{Player.Hp}/{maxHp}", new Vector2(104, 8), Color.White);
        sb.Draw(a.Sparkle, new Vector2(8, 20), ColorUtil.Rainbow(Time));
        Ui.Bar(sb, a, new Rectangle(20, 22, 60, 4), Player.Mana / (float)maxMana, new Color(80, 220, 255), new Color(255, 120, 230), false, Time);
        a.Font.DrawShadow(sb, $"{Player.Mana}", new Vector2(84, 20), new Color(180, 230, 255));
        sb.Draw(a.Coin[(int)(Time * 6) % 4], new Vector2(8, 30), Color.White);
        a.Font.DrawShadow(sb, State.Glitter.ToString(), new Vector2(20, 29), new Color(255, 230, 140));
        int abilityX = 60;
        foreach (var ab in new[] { "sashay", "strut", "bomb" })
            if (ab == "sashay" || State.Has(ab)) { sb.Draw(a.Icons[ab], new Rectangle(abilityX, 28, 10, 10), Color.White); abilityX += 12; }
        var lname = Level.Def.Name;
        a.Font.DrawShadow(sb, lname, new Vector2(VW - 6 - a.Font.Measure(lname).X, 6), Ui.Dim);
        if (Player.BuffTime > 0) a.Font.DrawShadow(sb, $"Latte {Player.BuffTime:0}s", new Vector2(140, 8), new Color(230, 200, 160));

        if (Boss is { Active: true } b)
        {
            var r = new Rectangle(VW / 2 - 120, VH - 22, 240, 6);
            a.Font.DrawCentered(sb, $"{b.Def.Name}, {b.Def.Title}", VW / 2f, VH - 34, b.Enraged ? new Color(255, 120, 130) : Ui.Bone);
            Ui.Bar(sb, a, r, b.Hp / (float)b.Def.Hp, new Color(90, 0, 20), new Color(200, 20, 40), false, Time);
        }

        if (_banner > 0)
        {
            float alpha = MathF.Min(1, MathF.Min(_banner, 3.5f - _banner) * 2);
            Ui.Rect(sb, a, new Rectangle(0, 70, VW, 44), new Color(0, 0, 0) * (alpha * 0.55f));
            a.Font.Draw(sb, _bannerTitle, new Vector2(VW / 2f - a.Font.Measure(_bannerTitle, 2).X / 2 + 1, 77), Color.Black * alpha, 2);
            a.Font.Draw(sb, _bannerTitle, new Vector2(VW / 2f - a.Font.Measure(_bannerTitle, 2).X / 2, 76), Ui.Bone * alpha, 2);
            var sub = _bannerSub;
            a.Font.Draw(sb, sub, new Vector2(VW / 2f - a.Font.Measure(sub).X / 2, 98), Ui.Dim * alpha);
        }

        if (_toast != null)
        {
            var parts = _toast.Split('|');
            float alpha = MathF.Min(1, MathF.Min(_toastTime, 3.6f - _toastTime) * 4);
            var r = new Rectangle(VW / 2 - 150, 44, 300, 40);
            Ui.Panel(sb, a, r, Time, 0.92f * alpha);
            if (parts.Length > 2 && a.Icons.TryGetValue(parts[2], out var icon))
                sb.Draw(icon, new Rectangle(r.X + 8, r.Y + 8, 24, 24), Color.White * alpha);
            a.Font.DrawRainbow(sb, "Obtained: " + parts[0], new Vector2(r.X + 40, r.Y + 8), Time);
            if (parts.Length > 1)
            {
                var lines = a.Font.Wrap("\"" + parts[1] + "\"", r.Width - 50);
                a.Font.DrawShadow(sb, lines[0] + (lines.Count > 1 ? "..." : ""), new Vector2(r.X + 40, r.Y + 22), new Color(255, 200, 240) * alpha);
            }
        }
    }
}
