using TndUtils.Localization;
using TndUtils.Tray;

namespace TndUtils.Tests;

/// <summary>
/// Tester for den rene logikken i tray-verten: menyoppbygging, ikon/tooltip-valg og avkorting av tekst.
/// </summary>
public class TrayHostTests
{
    /// <summary>
    /// Modulens punkter kommer først, så skillelinje, <c>Start med Windows</c> og <c>Avslutt</c>.
    /// </summary>
    [Fact]
    public void ComposeMenu_AppendsSeparatorStartupAndExitAfterModuleItems()
    {
        IReadOnlyList<MenuItemSpec> moduleItems = [new("Lokk lukket på batteri", Enabled: false), new("Hvilemodus", Checked: true)];

        IReadOnlyList<MenuItemSpec> menu = TrayHost.ComposeMenu(UiTexts.Norwegian, [moduleItems], startupEnabled: false, () => { }, () => { });

        Assert.Equal(["Lokk lukket på batteri", "Hvilemodus", "-", "Start med Windows", "Avslutt"], menu.Select(m => m.Text));
        Assert.Same(MenuItemSpec.Separator, menu[2]);
    }

    /// <summary>
    /// Med engelske tekster slutter menyen med <c>Start with Windows</c> og <c>Exit</c>.
    /// </summary>
    [Fact]
    public void ComposeMenu_English_EndsWithStartWithWindowsAndExit()
    {
        IReadOnlyList<MenuItemSpec> moduleItems = [new("Lid close on battery", Enabled: false)];

        IReadOnlyList<MenuItemSpec> menu = TrayHost.ComposeMenu(UiTexts.English, [moduleItems], startupEnabled: true, () => { }, () => { });

        Assert.Equal(["Lid close on battery", "-", "Start with Windows", "Exit"], menu.Select(m => m.Text));
        Assert.True(menu[2].Checked);
    }

    /// <summary>
    /// Haken på <c>Start med Windows</c> følger autostart-tilstanden.
    /// </summary>
    /// <param name="enabled">Om autostart er på.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ComposeMenu_StartupCheck_FollowsStartupState(bool enabled)
    {
        IReadOnlyList<MenuItemSpec> menu = TrayHost.ComposeMenu(UiTexts.Norwegian, [], enabled, () => { }, () => { });

        MenuItemSpec startup = Assert.Single(menu, m => m.Text == "Start med Windows");
        Assert.Equal(enabled, startup.Checked);
        Assert.True(startup.Enabled);
    }

    /// <summary>
    /// De faste valgene kaller handlingene verten gir.
    /// </summary>
    [Fact]
    public void ComposeMenu_FixedItems_InvokeGivenActions()
    {
        int toggled = 0;
        int exited = 0;

        IReadOnlyList<MenuItemSpec> menu = TrayHost.ComposeMenu(UiTexts.Norwegian, [], false, () => toggled++, () => exited++);
        menu.Single(m => m.Text == "Start med Windows").OnClick!();
        menu.Single(m => m.Text == "Avslutt").OnClick!();

        Assert.Equal(1, toggled);
        Assert.Equal(1, exited);
    }

    /// <summary>
    /// Flere moduler skilles med skillelinje.
    /// </summary>
    [Fact]
    public void ComposeMenu_SeparatesModules()
    {
        IReadOnlyList<MenuItemSpec> first = [new("A")];
        IReadOnlyList<MenuItemSpec> second = [new("B")];

        IReadOnlyList<MenuItemSpec> menu = TrayHost.ComposeMenu(UiTexts.Norwegian, [first, second], false, () => { }, () => { });

        Assert.Equal(["A", "-", "B", "-", "Start med Windows", "Avslutt"], menu.Select(m => m.Text));
    }

    /// <summary>
    /// En modul uten punkter gir ingen ekstra skillelinje.
    /// </summary>
    [Fact]
    public void ComposeMenu_EmptyModule_AddsNoExtraSeparator()
    {
        IReadOnlyList<MenuItemSpec> first = [new("A")];
        IReadOnlyList<MenuItemSpec> empty = [];

        IReadOnlyList<MenuItemSpec> menu = TrayHost.ComposeMenu(UiTexts.Norwegian, [empty, first, empty], false, () => { }, () => { });

        Assert.Equal(["A", "-", "Start med Windows", "Avslutt"], menu.Select(m => m.Text));
    }

    /// <summary>
    /// Den flate kommandolista har underpunktene i menyrekkefølge, uten skillelinjer og undermeny-forelder.
    /// </summary>
    [Fact]
    public void FlattenCommands_IncludesChildrenInOrder_ExcludesSeparatorsAndParents()
    {
        MenuItemSpec a = new("A");
        MenuItemSpec c1 = new("C1");
        MenuItemSpec c2 = new("C2");
        MenuItemSpec b = new("B");
        IReadOnlyList<MenuItemSpec> items = [a, MenuItemSpec.Separator, new("Sub", Children: [c1, c2]), b];

        List<MenuItemSpec> flat = TrayHost.FlattenCommands(items);

        Assert.Equal([a, c1, c2, b], flat);
    }

