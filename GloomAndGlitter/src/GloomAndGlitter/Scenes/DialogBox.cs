using GloomAndGlitter.Audio;
using GloomAndGlitter.Core;
using GloomAndGlitter.Dialog;
using GloomAndGlitter.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter.Scenes;

/// <summary>Typewriter dialogue box with portraits. Confirm advances; Pause skips the scene.</summary>
public sealed class DialogBox : IOverlay
{
    private readonly Scene _scene;
    private readonly IReadOnlyList<DialogLine> _lines;
    private readonly Action? _done;
    private int _index;
    private float _chars, _time, _blip;

    public DialogBox(Scene scene, IReadOnlyList<DialogLine> lines, Action? done)
    {
        _scene = scene;
        _lines = lines;
        _done = done;
    }

    private GlitterGame G => _scene.Game;
    private DialogLine Line => _lines[_index];

    public bool Update(float dt)
    {
        _time += dt;
        var input = G.Input;
        int total = Line.Text.Length;
        if (_chars < total)
        {
            _chars = MathF.Min(total, _chars + dt * 48);
            _blip -= dt;
            if (_blip <= 0 && Line.Speaker != "narrator")
            {
                G.Audio.Play(Line.Speaker == "lux" ? Sfx.BlipLux : Sfx.BlipVillain, 0.5f);
                _blip = 0.07f;
            }
        }
        if (input.Pressed(GameAction.Pause)) { Finish(); return false; }
        if (input.Pressed(GameAction.Confirm) || input.Pressed(GameAction.Attack))
        {
            if (_chars < total) _chars = total;
            else if (++_index >= _lines.Count) { Finish(); return false; }
            else { _chars = 0; G.Audio.Play(Sfx.MenuMove, 0.4f); }
        }
        return true;
    }

    private bool _finished;

    private void Finish()
    {
        if (_finished) return;
        _finished = true;
        _index = Math.Min(_index, _lines.Count - 1);
        _done?.Invoke();
    }

    /// <summary>Jumps to the end (used by the capture tool).</summary>
    internal void Skip()
    {
        Finish();
    }

    internal bool Finished => _finished;

    public void Draw(SpriteBatch sb)
    {
        var a = G.Assets;
        var line = Line;
        bool lux = line.Speaker == "lux";
        bool narrator = line.Speaker == "narrator";
        var box = new Rectangle(8, GlitterGame.VirtualHeight - 84, GlitterGame.VirtualWidth - 16, 78);
        Ui.Panel(sb, a, box, _time);

        string? portrait = lux ? "lux_" + line.Face : narrator ? null : line.Speaker;
        int textX = box.X + 10, textW = box.Width - 20;
        if (portrait != null && a.Portraits.TryGetValue(portrait, out var tex))
        {
            int px = lux ? box.X - 2 : box.Right - 62;
            var pr = new Rectangle(px, box.Y - 34, 64, 64);
            if (lux)
            {
                // a glittering halo behind Lux
                for (int i = 0; i < 8; i++)
                {
                    float ang = _time * 1.5f + i * MathHelper.PiOver4;
                    sb.Draw(a.Sparkle, pr.Center.ToVector2() + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 38, null, ColorUtil.Rainbow(i / 8f + _time * 0.3f), 0, new Vector2(3.5f), 1, SpriteEffects.None, 0);
                }
            }
            if (a.Fancy is { } fancy) fancy.DrawPortrait(sb, portrait, pr);
            else sb.Draw(tex, pr, Color.White);
            if (lux) { textX = box.X + 68; textW = box.Width - 78; }
            else textW = box.Width - 84;
        }

        string name = line.Speaker switch
        {
            "lux" => "Lux Valentine",
            "narrator" => "",
            "hemlock" => "Madame Hemlock",
            _ => BossDefs.All.TryGetValue(line.Speaker, out var d) ? d.Name : line.Speaker,
        };
        if (lux) a.Font.DrawRainbow(sb, name, new Vector2(textX, box.Y + 7), _time);
        else if (name.Length > 0) a.Font.DrawShadow(sb, name, new Vector2(textX, box.Y + 7), new Color(200, 60, 80));

        var shown = line.Text[..(int)_chars];
        var wrapped = a.Font.Wrap(line.Text, textW);
        int consumed = 0;
        int y = box.Y + (name.Length > 0 ? 20 : 12);
        foreach (var w in wrapped)
        {
            int take = Math.Clamp(shown.Length - consumed, 0, w.Length);
            var col = narrator ? new Color(190, 180, 210) : lux ? new Color(255, 236, 250) : Ui.Bone;
            a.Font.DrawShadow(sb, w[..take], new Vector2(textX, y), col);
            consumed += w.Length + 1;
            y += 11;
        }
        if (_chars >= line.Text.Length && (int)(_time * 3) % 2 == 0)
            a.Font.Draw(sb, "♥", new Vector2(box.Right - 14, box.Bottom - 12), lux ? ColorUtil.Rainbow(_time) : Ui.Gold);
    }
}

/// <summary>Shown when Lux falls. Offers a return to the last vanity mirror.</summary>
public sealed class GameOverOverlay : IOverlay
{
    private readonly GameplayScene _s;
    private float _t;

    public GameOverOverlay(GameplayScene s)
    {
        _s = s;
        s.Game.Audio.PlayMusic(null);
        s.Game.Audio.Play(Sfx.GameOver);
    }

    public bool Update(float dt)
    {
        _t += dt;
        if (_t > 1.5f && (_s.Game.Input.Pressed(GameAction.Confirm) || _s.Game.Input.Pressed(GameAction.Attack)))
        {
            _s.Respawn();
            return false;
        }
        return true;
    }

    public void Draw(SpriteBatch sb)
    {
        var a = _s.Game.Assets;
        float al = MathF.Min(1, _t);
        Ui.Rect(sb, a, new Rectangle(0, 0, GlitterGame.VirtualWidth, GlitterGame.VirtualHeight), new Color(10, 0, 8) * (al * 0.8f));
        a.Font.Draw(sb, "YOU'VE BEEN DIMMED", new Vector2(GlitterGame.VirtualWidth / 2f - a.Font.Measure("YOU'VE BEEN DIMMED", 3).X / 2, 90), new Color(200, 30, 50) * al, 3);
        if (_t > 0.8f) a.Font.DrawCentered(sb, "...but never extinguished.", GlitterGame.VirtualWidth / 2f, 130, Ui.Bone);
        if (_t > 1.5f)
        {
            var msg = "Press Confirm to rise again, darling";
            var size = a.Font.Measure(msg);
            a.Font.DrawRainbow(sb, msg, new Vector2(GlitterGame.VirtualWidth / 2f - size.X / 2, 170), _t);
        }
    }
}
