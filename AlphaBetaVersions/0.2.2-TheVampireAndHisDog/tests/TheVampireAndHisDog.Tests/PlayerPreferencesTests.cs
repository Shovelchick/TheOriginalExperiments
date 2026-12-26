// 261206_code
// 261204_documentation

using TheVampireAndHisDog.Data;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests the config file that remembers the phase-strip triangles.</summary>
public class PlayerPreferencesTests
{
    /// <summary>With no file every triangle is off; a toggle saved to the file comes back on the next load.</summary>
    [Fact]
    public void TrianglesStartOffAndTheirChoiceIsRemembered()
    {
        string folder = Path.Combine(Path.GetTempPath(), "qotd-prefs-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "preferences.json");
        try
        {
            var first = PlayerPreferences.Load(path, 4);
            Assert.Equal(new bool[4], first.AutoAdvancePhase);

            first.AutoAdvancePhase[2] = true;
            first.Save();
            Assert.True(File.Exists(path));

            Assert.Equal([false, false, true, false], PlayerPreferences.Load(path, 4).AutoAdvancePhase);
            Assert.Equal([false, false, true], PlayerPreferences.Load(path, 3).AutoAdvancePhase);
            Assert.Equal([false, false, true, false, false], PlayerPreferences.Load(path, 5).AutoAdvancePhase);
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>A damaged config file is ignored and the triangles stay off.</summary>
    [Fact]
    public void ADamagedFileFallsBackToOff()
    {
        string file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, "{ not json");
            Assert.Equal(new bool[3], PlayerPreferences.Load(file, 3).AutoAdvancePhase);
        }
        finally
        {
            File.Delete(file);
        }
    }
}
