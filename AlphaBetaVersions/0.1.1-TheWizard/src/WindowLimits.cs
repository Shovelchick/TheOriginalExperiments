// 261130_code
// 261130_documentation

using System.Reflection;
using System.Runtime.InteropServices;

namespace TheWizard;

/// <summary>
/// What MonoGame does not offer, done through the SDL library it runs on: a smallest window size and a
/// message box.
/// </summary>
internal static class WindowLimits
{
    private const string Sdl = "SDL2";

    /// <summary>Arranges for SDL to be found under whichever name this system uses.</summary>
    static WindowLimits() => NativeLibrary.SetDllImportResolver(typeof(WindowLimits).Assembly, Resolve);

    /// <summary>Stops the player making the window smaller than a size.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <param name="width">The least width in pixels.</param>
    /// <param name="height">The least height in pixels.</param>
    public static void SetMinimumSize(IntPtr window, int width, int height) =>
        SDL_SetWindowMinimumSize(window, width, height);

    /// <summary>Shows a message in an error box of its own and waits for it to be closed.</summary>
    /// <param name="title">The box's title.</param>
    /// <param name="message">What went wrong.</param>
    public static void ShowError(string title, string message)
    {
        const uint errorIcon = 0x10;
        _ = SDL_ShowSimpleMessageBox(errorIcon, title, message, IntPtr.Zero);
    }

    // MonoGame ships SDL under a different file name on each system.
    /// <summary>Loads SDL by its name on this system.</summary>
    /// <param name="name">The library asked for.</param>
    /// <param name="assembly">The assembly asking.</param>
    /// <param name="path">Where to search.</param>
    /// <returns>The library, or zero to leave the search to .NET.</returns>
    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Sdl)
            return IntPtr.Zero;

        string file = OperatingSystem.IsWindows() ? "SDL2.dll"
            : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib"
            : "libSDL2-2.0.so.0";
        return NativeLibrary.TryLoad(file, assembly, path, out IntPtr library) ? library : IntPtr.Zero;
    }

    /// <summary>SDL's smallest window size.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="minWidth">The least width in pixels.</param>
    /// <param name="minHeight">The least height in pixels.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowMinimumSize(IntPtr window, int minWidth, int minHeight);

    /// <summary>SDL's message box with an OK button.</summary>
    /// <param name="flags">Which icon to show.</param>
    /// <param name="title">The box's title.</param>
    /// <param name="message">The words in the box.</param>
    /// <param name="window">The window that owns it, or zero for none.</param>
    /// <returns>Zero if the box was shown.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_ShowSimpleMessageBox(
        uint flags,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string title,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string message,
        IntPtr window);
}
