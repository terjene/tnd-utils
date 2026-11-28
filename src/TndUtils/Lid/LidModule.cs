using TndUtils.Infrastructure;
using TndUtils.Localization;
using TndUtils.Policy;
using TndUtils.Tray;

namespace TndUtils.Lid;

/// <summary>
/// Tray-modulen for lokk-valget på batteri. Bygger menyen, utfører valg, oppdager policy-lås,
/// feil og tilbakestilling utenfra, og varsler brukeren.
/// </summary>
public sealed class LidModule : ITrayModule
{
    private readonly UiTexts _texts;
    private readonly ILidSettingStore _store;
    private readonly ILidPolicyReader _policy;
    private readonly ExternalChangeDetector<LidAction> _detector;
    private readonly INotifier _notifier;
    private readonly Action<string> _log;

    /// <summary>
    /// Lager modulen og leser gjeldende tilstand, uten varsler og uten <see cref="StateChanged"/>.
    /// </summary>
    /// <param name="texts">Tekstene i meny, tooltip og varsler.</param>
    /// <param name="store">Lesing og skriving av lokk-valget på batteri.</param>
    /// <param name="policy">Lesing av policy-lås.</param>
    /// <param name="detector">Oppdager tilbakestilling utenfra etter egen skriving.</param>
    /// <param name="notifier">Viser varsler til brukeren.</param>
    /// <param name="log">Skriver en linje til loggen.</param>
    public LidModule(
        UiTexts texts,
        ILidSettingStore store,
        ILidPolicyReader policy,
        ExternalChangeDetector<LidAction> detector,
        INotifier notifier,
        Action<string> log)
    {
        _texts = texts;
        _store = store;
        _policy = policy;
        _detector = detector;
        _notifier = notifier;
        _log = log;
        Status = ReadStatus().Status;
    }

    /// <summary>
    /// Gjeldende tilstand for lokk-valget på batteri.
    /// </summary>
    public LidStatus Status { get; private set; }

    /// <summary>
    /// Ikonet for gjeldende tilstand: <see cref="TrayIconState.Locked"/> ved policy-lås,
    /// ellers <see cref="TrayIconState.Sleep"/> eller <see cref="TrayIconState.Awake"/>, ellers <see cref="TrayIconState.Unknown"/>.
    /// </summary>
    public TrayIconState? IconState => Status switch
    {
        { Lock: not null } => TrayIconState.Locked,
        { Current: LidAction.Sleep } => TrayIconState.Sleep,
        { Current: LidAction.DoNothing } => TrayIconState.Awake,
        _ => TrayIconState.Unknown,
    };

    /// <summary>
    /// Tooltip-teksten for gjeldende tilstand.
    /// </summary>
    public string? Tooltip => _texts.LidTooltip(Status);

    /// <summary>
    /// Fyres bare når <see cref="Status"/> faktisk endres.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// Leser lokk-valget og policy-låsen på nytt. Varsler når valget ble endret tilbake utenfra
    /// kort tid etter egen skriving. Andre endringer utenfra logges uten varsel.
    /// </summary>
    public void Refresh()
    {
        LidAction? previous = Status.Current;
        (LidStatus status, LidReadResult read) = ReadStatus();
        if (_detector.IsRevert(read.Value))
        {
            _log($"Lid setting on battery was changed back externally to {read.Value}.");
            _notifier.Notify(_texts.LidRevertTitle, _texts.LidRevertText);
        }
        else if (previous is LidAction before && read.Value is LidAction now && before != now)
        {
            _log($"Lid setting on battery was changed externally from {before} to {now}.");
        }

        SetStatus(status);
    }

    /// <summary>
    /// Bygger menypunktene: overskrift, de to valgene og høyst én grå infolinje.
    /// </summary>
    /// <returns>Menypunktene i rekkefølge.</returns>
    public IReadOnlyList<MenuItemSpec> BuildMenu()
    {
        LidStatus status = Status;
        bool choicesEnabled = status.Lock is null;
        List<MenuItemSpec> items =
        [
            new(_texts.LidMenuHeader, Enabled: false),
            new(_texts.LidLabel(LidAction.Sleep), status.Current == LidAction.Sleep, choicesEnabled, () => Select(LidAction.Sleep)),
            new(_texts.LidLabel(LidAction.DoNothing), status.Current == LidAction.DoNothing, choicesEnabled, () => Select(LidAction.DoNothing)),
        ];

        string? info = InfoLine(status);
        if (info is not null)
        {
            items.Add(new MenuItemSpec(info, Enabled: false));
        }

        return items;
    }

    /// <summary>
    /// Velger hva som skjer når lokket lukkes på batteri. Skriver ikke når valget er låst av policy.
    /// Leser tilbake etter skriving og varsler ved feil eller avvik.
    /// </summary>
    /// <param name="action">Handlingen som skal gjelde.</param>
    public void Select(LidAction action)
    {
        if (Status.Lock is not null)
        {
            _log($"Lid setting on battery is locked by IT policy ({Status.Lock.Source.ToLogName()}). Not writing {action}.");
            return;
        }

        uint err = _store.WriteBattery(action);
        if (err != 0)
        {
            _log($"Lid setting on battery: writing {action} failed with code {err} (0x{err:X8}).");
            _notifier.Notify(_texts.LidWriteErrorTitle, _texts.WriteErrorText(err));
            Refresh();
            return;
        }

        (LidStatus status, LidReadResult readBack) = ReadStatus();
        if (readBack.Value != action)
        {
            _log($"Lid setting on battery was written as {action}, but reads back as {readBack.Value?.ToString() ?? "unknown"} (error {readBack.ErrorCode}).");
            _notifier.Notify(_texts.LidMismatchTitle, _texts.MismatchText);
        }
        else
        {
            _detector.RecordOwnWrite(action);
            _log($"Lid setting on battery is set to {action}.");
        }

        SetStatus(status);
    }

    private (LidStatus Status, LidReadResult Read) ReadStatus()
    {
        LidReadResult read = _store.ReadBattery();
        if (read.ErrorCode != 0)
        {
            _log($"Reading the lid setting failed with code {read.ErrorCode}.");
        }

        PolicyLock? policyLock = ReadLock();
        return (new LidStatus(read.Value, policyLock, read.ErrorCode), read);
    }

    private PolicyLock? ReadLock()
    {
        try
        {
            return _policy.ReadBatteryLock();
        }
        catch (Exception ex)
        {
            _log($"Reading the policy for the lid setting failed, treating it as not locked: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    private void SetStatus(LidStatus status)
    {
        if (status == Status)
        {
            return;
        }

        Status = status;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    // Prioritet: lås, så lesefeil, så dvalemodus eller avslutt satt utenfra.
    private string? InfoLine(LidStatus status)
    {
        if (status.Lock is not null)
        {
            return _texts.LockLine(status.Lock.Action is LidAction locked && Enum.IsDefined(locked) ? _texts.LidLabel(locked) : null);
        }

        if (status.ReadError != 0)
        {
            return _texts.LidReadErrorLine(status.ReadError);
        }

        return status.Current is LidAction.Hibernate or LidAction.ShutDown
            ? _texts.CurrentLine(_texts.LidLabel(status.Current.Value))
            : null;
    }
}
