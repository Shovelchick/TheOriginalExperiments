using SuperFightingFight.Core;
using SuperFightingFight.Scenes;

namespace SuperFightingFight;

/// <summary>Renders representative screens to images, for checking the art without playing.</summary>
public static class Capture
{
    public static void Run(FightingGame game, string folder, Action<Scene, string> save)
    {
        ArgumentNullException.ThrowIfNull(save);
        Directory.CreateDirectory(folder);
        void Save(Scene scene, string name) => save(scene, Path.Combine(folder, name + ".png"));

        Screens(game, Save);

        // The same screens again in Fancy mode.
        game.SetFancy(true);
        Directory.CreateDirectory(Path.Combine(folder, "fancy"));
        Screens(game, (scene, name) => Save(scene, Path.Combine("fancy", name)));
    }

    private static void Screens(FightingGame game, Action<Scene, string> Save)
    {
        Save(new TitleScene(game), "title");
        Save(new LineUpScene(game, 0), "lineup-a");
        Save(new LineUpScene(game, 5), "lineup-b");
        Save(new SelectScene(game, GameMode.Versus, Difficulty.Normal), "select");
        for (var i = 0; i < Stage.All.Count; i++)
        {
            var setup = new FightSetup(GameMode.Watch, Difficulty.Hard, Roster.All[i * 2], Roster.All[(i * 2) + 1], Stage.All[i]);
            var fight = new FightScene(game, setup);
            fight.Simulate(420 + (i * 97));
            Save(fight, $"stage{i + 1}-{Stage.All[i].Theme}");
        }

        var special = new FightScene(game, new FightSetup(GameMode.Watch, Difficulty.Hard, Roster.All[0], Roster.All[5], Stage.All[0]));
        special.Simulate(130);
        special.Simulate(30, Buttons.Down, Buttons.Down | Buttons.Right, Buttons.Right | Buttons.HeavyPunch);
        Save(special, "special");

        var beam = new FightScene(game, new FightSetup(GameMode.Training, Difficulty.Easy, Roster.All[8], Roster.All[6], Stage.All[3]));
        beam.Simulate(130);
        beam.Simulate(100, Buttons.Down, Buttons.Right, Buttons.Down, Buttons.Right | Buttons.HeavyPunch);
        Save(beam, "super");

        var moves = new FightScene(game, new FightSetup(GameMode.Training, Difficulty.Easy, Roster.All[2], Roster.All[9], Stage.All[2]));
        moves.Simulate(130);
        moves.ShowMoveList();
        Save(moves, "movelist");
    }
}
