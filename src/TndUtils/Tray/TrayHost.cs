using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TndUtils.Infrastructure;
using TndUtils.Localization;
using TndUtils.Startup;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Power;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace TndUtils.Tray;

/// <summary>
/// Tray-verten: et skjult toppnivå-vindu med meldingsløkke, tray-ikonet med tooltip og høyreklikkmeny,
/// ballongvarsler, temabytte, varsel ved bytte av strømplan og oppdatering hvert 30. sekund.
/// Ikonet kommer fra første modul som har <see cref="ITrayModule.IconState"/>. Tooltipen er linjene
/// fra alle modulene som har <see cref="ITrayModule.Tooltip"/>, i rekkefølge (se <see cref="SelectAppearance"/>).
/// Én instans per prosess, og alle kall skjer på tråden som kjører <see cref="Run"/>.
/// </summary>
internal sealed unsafe class TrayHost : INotifier, IDisposable
{
    private const string AppName = "TND Utils";
    private const string WindowClassName = "TndUtils.TrayHost";
    private const string ImmersiveColorSet = "ImmersiveColorSet";
    private const uint IconId = 1;
    private const uint CallbackMessage = PInvoke.WM_APP + 1;
    private const uint NinKeySelect = PInvoke.NIN_SELECT | 0x1; // NIN_SELECT | NINF_KEY
    private const nuint RefreshTimerId = 1;
    private const uint RefreshIntervalMs = 30_000;
    private const int TipMaxChars = 127;
    private const int InfoTitleMaxChars = 63;
    private const int InfoMaxChars = 255;
    private const uint DefaultDpi = 96;

    private static TrayHost? s_current;

    private readonly IReadOnlyList<ITrayModule> _modules;
    private readonly StartupRegistry _startup;
    private readonly FileLog _log;
    private readonly UiTexts _texts;
    private readonly IconSet _icons;
    private readonly uint _taskbarCreatedMessage;
    private HWND _hwnd;
    private HPOWERNOTIFY _powerNotify;
    private LoadedIcon _icon;
    private (TrayIconState State, bool Light, uint Dpi)? _iconKey;
    private bool _iconAdded;
    private bool _menuOpen;
    private bool _quitRequested;
    private bool _disposed;

    /// <summary>
    /// Lager verten og abonnerer på modulenes <see cref="ITrayModule.StateChanged"/>. Vinduet og ikonet lages i <see cref="Run"/>.
    /// </summary>
    /// <param name="modules">Modulene i menyrekkefølge.</param>
    /// <param name="startup">Autostart-bryteren bak <c>Start med Windows</c>.</param>
    /// <param name="log">Den felles loggen for appen.</param>
    /// <param name="texts">Tekstene i menyen og i varselet når autostart ikke kan endres.</param>
    public TrayHost(IReadOnlyList<ITrayModule> modules, StartupRegistry startup, FileLog log, UiTexts texts)
    {
        _modules = modules;
        _startup = startup;
        _log = log;
        _texts = texts;
        _icons = new IconSet(AppContext.BaseDirectory, log.Write);
        _taskbarCreatedMessage = PInvoke.RegisterWindowMessage("TaskbarCreated");
        foreach (ITrayModule module in _modules)
        {
            module.StateChanged += OnModuleStateChanged;
        }
    }

    /// <summary>
    /// Bygger hele menyen: modulenes punkter (skilt med skillelinje), skillelinje, <c>Start med Windows</c> og <c>Avslutt</c>
    /// (<see cref="UiTexts.StartWithWindows"/> og <see cref="UiTexts.Exit"/>). Moduler uten punkter hoppes over.
    /// </summary>
    /// <param name="texts">Tekstene for de faste punktene.</param>
    /// <param name="moduleMenus">Hver moduls menypunkter, i rekkefølge.</param>
    /// <param name="startupEnabled">Om autostart er på (hake på <c>Start med Windows</c>).</param>
    /// <param name="toggleStartup">Kjøres når <c>Start med Windows</c> velges.</param>
    /// <param name="exit">Kjøres når <c>Avslutt</c> velges.</param>
    /// <returns>Menypunktene i rekkefølge.</returns>
    internal static IReadOnlyList<MenuItemSpec> ComposeMenu(
        UiTexts texts, IReadOnlyList<IReadOnlyList<MenuItemSpec>> moduleMenus, bool startupEnabled, Action toggleStartup, Action exit)
    {
        List<MenuItemSpec> items = [];
        foreach (IReadOnlyList<MenuItemSpec> menu in moduleMenus)
        {
            if (menu.Count == 0)
            {
                continue;
            }

            if (items.Count > 0)
            {
                items.Add(MenuItemSpec.Separator);
            }

            items.AddRange(menu);
        }

        if (items.Count > 0)
        {
            items.Add(MenuItemSpec.Separator);
        }

        items.Add(new MenuItemSpec(texts.StartWithWindows, Checked: startupEnabled, OnClick: toggleStartup));
        items.Add(new MenuItemSpec(texts.Exit, OnClick: exit));
        return items;
    }

