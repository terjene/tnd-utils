using TndUtils.Timeouts;

namespace TndUtils.Tests;

/// <summary>
/// Tester for innstillingene for hvilemodus og skjerm: type, valg og hvor de ligger.
/// </summary>
public class TimeoutSettingTests
{
    /// <summary>
    /// Hver innstilling har riktig <see cref="TimeoutKind"/>, som gir tekstene.
    /// </summary>
    [Fact]
    public void Kind_MatchesSetting()
    {
        Assert.Equal(TimeoutKind.Sleep, TimeoutSetting.Sleep.Kind);
        Assert.Equal(TimeoutKind.Display, TimeoutSetting.Display.Kind);
    }

    /// <summary>
    /// Valgene i sekunder er de som står i spec-en, i samme rekkefølge.
    /// </summary>
    [Fact]
    public void Choices_MatchSpec()
    {
        Assert.Equal([300u, 900u, 1800u, 2700u, 3600u, 7200u, 0u], TimeoutSetting.Sleep.ChoicesSeconds);
        Assert.Equal([180u, 600u, 900u, 1800u], TimeoutSetting.Display.ChoicesSeconds);
    }

    /// <summary>
    /// GUID-ene, GPO-stien og MDM-verdinavnet for hvilemodus stemmer med spec-en.
    /// </summary>
    [Fact]
    public void Sleep_IdentifiersMatchSpec()
    {
        TimeoutSetting s = TimeoutSetting.Sleep;

        Assert.Equal(new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20"), s.Subgroup);
        Assert.Equal(new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da"), s.Setting);
        Assert.Equal(@"SOFTWARE\Policies\Microsoft\Power\PowerSettings\29F6C1DB-86DA-48C5-9FDB-F2B67B1F44DA", s.GpoPath);
        Assert.Equal("StandbyTimeoutOnBattery", s.MdmValueName);
    }

    /// <summary>
    /// GUID-ene, GPO-stien og MDM-verdinavnet for skjerm stemmer med spec-en.
    /// </summary>
    [Fact]
    public void Display_IdentifiersMatchSpec()
    {
        TimeoutSetting s = TimeoutSetting.Display;

        Assert.Equal(new Guid("7516b95f-f776-4464-8c53-06167f40cc99"), s.Subgroup);
        Assert.Equal(new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e"), s.Setting);
        Assert.Equal(@"SOFTWARE\Policies\Microsoft\Power\PowerSettings\3C0BC021-C8A8-4E07-A973-6B14CBCB2B7E", s.GpoPath);
        Assert.Equal("DisplayOffTimeoutOnBattery", s.MdmValueName);
    }

    /// <summary>
    /// Samme instans returneres hver gang, så modulene kan sammenligne på referanse.
    /// </summary>
    [Fact]
    public void StaticInstances_AreStable()
    {
        Assert.Same(TimeoutSetting.Sleep, TimeoutSetting.Sleep);
        Assert.Same(TimeoutSetting.Display, TimeoutSetting.Display);
    }
}
