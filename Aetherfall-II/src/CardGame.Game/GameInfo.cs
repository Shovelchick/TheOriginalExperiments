using System.Reflection;

namespace Aetherfall.Client;

/// <summary>Title and build information.</summary>
public static class GameInfo
{
    public const string Title = "Aetherfall II";

    /// <summary>PLACEHOLDER subtitle. This is the only place to change it; every screen and the window title read it from here.</summary>
    public const string Subtitle = "Shardwake";

    public static string FullTitle => $"{Title}: {Subtitle}";

    /// <summary>Version, taken from the assembly (set in Directory.Build.props).</summary>
    public static string Version { get; } =
        (typeof(GameInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];
}
