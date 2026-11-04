using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using TndUtils.Lid;

namespace TndUtils.Tests;

/// <summary>
/// Tester for Power-API-adapteren. Integrasjonstesten endrer lokk-valget på batteri i den ekte strømplanen
/// og skriver originalen tilbake. AC-verdien leses med <c>powercfg</c> før og etter, og skal være uendret.
/// </summary>
public sealed partial class PowerLidSettingStoreTests
{
    private readonly PowerLidSettingStore _store = new();

    /// <summary>
    /// Skriver «Ikke gjør noe» og «Hvilemodus» på batteri, leser tilbake via API-et og <c>powercfg</c>,
    /// og krever at AC-verdien er uendret. Original DC-verdi skrives tilbake til slutt.
    /// </summary>
    /// <returns>En oppgave som fullføres når testen er ferdig.</returns>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task WriteBattery_RoundTrip_LeavesAcUnchanged()
    {
        LidReadResult original = _store.ReadBattery();
        Assert.Equal(0u, original.ErrorCode);
        Assert.NotNull(original.Value);
        LidAction originalDc = original.Value.Value;
        (uint acBefore, uint dcBefore) = await ReadPowercfgAsync();
        Assert.Equal((uint)originalDc, dcBefore);

        try
        {
            Assert.Equal(0u, _store.WriteBattery(LidAction.DoNothing));
            Assert.Equal(new LidReadResult(LidAction.DoNothing, 0), _store.ReadBattery());
            (uint acAfterDoNothing, uint dcAfterDoNothing) = await ReadPowercfgAsync();
            Assert.Equal(0x00000000u, dcAfterDoNothing);
            Assert.Equal(acBefore, acAfterDoNothing);

            Assert.Equal(0u, _store.WriteBattery(LidAction.Sleep));
            Assert.Equal(new LidReadResult(LidAction.Sleep, 0), _store.ReadBattery());
            (uint acAfterSleep, uint dcAfterSleep) = await ReadPowercfgAsync();
            Assert.Equal(0x00000001u, dcAfterSleep);
            Assert.Equal(acBefore, acAfterSleep);
        }
        finally
        {
            _store.WriteBattery(originalDc);
        }

        (uint acRestored, uint dcRestored) = await ReadPowercfgAsync();
        Assert.Equal(acBefore, acRestored);
        Assert.Equal((uint)originalDc, dcRestored);
    }

    /// <summary>
    /// Kjente indekser 0–3 blir handlinger; alt annet blir <see langword="null"/> (aldri en udefinert enum-verdi).
    /// </summary>
    /// <param name="index">Indeksen fra strømplanen.</param>
    /// <param name="expected">Forventet handling.</param>
    [Theory]
    [InlineData(0u, LidAction.DoNothing)]
    [InlineData(1u, LidAction.Sleep)]
    [InlineData(2u, LidAction.Hibernate)]
    [InlineData(3u, LidAction.ShutDown)]
    [InlineData(4u, null)]
    [InlineData(uint.MaxValue, null)]
    public void ToAction_MapsKnownIndexesAndRejectsOthers(uint index, LidAction? expected)
    {
        Assert.Equal(expected, PowerLidSettingStore.ToAction(index));
    }

    private static async Task<(uint Ac, uint Dc)> ReadPowercfgAsync()
    {
        ProcessStartInfo startInfo = new("powercfg.exe")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        startInfo.ArgumentList.Add("/qh");
        startInfo.ArgumentList.Add("SCHEME_CURRENT");
        startInfo.ArgumentList.Add("SUB_BUTTONS");
        startInfo.ArgumentList.Add("LIDACTION");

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