    /// <summary>
    /// Gir alle punkter som kan velges, depth-first i menyrekkefølge: underpunktene står der undermenyen står,
    /// mens skillelinjer og selve undermeny-punktet er utelatt. Kommando-ID-en til et punkt er indeksen + 1.
    /// </summary>
    /// <param name="items">Menypunktene, eventuelt med undermenyer.</param>
    /// <returns>De valgbare punktene i rekkefølge.</returns>
    internal static List<MenuItemSpec> FlattenCommands(IReadOnlyList<MenuItemSpec> items)
    {
        List<MenuItemSpec> commands = [];
        AddCommands(items, commands);
        return commands;
    }

    /// <summary>
    /// Velger ikonet fra første modul med <see cref="ITrayModule.IconState"/>, og setter sammen
    /// tooltip av alle modulenes <see cref="ITrayModule.Tooltip"/> i rekkefølge, skilt med linjeskift.
    /// Ingen slik modul gir <see cref="TrayIconState.Unknown"/>; uten tooltip fra noen modul brukes appnavnet.
    /// </summary>
    /// <param name="modules">Modulene i rekkefølge.</param>
    /// <returns>Ikon-tilstanden og tooltip-teksten.</returns>
    internal static (TrayIconState State, string Tooltip) SelectAppearance(IReadOnlyList<ITrayModule> modules)
    {
        TrayIconState? state = null;
        List<string> lines = [];
        foreach (ITrayModule module in modules)
        {
            state ??= module.IconState;

            // Tom eller manglende tooltip hoppes over, så det ikke blir tomme linjer.
            string? tooltip = module.Tooltip;
            if (!string.IsNullOrEmpty(tooltip))
            {
                lines.Add(tooltip);
            }
        }

        string text = lines.Count > 0 ? string.Join("\n", lines) : AppName;
        return (state ?? TrayIconState.Unknown, text);
    }

