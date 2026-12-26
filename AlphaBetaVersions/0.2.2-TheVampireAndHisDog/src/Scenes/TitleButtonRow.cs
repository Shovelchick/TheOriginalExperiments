// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>The arithmetic that places the title screen's row of buttons, which needs nothing but numbers.</summary>
internal static class TitleButtonRow
{
    /// <summary>How tall a button's words are as a part of the button's height.</summary>
    public const float TextHeightFraction = 0.55f;

    /// <summary>Places every button in one row, centred in the space under the title and shrunk to fit the window's width.</summary>
    /// <param name="settings">The row's settings.</param>
    /// <param name="viewWidth">The window's width in pixels.</param>
    /// <param name="viewHeight">The window's height in pixels.</param>
    /// <param name="top">Where the space under the title starts, in pixels from the window's top.</param>
    /// <param name="measure">Gives the width of some words at a text size.</param>
    /// <returns>The area of each button, in the order of <see cref="MenuButtonsSettings.Buttons"/>.</returns>
    public static Rectangle[] Layout(MenuButtonsSettings settings, int viewWidth, int viewHeight, float top,
        Func<string, float, float> measure)
    {
        float space = viewHeight - top;
        float height = Math.Min(viewHeight * settings.HeightFraction, space * settings.MaxSpaceFraction);
        float RowWidth(float buttonHeight) => settings.Buttons.Sum(button => ButtonWidth(button, buttonHeight))
            + buttonHeight * settings.GapFraction * (settings.Buttons.Length - 1);
        float ButtonWidth(MenuButton button, float buttonHeight) =>
            measure(button.Text, buttonHeight * TextHeightFraction) + buttonHeight;

        // Words and padding both grow with the height, so one pass of shrinking fits the row.
        height *= Math.Min(1, viewWidth * settings.MaxRowWidthFraction / RowWidth(height));
        float left = (viewWidth - RowWidth(height)) / 2;
        float y = top + (space - height) / 2;
        var areas = new Rectangle[settings.Buttons.Length];
        for (int index = 0; index < areas.Length; index++)
        {
            float width = ButtonWidth(settings.Buttons[index], height);
            areas[index] = new Rectangle((int)left, (int)y, (int)width, (int)height);
            left += width + height * settings.GapFraction;
        }

        return areas;
    }
}
