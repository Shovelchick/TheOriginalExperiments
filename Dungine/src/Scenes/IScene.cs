// 261207_code
// 261207_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>The player's input for one update.</summary>
/// <param name="SkipPressed">True on the update where the player first asks to skip.</param>
/// <param name="Pointer">The mouse position in the window.</param>
/// <param name="Clicked">True on the update where the left mouse button goes down.</param>
/// <param name="Held">True while the left mouse button is down.</param>
/// <param name="RightClicked">True on the update where the right mouse button goes down.</param>
/// <param name="QuitPressed">True on the update where the quit key goes down, if the scene closes something on it instead of the game closing.</param>
/// <param name="Typed">The characters typed since the previous update, as the keyboard layout makes them; <see langword="null"/> if none.</param>
/// <param name="ScrollDelta">How far the mouse wheel turned since the last update: <see cref="WheelNotch"/> for each notch, positive away from the player.</param>
internal readonly record struct SceneInput(
    bool SkipPressed, Point Pointer, bool Clicked, bool Held = false, bool RightClicked = false,
    bool QuitPressed = false, string? Typed = null, int ScrollDelta = 0)
{
    /// <summary>What one notch of the mouse wheel adds to <see cref="ScrollDelta"/>.</summary>
    public const int WheelNotch = 120;
}

/// <summary>One screen of the game. The scene owns the graphics resources it creates.</summary>
internal interface IScene : IDisposable
{
    /// <summary>
    /// True if the player may resize the window on this scene. The others show in the fixed starting window.
    /// </summary>
    bool ResizableWindow => false;

    /// <summary>
    /// True if the window on this scene, which is resizable, has no fixed shape: it may be any size from the board's
    /// smallest, in any ratio. The board's window keeps the board's ratio.
    /// </summary>
    bool FreeWindow => false;

    /// <summary>
    /// A size the window takes on this scene and keeps: it cannot be resized or made full screen there. When the scene
    /// is left, the window goes back to the size and full screen it had. <see langword="null"/> for a scene with no size
    /// of its own.
    /// </summary>
    Point? OwnWindowSize => null;

    /// <summary>
    /// True while the scene has something the quit key closes first, such as an enlarged card; the key then
    /// reaches the scene as <see cref="SceneInput.QuitPressed"/> and does not close the game.
    /// </summary>
    bool ClosesOnQuit => false;

    /// <summary>Advances the scene.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <param name="input">What the player did since the previous update.</param>
    /// <returns>This scene to stay on it, or the scene that replaces it.</returns>
    IScene Update(TimeSpan elapsed, SceneInput input);

    /// <summary>Draws the scene.</summary>
    void Draw();

    /// <summary>
    /// Takes a request, made on the last update, to leave the game, such as the title screen's Quit button. The game
    /// then asks the screen's question, as for the quit key, or ends at once if the screen has none.
    /// </summary>
    /// <returns>True once for each request.</returns>
    bool TakeQuitRequest() => false;

    /// <summary>Pauses resources that keep running while scene updates are suspended.</summary>
    void Pause() { }
}
