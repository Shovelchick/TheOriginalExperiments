using System.Reflection;
using Xunit;

namespace CardGame.Tests;

public class VersionTests
{
    [Fact]
    public void CoreAssemblyVersionIs001()
    {
        var v = typeof(CardGame.Core.Game).Assembly.GetName().Version!;
        Assert.Equal(new Version(0, 0, 1, 0), v);
    }
}
