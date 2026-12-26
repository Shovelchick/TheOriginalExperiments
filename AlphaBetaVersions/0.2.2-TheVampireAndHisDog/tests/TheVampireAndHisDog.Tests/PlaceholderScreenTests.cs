// 261206_code
// 261206_documentation

using TheVampireAndHisDog.Data;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests the intro and dungeon intro placeholder screens and the well that leads to the second.</summary>
public class PlaceholderScreenTests
{
    /// <summary>Each placeholder has its words and a [CONTINUE] button in data, and its font exists.</summary>
    [Theory]
    [InlineData("Game/Intro/Intro.json", "INTRO PLACEHOLDER")]
    [InlineData("Game/DungeonIntro/DungeonIntro.json", "DUNGEON INTRO PLACEHOLDER")]
    public void PlaceholderHasItsWordsAndAContinueButton(string file, string message)
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        PlaceholderSettings settings = data.Load<PlaceholderSettings>(file);

        Assert.Equal(message, settings.Message);
        Assert.Equal("[CONTINUE]", settings.ButtonText);
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "AppData", settings.Font)));
    }

    /// <summary>The town has a well to click, inside its artwork, and the intro sits between the title and the town.</summary>
    [Fact]
    public void TownHasAWellAndTheFlowHasAnIntro()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        TownSettings town = data.Load<TownSettings>("Game/Town/Town.json");
        FlowSettings flow = data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");

        ButtonBox well = Assert.IsType<ButtonBox>(town.Well);
        Assert.True(well.Width > 0 && well.Height > 0 && well.X >= 0 && well.Y >= 0);
        Assert.Equal([SceneId.StudioLogo, SceneId.Title, SceneId.Intro, SceneId.Town], flow.Scenes);
    }
}
