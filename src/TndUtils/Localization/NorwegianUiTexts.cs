using System.Globalization;
using TndUtils.Lid;
using TndUtils.Timeouts;

namespace TndUtils.Localization;

/// <summary>
/// De norske tekstene. Bruk <see cref="UiTexts.Norwegian"/>.
/// </summary>
internal sealed class NorwegianUiTexts : UiTexts
{
    private const string TooltipPrefix = "TND Utils — Lokk på batteri: ";
    private const string LockPrefix = "Låst av IT-policy";

    /// <summary>
    /// Lager de norske tekstene. Bruk <see cref="UiTexts.Norwegian"/>.
    /// </summary>
    internal NorwegianUiTexts()
    {
    }

    /// <inheritdoc/>
    public override UiLanguage Language => UiLanguage.Norwegian;

    /// <inheritdoc/>
    public override string LidMenuHeader => "Lokk lukket på batteri";

    /// <inheritdoc/>
    public override string LidLabel(LidAction action) => action switch
    {
        LidAction.DoNothing => "Ikke gjør noe",
        LidAction.Sleep => "Hvilemodus",
        LidAction.Hibernate => "Dvalemodus",
        LidAction.ShutDown => "Avslutt",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown lid action."),
    };

    /// <inheritdoc/>
    public override string LidTooltip(LidStatus status)
    {
        if (status.Lock is not null)
        {
            return TooltipPrefix + "låst av IT-policy";
        }

        if (status.Current is not LidAction current)
        {
            return TooltipPrefix + Unknown;
        }

        return TooltipPrefix + LidLabel(current);
    }

    /// <inheritdoc/>
    public override string LidReadErrorLine(uint code) =>
        string.Create(CultureInfo.InvariantCulture, $"Kunne ikke lese lokk-valget (feil {code})");

    /// <inheritdoc/>
    public override string LidWriteErrorTitle => "Kunne ikke endre lokk-valget";

    /// <inheritdoc/>
    public override string LidMismatchTitle => "Lokk-valget ble ikke endret";

    /// <inheritdoc/>
    public override string LidRevertTitle => "Lokk-valget endret";

    /// <inheritdoc/>
    public override string LidRevertText => "Lokk-valget ble endret tilbake av noe annet (trolig IT-policy).";

    /// <inheritdoc/>
    public override string FormatDuration(uint seconds)
    {
        if (seconds == 0)
        {
            return "Aldri";
        }

        if (seconds % 60 != 0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{seconds} s");
        }

        uint minutes = seconds / 60;
        if (minutes < 60)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{minutes} min");
        }

        uint hours = minutes / 60;
        uint restMinutes = minutes % 60;
        if (restMinutes == 0)
        {
            return hours == 1
                ? "1 time"
                : string.Create(CultureInfo.InvariantCulture, $"{hours} timer");
        }

        return string.Create(CultureInfo.InvariantCulture, $"{hours} t {restMinutes} min");
    }

    /// <inheritdoc/>
    public override string TimeoutTitle(TimeoutKind kind) => kind switch
    {
        TimeoutKind.Sleep => "Hvilemodus på batteri",
        TimeoutKind.Display => "Skjerm av på batteri",
        _ => throw UnknownKind(kind),
    };

    /// <inheritdoc/>
    public override string TimeoutReadErrorLine(TimeoutKind kind, uint code) =>
        string.Create(CultureInfo.InvariantCulture, $"Kunne ikke lese {Noun(kind)} (feil {code})");

    /// <inheritdoc/>
    public override string TimeoutWriteErrorTitle(TimeoutKind kind) => "Kunne ikke endre " + Noun(kind);

    /// <inheritdoc/>
    public override string TimeoutMismatchTitle(TimeoutKind kind) => CapitalNoun(kind) + " ble ikke endret";

    /// <inheritdoc/>
    public override string TimeoutRevertTitle(TimeoutKind kind) => CapitalNoun(kind) + " endret";

    /// <inheritdoc/>
    public override string TimeoutRevertText(TimeoutKind kind) =>
        CapitalNoun(kind) + " ble endret tilbake av noe annet (trolig IT-policy).";

    /// <inheritdoc/>
    public override string Unknown => "ukjent";

    /// <inheritdoc/>
    public override string LockLine(string? value) => value is null ? LockPrefix : LockPrefix + ": " + value;

    /// <inheritdoc/>
    public override string CurrentLine(string value) => "Nå: " + value;

    /// <inheritdoc/>
    public override string MismatchText => "Windows godtok ikke endringen — trolig styrt av policy.";

    /// <inheritdoc/>
    public override string WriteErrorText(uint code) =>
        string.Create(CultureInfo.InvariantCulture, $"Windows svarte med feilkode {code} (0x{code:X8}). Valget er uendret.");

    /// <inheritdoc/>
    public override string StartWithWindows => "Start med Windows";

    /// <inheritdoc/>
    public override string Exit => "Avslutt";

    /// <inheritdoc/>
    public override string StartupFailedTitle => "Kunne ikke endre Start med Windows";

    /// <inheritdoc/>
    public override string StartupFailedText => "Innstillingen ble ikke lagret. Se loggen for detaljer.";

    /// <summary>
    /// Gir substantivet med liten forbokstav, f.eks. <c>hvilemodus-valget</c>.
    /// </summary>
    private static string Noun(TimeoutKind kind) => kind switch
    {
        TimeoutKind.Sleep => "hvilemodus-valget",
        TimeoutKind.Display => "skjerm-valget",
        _ => throw UnknownKind(kind),
    };

    /// <summary>
    /// Gir substantivet med stor forbokstav, f.eks. <c>Hvilemodus-valget</c>.
    /// </summary>
    private static string CapitalNoun(TimeoutKind kind) => kind switch
    {
        TimeoutKind.Sleep => "Hvilemodus-valget",
        TimeoutKind.Display => "Skjerm-valget",
        _ => throw UnknownKind(kind),
    };

    private static ArgumentOutOfRangeException UnknownKind(TimeoutKind kind) =>
        new(nameof(kind), kind, "Unknown timeout setting.");
}
