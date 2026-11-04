using System.Globalization;
using TndUtils.Lid;
using TndUtils.Timeouts;

namespace TndUtils.Localization;

/// <summary>
/// De engelske tekstene. Bruk <see cref="UiTexts.English"/>.
/// </summary>
internal sealed class EnglishUiTexts : UiTexts
{
    private const string TooltipPrefix = "TND Utils — Lid on battery: ";
    private const string LockPrefix = "Locked by IT policy";

    /// <summary>
    /// Lager de engelske tekstene. Bruk <see cref="UiTexts.English"/>.
    /// </summary>
    internal EnglishUiTexts()
    {
    }

    /// <inheritdoc/>
    public override UiLanguage Language => UiLanguage.English;

    /// <inheritdoc/>
    public override string LidMenuHeader => "Lid close on battery";

    /// <inheritdoc/>
    public override string LidLabel(LidAction action) => action switch
    {
        LidAction.DoNothing => "Do nothing",
        LidAction.Sleep => "Sleep",
        LidAction.Hibernate => "Hibernate",
        LidAction.ShutDown => "Shut down",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown lid action."),
    };

    /// <inheritdoc/>
    public override string LidTooltip(LidStatus status)
    {
        if (status.Lock is not null)
        {
            return TooltipPrefix + "locked by IT policy";
        }

        if (status.Current is not LidAction current)
        {
            return TooltipPrefix + Unknown;
        }

        return TooltipPrefix + LidLabel(current);
    }

    /// <inheritdoc/>
    public override string LidReadErrorLine(uint code) =>
        string.Create(CultureInfo.InvariantCulture, $"Could not read the lid setting (error {code})");

    /// <inheritdoc/>
    public override string LidWriteErrorTitle => "Could not change the lid setting";

    /// <inheritdoc/>
    public override string LidMismatchTitle => "Lid setting not changed";

    /// <inheritdoc/>
    public override string LidRevertTitle => "Lid setting changed";

    /// <inheritdoc/>
    public override string LidRevertText => "The lid setting was changed back by something else (probably IT policy).";

    /// <inheritdoc/>
    public override string FormatDuration(uint seconds)
    {
        if (seconds == 0)
        {
            return "Never";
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
                ? "1 hour"
                : string.Create(CultureInfo.InvariantCulture, $"{hours} hours");
        }

        return string.Create(CultureInfo.InvariantCulture, $"{hours} h {restMinutes} min");
    }

    /// <inheritdoc/>
    public override string TimeoutTitle(TimeoutKind kind) => kind switch
    {
        TimeoutKind.Sleep => "Sleep on battery",
        TimeoutKind.Display => "Screen off on battery",
        _ => throw UnknownKind(kind),
    };

    /// <inheritdoc/>
    public override string TimeoutReadErrorLine(TimeoutKind kind, uint code) =>
        string.Create(CultureInfo.InvariantCulture, $"Could not read the {Noun(kind)} (error {code})");

    /// <inheritdoc/>
    public override string TimeoutWriteErrorTitle(TimeoutKind kind) => "Could not change the " + Noun(kind);

    /// <inheritdoc/>
    public override string TimeoutMismatchTitle(TimeoutKind kind) => kind switch
    {
        TimeoutKind.Sleep => "Sleep setting not changed",
        TimeoutKind.Display => "Screen setting not changed",
        _ => throw UnknownKind(kind),
    };

    /// <inheritdoc/>
    public override string TimeoutRevertTitle(TimeoutKind kind) => kind switch
    {
        TimeoutKind.Sleep => "Sleep setting changed",
        TimeoutKind.Display => "Screen setting changed",
        _ => throw UnknownKind(kind),
    };

    /// <inheritdoc/>
    public override string TimeoutRevertText(TimeoutKind kind) =>
        "The " + Noun(kind) + " was changed back by something else (probably IT policy).";

    /// <inheritdoc/>
    public override string Unknown => "unknown";

    /// <inheritdoc/>
    public override string LockLine(string? value) => value is null ? LockPrefix : LockPrefix + ": " + value;

    /// <inheritdoc/>
    public override string CurrentLine(string value) => "Current: " + value;

    /// <inheritdoc/>
    public override string MismatchText => "Windows did not accept the change — probably controlled by policy.";

    /// <inheritdoc/>
    public override string WriteErrorText(uint code) =>
        string.Create(CultureInfo.InvariantCulture, $"Windows returned error code {code} (0x{code:X8}). The setting is unchanged.");

    /// <inheritdoc/>
    public override string StartWithWindows => "Start with Windows";

    /// <inheritdoc/>
    public override string Exit => "Exit";

    /// <inheritdoc/>
    public override string StartupFailedTitle => "Could not change Start with Windows";

    /// <inheritdoc/>
    public override string StartupFailedText => "The setting was not saved. See the log for details.";

    /// <summary>
    /// Gir substantivet med liten forbokstav, f.eks. <c>sleep setting</c>.
    /// </summary>
    private static string Noun(TimeoutKind kind) => kind switch
    {
        TimeoutKind.Sleep => "sleep setting",
        TimeoutKind.Display => "screen setting",
        _ => throw UnknownKind(kind),
    };

    private static ArgumentOutOfRangeException UnknownKind(TimeoutKind kind) =>
        new(nameof(kind), kind, "Unknown timeout setting.");
}
