using IsleWin.Core;
using Xunit;

namespace IsleWin.Tests;

/// The panel backgrounds: his blend from black to glass over the open, and how the setting is stored and read.
public class LookTests
{
    [Theory]
    [InlineData(0.0, 0.0, 1.0)]   // closed on the notch: all black
    [InlineData(0.1, 0.0, 1.0)]   // the blend hasn't begun
    [InlineData(0.35, 0.0, 0.5)]  // half way through it (smoothstep's middle)
    [InlineData(0.6, 0.0, 0.0)]   // all glass, before the content fades in at 0.65
    [InlineData(1.0, 0.0, 0.0)]
    [InlineData(0.0, 1.0, 0.0)]   // off the notch nothing covers it, closed or open
    [InlineData(0.0, 0.5, 0.5)]
    public void BlackCover(double progress, double lift, double expected) =>
        Assert.Equal(expected, IslandGlass.BlackCover(progress, lift), 6);

    [Fact]
    public void ShowsGlass_OnlyPastTheBlendsStart_OrOffTheNotch()
    {
        Assert.False(IslandGlass.ShowsGlass(0.1, 0));
        Assert.True(IslandGlass.ShowsGlass(0.11, 0));
        Assert.True(IslandGlass.ShowsGlass(0, 1));
    }

    [Fact]
    public void GlassOpen_IsItsTint_AndClosed_IsBlack()
    {
        Assert.Equal(0.25, IslandGlass.Over(IslandGlass.BlackCover(1, 0), IslandGlass.GlassTint), 6);
        Assert.Equal(1.0, IslandGlass.Over(IslandGlass.BlackCover(0, 0), IslandGlass.GlassTint), 6);
    }

    [Fact]
    public void PrismCap_TakesWhiteToHisLightest()
    {
        // his capLightest: 0.82 × 0.34 + 0.18
        Assert.Equal(0.4588, 1 - IslandGlass.CapBlack, 4);
    }

    [Theory]
    [InlineData("black", PanelBackground.Black)]
    [InlineData("glass", PanelBackground.Glass)]
    [InlineData("prism", PanelBackground.Prism)]
    [InlineData("smoked", PanelBackground.Glass)] // his retired backgrounds read as Glass
    [InlineData("fade", PanelBackground.Glass)]
    [InlineData("neon", PanelBackground.Black)]   // anything unknown stays black
    public void StoredBackground_ReadsAsHisDoes(string stored, PanelBackground expected) =>
        Assert.Equal(expected, new IsleSettings { PanelBackground = stored }.Background);

    [Fact]
    public void Settings_KeepHisKeys_AndDefaults()
    {
        var dir = Directory.CreateTempSubdirectory("isle-look").FullName;
        try
        {
            var path = Path.Combine(dir, "settings.json");
            var fresh = IsleSettings.Load(path);
            Assert.Equal(PanelBackground.Black, fresh.Background);
            Assert.True(fresh.PanelNotchGlow);

            fresh.PanelBackground = PanelBackgrounds.Key(PanelBackground.Prism);
            fresh.PanelNotchGlow = false;
            fresh.Save();
            var json = File.ReadAllText(path);
            Assert.Contains("\"panelBackground\": \"prism\"", json);
            Assert.Contains("\"panelNotchGlow\": false", json);
            Assert.DoesNotContain("\"background\"", json);

            var back = IsleSettings.Load(path);
            Assert.Equal(PanelBackground.Prism, back.Background);
            Assert.False(back.PanelNotchGlow);
        }
        finally { Directory.Delete(dir, true); }
    }
}
