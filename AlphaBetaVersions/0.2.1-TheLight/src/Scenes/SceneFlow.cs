using Microsoft.Xna.Framework.Graphics;
using TheLight.Data;

namespace TheLight.Scenes;

/// <summary>Makes the screens in the order AppData/Game/Flow.json lists them.</summary>
/// <param name="device">The graphics device.</param>
/// <param name="data">The loader for AppData files.</param>
/// <param name="flow">The order of the screens.</param>
internal sealed class SceneFlow(GraphicsDevice device, GameData data, FlowSettings flow)
{
    /// <summary>Makes the first screen.</summary>
    public IScene Start() => Create(0);

    /// <summary>Makes the title screen again, with the screens after it, as when a match is given up.</summary>
    public IScene ReturnToTitle() => Create(Math.Max(0, Array.IndexOf(flow.Scenes, SceneId.Title)));

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<IScene, string> _questions = [];

    /// <summary>Finds the question Esc asks on a screen this flow made.</summary>
    /// <param name="scene">The screen.</param>
    /// <returns>The question's name in Game/Dialog.json, or <see langword="null"/> if Esc ends the game at once.</returns>
    public string? QuestionFor(IScene scene) => _questions.TryGetValue(scene, out string? question) ? question : null;

    // Each screen is made only when the one before it finishes.
    private IScene Create(int index, bool returning = false)
    {
        IScene scene = Make(index, returning);
        if (flow.Questions?.GetValueOrDefault(flow.Scenes[index]) is { } question)
            _questions.Add(scene, question);
        return scene;
    }

    private IScene Make(int index, bool returning)
    {
        IScene Next() => Create(index + 1);
        return flow.Scenes[index] switch
        {
            SceneId.StudioLogo => new StudioLogoScene(device, data, Next),
            SceneId.StudioIntro => new StudioIntroScene(device, data, Next),
            SceneId.DungineIntro => new DungineIntroScene(device, data, Next),
            // The Collection leads back to the title, which then shows its buttons at once.
            SceneId.Title => new TitleScene(device, data, Next,
                () => new CollectionScene(device, data, () => Create(index, returning: true)), returning),
            SceneId.Town => new TownScene(device, data),
            SceneId.Board => new GameBoardScene(device, data),
            _ => throw new InvalidDataException($"Game/Flow.json names an unknown screen: {flow.Scenes[index]}."),
        };
    }
}