    /// <summary>
    /// Kutter teksten til høyst <paramref name="maxChars"/> tegn uten å dele et surrogatpar.
    /// </summary>
    /// <param name="text">Teksten.</param>
    /// <param name="maxChars">Største antall tegn, uten avsluttende null.</param>
    /// <returns>Teksten, eventuelt kuttet.</returns>
    internal static string Truncate(string text, int maxChars)
    {
        if (text.Length <= maxChars)
        {
            return text;
        }

        int length = maxChars;
        if (length > 0 && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return text[..length];
    }

    /// <summary>
    /// Lager det skjulte vinduet, legger inn tray-ikonet, starter timer og strømplan-varsel, og kjører meldingsløkka
    /// til <c>Avslutt</c> velges eller Windows ber appen lukke seg.
    /// </summary>
    /// <returns>Exit-koden fra <c>WM_QUIT</c>, eller 1 når vinduet ikke kunne lages.</returns>
    public int Run()
    {
        s_current = this;
        HINSTANCE instance = new(PInvoke.GetModuleHandle((PCWSTR)null).Value);

        fixed (char* className = WindowClassName)
        fixed (char* windowName = AppName)
        {
            WNDCLASSEXW windowClass = new()
            {
                cbSize = (uint)sizeof(WNDCLASSEXW),
                lpfnWndProc = &WndProc,
                hInstance = instance,
                lpszClassName = className,
            };

            if (PInvoke.RegisterClassEx(&windowClass) == 0)
            {
                _log.Write($"Could not register the window class (error {Marshal.GetLastPInvokeError()}).");
                return 1;
            }

            _hwnd = PInvoke.CreateWindowEx(
                0, className, windowName, WINDOW_STYLE.WS_OVERLAPPED, 0, 0, 0, 0, HWND.Null, HMENU.Null, instance, null);
        }

        if (_hwnd.IsNull)
        {
            _log.Write($"Could not create the window (error {Marshal.GetLastPInvokeError()}).");
            return 1;
        }

        AddIcon();

        Guid personality = PInvoke.GUID_POWERSCHEME_PERSONALITY;
        _powerNotify = PInvoke.RegisterPowerSettingNotification(
            new HANDLE(_hwnd.Value), &personality, REGISTER_NOTIFICATION_FLAGS.DEVICE_NOTIFY_WINDOW_HANDLE);
        if (_powerNotify.IsNull)
        {
            _log.Write($"Could not subscribe to power plan changes (error {Marshal.GetLastPInvokeError()}).");
        }

        if (PInvoke.SetTimer(_hwnd, RefreshTimerId, RefreshIntervalMs, null) == 0)
        {
            _log.Write($"Could not start the refresh timer (error {Marshal.GetLastPInvokeError()}).");
        }

        MSG message;
        while (true)
        {
            BOOL result = PInvoke.GetMessage(&message, HWND.Null, 0, 0);
            if (result.Value == 0)
            {
                return (int)message.wParam.Value;
            }

            if (result.Value == -1)
            {
                _log.Write($"The message loop failed (error {Marshal.GetLastPInvokeError()}).");
                return 1;
            }

            PInvoke.TranslateMessage(&message);
            PInvoke.DispatchMessage(&message);
        }
    }

    /// <summary>
    /// Viser et ballongvarsel fra tray-ikonet. Mangler ikonet, logges varselet i stedet.
    /// </summary>
    /// <param name="title">Tittelen på varselet. Kuttes til 63 tegn.</param>
    /// <param name="text">Teksten i varselet. Kuttes til 255 tegn.</param>
    public void Notify(string title, string text)
    {
        _log.Write($"Notification: {title} — {text}");
        if (!_iconAdded)
        {
            _log.Write("The notification was not shown because the tray icon is missing.");
            return;
        }

        NOTIFYICONDATAW data = NewIconData();
        data.uFlags = NOTIFY_ICON_DATA_FLAGS.NIF_INFO;
        data.dwInfoFlags = NOTIFY_ICON_INFOTIP_FLAGS.NIIF_WARNING;
        CopyText(data.szInfoTitle.AsSpan(), Truncate(title, InfoTitleMaxChars));
        CopyText(data.szInfo.AsSpan(), Truncate(text, InfoMaxChars));
        if (!PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_MODIFY, &data))
        {
            _log.Write("Could not show the notification.");
        }
    }

    /// <summary>
    /// Fjerner ikonet, stopper timer og strømplan-varsel, lukker vinduet og frigir ikonet.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (ITrayModule module in _modules)
        {
            module.StateChanged -= OnModuleStateChanged;
        }

        RemoveIcon();
        s_current = null;
        if (!_powerNotify.IsNull)
        {
            PInvoke.UnregisterPowerSettingNotification(_powerNotify);
            _powerNotify = default;
        }

        if (!_hwnd.IsNull)
        {
            PInvoke.KillTimer(_hwnd, RefreshTimerId);
            PInvoke.DestroyWindow(_hwnd);
            _hwnd = HWND.Null;
        }

        IconSet.Release(_icon);
        _icon = default;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static LRESULT WndProc(HWND hwnd, uint msg, WPARAM wParam, LPARAM lParam)
    {
        TrayHost? host = s_current;
        if (host is not null)
        {
            try
            {
                if (host.HandleMessage(msg, wParam, lParam, out LRESULT result))
                {
                    return result;
                }
            }
            catch (Exception ex)
            {
                // Et unntak som slipper ut av en UnmanagedCallersOnly-metode avslutter prosessen.
                host.LogException($"Error while handling message 0x{msg:X4}", ex);
            }
        }

        return PInvoke.DefWindowProc(hwnd, msg, wParam, lParam);
    }

    private static void AddCommands(IReadOnlyList<MenuItemSpec> items, List<MenuItemSpec> commands)
    {
        foreach (MenuItemSpec item in items)
        {
            if (item.Children is IReadOnlyList<MenuItemSpec> children)
            {
                AddCommands(children, commands);
            }
            else if (item.Text != MenuItemSpec.Separator.Text)
            {
                commands.Add(item);
            }
        }
    }

