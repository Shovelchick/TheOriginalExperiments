using System.Reflection;

namespace Aetherfall.Client;

/// <summary>Build version information, taken from the assembly (set in Directory.Build.props).</summary>
public static class GameInfo
{
    public static string Version { get; } =
        (typeof(GameInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];
}
