using TndUtils.Lid;
using TndUtils.Localization;
using TndUtils.Policy;
using TndUtils.Timeouts;

namespace TndUtils.Tests;

/// <summary>
/// Tester for de engelske og norske tekstene. Forventet tekst er ordrett fra spec-tabellene.
/// </summary>
public class UiTextsTests
{
    /// <summary>
    /// <see cref="UiTexts.For"/> gir de faste instansene, og <see cref="UiTexts.Language"/> stemmer.
    /// </summary>
    [Fact]
    public void For_ReturnsSingletons()
    {
        Assert.Same(UiTexts.English, UiTexts.For(UiLanguage.English));
        Assert.Same(UiTexts.Norwegian, UiTexts.For(UiLanguage.Norwegian));
        Assert.Equal(UiLanguage.English, UiTexts.English.Language);
        Assert.Equal(UiLanguage.Norwegian, UiTexts.Norwegian.Language);
    }

    /// <summary>
    /// Etikettene for lokk-handlingene følger lokk-tabellen.
    /// </summary>
    /// <param name="language">Språket.</param>
    /// <param name="action">Handlingen.</param>
    /// <param name="expected">Forventet etikett.</param>
    [Theory]
    [InlineData(UiLanguage.English, LidAction.DoNothing, "Do nothing")]
    [InlineData(UiLanguage.English, LidAction.Sleep, "Sleep")]
    [InlineData(UiLanguage.English, LidAction.Hibernate, "Hibernate")]
    [InlineData(UiLanguage.English, LidAction.ShutDown, "Shut down")]
    [InlineData(UiLanguage.Norwegian, LidAction.DoNothing, "Ikke gjør noe")]
    [InlineData(UiLanguage.Norwegian, LidAction.Sleep, "Hvilemodus")]
    [InlineData(UiLanguage.Norwegian, LidAction.Hibernate, "Dvalemodus")]
    [InlineData(UiLanguage.Norwegian, LidAction.ShutDown, "Avslutt")]
    public void LidLabel_MatchesSpec(UiLanguage language, LidAction action, string expected) =>
        Assert.Equal(expected, UiTexts.For(language).LidLabel(action));

