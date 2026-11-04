using TndUtils.Tray;

namespace TndUtils.Tests;

/// <summary>
/// Tester for lasting av tray-ikoner: filsti, tema og reserveikon.
/// </summary>
public class IconSetTests
{
    /// <summary>
    /// Stien er <c>{base}Icons\{tilstand}-{tema}.ico</c> med små bokstaver.
    /// </summary>
    /// <param name="state">Ikon-tilstanden.</param>
    /// <param name="light">Om oppgavelinja er lys.</param>
    /// <param name="fileName">Forventet filnavn.</param>
    [Theory]
    [InlineData(TrayIconState.Sleep, true, "sleep-light.ico")]
    [InlineData(TrayIconState.Awake, false, "awake-dark.ico")]
    [InlineData(TrayIconState.Locked, true, "locked-light.ico")]
    [InlineData(TrayIconState.Unknown, false, "unknown-dark.ico")]
    public void PathFor_BuildsIconsPath(TrayIconState state, bool light, string fileName)
    {
        string path = IconSet.PathFor(@"C:\App\", state, light);

        Assert.Equal(@"C:\App\Icons\" + fileName, path);
    }

    /// <summary>
    /// Bare DWORD 1 i <c>SystemUsesLightTheme</c> betyr lys oppgavelinje.
    /// </summary>
    [Fact]
    public void IsLightThemeValue_OnlyOneIsLight()
    {
        Assert.True(IconSet.IsLightThemeValue(1));
        Assert.False(IconSet.IsLightThemeValue(0));
        Assert.False(IconSet.IsLightThemeValue(null));
        Assert.False(IconSet.IsLightThemeValue("1"));
    }

    /// <summary>
    /// Ikonene ligger ved siden av exe-en og lastes som egne ikoner.
    /// </summary>
    [Fact]
    public void Load_ExistingFile_ReturnsOwnedIcon()
    {
        List<string> log = [];
        IconSet icons = new(AppContext.BaseDirectory, log.Add);

        LoadedIcon icon = icons.Load(TrayIconState.Awake, light: true, dpi: 96);
        try
        {
            Assert.True(icon.Owned);
            Assert.False(icon.Handle.IsNull);
            Assert.Empty(log);
        }
        finally
        {
            IconSet.Release(icon);
        }
    }

    /// <summary>
    /// Mangler fila, logges det og systemets appikon brukes.
    /// </summary>
    [Fact]
    public void Load_MissingFile_LogsAndFallsBackToApplicationIcon()
    {
        List<string> log = [];
        string empty = Path.Combine(Path.GetTempPath(), "TndUtils.Tests.NoIcons", Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar;
        IconSet icons = new(empty, log.Add);

        LoadedIcon icon = icons.Load(TrayIconState.Sleep, light: false, dpi: 96);

        Assert.False(icon.Owned);
        Assert.False(icon.Handle.IsNull);
        string line = Assert.Single(log);
        Assert.Equal($"Icon not found: {Path.Combine(empty, "Icons", "sleep-dark.ico")}. Using the default icon.", line);
        IconSet.Release(icon);
    }
}
