using Microsoft.Xna.Framework;
using SuperFightingFight.Core;
using SuperFightingFight.Rendering;

namespace SuperFightingFight.Scenes;

/// <summary>Five fighters side by side, used by screen capture to judge the art.</summary>
public sealed class LineUpScene(FightingGame game, int first) : Scene(game)
{
    public override void Draw(Canvas canvas)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        canvas.Gradient(0, 0, 1280, 720, new(86, 90, 112), new(44, 46, 60));
        Game.Fighters.Rim = new Color(150, 180, 255);
        for (var i = 0; i < 5; i++)
        {
            var character = Roster.All[first + i];
            canvas.Camera(2.1f, new Vector2(140 + (i * 250), 640));
            Game.Fighters.Draw(canvas, character, Vector2.Zero, 1, Poses.Stance, 0);
            canvas.ResetCamera();
            canvas.Centered(character.Name, 140 + (i * 250), 670, 3, Color.White);
        }
    }
}
