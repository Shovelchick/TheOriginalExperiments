// 261207_code
// 261207_documentation

using Dungine.Data;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the title and buttons of the title screen, which are read from AppData.</summary>
public class TitleMenuTests
{
    private static MenuButtonsSettings LoadMenu()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        return data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json").MenuButtons;
    }

    /// <summary>The title is one line of text in the standard UI font.</summary>
    [Fact]
    public void TitleIsTextInTheStandardFont()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        TitleSettings title = data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json");

        Assert.Equal("Dungine v0.3.0", title.Title);
        Assert.Equal("Game/Fonts/UiFont.json", title.TitleFont);
        Assert.InRange(title.TitleHeightFraction, 0.05f, 0.3f);
        Assert.InRange(title.MaxTitleWidthFraction, 0.5f, 1f);
    }

    /// <summary>The menu buttons are in the standard UI font, like the title.</summary>
    [Fact]
    public void MenuButtonsAreInTheStandardFont() => Assert.Equal("Game/Fonts/UiFont.json", LoadMenu().Font);

    /// <summary>The title screen has four buttons in order; New Game and Quit act, and nothing opens a Collection.</summary>
    [Fact]
    public void TitleScreenHasFourButtonsAndNewGameAndQuitAct()
    {
        MenuButtonsSettings menu = LoadMenu();

        Assert.Equal(["New Game", "Load Game", "Settings", "Quit"], menu.Buttons.Select(button => button.Text));
        Assert.Equal([TitleAction.Play, TitleAction.None, TitleAction.None, TitleAction.Quit],
            menu.Buttons.Select(button => button.Action));
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "AppData", menu.Font)));
        Assert.InRange(menu.MaxRowWidthFraction, 0.5f, 1f);
    }

    /// <summary>The Quit button asks the question the title screen already asks for Esc, which leaves the game on yes.</summary>
    [Fact]
    public void QuitAsksTheTitleScreensExitQuestion()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        FlowSettings flow = data.Load<FlowSettings>("Game/Flow.json");
        string question = Assert.IsType<string>(flow.Questions?[SceneId.Title]);
        Assert.Equal(DialogAction.ExitGame, data.Load<DialogSettings>("Game/Dialog.json").Dialogs[question].OnConfirm);
    }

    /// <summary>All four buttons get an area, in one row from left to right, inside the window, without overlapping.</summary>
    [Theory]
    [InlineData(1000, 700)]
    [InlineData(1280, 720)]
    [InlineData(400, 700)]
    public void EveryButtonIsLaidOutInOneRowInsideTheWindow(int width, int height)
    {
        MenuButtonsSettings menu = LoadMenu();
        // A stand-in for the font: each letter is half as wide as the text is tall.
        Rectangle[] areas = TitleButtonRow.Layout(menu, width, height, height * 0.6f, (text, size) => text.Length * size * 0.5f);

        Assert.Equal(4, areas.Length);
        Assert.All(areas, area => Assert.True(area.Width > 0 && area.Height > 0));
        Assert.All(areas, area => Assert.Equal(areas[0].Y, area.Y));
        Assert.True(areas[0].Left >= 0 && areas[^1].Right <= width);
        for (int index = 1; index < areas.Length; index++)
            Assert.True(areas[index].Left > areas[index - 1].Right);
    }
}
