using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using TndUtils.Timeouts;

namespace TndUtils.Tests;

/// <summary>
/// Tester for Power-API-adapteren for tidsavbrudd. Integrasjonstestene endrer hvilemodus og skjerm av på batteri
/// i den ekte strømplanen og skriver originalen tilbake. AC-verdien leses med <c>powercfg</c> før og etter, og skal være uendret.
/// </summary>
public sealed partial class PowerTimeoutSettingStoreTests
{
    /// <summary>
    /// Skriver 900 og 0 sekunder for hvilemodus på batteri og krever at DC følger og AC er uendret.
    /// </summary>
    /// <returns>En oppgave som fullføres når testen er ferdig.</returns>
    [Fact]
    [Trait("Category", "Integration")]
    public Task Sleep_WriteBattery_RoundTrip_LeavesAcUnchanged() =>
        RoundTripAsync(TimeoutSetting.Sleep, "SUB_SLEEP", "STANDBYIDLE", 900u, 0u);

    /// <summary>
    /// Skriver 180 og 1800 sekunder for skjerm av på batteri og krever at DC følger og AC er uendret.
    /// </summary>
    /// <returns>En oppgave som fullføres når testen er ferdig.</returns>
    [Fact]
    [Trait("Category", "Integration")]
    public Task Display_WriteBattery_RoundTrip_LeavesAcUnchanged() =>
        RoundTripAsync(TimeoutSetting.Display, "SUB_VIDEO", "VIDEOIDLE", 180u, 1800u);

    // Leser originalen, skriver to verdier og sjekker hver mot API-et og powercfg. Originalen skrives tilbake i finally.
    private static async Task RoundTripAsync(TimeoutSetting setting, string subgroupAlias, string settingAlias, uint first, uint second)
    {
        PowerTimeoutSettingStore store = new(setting.Subgroup, setting.Setting);
        TimeoutReadResult original = store.ReadBattery();
        Assert.Equal(0u, original.ErrorCode);
        Assert.NotNull(original.Seconds);
        uint originalDc = original.Seconds.Value;
        (uint acBefore, uint dcBefore) = await ReadPowercfgAsync(subgroupAlias, settingAlias);
        Assert.Equal(originalDc, dcBefore);

        try
        {
            foreach (uint seconds in new[] { first, second })
            {
                Assert.Equal(0u, store.WriteBattery(seconds));
                Assert.Equal(new TimeoutReadResult(seconds, 0), store.ReadBattery());
                (uint acAfter, uint dcAfter) = await ReadPowercfgAsync(subgroupAlias, settingAlias);
                Assert.Equal(seconds, dcAfter);
                Assert.Equal(acBefore, acAfter);
            }
        }
        finally
        {
            store.WriteBattery(originalDc);
        }

        (uint acRestored, uint dcRestored) = await ReadPowercfgAsync(subgroupAlias, settingAlias);
        Assert.Equal(acBefore, acRestored);
        Assert.Equal(originalDc, dcRestored);
    }

    // Samme powercfg-kall som i PowerLidSettingStoreTests, men med undergruppe og innstilling som parametre.
    private static async Task<(uint Ac, uint Dc)> ReadPowercfgAsync(string subgroupAlias, string settingAlias)
    {
        ProcessStartInfo startInfo = new("powercfg.exe")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        startInfo.ArgumentList.Add("/qh");
        startInfo.ArgumentList.Add("SCHEME_CURRENT");
        startInfo.ArgumentList.Add(subgroupAlias);
        startInfo.ArgumentList.Add(settingAlias);

        using Process process = Process.Start(startInfo)!;
        string output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        Assert.True(process.ExitCode == 0, $"powercfg feilet med {process.ExitCode}: {output}");

        Match ac = AcRegex().Match(output);
        Match dc = DcRegex().Match(output);
        Assert.True(ac.Success && dc.Success, $"Fant ikke AC/DC-indeks i powercfg-utdata: {output}");
        return (ParseHex(ac), ParseHex(dc));
    }

    private static uint ParseHex(Match match) =>
        uint.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"Current AC Power Setting Index:\s*0x([0-9a-fA-F]+)")]
    private static partial Regex AcRegex();

    [GeneratedRegex(@"Current DC Power Setting Index:\s*0x([0-9a-fA-F]+)")]
    private static partial Regex DcRegex();
}
