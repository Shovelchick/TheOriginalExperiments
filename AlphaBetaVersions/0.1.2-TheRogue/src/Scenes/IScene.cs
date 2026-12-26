// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;

namespace TheRogue.Scenes;

/// <summary>The player's input for one update.</summary>
/// <param name="SkipPressed">True on the update where the player first asks to skip.</param>
/// <param name="Pointer">The mouse position in the window.</param>
/// <param name="Clicked">True on the update where the left mouse button goes down.</param>
/// <param name="Held">True while the left mouse button is down.</param>
internal readonly record struct SceneInput(bool SkipPressed, Point Pointer, bool Clicked, bool Held = false);

/// <summary>One screen of the game. The scene owns the graphics resources it creates.</summary>
internal interface IScene : IDisposable
{
    /// <summary>
    /// True if the player may resize the window on this scene. The others show in the fixed starting window.
    /// </summary>
    bool ResizableWindow => false;

    /// <summary>Advances the scene.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <param name="input">What the player did since the previous update.</param>
    /// <returns>This scene to stay on it, or the scene that replaces it.</returns>
    IScene Update(TimeSpan elapsed, SceneInput input);

    /// <summary>Draws the scene.</summary>
    void Draw();

    /// <summary>Pauses resources that keep running while scene updates are suspended.</summary>
    void Pause() { }
}
