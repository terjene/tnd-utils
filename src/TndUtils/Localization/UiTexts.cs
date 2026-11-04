using TndUtils.Lid;
using TndUtils.Timeouts;

namespace TndUtils.Localization;

/// <summary>
/// Alle tekstene i meny, undermenyer, tooltip og varsler for ett språk. Hvert språk har sin egen
/// underklasse med alle tekstene samlet. Bruk <see cref="English"/>, <see cref="Norwegian"/> eller <see cref="For"/>.
/// </summary>
public abstract class UiTexts
{
    /// <summary>
    /// De engelske tekstene.
    /// </summary>
    public static UiTexts English { get; } = new EnglishUiTexts();

    /// <summary>
    /// De norske tekstene.
    /// </summary>
    public static UiTexts Norwegian { get; } = new NorwegianUiTexts();

    /// <summary>
    /// Gir tekstene for et språk.
    /// </summary>
    /// <param name="language">Språket.</param>
    /// <returns><see cref="Norwegian"/> for norsk, ellers <see cref="English"/>.</returns>
    public static UiTexts For(UiLanguage language) => language == UiLanguage.Norwegian ? Norwegian : English;

    /// <summary>
    /// Språket tekstene er på.
    /// </summary>
    public abstract UiLanguage Language { get; }

    // Lokk

    /// <summary>
    /// Overskriften over lokk-valgene i menyen.
    /// </summary>
    public abstract string LidMenuHeader { get; }

    /// <summary>
    /// Gir etiketten for en lokk-handling.
    /// </summary>
    /// <param name="action">Handlingen.</param>
    /// <returns>Etiketten, f.eks. <c>Sleep</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Verdien er ikke en definert <see cref="LidAction"/>.</exception>
    public abstract string LidLabel(LidAction action);

    /// <summary>
    /// Gir tooltip-teksten for tray-ikonet. Policy-lås går foran ukjent verdi.
    /// </summary>
    /// <param name="status">Gjeldende status.</param>
    /// <returns>Tooltip-teksten.</returns>
    public abstract string LidTooltip(LidStatus status);

    /// <summary>
    /// Gir lesefeil-linja for lokket.
    /// </summary>
    /// <param name="code">Feilkoden fra Windows.</param>
    /// <returns>Lesefeil-linja.</returns>
    public abstract string LidReadErrorLine(uint code);

    /// <summary>
    /// Tittelen i skrivefeil-varselet for lokket.
    /// </summary>
    public abstract string LidWriteErrorTitle { get; }

    /// <summary>
    /// Tittelen i avviksvarselet for lokket.
    /// </summary>
    public abstract string LidMismatchTitle { get; }

    /// <summary>
    /// Tittelen i varselet om at lokk-valget ble endret utenfra.
    /// </summary>
    public abstract string LidRevertTitle { get; }

    /// <summary>
    /// Teksten i varselet om at lokk-valget ble endret utenfra.
    /// </summary>
    public abstract string LidRevertText { get; }

    // Hvilemodus og skjerm

    /// <summary>
    /// Formaterer en varighet i sekunder, f.eks. <c>45 min</c>. <c>0</c> betyr aldri.
    /// </summary>
    /// <param name="seconds">Varigheten i sekunder.</param>
    /// <returns>Den formaterte teksten.</returns>
    public abstract string FormatDuration(uint seconds);

    /// <summary>
    /// Gir tittelen for en innstilling, f.eks. <c>Sleep on battery</c>.
    /// </summary>
    /// <param name="kind">Innstillingen.</param>
    /// <returns>Tittelen.</returns>
    public abstract string TimeoutTitle(TimeoutKind kind);