    private static void CopyText(Span<char> destination, string text)
    {
        destination.Clear();
        text.AsSpan().CopyTo(destination);
    }

    private bool HandleMessage(uint msg, WPARAM wParam, LPARAM lParam, out LRESULT result)
    {
        result = default;
        if (msg == CallbackMessage)
        {
            uint trayEvent = (uint)(lParam.Value & 0xFFFF);
            if (trayEvent is PInvoke.WM_CONTEXTMENU or PInvoke.NIN_SELECT or NinKeySelect)
            {
                int x = (short)(wParam.Value & 0xFFFF);
                int y = (short)((wParam.Value >> 16) & 0xFFFF);
                ShowMenu(x, y);
            }

            return true;
        }

        if (_taskbarCreatedMessage != 0 && msg == _taskbarCreatedMessage)
        {
            _log.Write("The taskbar was recreated. Adding the icon again.");
            AddIcon();
            return true;
        }

        switch (msg)
        {
            case PInvoke.WM_TIMER when wParam.Value == RefreshTimerId:
                if (!_iconAdded && !_quitRequested)
                {
                    // NIM_ADD kan feile ved innlogging (tidsavbrudd i skallet). Uten nytt forsøk kjører appen usynlig.
                    AddIcon();
                }

                RefreshAll();
                return true;

            case PInvoke.WM_POWERBROADCAST when wParam.Value == PInvoke.PBT_POWERSETTINGCHANGE:
                RefreshAll();
                result = new LRESULT(1);
                return true;

            case PInvoke.WM_SETTINGCHANGE when lParam.Value != 0 && new string((char*)lParam.Value) == ImmersiveColorSet:
                UpdateIcon();
                return false;

            case PInvoke.WM_DPICHANGED:
                UpdateIcon();
                return true;

            case PInvoke.WM_ENDSESSION when wParam.Value != 0:
                // Også når Restart Manager eller Windows Installer ber appen lukke seg (ENDSESSION_CLOSEAPP).
                _log.Write("TND Utils is exiting because Windows asked it to.");
                RemoveIcon();
                RequestQuit();
                return true;

            case PInvoke.WM_DESTROY:
                // Fjern ikonet mens vinduet fortsatt finnes. Vinduet er borte etterpå, så Dispose skal ikke røre det.
                RemoveIcon();
                _hwnd = HWND.Null;
                RequestQuit();
                return true;

            default:
                return false;
        }
    }

    private void OnModuleStateChanged(object? sender, EventArgs e)
    {
        UpdateIcon();
    }

    private void RefreshAll()
    {
        foreach (ITrayModule module in _modules)
        {
            try
            {
                module.Refresh();
            }
            catch (Exception ex)
            {
                LogException($"Refreshing the module {module.GetType().Name} failed", ex);
            }
        }
    }

    private void ShowMenu(int x, int y)
    {
        if (_menuOpen)
        {
            return;
        }

        _menuOpen = true;
        try
        {
            RefreshAll();
            IReadOnlyList<MenuItemSpec> items = ComposeMenu(_texts, BuildModuleMenus(), ReadStartupEnabled(), ToggleStartup, Exit);
            MenuItemSpec? selected = TrackMenu(items, x, y);
            if (selected?.OnClick is Action onClick)
            {
                try
                {
                    onClick();
                }
                catch (Exception ex)
                {
                    LogException($"The menu item \"{selected.Text}\" failed", ex);
                }
            }
        }
        finally
        {
            _menuOpen = false;
        }
    }

    private List<IReadOnlyList<MenuItemSpec>> BuildModuleMenus()
    {
        List<IReadOnlyList<MenuItemSpec>> menus = [];
        foreach (ITrayModule module in _modules)
        {
            try
            {
                menus.Add(module.BuildMenu());
            }
            catch (Exception ex)
            {
                LogException($"Building the menu of the module {module.GetType().Name} failed", ex);
            }
        }

        return menus;
    }

