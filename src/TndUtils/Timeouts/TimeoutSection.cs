using TndUtils.Infrastructure;
using TndUtils.Localization;
using TndUtils.Policy;
using TndUtils.Tray;

namespace TndUtils.Timeouts;

/// <summary>
/// Én undermeny for et tidsavbrudd på batteri (hvilemodus eller skjerm). Bygger undermenyen, utfører valg,
/// oppdager policy-lås, feil og tilbakestilling utenfra, og varsler brukeren.
/// </summary>
public sealed class TimeoutSection
{
    private readonly TimeoutSetting _setting;
    private readonly UiTexts _texts;
    private readonly ITimeoutSettingStore _store;
    private readonly ITimeoutPolicyReader _policy;
    private readonly ExternalChangeDetector<uint> _detector;
    private readonly INotifier _notifier;
    private readonly Action<string> _log;

    /// <summary>
    /// Lager seksjonen og leser gjeldende tilstand, uten varsler og uten <see cref="StateChanged"/>.
    /// </summary>
    /// <param name="setting">Innstillingen seksjonen gjelder, med type og valg.</param>
    /// <param name="texts">Tekstene i undermeny, tooltip og varsler.</param>
    /// <param name="store">Lesing og skriving av tidsavbruddet på batteri.</param>
    /// <param name="policy">Lesing av policy-lås.</param>
    /// <param name="detector">Oppdager tilbakestilling utenfra etter egen skriving.</param>
    /// <param name="notifier">Viser varsler til brukeren.</param>
    /// <param name="log">Skriver en linje til loggen.</param>
    public TimeoutSection(
        TimeoutSetting setting,
        UiTexts texts,
        ITimeoutSettingStore store,
        ITimeoutPolicyReader policy,
        ExternalChangeDetector<uint> detector,
        INotifier notifier,
        Action<string> log)
    {
        _setting = setting;
        _texts = texts;
        _store = store;
        _policy = policy;
        _detector = detector;
        _notifier = notifier;
        _log = log;
        Status = ReadStatus().Status;
    }

    /// <summary>
    /// Gjeldende tilstand for tidsavbruddet på batteri.
    /// </summary>
    public TimeoutStatus Status { get; private set; }

    /// <summary>
    /// Tooltip-linja for seksjonen, lik teksten på undermenyen.
    /// </summary>
    public string TooltipLine => _texts.TimeoutMenuTitle(_setting.Kind, Status.Current);

    /// <summary>
    /// Fyres bare når <see cref="Status"/> faktisk endres.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// Leser verdien og policy-låsen på nytt. Varsler når verdien ble endret tilbake utenfra
    /// kort tid etter egen skriving. Andre endringer utenfra logges uten varsel.
    /// </summary>
    public void Refresh()
    {
        uint? previous = Status.Current;
        (TimeoutStatus status, TimeoutReadResult read) = ReadStatus();
        if (_detector.IsRevert(read.Seconds))
        {
            _log($"{_setting.Kind} timeout on battery was changed back externally to {read.Seconds} s.");
            _notifier.Notify(_texts.TimeoutRevertTitle(_setting.Kind), _texts.TimeoutRevertText(_setting.Kind));
        }
        else if (previous is uint before && read.Seconds is uint now && before != now)
        {
            _log($"{_setting.Kind} timeout on battery was changed externally from {before} s to {now} s.");
        }

        SetStatus(status);
    }

    /// <summary>
    /// Bygger undermenyen: valgene i rekkefølge og høyst én grå infolinje nederst.
    /// Ved policy-lås er alle valgene grå, og ingen har hake.
    /// </summary>
    /// <returns>Forelderen med undermenyens punkter i <see cref="MenuItemSpec.Children"/>.</returns>
    public MenuItemSpec BuildMenuItem()
    {
        TimeoutStatus status = Status;
        bool choicesEnabled = status.Lock is null;
        List<MenuItemSpec> children = [];
        foreach (uint choice in _setting.ChoicesSeconds)
        {
            children.Add(new MenuItemSpec(
                _texts.FormatDuration(choice),
                choicesEnabled && status.Current == choice,
                choicesEnabled,
                () => Select(choice)));
        }

        string? info = InfoLine(status);
        if (info is not null)
        {
            children.Add(new MenuItemSpec(info, Enabled: false));
        }

        return new MenuItemSpec(_texts.TimeoutMenuTitle(_setting.Kind, status.Current), Children: children);
    }

    /// <summary>
    /// Velger tidsavbruddet på batteri. Skriver ikke når valget er låst av policy.
    /// Leser tilbake etter skriving og varsler ved feil eller avvik.
    /// </summary>
    /// <param name="seconds">Ny verdi i sekunder. <c>0</c> betyr aldri.</param>
    public void Select(uint seconds)
    {
        if (Status.Lock is not null)
        {
            _log($"{_setting.Kind} timeout on battery is locked by IT policy ({Status.Lock.Source.ToLogName()}). Not writing {seconds} s.");
            return;
        }

        uint err = _store.WriteBattery(seconds);
        if (err != 0)
        {
            _log($"{_setting.Kind} timeout on battery: writing {seconds} s failed with code {err} (0x{err:X8}).");
            _notifier.Notify(_texts.TimeoutWriteErrorTitle(_setting.Kind), _texts.WriteErrorText(err));
            Refresh();
            return;
        }

        (TimeoutStatus status, TimeoutReadResult readBack) = ReadStatus();
        if (readBack.Seconds != seconds)
        {
            string observed = readBack.Seconds is uint s ? $"{s} s" : "unknown";
            _log($"{_setting.Kind} timeout on battery was written as {seconds} s, but reads back as {observed} (error {readBack.ErrorCode}).");
            _notifier.Notify(_texts.TimeoutMismatchTitle(_setting.Kind), _texts.MismatchText);
        }
        else
        {
            _detector.RecordOwnWrite(seconds);
            _log($"{_setting.Kind} timeout on battery is set to {seconds} s.");
        }

        SetStatus(status);
    }

    private (TimeoutStatus Status, TimeoutReadResult Read) ReadStatus()
    {
        TimeoutReadResult read = _store.ReadBattery();
        if (read.ErrorCode != 0)
        {
            _log($"{_setting.Kind} timeout on battery: reading failed with code {read.ErrorCode}.");
        }

        TimeoutPolicyLock? policyLock = ReadLock();
        return (new TimeoutStatus(read.Seconds, policyLock, read.ErrorCode), read);
    }

    private TimeoutPolicyLock? ReadLock()
    {
        try
        {
            return _policy.ReadBatteryLock();
        }
        catch (Exception ex)
        {
            _log($"{_setting.Kind} timeout on battery: reading the policy failed, treating it as not locked: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    private void SetStatus(TimeoutStatus status)
    {
        if (status == Status)
        {
            return;
        }

        Status = status;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    // Prioritet: lås, så lesefeil, så en verdi som ikke er blant valgene.
    private string? InfoLine(TimeoutStatus status)
    {
        if (status.Lock is not null)
        {
            return _texts.LockLine(status.Lock.Seconds is uint s ? _texts.FormatDuration(s) : null);
        }

        if (status.ReadError != 0)
        {
            return _texts.TimeoutReadErrorLine(_setting.Kind, status.ReadError);
        }

        return status.Current is uint current && !_setting.ChoicesSeconds.Contains(current)
            ? _texts.CurrentLine(_texts.FormatDuration(current))
            : null;
    }
}