    /// <summary>
    /// Udefinert lokk-handling kaster på begge språk.
    /// </summary>
    /// <param name="language">Språket.</param>
    [Theory]
    [InlineData(UiLanguage.English)]
    [InlineData(UiLanguage.Norwegian)]
    public void LidLabel_Undefined_Throws(UiLanguage language) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => UiTexts.For(language).LidLabel((LidAction)99));

    /// <summary>
    /// Overskrift, tooltip, lesefeil og varsler for lokket følger lokk-tabellen.
    /// </summary>
    /// <param name="language">Språket.</param>
    /// <param name="header">Overskrift i menyen.</param>
    /// <param name="tooltip">Tooltip med verdien <c>Sleep</c>.</param>
    /// <param name="tooltipLocked">Tooltip ved lås.</param>
    /// <param name="tooltipUnknown">Tooltip uten verdi.</param>
    /// <param name="readError">Lesefeil-linja med kode 5.</param>
    /// <param name="writeErrorTitle">Skrivefeil, tittel.</param>
    /// <param name="mismatchTitle">Avvik, tittel.</param>
    /// <param name="revertTitle">Endret utenfra, tittel.</param>
    /// <param name="revertText">Endret utenfra, tekst.</param>
    [Theory]
    [InlineData(
        UiLanguage.English,
        "Lid close on battery",
        "TND Utils — Lid on battery: Sleep",
        "TND Utils — Lid on battery: locked by IT policy",
        "TND Utils — Lid on battery: unknown",
        "Could not read the lid setting (error 5)",
        "Could not change the lid setting",
        "Lid setting not changed",
        "Lid setting changed",
        "The lid setting was changed back by something else (probably IT policy).")]
    [InlineData(
        UiLanguage.Norwegian,
        "Lokk lukket på batteri",
        "TND Utils — Lokk på batteri: Hvilemodus",
        "TND Utils — Lokk på batteri: låst av IT-policy",
        "TND Utils — Lokk på batteri: ukjent",
        "Kunne ikke lese lokk-valget (feil 5)",
        "Kunne ikke endre lokk-valget",
        "Lokk-valget ble ikke endret",
        "Lokk-valget endret",
        "Lokk-valget ble endret tilbake av noe annet (trolig IT-policy).")]
    public void LidTexts_MatchSpec(
        UiLanguage language,
        string header,
        string tooltip,
        string tooltipLocked,
        string tooltipUnknown,
        string readError,
        string writeErrorTitle,
        string mismatchTitle,
        string revertTitle,
        string revertText)
    {
        UiTexts texts = UiTexts.For(language);

        Assert.Equal(header, texts.LidMenuHeader);
        Assert.Equal(tooltip, texts.LidTooltip(new LidStatus(LidAction.Sleep, null, 0)));
        Assert.Equal(tooltipLocked, texts.LidTooltip(new LidStatus(LidAction.Sleep, new PolicyLock(LidAction.Sleep, PolicySource.Intune), 0)));
        Assert.Equal(tooltipLocked, texts.LidTooltip(new LidStatus(null, new PolicyLock(null, PolicySource.Intune), 0)));
        Assert.Equal(tooltipUnknown, texts.LidTooltip(new LidStatus(null, null, 0)));
        Assert.Equal(readError, texts.LidReadErrorLine(5));
        Assert.Equal(writeErrorTitle, texts.LidWriteErrorTitle);
        Assert.Equal(mismatchTitle, texts.LidMismatchTitle);
        Assert.Equal(revertTitle, texts.LidRevertTitle);
        Assert.Equal(revertText, texts.LidRevertText);
    }

    /// <summary>
    /// Tekstene for hvilemodus og skjerm følger tabellen for hvilemodus og skjerm.
    /// </summary>
    /// <param name="language">Språket.</param>
    /// <param name="kind">Innstillingen.</param>
    /// <param name="title">Tittel.</param>
    /// <param name="menuTitle">Undermeny med 2700 sekunder.</param>
    /// <param name="menuTitleUnknown">Undermeny uten verdi.</param>
    /// <param name="readError">Lesefeil-linja med kode 2.</param>
    /// <param name="writeErrorTitle">Skrivefeil, tittel.</param>
    /// <param name="mismatchTitle">Avvik, tittel.</param>
    /// <param name="revertTitle">Endret utenfra, tittel.</param>
    /// <param name="revertText">Endret utenfra, tekst.</param>
    [Theory]
    [InlineData(
        UiLanguage.English,
        TimeoutKind.Sleep,
        "Sleep on battery",
        "Sleep on battery: 45 min",
        "Sleep on battery: unknown",
        "Could not read the sleep setting (error 2)",
        "Could not change the sleep setting",
        "Sleep setting not changed",
        "Sleep setting changed",
        "The sleep setting was changed back by something else (probably IT policy).")]
    [InlineData(
        UiLanguage.English,
        TimeoutKind.Display,
        "Screen off on battery",
        "Screen off on battery: 45 min",
        "Screen off on battery: unknown",
        "Could not read the screen setting (error 2)",
        "Could not change the screen setting",
        "Screen setting not changed",
        "Screen setting changed",
        "The screen setting was changed back by something else (probably IT policy).")]
    [InlineData(
        UiLanguage.Norwegian,
        TimeoutKind.Sleep,
        "Hvilemodus på batteri",
        "Hvilemodus på batteri: 45 min",
        "Hvilemodus på batteri: ukjent",
        "Kunne ikke lese hvilemodus-valget (feil 2)",
        "Kunne ikke endre hvilemodus-valget",
        "Hvilemodus-valget ble ikke endret",
        "Hvilemodus-valget endret",
        "Hvilemodus-valget ble endret tilbake av noe annet (trolig IT-policy).")]
    [InlineData(
        UiLanguage.Norwegian,
        TimeoutKind.Display,
        "Skjerm av på batteri",
        "Skjerm av på batteri: 45 min",
        "Skjerm av på batteri: ukjent",
        "Kunne ikke lese skjerm-valget (feil 2)",
        "Kunne ikke endre skjerm-valget",
        "Skjerm-valget ble ikke endret",
        "Skjerm-valget endret",
        "Skjerm-valget ble endret tilbake av noe annet (trolig IT-policy).")]
    public void TimeoutTexts_MatchSpec(
        UiLanguage language,
        TimeoutKind kind,
        string title,
        string menuTitle,
        string menuTitleUnknown,
        string readError,
        string writeErrorTitle,
        string mismatchTitle,
        string revertTitle,
        string revertText)
    {
        UiTexts texts = UiTexts.For(language);

        Assert.Equal(title, texts.TimeoutTitle(kind));
        Assert.Equal(menuTitle, texts.TimeoutMenuTitle(kind, 2700u));
        Assert.Equal(menuTitleUnknown, texts.TimeoutMenuTitle(kind, null));
        Assert.Equal(readError, texts.TimeoutReadErrorLine(kind, 2));
        Assert.Equal(writeErrorTitle, texts.TimeoutWriteErrorTitle(kind));
        Assert.Equal(mismatchTitle, texts.TimeoutMismatchTitle(kind));
        Assert.Equal(revertTitle, texts.TimeoutRevertTitle(kind));
        Assert.Equal(revertText, texts.TimeoutRevertText(kind));
    }

    /// <summary>
    /// Varighetene følger varighet-tabellen.
    /// </summary>
    /// <param name="language">Språket.</param>
    /// <param name="seconds">Varigheten i sekunder.</param>
    /// <param name="expected">Forventet tekst.</param>
    [Theory]
    [InlineData(UiLanguage.English, 0u, "Never")]
    [InlineData(UiLanguage.English, 180u, "3 min")]
    [InlineData(UiLanguage.English, 2700u, "45 min")]
    [InlineData(UiLanguage.English, 3540u, "59 min")]
    [InlineData(UiLanguage.English, 3600u, "1 hour")]
    [InlineData(UiLanguage.English, 7200u, "2 hours")]
    [InlineData(UiLanguage.English, 5400u, "1 h 30 min")]
    [InlineData(UiLanguage.English, 90u, "90 s")]
    [InlineData(UiLanguage.English, 3630u, "3630 s")]
    [InlineData(UiLanguage.Norwegian, 0u, "Aldri")]
    [InlineData(UiLanguage.Norwegian, 180u, "3 min")]
    [InlineData(UiLanguage.Norwegian, 2700u, "45 min")]
    [InlineData(UiLanguage.Norwegian, 3540u, "59 min")]
    [InlineData(UiLanguage.Norwegian, 3600u, "1 time")]
    [InlineData(UiLanguage.Norwegian, 7200u, "2 timer")]
    [InlineData(UiLanguage.Norwegian, 5400u, "1 t 30 min")]
    [InlineData(UiLanguage.Norwegian, 90u, "90 s")]
    [InlineData(UiLanguage.Norwegian, 3630u, "3630 s")]
    public void FormatDuration_MatchesSpec(UiLanguage language, uint seconds, string expected) =>
        Assert.Equal(expected, UiTexts.For(language).FormatDuration(seconds));

    /// <summary>
    /// De felles tekstene og tray-tekstene følger felles-tabellen.
    /// </summary>
    /// <param name="language">Språket.</param>
    /// <param name="unknown">Ukjent verdi.</param>
    /// <param name="lockLine">Lås-linja med verdien <c>45 min</c>.</param>
    /// <param name="lockLineNoValue">Lås-linja uten verdi.</param>
    /// <param name="currentLine">Verdi utenfor valgene, <c>20 min</c>.</param>
    /// <param name="mismatchText">Avvik, tekst.</param>
    /// <param name="writeErrorText">Skrivefeil, tekst med kode 5.</param>
    /// <param name="startWithWindows">Start med Windows.</param>
    /// <param name="exit">Avslutt appen.</param>
    /// <param name="startupFailedTitle">Autostart feilet, tittel.</param>
    /// <param name="startupFailedText">Autostart feilet, tekst.</param>
    [Theory]
    [InlineData(
        UiLanguage.English,
        "unknown",
        "Locked by IT policy: 45 min",
        "Locked by IT policy",
        "Current: 20 min",
        "Windows did not accept the change — probably controlled by policy.",
        "Windows returned error code 5 (0x00000005). The setting is unchanged.",
        "Start with Windows",
        "Exit",
        "Could not change Start with Windows",
        "The setting was not saved. See the log for details.")]
    [InlineData(
        UiLanguage.Norwegian,
        "ukjent",
        "Låst av IT-policy: 45 min",
        "Låst av IT-policy",
        "Nå: 20 min",
        "Windows godtok ikke endringen — trolig styrt av policy.",
        "Windows svarte med feilkode 5 (0x00000005). Valget er uendret.",
        "Start med Windows",
        "Avslutt",
        "Kunne ikke endre Start med Windows",
        "Innstillingen ble ikke lagret. Se loggen for detaljer.")]
    public void CommonTexts_MatchSpec(
        UiLanguage language,
        string unknown,
        string lockLine,
        string lockLineNoValue,
        string currentLine,
        string mismatchText,
        string writeErrorText,
        string startWithWindows,
        string exit,
        string startupFailedTitle,
        string startupFailedText)
    {
        UiTexts texts = UiTexts.For(language);

        Assert.Equal(unknown, texts.Unknown);
        Assert.Equal(lockLine, texts.LockLine("45 min"));
        Assert.Equal(lockLineNoValue, texts.LockLine(null));
        Assert.Equal(currentLine, texts.CurrentLine("20 min"));
        Assert.Equal(mismatchText, texts.MismatchText);
        Assert.Equal(writeErrorText, texts.WriteErrorText(5));
        Assert.Equal(startWithWindows, texts.StartWithWindows);
        Assert.Equal(exit, texts.Exit);
        Assert.Equal(startupFailedTitle, texts.StartupFailedTitle);
        Assert.Equal(startupFailedText, texts.StartupFailedText);
    }

    /// <summary>
    /// En feilkode over <see cref="int.MaxValue"/> (typisk HRESULT) skrives som positivt desimaltall og med 8 heksadesimale sifre.
    /// </summary>
    /// <param name="language">Språket.</param>
    /// <param name="expected">Forventet tekst.</param>
    [Theory]
    [InlineData(UiLanguage.English, "Windows returned error code 2147942405 (0x80070005). The setting is unchanged.")]
    [InlineData(UiLanguage.Norwegian, "Windows svarte med feilkode 2147942405 (0x80070005). Valget er uendret.")]
    public void WriteErrorText_HResultCode_FormatsDecimalAndHex(UiLanguage language, string expected)
    {
        Assert.Equal(expected, UiTexts.For(language).WriteErrorText(0x80070005u));
    }
}