    private MenuItemSpec? TrackMenu(IReadOnlyList<MenuItemSpec> items, int x, int y)
    {
        HMENU menu = PInvoke.CreatePopupMenu();
        if (menu.IsNull)
        {
            _log.Write($"Could not create the menu (error {Marshal.GetLastPInvokeError()}).");
            return null;
        }

        try
        {
            // ID-ene kommer fra den flate lista, så et klikk i en undermeny treffer akkurat det underpunktet.
            // Records sammenlignes på verdi, så oppslaget må gå på referanse.
            List<MenuItemSpec> commands = FlattenCommands(items);
            Dictionary<MenuItemSpec, nuint> ids = new(ReferenceEqualityComparer.Instance);
            for (int i = 0; i < commands.Count; i++)
            {
                ids.TryAdd(commands[i], (nuint)(i + 1));
            }

            AppendItems(menu, items, ids);

            PInvoke.SetForegroundWindow(_hwnd);
            uint flags = (uint)(TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD | TRACK_POPUP_MENU_FLAGS.TPM_RIGHTBUTTON);
            int command = PInvoke.TrackPopupMenuEx(menu, flags, x, y, _hwnd, null).Value;

            // Kjent tray-quirk: uten en melding etter menyen lukkes den ikke ved neste klikk utenfor.
            PInvoke.PostMessage(_hwnd, PInvoke.WM_NULL, default, default);
            return command >= 1 && command <= commands.Count ? commands[command - 1] : null;
        }
        finally
        {
            // Undermenyer som er festet til hovedmenyen ødelegges sammen med den.
            PInvoke.DestroyMenu(menu);
        }
    }

    private void AppendItems(HMENU menu, IReadOnlyList<MenuItemSpec> items, Dictionary<MenuItemSpec, nuint> ids)
    {
        foreach (MenuItemSpec item in items)
        {
            AppendItem(menu, item, ids);
        }
    }

    private void AppendItem(HMENU menu, MenuItemSpec item, Dictionary<MenuItemSpec, nuint> ids)
    {
        BOOL appended;
        if (item.Children is IReadOnlyList<MenuItemSpec> children)
        {
            HMENU subMenu = PInvoke.CreatePopupMenu();
            if (subMenu.IsNull)
            {
                _log.Write($"Could not create the submenu \"{item.Text}\" (error {Marshal.GetLastPInvokeError()}).");
                return;
            }

            AppendItems(subMenu, children, ids);
            MENU_ITEM_FLAGS flags = MENU_ITEM_FLAGS.MF_POPUP | MENU_ITEM_FLAGS.MF_STRING;
            if (!item.Enabled)
            {
                flags |= MENU_ITEM_FLAGS.MF_GRAYED;
            }

            fixed (char* text = item.Text)
            {
                appended = PInvoke.AppendMenu(menu, flags, (nuint)subMenu.Value, text);
            }

            if (!appended)
            {
                // Ikke festet til forelderen, så den må ødelegges her.
                _log.Write($"Could not add \"{item.Text}\" to the menu (error {Marshal.GetLastPInvokeError()}).");
                PInvoke.DestroyMenu(subMenu);
            }

            return;
        }

        if (item.Text == MenuItemSpec.Separator.Text)
        {
            appended = PInvoke.AppendMenu(menu, MENU_ITEM_FLAGS.MF_SEPARATOR, 0, (PCWSTR)null);
        }
        else
        {
            nuint id = ids.GetValueOrDefault(item);
            MENU_ITEM_FLAGS flags = MENU_ITEM_FLAGS.MF_STRING;
            if (item.Checked)
            {
                flags |= MENU_ITEM_FLAGS.MF_CHECKED;
            }

            if (!item.Enabled)
            {
                flags |= MENU_ITEM_FLAGS.MF_GRAYED;
            }

            fixed (char* text = item.Text)
            {
                appended = PInvoke.AppendMenu(menu, flags, id, text);
            }
        }

        if (!appended)
        {
            _log.Write($"Could not add \"{item.Text}\" to the menu (error {Marshal.GetLastPInvokeError()}).");
        }
    }

    private bool ReadStartupEnabled()
    {
        try
        {
            return _startup.IsEnabled();
        }
        catch (Exception ex)
        {
            LogException("Could not read Start with Windows", ex);
            return false;
        }
    }

