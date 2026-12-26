using Microsoft.Xna.Framework;
using SuperFightingFight.Core;
using SuperFightingFight.Rendering;

namespace SuperFightingFight.Scenes;

/// <summary>One screen of the game, updated 60 times a second.</summary>
public abstract class Scene(FightingGame game)
{
    protected static readonly Color Gold = new(255, 208, 64);
    protected static readonly Color Dim = new(150, 150, 172);

    protected FightingGame Game { get; } = game;
    protected Controls Controls => Game.Controls;
    protected int Time { get; set; }

    public virtual void Update() => Time++;

    public abstract void Draw(Canvas canvas);

    /// <summary>Draws a stage behind everything, as a photograph in Fancy mode.</summary>
    protected void DrawBackdrop(Canvas canvas, StageTheme theme, float cameraX)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        if (Game.Fancy && Game.Art.Backdrop(theme) is { } backdrop)
        {
            var pan = (FancyArt.BackdropWidth - FightingGame.Width) / 2f;
            var offset = -pan - (Math.Clamp(cameraX / Match.HalfWidth, -1, 1) * pan);
            canvas.Image(backdrop, (new Vector2(offset, 0) * canvas.Scale) + canvas.Offset, Color.White, canvas.Scale);
        }
        else
        {
            StageRenderer.Draw(canvas, theme, cameraX, Time);
        }
    }

    /// <summary>Menu movement from either player, wrapping around.</summary>
    protected int Scroll(int index, int count, Buttons previous, Buttons next, int player = -1)
    {
        var moved = index;
        for (var p = 0; p < 2; p++)
        {
            if (player >= 0 && p != player)
            {
                continue;
            }

            if (Controls.Tapped(p, previous))
            {
                moved--;
            }

            if (Controls.Tapped(p, next))
            {
                moved++;
            }
        }

        if (moved != index)
        {
            Game.Audio.Play(Sound.Menu);
        }

        return ((moved % count) + count) % count;
    }
}
