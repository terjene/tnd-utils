namespace TndUtils.Timeouts;

/// <summary>
/// Beskriver en tidsavbrudd-innstilling på batteri (DC): hvor den ligger i strømplanen,
/// hvor IT-policy kan låse den, hvilken innstilling det er og valgene i menyen. Tekstene står i <see cref="Localization.UiTexts"/>.
/// </summary>
/// <param name="Subgroup">GUID for undergruppen i strømplanen, f.eks. <c>SUB_SLEEP</c>.</param>
/// <param name="Setting">GUID for selve innstillingen, f.eks. <c>STANDBYIDLE</c>.</param>
/// <param name="GpoPath">Registersti for gruppepolicy, relativ til HKLM. Verdien heter <c>DCSettingIndex</c>.</param>
/// <param name="MdmValueName">Navnet på Intune-verdien under <c>SOFTWARE\Microsoft\PolicyManager\current\device\Power</c>.</param>
/// <param name="Kind">Hvilken innstilling det er. Gir tekstene og navnet i loggen.</param>
/// <param name="ChoicesSeconds">Valgene i menyen i sekunder, i visningsrekkefølge. <c>0</c> betyr aldri.</param>
public sealed record TimeoutSetting(
    Guid Subgroup,
    Guid Setting,
    string GpoPath,
    string MdmValueName,
    TimeoutKind Kind,
    IReadOnlyList<uint> ChoicesSeconds)
{
    /// <summary>
    /// Hvilemodus på batteri (<c>STANDBYIDLE</c> i <c>SUB_SLEEP</c>).
    /// </summary>
    public static TimeoutSetting Sleep { get; } = new(
        new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20"),
        new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da"),
        @"SOFTWARE\Policies\Microsoft\Power\PowerSettings\29F6C1DB-86DA-48C5-9FDB-F2B67B1F44DA",
        "StandbyTimeoutOnBattery",
        TimeoutKind.Sleep,
        [300u, 900u, 1800u, 2700u, 3600u, 7200u, 0u]);

    /// <summary>
    /// Skjerm av på batteri (<c>VIDEOIDLE</c> i <c>SUB_VIDEO</c>).
    /// </summary>
    public static TimeoutSetting Display { get; } = new(
        new Guid("7516b95f-f776-4464-8c53-06167f40cc99"),
        new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e"),
        @"SOFTWARE\Policies\Microsoft\Power\PowerSettings\3C0BC021-C8A8-4E07-A973-6B14CBCB2B7E",
        "DisplayOffTimeoutOnBattery",
        TimeoutKind.Display,
        [180u, 600u, 900u, 1800u]);
}