    /// <summary>
    /// To undermenyer fra samme modul står rett under hverandre, uten skillelinje mellom.
    /// </summary>
    [Fact]
    public void ComposeMenu_ModuleWithTwoSubmenus_HasNoSeparatorBetweenThem()
    {
        IReadOnlyList<MenuItemSpec> lid = [new("Lokk lukket på batteri", Enabled: false)];
        IReadOnlyList<MenuItemSpec> timeouts = [new("Hvilemodus på batteri: 45 min", Children: [new("5 min")]), new("Skjerm av på batteri: 10 min", Children: [new("3 min")])];

        IReadOnlyList<MenuItemSpec> menu = TrayHost.ComposeMenu(UiTexts.Norwegian, [lid, timeouts], false, () => { }, () => { });

        Assert.Equal(["Lokk lukket på batteri", "-", "Hvilemodus på batteri: 45 min", "Skjerm av på batteri: 10 min", "-", "Start med Windows", "Avslutt"], menu.Select(m => m.Text));
    }

    /// <summary>
    /// Ikonet kommer fra første modul med ikon-tilstand; tooltip er alle modulenes linjer i rekkefølge.
    /// </summary>
    [Fact]
    public void SelectAppearance_IconFromFirstWithState_TooltipJoinsAllModules()
    {
        ITrayModule[] modules =
        [
            new FakeTrayModule(TrayIconState.Awake, "TND Utils — Lokk på batteri: Ikke gjør noe"),
            new FakeTrayModule(null, "Hvilemodus på batteri: 45 min\nSkjerm av på batteri: 10 min"),
            new FakeTrayModule(TrayIconState.Sleep, null),
        ];

        (TrayIconState state, string tooltip) = TrayHost.SelectAppearance(modules);

        Assert.Equal(TrayIconState.Awake, state);
        Assert.Equal("TND Utils — Lokk på batteri: Ikke gjør noe\nHvilemodus på batteri: 45 min\nSkjerm av på batteri: 10 min", tooltip);
    }

    /// <summary>
    /// Første modul uten tooltip gir ingen tom linje i starten.
    /// </summary>
    [Fact]
    public void SelectAppearance_FirstModuleWithoutTooltip_HasNoEmptyLine()
    {
        (TrayIconState _, string tooltip) = TrayHost.SelectAppearance([new FakeTrayModule(TrayIconState.Locked, null), new FakeTrayModule(null, "Hvilemodus på batteri: Aldri")]);

        Assert.Equal("Hvilemodus på batteri: Aldri", tooltip);
    }

    /// <summary>
    /// En sammensatt tooltip over 127 tegn kuttes til høyst 127 tegn.
    /// </summary>
    [Fact]
    public void SelectAppearance_LongJoinedTooltip_TruncatesToTipMax()
    {
        ITrayModule[] modules =
        [
            new FakeTrayModule(TrayIconState.Awake, "TND Utils — Lokk på batteri: Ikke gjør noe"),
            new FakeTrayModule(null, "Hvilemodus på batteri: Låst av IT-policy: 2 t 30 min\nSkjerm av på batteri: Låst av IT-policy: 1 t 15 min"),
        ];

        (TrayIconState _, string tooltip) = TrayHost.SelectAppearance(modules);
        string result = TrayHost.Truncate(tooltip, 127);

        Assert.True(tooltip.Length > 127);
        Assert.True(result.Length <= 127);
    }

    /// <summary>
    /// Uten modul som styrer ikonet blir ikonet <c>Unknown</c> og tooltip appnavnet.
    /// </summary>
    [Fact]
    public void SelectAppearance_NoModuleWithIcon_GivesUnknownAndAppName()
    {
        (TrayIconState state, string tooltip) = TrayHost.SelectAppearance([new FakeTrayModule(null, null)]);

        Assert.Equal(TrayIconState.Unknown, state);
        Assert.Equal("TND Utils", tooltip);
    }

    /// <summary>
    /// Modulen styrer ikonet men gir ingen tooltip: tooltip blir appnavnet.
    /// </summary>
    [Fact]
    public void SelectAppearance_IconWithoutTooltip_GivesAppName()
    {
        (TrayIconState state, string tooltip) = TrayHost.SelectAppearance([new FakeTrayModule(TrayIconState.Locked, null)]);

        Assert.Equal(TrayIconState.Locked, state);
        Assert.Equal("TND Utils", tooltip);
    }

    /// <summary>
    /// Kort tekst endres ikke.
    /// </summary>
    [Fact]
    public void Truncate_ShortText_IsUnchanged()
    {
        Assert.Equal("TND Utils", TrayHost.Truncate("TND Utils", 127));
    }

    /// <summary>
    /// Lang tekst kuttes til maks antall tegn.
    /// </summary>
    [Fact]
    public void Truncate_LongText_IsCutToMax()
    {
        string text = new('x', 300);

        string result = TrayHost.Truncate(text, 127);

        Assert.Equal(127, result.Length);
    }

    /// <summary>
    /// Avkorting deler aldri et surrogatpar.
    /// </summary>
    [Fact]
    public void Truncate_DoesNotSplitSurrogatePair()
    {
        string text = new string('x', 62) + "\U0001F600" + "y";

        string result = TrayHost.Truncate(text, 63);

        Assert.Equal(new string('x', 62), result);
    }

    private sealed class FakeTrayModule(TrayIconState? iconState, string? tooltip) : ITrayModule
    {
        public TrayIconState? IconState => iconState;

        public string? Tooltip => tooltip;

        public event EventHandler? StateChanged
        {
            add { }
            remove { }
        }

        public void Refresh()
        {
        }

        public IReadOnlyList<MenuItemSpec> BuildMenu() => [];
    }
}
