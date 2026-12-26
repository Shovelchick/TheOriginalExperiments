// 261205_code
// 261205_documentation

using Microsoft.Xna.Framework;
using TheLight.Data;
using TheLight.Scenes;
using Xunit;

namespace TheLight.Tests;

/// <summary>Tests the buttons of the title screen, which are read from AppData.</summary>
public class TitleMenuTests
{
    private static MenuButtonsSettings LoadMenu()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        return data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json").MenuButtons;
    }

    /// <summary>The title screen has five buttons in order; Play, Collection and Quit act.</summary>
    [Fact]
    public void TitleScreenHasFiveButtonsAndPlayCollectionAndQuitAct()
    {
        MenuButtonsSettings menu = LoadMenu();

        Assert.Equal(["Play", "Deckbuilder", "Collection", "Settings", "Quit"], menu.Buttons.Select(button => button.Text));
        Assert.Equal([TitleAction.Play, TitleAction.None, TitleAction.Collection, TitleAction.None, TitleAction.Quit],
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

    /// <summary>All five buttons get an area, in one row from left to right, inside the window, without overlapping.</summary>
    [Theory]
    [InlineData(1000, 700)]
    [InlineData(1280, 720)]
    [InlineData(400, 700)]
    public void EveryButtonIsLaidOutInOneRowInsideTheWindow(int width, int height)
    {
        MenuButtonsSettings menu = LoadMenu();
        // A stand-in for the font: each letter is half as wide as the text is tall.
        Rectangle[] areas = TitleButtonRow.Layout(menu, width, height, height * 0.6f, (text, size) => text.Length * size * 0.5f);

        Assert.Equal(5, areas.Length);
        Assert.All(areas, area => Assert.True(area.Width > 0 && area.Height > 0));
        Assert.All(areas, area => Assert.Equal(areas[0].Y, area.Y));
        Assert.True(areas[0].Left >= 0 && areas[^1].Right <= width);
        for (int index = 1; index < areas.Length; index++)
            Assert.True(areas[index].Left > areas[index - 1].Right);
    }
}