    /// <summary>
    /// Gir teksten på undermenyen: <c>{tittel}: {verdi}</c>, eller <c>{tittel}: {ukjent}</c> uten verdi.
    /// </summary>
    /// <param name="kind">Innstillingen.</param>
    /// <param name="seconds">Gjeldende verdi i sekunder, eller <see langword="null"/> ved lesefeil eller ukjent verdi.</param>
    /// <returns>Menyteksten.</returns>
    public string TimeoutMenuTitle(TimeoutKind kind, uint? seconds) =>
        TimeoutTitle(kind) + ": " + (seconds is uint s ? FormatDuration(s) : Unknown);

    /// <summary>
    /// Gir lesefeil-linja for en innstilling.
    /// </summary>
    /// <param name="kind">Innstillingen som ikke kunne leses.</param>
    /// <param name="code">Feilkoden fra Windows.</param>
    /// <returns>Lesefeil-linja.</returns>
    public abstract string TimeoutReadErrorLine(TimeoutKind kind, uint code);

    /// <summary>
    /// Gir tittelen i skrivefeil-varselet for en innstilling.
    /// </summary>
    /// <param name="kind">Innstillingen som ikke kunne skrives.</param>
    /// <returns>Tittelen.</returns>
    public abstract string TimeoutWriteErrorTitle(TimeoutKind kind);

    /// <summary>
    /// Gir tittelen i avviksvarselet for en innstilling.
    /// </summary>
    /// <param name="kind">Innstillingen som ikke ble endret.</param>
    /// <returns>Tittelen.</returns>
    public abstract string TimeoutMismatchTitle(TimeoutKind kind);

    /// <summary>
    /// Gir tittelen i varselet om at en innstilling ble endret utenfra.
    /// </summary>
    /// <param name="kind">Innstillingen som ble endret.</param>
    /// <returns>Tittelen.</returns>
    public abstract string TimeoutRevertTitle(TimeoutKind kind);

    /// <summary>
    /// Gir teksten i varselet om at en innstilling ble endret utenfra.
    /// </summary>
    /// <param name="kind">Innstillingen som ble endret.</param>
    /// <returns>Teksten.</returns>
    public abstract string TimeoutRevertText(TimeoutKind kind);

    // Felles

    /// <summary>
    /// Ordet for ukjent verdi, f.eks. <c>unknown</c>.
    /// </summary>
    public abstract string Unknown { get; }

    /// <summary>
    /// Gir lås-linja: prefikset og verdien, eller bare prefikset uten verdi.
    /// </summary>
    /// <param name="value">Verdien policyen låser til, allerede formatert, eller <see langword="null"/> hvis den ikke kunne tolkes.</param>
    /// <returns>Lås-linja.</returns>
    public abstract string LockLine(string? value);

    /// <summary>
    /// Gir linja for en verdi som ikke er blant valgene.
    /// </summary>
    /// <param name="value">Gjeldende verdi, allerede formatert.</param>
    /// <returns>Linja, f.eks. <c>Current: 20 min</c>.</returns>
    public abstract string CurrentLine(string value);

    /// <summary>
    /// Teksten i avviksvarselet: Windows godtok skrivingen, men verdien ble ikke endret.
    /// </summary>
    public abstract string MismatchText { get; }

    /// <summary>
    /// Gir teksten i skrivefeil-varselet med koden i desimal og heksadesimal.
    /// </summary>
    /// <param name="code">Feilkoden fra Windows.</param>
    /// <returns>Teksten.</returns>
    public abstract string WriteErrorText(uint code);

    // Tray

    /// <summary>
    /// Menypunktet for autostart.
    /// </summary>
    public abstract string StartWithWindows { get; }

    /// <summary>
    /// Menypunktet som avslutter appen.
    /// </summary>
    public abstract string Exit { get; }

    /// <summary>
    /// Tittelen i varselet når autostart ikke kunne endres.
    /// </summary>
    public abstract string StartupFailedTitle { get; }

    /// <summary>
    /// Teksten i varselet når autostart ikke kunne endres.
    /// </summary>
    public abstract string StartupFailedText { get; }
}
