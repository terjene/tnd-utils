using TndUtils.Infrastructure;
using TndUtils.Lid;
using TndUtils.Localization;
using TndUtils.Policy;
using TndUtils.Tray;

namespace TndUtils.Tests;

/// <summary>
/// Tester for lokk-modulen: meny, valg, varsler og ikon-tilstand.
/// </summary>
public class LidModuleTests
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    private readonly FakeClock _clock = new();
    private readonly FakeLidStore _store = new();
    private readonly FakePolicyReader _policy = new();
    private readonly FakeNotifier _notifier = new();
    private readonly List<string> _log = [];

    private LidModule CreateModule() => CreateModule(UiTexts.Norwegian);

    private LidModule CreateModule(UiTexts texts) =>
        new(texts, _store, _policy, new ExternalChangeDetector<LidAction>(_clock, Window), _notifier, _log.Add);

    private static MenuItemSpec Item(IReadOnlyList<MenuItemSpec> menu, string text) =>
        Assert.Single(menu, m => m.Text == text);

    /// <summary>
    /// Hvilemodus på batteri gir hake på <c>Hvilemodus</c> og ikon <c>Sleep</c>.
    /// </summary>
    [Fact]
    public void Menu_Sleep_ChecksHvilemodus()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule();

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal(["Lokk lukket på batteri", "Hvilemodus", "Ikke gjør noe"], menu.Select(m => m.Text));
        Assert.False(menu[0].Enabled);
        Assert.True(Item(menu, "Hvilemodus").Checked);
        Assert.True(Item(menu, "Hvilemodus").Enabled);
        Assert.False(Item(menu, "Ikke gjør noe").Checked);
        Assert.True(Item(menu, "Ikke gjør noe").Enabled);
        Assert.Equal(TrayIconState.Sleep, module.IconState);
        Assert.Equal("TND Utils — Lokk på batteri: Hvilemodus", module.Tooltip);
    }

    /// <summary>
    /// Ikke gjør noe på batteri gir hake på <c>Ikke gjør noe</c> og ikon <c>Awake</c>.
    /// </summary>
    [Fact]
    public void Menu_DoNothing_ChecksIkkeGjorNoe()
    {
        _store.Current = new LidReadResult(LidAction.DoNothing, 0);
        LidModule module = CreateModule();

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal(3, menu.Count);
        Assert.False(Item(menu, "Hvilemodus").Checked);
        Assert.True(Item(menu, "Ikke gjør noe").Checked);
        Assert.Equal(TrayIconState.Awake, module.IconState);
        Assert.Equal("TND Utils — Lokk på batteri: Ikke gjør noe", module.Tooltip);
    }

    /// <summary>
    /// Dvalemodus satt utenfra gir ingen hake, linjen <c>Nå: Dvalemodus</c> og ikon <c>Unknown</c>.
    /// </summary>
    [Fact]
    public void Menu_WhenHibernate_ShowsNowLineAndNoCheck()
    {
        _store.Current = new LidReadResult(LidAction.Hibernate, 0);
        LidModule module = CreateModule();

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal(["Lokk lukket på batteri", "Hvilemodus", "Ikke gjør noe", "Nå: Dvalemodus"], menu.Select(m => m.Text));
        Assert.DoesNotContain(menu, m => m.Checked);
        Assert.False(menu[3].Enabled);
        Assert.True(Item(menu, "Hvilemodus").Enabled);
        Assert.True(Item(menu, "Ikke gjør noe").Enabled);
        Assert.Equal(TrayIconState.Unknown, module.IconState);
    }

    /// <summary>
    /// Avslutt satt utenfra gir linjen <c>Nå: Avslutt</c>.
    /// </summary>
    [Fact]
    public void Menu_WhenShutDown_ShowsNowLine()
    {
        _store.Current = new LidReadResult(LidAction.ShutDown, 0);
        LidModule module = CreateModule();

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal("Nå: Avslutt", menu[^1].Text);
        Assert.Equal(TrayIconState.Unknown, module.IconState);
    }

    /// <summary>
    /// Låst av policy gir grå valg, policy-linje og ikon <c>Locked</c>. Haken følger faktisk verdi.
    /// </summary>
    [Fact]
    public void Menu_WhenLocked_DisablesChoicesAndShowsPolicyLine()
    {
        _store.Current = new LidReadResult(LidAction.DoNothing, 0);
        _policy.Lock = new PolicyLock(LidAction.DoNothing, PolicySource.GroupPolicy);
        LidModule module = CreateModule();

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal(["Lokk lukket på batteri", "Hvilemodus", "Ikke gjør noe", "Låst av IT-policy: Ikke gjør noe"], menu.Select(m => m.Text));
        Assert.DoesNotContain(menu, m => m.Enabled);
        Assert.True(Item(menu, "Ikke gjør noe").Checked);
        Assert.False(Item(menu, "Hvilemodus").Checked);
        Assert.Equal(TrayIconState.Locked, module.IconState);
        Assert.Equal("TND Utils — Lokk på batteri: låst av IT-policy", module.Tooltip);
    }

    /// <summary>
    /// Policy-lås med ukjent handling gir linjen <c>Låst av IT-policy</c> uten etikett.
    /// </summary>
    [Fact]
    public void Menu_WhenLockedWithUnknownAction_ShowsPolicyLineWithoutLabel()
    {
        _store.Current = new LidReadResult(LidAction.Hibernate, 0);
        _policy.Lock = new PolicyLock(null, PolicySource.Intune);
        LidModule module = CreateModule();

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal(4, menu.Count);
        Assert.Equal("Låst av IT-policy", menu[^1].Text);
        Assert.Equal(TrayIconState.Locked, module.IconState);
    }

    /// <summary>
    /// Policy-linjen går foran feillinjen når begge gjelder.
    /// </summary>
    [Fact]
    public void Menu_WhenLockedAndReadFails_ShowsOnlyPolicyLine()
    {
        _store.Current = new LidReadResult(null, 2);
        _policy.Lock = new PolicyLock(LidAction.Sleep, PolicySource.GroupPolicy);
        LidModule module = CreateModule();

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal(4, menu.Count);
        Assert.Equal("Låst av IT-policy: Hvilemodus", menu[3].Text);
    }

    /// <summary>
    /// Med engelske tekster heter overskriften og valgene som i spec-en.
    /// </summary>
    [Fact]
    public void Menu_English_UsesEnglishTexts()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule(UiTexts.English);

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal(["Lid close on battery", "Sleep", "Do nothing"], menu.Select(m => m.Text));
        Assert.True(Item(menu, "Sleep").Checked);
    }

    /// <summary>
    /// Med engelske tekster gir policy-lås linja <c>Locked by IT policy: Do nothing</c>.
    /// </summary>
    [Fact]
    public void Menu_EnglishLocked_ShowsEnglishLockLine()
    {
        _store.Current = new LidReadResult(LidAction.DoNothing, 0);
        _policy.Lock = new PolicyLock(LidAction.DoNothing, PolicySource.GroupPolicy);
        LidModule module = CreateModule(UiTexts.English);

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();

        Assert.Equal(4, menu.Count);
        Assert.Equal("Locked by IT policy: Do nothing", menu[^1].Text);
        Assert.DoesNotContain(menu, m => m.Enabled);
    }

    /// <summary>
    /// Med engelske tekster er skrivefeil-varselet på engelsk.
    /// </summary>
    [Fact]
    public void Select_EnglishWriteError_NotifiesInEnglish()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        _store.WriteError = 5;
        LidModule module = CreateModule(UiTexts.English);

        module.Select(LidAction.DoNothing);

        (string title, string text) = Assert.Single(_notifier.Notifications);
        Assert.Equal("Could not change the lid setting", title);
        Assert.Equal("Windows returned error code 5 (0x00000005). The setting is unchanged.", text);
    }

    /// <summary>
    /// Klikk på et valg velger den handlingen.
    /// </summary>
    [Fact]
    public void Menu_OnClick_SelectsAction()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule();

        Item(module.BuildMenu(), "Ikke gjør noe").OnClick!();
        Item(module.BuildMenu(), "Hvilemodus").OnClick!();

        Assert.Equal([LidAction.DoNothing, LidAction.Sleep], _store.Writes);
    }

    /// <summary>
    /// Når valget er låst forsøkes ingen skriving, selv om <see cref="LidModule.Select"/> kalles.
    /// </summary>
    [Fact]
    public void Select_WhenLocked_DoesNotWrite()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        _policy.Lock = new PolicyLock(LidAction.Sleep, PolicySource.GroupPolicy);
        LidModule module = CreateModule();

        module.Select(LidAction.DoNothing);

        Assert.Empty(_store.Writes);
        Assert.Equal(LidAction.Sleep, module.Status.Current);
        Assert.Empty(_notifier.Notifications);
        Assert.Contains("Lid setting on battery is locked by IT policy (Group Policy). Not writing DoNothing.", _log);
    }

    /// <summary>
    /// Vellykket valg skriver, leser tilbake, oppdaterer status og fyrer <c>StateChanged</c> én gang.
    /// </summary>
    [Fact]
    public void Select_Success_WritesReadsBackAndRaisesStateChanged()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule();
        int changes = 0;
        module.StateChanged += (_, _) => changes++;
        int readsBefore = _store.Reads;

        module.Select(LidAction.DoNothing);

        Assert.Equal([LidAction.DoNothing], _store.Writes);
        Assert.True(_store.Reads > readsBefore);
        Assert.Equal(new LidStatus(LidAction.DoNothing, null, 0), module.Status);
        Assert.Equal(1, changes);
        Assert.Empty(_notifier.Notifications);
        Assert.True(Item(module.BuildMenu(), "Ikke gjør noe").Checked);
        Assert.Equal(TrayIconState.Awake, module.IconState);
    }

    /// <summary>
    /// Valg av verdien som allerede gjelder endrer ikke status og fyrer ikke <c>StateChanged</c>.
    /// </summary>
    [Fact]
    public void Select_SameValue_DoesNotRaiseStateChanged()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule();
        int changes = 0;
        module.StateChanged += (_, _) => changes++;

        module.Select(LidAction.Sleep);

        Assert.Equal([LidAction.Sleep], _store.Writes);
        Assert.Equal(0, changes);
    }

    /// <summary>
    /// Skrivefeil 5 gir varsel med koden i desimal og heksadesimal, og valget er uendret.
    /// </summary>
    [Fact]
    public void Select_WriteError5_NotifiesWithCode()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        _store.WriteError = 5;
        LidModule module = CreateModule();

        module.Select(LidAction.DoNothing);

        (string title, string text) = Assert.Single(_notifier.Notifications);
        Assert.Equal("Kunne ikke endre lokk-valget", title);
        Assert.Contains("feilkode 5 (0x00000005)", text);
        Assert.Equal("Windows svarte med feilkode 5 (0x00000005). Valget er uendret.", text);
        Assert.Equal(LidAction.Sleep, module.Status.Current);
        Assert.NotEmpty(_log);
    }

    /// <summary>
    /// Skriving OK men tilbakelest verdi avviker: avviksvarsel, og haken følger faktisk verdi.
    /// Egen skriving registreres ikke, så neste lesing gir ikke varsel om tilbakestilling.
    /// </summary>
    [Fact]
    public void Select_WhenReadBackDiffers_NotifiesMismatch()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        _store.ApplyWrites = false;
        LidModule module = CreateModule();

        module.Select(LidAction.DoNothing);

        (string title, string text) = Assert.Single(_notifier.Notifications);
        Assert.Equal("Lokk-valget ble ikke endret", title);
        Assert.Equal("Windows godtok ikke endringen — trolig styrt av policy.", text);
        Assert.Equal(LidAction.Sleep, module.Status.Current);
        Assert.True(Item(module.BuildMenu(), "Hvilemodus").Checked);
        Assert.False(Item(module.BuildMenu(), "Ikke gjør noe").Checked);
        Assert.Contains(_log, l => l.StartsWith("Lid setting on battery was written as DoNothing, but reads back as Sleep", StringComparison.Ordinal));

        module.Refresh();

        Assert.Single(_notifier.Notifications);
    }

    /// <summary>
    /// Lesefeil gir feillinje, ikon <c>Unknown</c> og aktive valg, uten unntak.
    /// </summary>
    [Fact]
    public void Refresh_WhenReadFails_ShowsErrorAndKeepsChoicesEnabled()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule();
        int changes = 0;
        module.StateChanged += (_, _) => changes++;
        _store.Current = new LidReadResult(null, 2);

        module.Refresh();

        IReadOnlyList<MenuItemSpec> menu = module.BuildMenu();
        Assert.Equal(["Lokk lukket på batteri", "Hvilemodus", "Ikke gjør noe", "Kunne ikke lese lokk-valget (feil 2)"], menu.Select(m => m.Text));
        Assert.False(menu[3].Enabled);
        Assert.True(Item(menu, "Hvilemodus").Enabled);
        Assert.True(Item(menu, "Ikke gjør noe").Enabled);
        Assert.DoesNotContain(menu, m => m.Checked);
        Assert.Equal(TrayIconState.Unknown, module.IconState);
        Assert.Equal("TND Utils — Lokk på batteri: ukjent", module.Tooltip);
        Assert.Equal(1, changes);
    }

    /// <summary>
    /// Verdi endret tilbake utenfra innenfor vinduet gir ett varsel, ikke flere ved nye lesinger.
    /// </summary>
    [Fact]
    public void Refresh_RevertWithinWindow_NotifiesOnce()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule();
        module.Select(LidAction.DoNothing);
        _clock.Advance(TimeSpan.FromMinutes(2));
        _store.Current = new LidReadResult(LidAction.Sleep, 0);

        module.Refresh();
        module.Refresh();

        (string title, string text) = Assert.Single(_notifier.Notifications);
        Assert.Equal("Lokk-valget endret", title);
        Assert.Equal("Lokk-valget ble endret tilbake av noe annet (trolig IT-policy).", text);
        Assert.Equal(LidAction.Sleep, module.Status.Current);
        Assert.Single(_log, l => l.Contains("was changed back externally", StringComparison.Ordinal));
        Assert.DoesNotContain(_log, l => l.Contains("was changed externally from", StringComparison.Ordinal));
    }

    /// <summary>
    /// Endring utenfra uten egen skriving logges én gang med verdien før og etter, uten varsel.
    /// </summary>
    [Fact]
    public void Refresh_ExternalChange_IsLoggedOnce()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule();
        _store.Current = new LidReadResult(LidAction.DoNothing, 0);

        module.Refresh();
        module.Refresh();

        Assert.Empty(_notifier.Notifications);
        Assert.Equal(
            ["Lid setting on battery was changed externally from Sleep to DoNothing."],
            _log.Where(l => l.Contains("was changed externally from", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Endring utenfra uten egen skriving gir ikke varsel, men status og <c>StateChanged</c> oppdateres.
    /// </summary>
    [Fact]
    public void Refresh_ExternalChangeWithoutOwnWrite_NoNotification()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        LidModule module = CreateModule();
        int changes = 0;
        module.StateChanged += (_, _) => changes++;
        _store.Current = new LidReadResult(LidAction.DoNothing, 0);

        module.Refresh();

        Assert.Empty(_notifier.Notifications);
        Assert.Equal(LidAction.DoNothing, module.Status.Current);
        Assert.Equal(1, changes);
    }

    /// <summary>
    /// Uendret tilstand fyrer ikke <c>StateChanged</c>.
    /// </summary>
    [Fact]
    public void Refresh_Unchanged_DoesNotRaiseStateChanged()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        _policy.Lock = new PolicyLock(LidAction.Sleep, PolicySource.GroupPolicy);
        LidModule module = CreateModule();
        int changes = 0;
        module.StateChanged += (_, _) => changes++;

        module.Refresh();

        Assert.Equal(0, changes);
    }

    /// <summary>
    /// Policy-leser som kaster gir ingen lås og ikke noe unntak, og feilen logges.
    /// </summary>
    [Fact]
    public void Refresh_WhenPolicyReaderThrows_TreatsAsUnlocked()
    {
        _store.Current = new LidReadResult(LidAction.Sleep, 0);
        _policy.Throw = new UnauthorizedAccessException("nektet");

        LidModule module = CreateModule();
        module.Refresh();

        Assert.Null(module.Status.Lock);
        Assert.Equal(LidAction.Sleep, module.Status.Current);
        Assert.Equal(TrayIconState.Sleep, module.IconState);
        Assert.Contains(module.BuildMenu(), m => m.Text == "Ikke gjør noe" && m.Enabled);
        Assert.NotEmpty(_log);
    }

    /// <summary>
    /// Konstruktøren leser tilstanden uten varsel og uten skriving.
    /// </summary>
    [Fact]
    public void Ctor_ReadsStatusWithoutNotification()
    {
        _store.Current = new LidReadResult(LidAction.Hibernate, 0);
        _policy.Lock = new PolicyLock(LidAction.Hibernate, PolicySource.Intune);

        LidModule module = CreateModule();

        Assert.Equal(new LidStatus(LidAction.Hibernate, new PolicyLock(LidAction.Hibernate, PolicySource.Intune), 0), module.Status);
        Assert.Empty(_notifier.Notifications);
        Assert.Empty(_store.Writes);
    }

    /// <summary>
    /// Fake lagring av lokk-valget. Vellykket skriving blir lest tilbake når <see cref="ApplyWrites"/> er satt.
    /// </summary>
    private sealed class FakeLidStore : ILidSettingStore
    {
        /// <summary>Det neste lesing returnerer.</summary>
        public LidReadResult Current { get; set; } = new(LidAction.Sleep, 0);

        /// <summary>Feilkoden skriving returnerer.</summary>
        public uint WriteError { get; set; }

        /// <summary>Om vellykket skriving endrer verdien som leses.</summary>
        public bool ApplyWrites { get; set; } = true;

        /// <summary>Alle skrivinger i rekkefølge.</summary>
        public List<LidAction> Writes { get; } = [];

        /// <summary>Antall lesinger.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc />
        public LidReadResult ReadBattery()
        {
            Reads++;
            return Current;
        }

        /// <inheritdoc />
        public uint WriteBattery(LidAction action)
        {
            Writes.Add(action);
            if (WriteError == 0 && ApplyWrites)
            {
                Current = new LidReadResult(action, 0);
            }

            return WriteError;
        }
    }

    /// <summary>
    /// Fake policy-leser som kan gi en lås eller kaste.
    /// </summary>
    private sealed class FakePolicyReader : ILidPolicyReader
    {
        /// <summary>Låsen som returneres.</summary>
        public PolicyLock? Lock { get; set; }

        /// <summary>Unntaket som kastes, eller <see langword="null"/>.</summary>
        public Exception? Throw { get; set; }

        /// <inheritdoc />
        public PolicyLock? ReadBatteryLock() => Throw is null ? Lock : throw Throw;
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
