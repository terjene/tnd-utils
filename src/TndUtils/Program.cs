using System.Globalization;
using Microsoft.Win32;
using TndUtils.Infrastructure;
using TndUtils.Lid;
using TndUtils.Localization;
using TndUtils.Startup;
using TndUtils.Timeouts;
using TndUtils.Tray;
using Windows.Win32;

namespace TndUtils;

/// <summary>
/// Inngangspunktet for TND Utils.
/// </summary>
internal static class Program
{
    private const string SingleInstanceMutexName = @"Local\TndUtils.SingleInstance";

    /// <summary>
    /// Starter applikasjonen: én instans per brukerøkt, språkvalg, autostart-standard, modulene og tray-verten.
    /// </summary>
    /// <returns>Prosessens exit-kode. 0 betyr OK, også når en annen instans allerede kjører.</returns>
    private static int Main()
    {
        using Mutex singleInstance = new(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew);
        if (!createdNew)
        {
            return 0;
        }

        FileLog log = new(FileLog.DefaultPath);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log.Write($"Unhandled exception: {e.ExceptionObject}");
        log.Write($"TND Utils started (version {typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "unknown"}).");

        UiTexts texts = SelectTexts(log);

        StartupRegistry startup = new();
        try
        {
            startup.EnsureDefaultEnabled(Environment.ProcessPath!);
        }
        catch (Exception ex)
        {
            log.Write($"Could not set the default for Start with Windows: {ex}");
        }

        // Modulene trenger en varsler før tray-verten finnes; verten kobles på etterpå.
        ForwardingNotifier notifier = new(log.Write);
        LidModule lidModule = new(
            texts,
            new PowerLidSettingStore(),
            RegistryLidPolicyReader.CreateDefault(),
            new ExternalChangeDetector<LidAction>(new SystemClock(), TimeSpan.FromMinutes(10)),
            notifier,
            log.Write);

        TimeoutModule timeoutModule = new(
        [
            CreateTimeoutSection(TimeoutSetting.Sleep, texts, notifier, log.Write),
            CreateTimeoutSection(TimeoutSetting.Display, texts, notifier, log.Write),
        ]);

        ITrayModule[] modules = [lidModule, timeoutModule];

        int exitCode;
        using (TrayHost host = new(modules, startup, log, texts))
        {
            notifier.Target = host;
            exitCode = host.Run();
            notifier.Target = null;
        }

        log.Write(string.Create(CultureInfo.InvariantCulture, $"TND Utils exited (code {exitCode})."));
        singleInstance.ReleaseMutex();
        GC.KeepAlive(singleInstance);
        return exitCode;
    }

    /// <summary>
    /// Velger språket én gang ved oppstart: overstyringen <c>Language</c> under <c>HKCU\Software\TN Data\TND Utils</c>
    /// hvis den finnes, ellers visningsspråket i Windows. Valget og begrunnelsen logges.
    /// </summary>
    /// <param name="log">Den felles loggen for appen.</param>
    /// <returns>Tekstene for det valgte språket.</returns>
    private static UiTexts SelectTexts(FileLog log)
    {
        string? overrideValue = null;
        try
        {
            overrideValue = UiLanguageSelector.ReadOverride(Registry.CurrentUser, StartupRegistry.AppKeyPath);
        }
        catch (Exception ex)
        {
            // En overstyring som ikke kan leses, regnes som ingen overstyring.
            log.Write($"Could not read the language override: {ex}");
        }

        ushort windowsLanguage = PInvoke.GetUserDefaultUILanguage();
        UiLanguage language = UiLanguageSelector.Select(overrideValue, windowsLanguage);
        string overrideText = overrideValue is null
            ? "none"
            : UiLanguageSelector.ParseOverride(overrideValue) is null ? $"\"{overrideValue}\" (ignored)" : $"\"{overrideValue}\"";
        log.Write(string.Create(
            CultureInfo.InvariantCulture,
            $"UI language: {language} (Windows UI language 0x{windowsLanguage:X4}, override: {overrideText})."));
        return UiTexts.For(language);
    }

    /// <summary>
    /// Lager seksjonen for ett tidsavbrudd på batteri, med eget lager, egen policy-leser og egen detektor.
    /// </summary>
    /// <param name="setting">Innstillingen seksjonen gjelder.</param>
    /// <param name="texts">Tekstene i undermeny, tooltip og varsler.</param>
    /// <param name="notifier">Den felles varsleren.</param>
    /// <param name="log">Skriver en linje til loggen.</param>
    /// <returns>Seksjonen, med gjeldende tilstand lest.</returns>
    private static TimeoutSection CreateTimeoutSection(TimeoutSetting setting, UiTexts texts, INotifier notifier, Action<string> log) => new(
        setting,
        texts,
        new PowerTimeoutSettingStore(setting.Subgroup, setting.Setting),
        RegistryTimeoutPolicyReader.CreateDefault(setting),
        new ExternalChangeDetector<uint>(new SystemClock(), TimeSpan.FromMinutes(10)),
        notifier,
        log);
}
