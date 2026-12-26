// 261205_code
// 261205_documentation

using TheLight.Data;
using Xunit;

namespace TheLight.Tests;

/// <summary>Tests that values that belong to this game are read from AppData, not fixed in the source.</summary>
public class GameSpecificDataTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    /// <summary>The words on the board's buttons and the Collection screen's buttons come from data.</summary>
    [Fact]
    public void ButtonWordsComeFromData()
    {
        using var data = new GameData(AppData);
        BoardSettings board = data.Load<BoardSettings>("GameBoard/GameBoard.json");
        CollectionSettings collection = data.Load<CollectionSettings>("Game/Collection/Collection.json");

        Assert.False(string.IsNullOrWhiteSpace(board.Text.NextPhase));
        Assert.All(new[] { collection.Text.Back, collection.Text.PreviousSet, collection.Text.NextSet,
            collection.Text.PreviousPage, collection.Text.NextPage }, words => Assert.False(string.IsNullOrWhiteSpace(words)));
    }

    /// <summary>The look and timing of the phase strip and the End Turn light are set in data, and make sense.</summary>
    [Fact]
    public void PhaseStripAndEndTurnLightAreTunedInData()
    {
        using var data = new GameData(AppData);
        BoardStyle style = data.Load<BoardSettings>("GameBoard/GameBoard.json").Style;

        Assert.InRange(style.Phases.IconFillFraction, 0.01f, 1f);
        Assert.True(style.Phases.SeparatorEdgeDistance > 1);
        Assert.True(style.Phases.LightSpeed > 0 && style.Phases.LightTrailLength > 0);
        Assert.True(style.EndTurn.OrbitSegments > 0 && style.EndTurn.OrbitSecondsPerLap > 0);
    }
}
