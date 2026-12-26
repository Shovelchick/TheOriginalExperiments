using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Makes the screens in the order AppData/Game/Flow.json lists them.</summary>
/// <param name="device">The graphics device.</param>
/// <param name="data">The loader for AppData files.</param>
/// <param name="flow">The order of the screens.</param>
internal sealed class SceneFlow(GraphicsDevice device, GameData data, FlowSettings flow)
{
    /// <summary>Makes the first screen.</summary>
    public IScene Start() => Create(0);

    /// <summary>
    /// Makes the dungeon intro, which the town's well leads to, and after it the dungeon crawler.
    /// </summary>
    public IScene EnterDungeon()
    {
        IScene scene = new PlaceholderScene(device, data, "Game/DungeonIntro/DungeonIntro.json", StartDungeon);
        if (flow.Questions?.GetValueOrDefault(SceneId.Town) is { } question)
            _questions.Add(scene, question);
        return scene;
    }

    /// <summary>Makes the dungeon crawler, which asks its own question (DungeonCrawler/UI/DungeonCrawlerUI.json) on Esc.</summary>
    private DungeonScene StartDungeon() => MakeDungeon(null);

    /// <summary>
    /// Makes the dungeon crawler. In Design Mode a click in its view's upper-left corner opens the Dungeon Crawler Map
    /// Editor, whose Close button makes the dungeon again where the party stood.
    /// </summary>
    /// <param name="resume">Where to pick up, or null to start at the floor's start.</param>
    private DungeonScene MakeDungeon((int Floor, DungeonPosition Position)? resume)
    {
        DungeonScene? dungeon = null;
        Func<IScene>? openEditor = data.DesignMode ? () => OpenEditor(dungeon!.Where) : null;
        dungeon = new DungeonScene(device, data, ReturnToTown, openEditor, resume);
        _questions.Add(dungeon, dungeon.Question);
        return dungeon;
    }

    /// <summary>Makes the map editor, which its Close button leaves for the dungeon at the given place.</summary>
    private MapEditorScene OpenEditor((int Floor, DungeonPosition Position) where)
    {
        var editor = new MapEditorScene(device, data, () => MakeDungeon(where));
        _questions.Add(editor, editor.Question);
        return editor;
    }

    /// <summary>Makes the town again, as when the party climbs out of the dungeon.</summary>
    private TownScene ReturnToTown()
    {
        var town = new TownScene(device, data, EnterDungeon);
        if (flow.Questions?.GetValueOrDefault(SceneId.Town) is { } question)
            _questions.Add(town, question);
        return town;
    }

    /// <summary>Makes the title screen again, with the screens after it, as when a match is given up.</summary>
    public IScene ReturnToTitle() => Create(Math.Max(0, Array.IndexOf(flow.Scenes, SceneId.Title)));

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<IScene, string> _questions = [];

    /// <summary>Finds the question Esc asks on a screen this flow made.</summary>
    /// <param name="scene">The screen.</param>
    /// <returns>The question's name in Game/Dialog.json, or <see langword="null"/> if Esc ends the game at once.</returns>
    public string? QuestionFor(IScene scene) => _questions.TryGetValue(scene, out string? question) ? question : null;

    // Each screen is made only when the one before it finishes.
    private IScene Create(int index)
    {
        IScene scene = Make(index);
        if (flow.Questions?.GetValueOrDefault(flow.Scenes[index]) is { } question)
            _questions.Add(scene, question);
        return scene;
    }

    private IScene Make(int index)
    {
        IScene Next() => Create(index + 1);
        return flow.Scenes[index] switch
        {
            SceneId.StudioLogo => new StudioLogoScene(device, data, Next),
            SceneId.StudioIntro => new StudioIntroScene(device, data, Next),
            SceneId.DungineIntro => new DungineIntroScene(device, data, Next),
            SceneId.Title => new TitleScene(device, data, Next),
            SceneId.Intro => new PlaceholderScene(device, data, "Game/Intro/Intro.json", Next),
            SceneId.Town => new TownScene(device, data, EnterDungeon),
            SceneId.Board => new GameBoardScene(device, data),
            _ => throw new InvalidDataException($"Game/Flow.json names an unknown screen: {flow.Scenes[index]}."),
        };
    }
}