    private void ToggleStartup()
    {
        try
        {
            bool enable = !_startup.IsEnabled();
            _startup.SetEnabled(enable, Environment.ProcessPath!);
            _log.Write(enable ? "Start with Windows is turned on." : "Start with Windows is turned off.");
        }
        catch (Exception ex)
        {
            LogException("Could not change Start with Windows", ex);
            Notify(_texts.StartupFailedTitle, _texts.StartupFailedText);
        }
    }

    private void Exit()
    {
        _log.Write("TND Utils is exiting from the menu.");
        RemoveIcon();
        RequestQuit();
    }

    /// <summary>
    /// Ber meldingsløkka avslutte. Kalles flere ganger (f.eks. <c>WM_ENDSESSION</c> og så <c>WM_DESTROY</c>),
    /// postes <c>WM_QUIT</c> bare én gang.
    /// </summary>
    private void RequestQuit()
    {
        if (_quitRequested)
        {
            return;
        }

        _quitRequested = true;
        PInvoke.PostQuitMessage(0);
    }

    private void AddIcon()
    {
        // Etter TaskbarCreated kan et gammelt ikon fortsatt være registrert; fjern først så NIM_ADD ikke feiler.
        RemoveIcon();
        NOTIFYICONDATAW data = BuildIconData(out LoadedIcon previous);
        data.uFlags |= NOTIFY_ICON_DATA_FLAGS.NIF_MESSAGE;
        data.uCallbackMessage = CallbackMessage;
        if (PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_ADD, &data))
        {
            data.uVersion = PInvoke.NOTIFYICON_VERSION_4;
            if (!PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_SETVERSION, &data))
            {
                _log.Write("Could not set version 4 on the tray icon.");
            }

            _iconAdded = true;
        }
        else
        {
            _log.Write("Could not add the tray icon. Retrying at the next refresh (30 s) or when the taskbar is created.");
        }

        IconSet.Release(previous);
    }

    private void UpdateIcon()
    {
        NOTIFYICONDATAW data = BuildIconData(out LoadedIcon previous);
        if (_iconAdded && !PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_MODIFY, &data))
        {
            _log.Write("Could not update the tray icon.");
        }

        IconSet.Release(previous);
    }

    /// <summary>
    /// Fjerner tray-ikonet. Trygt å kalle flere ganger, og gjør ingenting når vinduet er borte.
    /// </summary>
    private void RemoveIcon()
    {
        if (_hwnd.IsNull)
        {
            return;
        }

        NOTIFYICONDATAW data = NewIconData();
        PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_DELETE, &data);
        _iconAdded = false;
    }

    /// <summary>
    /// Fyller ikon og tooltip. Lastes et nytt ikon, returneres det forrige i <paramref name="previous"/>, som
    /// kalleren frigir etter at skallet har fått det nye (ellers <see langword="default"/>).
    /// </summary>
    private NOTIFYICONDATAW BuildIconData(out LoadedIcon previous)
    {
        (TrayIconState state, string tooltip) = SelectAppearance(_modules);
        (TrayIconState State, bool Light, uint Dpi) key = (state, IconSet.IsLightTheme(_log.Write), CurrentDpi());
        previous = default;
        if (_iconKey != key || _icon.Handle.IsNull)
        {
            previous = _icon;
            _icon = _icons.Load(key.State, key.Light, key.Dpi);
            _iconKey = key;
        }

        NOTIFYICONDATAW data = NewIconData();
        data.uFlags = NOTIFY_ICON_DATA_FLAGS.NIF_ICON | NOTIFY_ICON_DATA_FLAGS.NIF_TIP | NOTIFY_ICON_DATA_FLAGS.NIF_SHOWTIP;
        data.hIcon = _icon.Handle;
        CopyText(data.szTip.AsSpan(), Truncate(tooltip, TipMaxChars));
        return data;
    }

    private NOTIFYICONDATAW NewIconData() => new()
    {
        cbSize = (uint)sizeof(NOTIFYICONDATAW),
        hWnd = _hwnd,
        uID = IconId,
    };

    private uint CurrentDpi()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393))
        {
            return DefaultDpi;
        }

        uint dpi = _hwnd.IsNull ? 0 : PInvoke.GetDpiForWindow(_hwnd);
        return dpi != 0 ? dpi : PInvoke.GetDpiForSystem();
    }

    private void LogException(string context, Exception ex)
    {
        _log.Write($"{context}: {ex}");
    }
}
