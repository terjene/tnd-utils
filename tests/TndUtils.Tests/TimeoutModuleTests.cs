using TndUtils.Infrastructure;
using TndUtils.Localization;
using TndUtils.Policy;
using TndUtils.Timeouts;
using TndUtils.Tray;

namespace TndUtils.Tests;

/// <summary>
/// Tester for seksjonene for hvilemodus og skjerm og modulen som samler dem: meny, valg, varsler og tooltip.
/// </summary>
public class TimeoutModuleTests
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    private readonly FakeClock _clock = new();
    private readonly FakeTimeoutStore _store = new();
    private readonly FakeTimeoutPolicy _policy = new();
    private readonly FakeNotifier _notifier = new();
    private readonly List<string> _log = [];

    private TimeoutSection CreateSection(TimeoutSetting setting) => CreateSection(setting, _store, _policy);

    private TimeoutSection CreateSection(TimeoutSetting setting, FakeTimeoutStore store, FakeTimeoutPolicy policy) =>
        CreateSection(setting, UiTexts.Norwegian, store, policy);

    private TimeoutSection CreateSection(TimeoutSetting setting, UiTexts texts, FakeTimeoutStore store, FakeTimeoutPolicy policy) =>
        new(setting, texts, store, policy, new ExternalChangeDetector<uint>(_clock, Window), _notifier, _log.Add);

    private static IReadOnlyList<MenuItemSpec> Children(TimeoutSection section) => section.BuildMenuItem().Children!;

    /// <summary>
    /// Hvilemodus 2700 s gir undermenyen <c>Hvilemodus på batteri: 45 min</c> med hake bare på <c>45 min</c>.
    /// </summary>
    [Fact]
    public void Menu_Sleep2700_ChecksFortyFive()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);

        MenuItemSpec parent = section.BuildMenuItem();

        Assert.Equal("Hvilemodus på batteri: 45 min", parent.Text);
        IReadOnlyList<MenuItemSpec> children = parent.Children!;
        Assert.Equal(["5 min", "15 min", "30 min", "45 min", "1 time", "2 timer", "Aldri"], children.Select(c => c.Text));
        Assert.Equal(["45 min"], children.Where(c => c.Checked).Select(c => c.Text));
        Assert.All(children, c => Assert.True(c.Enabled));
        Assert.Equal("Hvilemodus på batteri: 45 min", section.TooltipLine);
    }

    /// <summary>
    /// Med engelske tekster heter undermenyen og valgene som i spec-en.
    /// </summary>
    [Fact]
    public void Menu_EnglishSleep2700_UsesEnglishTexts()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep, UiTexts.English, _store, _policy);

        MenuItemSpec parent = section.BuildMenuItem();

        Assert.Equal("Sleep on battery: 45 min", parent.Text);
        IReadOnlyList<MenuItemSpec> children = parent.Children!;
        Assert.Equal(["5 min", "15 min", "30 min", "45 min", "1 hour", "2 hours", "Never"], children.Select(c => c.Text));
        Assert.Equal(["45 min"], children.Where(c => c.Checked).Select(c => c.Text));
    }

    /// <summary>
    /// Med engelske tekster gir policy-lås med 2700 s linja <c>Locked by IT policy: 45 min</c> nederst.
    /// </summary>
    [Fact]
    public void Menu_EnglishLocked_ShowsEnglishLockLine()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        _policy.Lock = new TimeoutPolicyLock(2700u, PolicySource.GroupPolicy);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep, UiTexts.English, _store, _policy);

        IReadOnlyList<MenuItemSpec> children = Children(section);

        Assert.Equal(8, children.Count);
        Assert.Equal("Locked by IT policy: 45 min", children[^1].Text);
        Assert.DoesNotContain(children, c => c.Enabled);
    }

    /// <summary>
    /// Med engelske tekster er tooltip-linja for skjerm med 600 s <c>Screen off on battery: 10 min</c>.
    /// </summary>
    [Fact]
    public void TooltipLine_EnglishDisplay600_UsesEnglishTitle()
    {
        _store.Current = new TimeoutReadResult(600u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Display, UiTexts.English, _store, _policy);

        Assert.Equal("Screen off on battery: 10 min", section.TooltipLine);
    }

    /// <summary>
    /// Skjerm har fire valg og ikke <c>Aldri</c>.
    /// </summary>
    [Fact]
    public void Menu_Display_HasFourChoicesNoNever()
    {
        _store.Current = new TimeoutReadResult(600u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Display);

        Assert.Equal(["3 min", "10 min", "15 min", "30 min"], Children(section).Select(c => c.Text));
    }

    /// <summary>
    /// En verdi som ikke er blant valgene gir ingen hake og en grå <c>Nå:</c>-linje nederst, og valgene virker.
    /// </summary>
    [Fact]
    public void Menu_ValueNotInList_ShowsNowLine()
    {
        _store.Current = new TimeoutReadResult(1200u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);

        IReadOnlyList<MenuItemSpec> children = Children(section);

        Assert.Equal(8, children.Count);
        Assert.DoesNotContain(children, c => c.Checked);
        Assert.Equal("Nå: 20 min", children[^1].Text);
        Assert.False(children[^1].Enabled);
        Assert.All(children.Take(7), c => Assert.True(c.Enabled));
        Assert.Equal("Hvilemodus på batteri: 20 min", section.BuildMenuItem().Text);
    }

    /// <summary>
    /// Skjerm satt til aldri et annet sted gir <c>Nå: Aldri</c> og ingen hake.
    /// </summary>
    [Fact]
    public void Menu_DisplayZero_ShowsNowAldri()
    {
        _store.Current = new TimeoutReadResult(0u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Display);

        IReadOnlyList<MenuItemSpec> children = Children(section);

        Assert.Equal(5, children.Count);
        Assert.Equal("Nå: Aldri", children[^1].Text);
        Assert.False(children[^1].Enabled);
        Assert.DoesNotContain(children, c => c.Checked);
    }

    /// <summary>
    /// Policy-lås gir grå valg, lås-linja nederst og ingen hake, selv når verdien er et av valgene.
    /// </summary>
    [Fact]
    public void Menu_Locked_GraysChoicesAndShowsLockLine()
    {
        _store.Current = new TimeoutReadResult(600u, 0);
        _policy.Lock = new TimeoutPolicyLock(600u, PolicySource.GroupPolicy);
        TimeoutSection section = CreateSection(TimeoutSetting.Display);

        IReadOnlyList<MenuItemSpec> children = Children(section);

        Assert.Equal(5, children.Count);
        Assert.DoesNotContain(children, c => c.Enabled);
        Assert.Equal("Låst av IT-policy: 10 min", children[^1].Text);
        Assert.DoesNotContain(children, c => c.Checked);
    }

    /// <summary>
    /// Ved lås og en verdi utenfor lista vises bare lås-linja, ikke <c>Nå:</c>-linja.
    /// </summary>
    [Fact]
    public void Menu_LockedWithValueNotInList_LockLineWinsOverNowLine()
    {
        _store.Current = new TimeoutReadResult(1200u, 0);
        _policy.Lock = new TimeoutPolicyLock(600u, PolicySource.GroupPolicy);
        TimeoutSection section = CreateSection(TimeoutSetting.Display);

        IReadOnlyList<MenuItemSpec> children = Children(section);

        Assert.Equal(5, children.Count);
        Assert.Equal("Låst av IT-policy: 10 min", children[^1].Text);
        Assert.DoesNotContain(children, c => c.Text.StartsWith("Nå:", StringComparison.Ordinal));
        Assert.DoesNotContain(children, c => c.Checked);
    }

    /// <summary>
    /// Lås uten tolkbar verdi (f.eks. Intune-XML) gir <c>Låst av IT-policy</c> uten verdi.
    /// </summary>
    [Fact]
    public void Menu_LockedWithoutValue_ShowsPlainLockLine()
    {
        _store.Current = new TimeoutReadResult(600u, 0);
        _policy.Lock = new TimeoutPolicyLock(null, PolicySource.Intune);
        TimeoutSection section = CreateSection(TimeoutSetting.Display);

        IReadOnlyList<MenuItemSpec> children = Children(section);

        Assert.Equal("Låst av IT-policy", children[^1].Text);
        Assert.False(children[^1].Enabled);
        Assert.DoesNotContain(children, c => c.Enabled);
    }

    /// <summary>
    /// Når valget er låst, skrives ingenting og det kommer ingen varsel.
    /// </summary>
    [Fact]
    public void Select_WhenLocked_DoesNotWrite()
    {
        _store.Current = new TimeoutReadResult(600u, 0);
        _policy.Lock = new TimeoutPolicyLock(null, PolicySource.Intune);
        TimeoutSection section = CreateSection(TimeoutSetting.Display);

        section.Select(1800u);
        Children(section)[3].OnClick!();

        Assert.Empty(_store.Writes);
        Assert.Empty(_notifier.Notifications);
        Assert.Equal(600u, section.Status.Current);
        Assert.Contains("Display timeout on battery is locked by IT policy (Intune). Not writing 1800 s.", _log);
    }

    /// <summary>
    /// Lesefeil gir <c>… : ukjent</c>, feillinja nederst og aktive valg.
    /// </summary>
    [Fact]
    public void Menu_ReadError_ShowsUnknownAndErrorLine()
    {
        _store.Current = new TimeoutReadResult(null, 2);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);

        MenuItemSpec parent = section.BuildMenuItem();

        Assert.Equal("Hvilemodus på batteri: ukjent", parent.Text);
        IReadOnlyList<MenuItemSpec> children = parent.Children!;
        Assert.Equal(8, children.Count);
        Assert.Equal("Kunne ikke lese hvilemodus-valget (feil 2)", children[^1].Text);
        Assert.False(children[^1].Enabled);
        Assert.All(children.Take(7), c => Assert.True(c.Enabled));
        Assert.DoesNotContain(children, c => c.Checked);
        Assert.Equal("Hvilemodus på batteri: ukjent", section.TooltipLine);
    }

    /// <summary>
    /// Etter lesefeil ved oppstart virker et valg, og feillinja forsvinner.
    /// </summary>
    [Fact]
    public void Select_AfterReadError_Success_ClearsErrorLine()
    {
        _store.Current = new TimeoutReadResult(null, 2);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);

        section.Select(900u);

        IReadOnlyList<MenuItemSpec> children = Children(section);
        Assert.Equal(7, children.Count);
        Assert.DoesNotContain(children, c => c.Text.StartsWith("Kunne ikke lese", StringComparison.Ordinal));
        Assert.Equal(["15 min"], children.Where(c => c.Checked).Select(c => c.Text));
        Assert.Empty(_notifier.Notifications);
        Assert.Equal(new TimeoutStatus(900u, null, 0), section.Status);
    }

    /// <summary>
    /// Skrivefeil 5 gir ett varsel med koden i desimal og heksadesimal, og valget er uendret.
    /// </summary>
    [Fact]
    public void Select_WriteError_NotifiesWithCode()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        _store.WriteError = 5;
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);

        section.Select(900u);

        (string title, string text) = Assert.Single(_notifier.Notifications);
        Assert.Equal("Kunne ikke endre hvilemodus-valget", title);
        Assert.Equal("Windows svarte med feilkode 5 (0x00000005). Valget er uendret.", text);
        Assert.Equal(2700u, section.Status.Current);
        Assert.NotEmpty(_log);
    }

    /// <summary>
    /// Skriving OK, men tilbakelest verdi avviker: avviksvarsel, og egen skriving registreres ikke.
    /// </summary>
    [Fact]
    public void Select_ReadBackMismatch_Notifies()
    {
        _store.Current = new TimeoutReadResult(600u, 0);
        _store.ApplyWrites = false;
        TimeoutSection section = CreateSection(TimeoutSetting.Display);

        section.Select(1800u);

        (string title, string text) = Assert.Single(_notifier.Notifications);
        Assert.Equal("Skjerm-valget ble ikke endret", title);
        Assert.Equal("Windows godtok ikke endringen — trolig styrt av policy.", text);
        Assert.Equal(600u, section.Status.Current);
        Assert.Equal(["10 min"], Children(section).Where(c => c.Checked).Select(c => c.Text));

        section.Refresh();

        Assert.Single(_notifier.Notifications);
    }

    /// <summary>
    /// Verdi endret tilbake utenfra innenfor vinduet gir ett varsel, ikke flere ved nye lesinger.
    /// </summary>
    [Fact]
    public void Refresh_ExternalRevertWithinWindow_Notifies()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);
        section.Select(900u);
        _clock.Advance(TimeSpan.FromMinutes(2));
        _store.Current = new TimeoutReadResult(2700u, 0);

        section.Refresh();
        section.Refresh();

        (string title, string text) = Assert.Single(_notifier.Notifications);
        Assert.Equal("Hvilemodus-valget endret", title);
        Assert.Equal("Hvilemodus-valget ble endret tilbake av noe annet (trolig IT-policy).", text);
        Assert.Equal(2700u, section.Status.Current);
        Assert.Single(_log, l => l.Contains("was changed back externally", StringComparison.Ordinal));
        Assert.DoesNotContain(_log, l => l.Contains("was changed externally from", StringComparison.Ordinal));
    }

    /// <summary>
    /// Endring utenfra etter vinduet gir ikke varsel, men status oppdateres og endringen logges én gang.
    /// </summary>
    [Fact]
    public void Refresh_ExternalChangeAfterWindow_DoesNotNotify()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);
        section.Select(900u);
        _clock.Advance(Window + TimeSpan.FromSeconds(1));
        _store.Current = new TimeoutReadResult(3600u, 0);

        section.Refresh();
        section.Refresh();

        Assert.Empty(_notifier.Notifications);
        Assert.Equal(3600u, section.Status.Current);
        Assert.Equal(
            ["Sleep timeout on battery was changed externally from 900 s to 3600 s."],
            _log.Where(l => l.Contains("was changed externally from", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Policy-leser som kaster gir ingen lås og ikke noe unntak, og feilen logges én gang.
    /// </summary>
    [Fact]
    public void PolicyReaderThrows_TreatedAsUnlocked()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        _policy.Throw = new UnauthorizedAccessException("nektet");

        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);

        Assert.Null(section.Status.Lock);
        Assert.All(Children(section), c => Assert.True(c.Enabled));
        Assert.Single(_log);
    }

    /// <summary>
    /// Klikk på et underpunkt velger akkurat den verdien.
    /// </summary>
    [Fact]
    public void Child_OnClick_SelectsThatValue()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);

        section.BuildMenuItem().Children![2].OnClick!();

        Assert.Equal([1800u], _store.Writes);
        Assert.Equal(1800u, section.Status.Current);
    }

    /// <summary>
    /// Modulen setter sammen tooltip-linjene og ett menypunkt per seksjon, og styrer ikke ikonet.
    /// </summary>
    [Fact]
    public void Module_TooltipAndMenu_CombineSections()
    {
        FakeTimeoutStore sleepStore = new() { Current = new TimeoutReadResult(2700u, 0) };
        FakeTimeoutStore displayStore = new() { Current = new TimeoutReadResult(600u, 0) };
        TimeoutModule module = new(
        [
            CreateSection(TimeoutSetting.Sleep, sleepStore, new FakeTimeoutPolicy()),
            CreateSection(TimeoutSetting.Display, displayStore, new FakeTimeoutPolicy()),
        ]);

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal("Hvilemodus på batteri: 45 min\nSkjerm av på batteri: 10 min", module.Tooltip);
        Assert.Equal(2, menu.Count);
        Assert.Equal(["Hvilemodus på batteri: 45 min", "Skjerm av på batteri: 10 min"], menu.Select(m => m.Text));
        Assert.All(menu, m => Assert.NotNull(m.Children));
        Assert.Null(module.IconState);
    }

    /// <summary>
    /// Modulen fyrer <c>StateChanged</c> én gang når en seksjon endres, og <c>Refresh</c> leser alle seksjonene.
    /// </summary>
    [Fact]
    public void Module_StateChanged_FiresWhenSectionChanges()
    {
        FakeTimeoutStore sleepStore = new() { Current = new TimeoutReadResult(2700u, 0) };
        FakeTimeoutStore displayStore = new() { Current = new TimeoutReadResult(600u, 0) };
        TimeoutSection sleep = CreateSection(TimeoutSetting.Sleep, sleepStore, new FakeTimeoutPolicy());
        TimeoutSection display = CreateSection(TimeoutSetting.Display, displayStore, new FakeTimeoutPolicy());
        TimeoutModule module = new([sleep, display]);
        int changes = 0;
        module.StateChanged += (_, _) => changes++;

        display.Select(1800u);

        Assert.Equal(1, changes);

        int sleepReads = sleepStore.Reads;
        int displayReads = displayStore.Reads;
        module.Refresh();

        Assert.True(sleepStore.Reads > sleepReads);
        Assert.True(displayStore.Reads > displayReads);
        Assert.Equal(1, changes);
    }

    /// <summary>
    /// Valg av verdien som allerede gjelder fyrer ikke <c>StateChanged</c>.
    /// </summary>
    [Fact]
    public void Select_SameValue_DoesNotRaiseStateChanged()
    {
        _store.Current = new TimeoutReadResult(2700u, 0);
        TimeoutSection section = CreateSection(TimeoutSetting.Sleep);
        int changes = 0;
        section.StateChanged += (_, _) => changes++;

        section.Select(2700u);

        Assert.Equal([2700u], _store.Writes);
        Assert.Equal(0, changes);
    }

    /// <summary>
    /// Fake lagring av et tidsavbrudd. Vellykket skriving blir lest tilbake når <see cref="ApplyWrites"/> er satt.
    /// </summary>
    private sealed class FakeTimeoutStore : ITimeoutSettingStore
    {
        /// <summary>Det neste lesing returnerer.</summary>
        public TimeoutReadResult Current { get; set; } = new(2700u, 0);

        /// <summary>Feilkoden skriving returnerer.</summary>
        public uint WriteError { get; set; }

        /// <summary>Om vellykket skriving endrer verdien som leses.</summary>
        public bool ApplyWrites { get; set; } = true;

        /// <summary>Alle skrivinger i rekkefølge.</summary>
        public List<uint> Writes { get; } = [];

        /// <summary>Antall lesinger.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc />
        public TimeoutReadResult ReadBattery()
        {
            Reads++;
            return Current;
        }

        /// <inheritdoc />
        public uint WriteBattery(uint seconds)
        {
            Writes.Add(seconds);
            if (WriteError == 0 && ApplyWrites)
            {
                Current = new TimeoutReadResult(seconds, 0);
            }

            return WriteError;
        }
    }

    /// <summary>
    /// Fake policy-leser som kan gi en lås eller kaste.
    /// </summary>
    private sealed class FakeTimeoutPolicy : ITimeoutPolicyReader
    {
        /// <summary>Låsen som returneres.</summary>
        public TimeoutPolicyLock? Lock { get; set; }

        /// <summary>Unntaket som kastes, eller <see langword="null"/>.</summary>
        public Exception? Throw { get; set; }

        /// <inheritdoc />
        public TimeoutPolicyLock? ReadBatteryLock() => Throw is null ? Lock : throw Throw;
    }

    /// <summary>
    /// Fake varsler som samler varslene.
    /// </summary>
    private sealed class FakeNotifier : INotifier
    {
        /// <summary>Alle varsler i rekkefølge.</summary>
        public List<(string Title, string Text)> Notifications { get; } = [];

        /// <inheritdoc />
        public void Notify(string title, string text) => Notifications.Add((title, text));
    }
}
