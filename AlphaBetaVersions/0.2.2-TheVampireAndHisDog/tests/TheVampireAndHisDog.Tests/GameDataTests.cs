using System.IO.Compression;
using TheVampireAndHisDog.Data;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Checks that the shipped AppData files load.</summary>
public class GameDataTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "AppData");

    /// <summary>Design mode and debug mode are each on only when their own marker file is in the AppData folder.</summary>
    [Fact]
    public void ModeMarkersTurnOnTheirOwnModes()
    {
        string folder = Path.Combine(Path.GetTempPath(), "TvhdModes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            using (var none = new GameData(folder))
                Assert.False(none.DesignMode || none.DebugMode);

            File.WriteAllText(Path.Combine(folder, "design.mode"), "");
            using (var design = new GameData(folder))
                Assert.True(design.DesignMode && !design.DebugMode);

            File.WriteAllText(Path.Combine(folder, "debug.mode"), "");
            using var both = new GameData(folder);
            Assert.True(both.DesignMode && both.DebugMode);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>Every settings file loads, and the images and sounds they name are there.</summary>
    [Fact]
    public void ShippedFilesLoadAndTheirAssetsExist()
    {
        using var data = new GameData(Root);

        data.Load<GameSettings>("Game/Game.json");
        data.Load<InputSettings>("Game/Input.json");
        data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");
        StudioIntroSettings intro = data.Load<StudioIntroSettings>("Game/SGIntro/SGIntro.json");
        FontFile introFont = data.Load<FontFile>(intro.Ident.WordmarkFont);
        DungineSettings dungine = data.Load<DungineSettings>("Dungine/Dungine.json");
        TitleSettings title = data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json");
        BoardSettings board = data.Load<BoardSettings>("GameBoard/GameBoard.json");
        FontFile font = data.Load<FontFile>(board.Font);
        FontFile cardFont = data.Load<FontFile>(board.CardFont);
        FontFile shardFont = data.Load<FontFile>(board.ShardFont);
        MatchSettings match = data.Load<MatchSettings>("Match.json");

        string[] assets =
        [
            introFont.File,
            Assert.IsType<string>(intro.Music),
            dungine.Frames,
            dungine.Sound,
            .. title.WordImages,
            Assert.IsType<string>(title.AppearanceSound),
            match.Player.Portrait,
            .. match.Opponents.Select(opponent => opponent.Portrait),
            font.File,
            cardFont.File,
            shardFont.File,
            .. board.Style.Sleep.Pieces.Select(piece => piece.Image),
        ];
        Assert.All(assets, asset => Assert.True(File.Exists(Path.Combine(Root, asset)), asset));

        using ZipArchive frames = ZipFile.OpenRead(Path.Combine(Root, dungine.Frames));
        Assert.Equal(8.5, frames.Entries.Count / dungine.FramesPerSecond);
        Assert.Equal(Enumerable.Range(0, frames.Entries.Count).Select(i => $"frame-{i:D4}.png"),
            frames.Entries.Select(frame => frame.Name).Order(StringComparer.Ordinal));
    }
}
