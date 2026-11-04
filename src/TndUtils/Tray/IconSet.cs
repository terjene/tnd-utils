using System.Runtime.InteropServices;
using Microsoft.Win32;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace TndUtils.Tray;

/// <summary>
/// Et lastet ikon-håndtak.
/// </summary>
/// <param name="Handle">Håndtaket til ikonet.</param>
/// <param name="Owned">
/// <see langword="true"/> når ikonet er lastet fra fil og må frigis med <see cref="IconSet.Release"/>;
/// <see langword="false"/> for systemets delte standardikon.
/// </param>
internal readonly record struct LoadedIcon(HICON Handle, bool Owned);

/// <summary>
/// Laster tray-ikonene fra <c>{base}Icons\{tilstand}-{tema}.ico</c> i riktig størrelse for DPI.
/// Mangler fila, logges det og systemets standard appikon brukes.
/// </summary>
/// <param name="baseDirectory">Mappa ikonmappa ligger i, med avsluttende skråstrek (som <see cref="AppContext.BaseDirectory"/>).</param>
/// <param name="log">Skriver en linje til loggen.</param>
internal sealed class IconSet(string baseDirectory, Action<string> log)
{
    private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string LightThemeValueName = "SystemUsesLightTheme";
    private const int FallbackSize = 16;

    /// <summary>
    /// Bygger stien til ikonfila for en tilstand og et tema.
    /// </summary>
    /// <param name="baseDirectory">Mappa ikonmappa ligger i, med avsluttende skråstrek.</param>
    /// <param name="state">Ikon-tilstanden.</param>
    /// <param name="light">
    /// <see langword="true"/> for lys oppgavelinje (ikonet med mørk tegning, <c>-light</c>), ellers <c>-dark</c>.
    /// </param>
    /// <returns>Full sti til ikonfila.</returns>
    public static string PathFor(string baseDirectory, TrayIconState state, bool light) =>
        Path.Combine(baseDirectory, "Icons", $"{StateName(state)}-{(light ? "light" : "dark")}.ico");

    /// <summary>
    /// Tolker registerverdien <c>SystemUsesLightTheme</c>. Bare DWORD 1 betyr lys oppgavelinje.
    /// </summary>
    /// <param name="value">Verdien fra registeret, eller <see langword="null"/> når den mangler.</param>
    /// <returns><see langword="true"/> for lys oppgavelinje.</returns>
    public static bool IsLightThemeValue(object? value) => value is int dword && dword == 1;

    /// <summary>
    /// Leser om oppgavelinja er lys, fra <c>HKCU\…\Themes\Personalize</c>. Feil ved lesing gir mørk.
    /// </summary>
    /// <param name="log">Skriver en linje til loggen ved feil.</param>
    /// <returns><see langword="true"/> for lys oppgavelinje.</returns>
    public static bool IsLightTheme(Action<string> log)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath);
            return IsLightThemeValue(key?.GetValue(LightThemeValueName));
        }
        catch (Exception ex)
        {
            log($"Could not read the taskbar theme, using dark: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Frigir et ikon lastet fra fil. Systemets delte standardikon røres ikke.
    /// </summary>
    /// <param name="icon">Ikonet som skal frigis.</param>
    public static void Release(LoadedIcon icon)
    {
        if (icon.Owned && !icon.Handle.IsNull)
        {
            PInvoke.DestroyIcon(icon.Handle);
        }
    }

    /// <summary>
    /// Laster ikonet for en tilstand og et tema i størrelsen <c>SM_CXSMICON</c> for <paramref name="dpi"/>.
    /// </summary>
    /// <param name="state">Ikon-tilstanden.</param>
    /// <param name="light">Om oppgavelinja er lys.</param>
    /// <param name="dpi">DPI ikonet skal vises i.</param>
    /// <returns>Det lastede ikonet. Kalleren frigir det med <see cref="Release"/>.</returns>
    public unsafe LoadedIcon Load(TrayIconState state, bool light, uint dpi)
    {
        string path = PathFor(baseDirectory, state, light);
        int size = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393)
            ? PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CXSMICON, dpi)
            : 0;
        if (size <= 0)
        {
            size = FallbackSize;
        }

        if (!File.Exists(path))
        {
            log($"Icon not found: {path}. Using the default icon.");
            return ApplicationIcon();
        }

        HANDLE handle;
        fixed (char* pathPointer = path)
        {
            handle = PInvoke.LoadImage(HINSTANCE.Null, pathPointer, GDI_IMAGE_TYPE.IMAGE_ICON, size, size, IMAGE_FLAGS.LR_LOADFROMFILE);
        }

        if (handle.IsNull)
        {
            log($"Could not load the icon {path} (error {Marshal.GetLastPInvokeError()}). Using the default icon.");
            return ApplicationIcon();
        }

        return new LoadedIcon(new HICON(handle.Value), Owned: true);
    }

    private static LoadedIcon ApplicationIcon() =>
        new(PInvoke.LoadIcon(HINSTANCE.Null, PInvoke.IDI_APPLICATION), Owned: false);

    private static string StateName(TrayIconState state) => state switch
    {
        TrayIconState.Sleep => "sleep",
        TrayIconState.Awake => "awake",
        TrayIconState.Locked => "locked",
        _ => "unknown",
    };
}
