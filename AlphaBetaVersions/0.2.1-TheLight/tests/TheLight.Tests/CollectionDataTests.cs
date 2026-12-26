// 261204_code
// 261204_documentation

using TheLight.Data;
using TheLight.Rules;
using Xunit;

namespace TheLight.Tests;

/// <summary>Tests the data the Collection screen and its title-screen button read.</summary>
public class CollectionDataTests
{
    /// <summary>The shipped sets list their cards, and the Collection and its button are set up.</summary>
    [Fact]
    public void TheCollectionHasSetsAndSettings()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        List<SetFile> sets = data.LoadSetFiles();
        Assert.Contains(sets, set => set.Code == "UNLT" && set.Cards.Length == 277);
        Assert.All(sets, set => Assert.All(set.Cards, card => Assert.StartsWith(set.Code + "-", card.Id)));

        CollectionSettings collection = data.Load<CollectionSettings>("Game/Collection/Collection.json");
        Assert.True(collection.Columns > 0 && collection.Rows > 0);

        TitleSettings title = data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json");
        Assert.Equal(TitleAction.Collection, title.MenuButtons?.Buttons.Single(button => button.Text == "Collection").Action);
    }
}
