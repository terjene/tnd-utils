using Microsoft.Win32;

namespace TndUtils.Startup;

/// <summary>
/// Autostart per bruker, helt i <c>HKCU</c>: appen eier Run-verdien og godkjenningsverdien i <c>StartupApproved\Run</c>
/// (samme mekanisme som Oppstart-fanen i Oppgavebehandling). Ingen admin trengs.
/// </summary>
/// <param name="valueName">Navnet på verdien under Run- og StartupApproved-nøkkelen.</param>
/// <param name="runKeyPath">Stien til Run-nøkkelen under <c>HKCU</c>.</param>
/// <param name="approvedKeyPath">Stien til StartupApproved-nøkkelen under <c>HKCU</c>.</param>
/// <param name="markerKeyPath">Stien til nøkkelen under <c>HKCU</c> der markøren for første oppsett lagres.</param>
public sealed class StartupRegistry(
    string valueName = "TND Utils",
    string runKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run",
    string approvedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run",
    string markerKeyPath = StartupRegistry.AppKeyPath)
{
    /// <summary>
    /// Appens egen nøkkel under <c>HKCU</c>, med markøren for første oppsett og språkoverstyringen.
    /// </summary>
    public const string AppKeyPath = @"Software\TN Data\TND Utils";

    private const string MarkerName = "AutostartInitialisert";

    /// <summary>
    /// Leser om autostart er på: Run-verdien må finnes, og godkjenningsverdien må si på.
    /// Mangler godkjenningsverdien, regnes den som på. Slått av i Oppgavebehandling gir dermed <see langword="false"/>.
    /// </summary>
    /// <returns><see langword="true"/> hvis autostart er på.</returns>
    public bool IsEnabled()
    {
        if (ReadRunValue() is null)
        {
            return false;
        }

        using RegistryKey? approvedKey = Registry.CurrentUser.OpenSubKey(approvedKeyPath);
        byte[]? approval = approvedKey?.GetValue(valueName) as byte[];
        return StartupApproval.IsEnabled(approval);
    }

    /// <summary>
    /// Slår autostart på eller av. På skriver Run-verdien som <c>"&lt;exePath&gt;"</c> (REG_SZ, i anførselstegn)
    /// og godkjenningsverdien «på»; nøklene lages hvis de mangler. Av sletter begge verdiene, og manglende
    /// verdier eller nøkler ignoreres.
    /// </summary>
    /// <param name="enabled">Om autostart skal være på.</param>
    /// <param name="exePath">Full sti til exe-fila som skal startes.</param>
    public void SetEnabled(bool enabled, string exePath)
    {
        if (enabled)
        {
            WriteRunValue(exePath);
            using RegistryKey approvedKey = Registry.CurrentUser.CreateSubKey(approvedKeyPath, writable: true);
            approvedKey.SetValue(valueName, StartupApproval.Encode(true, DateTimeOffset.UtcNow), RegistryValueKind.Binary);
        }
        else
        {
            DeleteValue(runKeyPath);
            DeleteValue(approvedKeyPath);
        }
    }

    /// <summary>
    /// Sørger for standardvalget «på» ved første kjøring fra en installert app. Ligger ikke <paramref name="exePath"/>
    /// under Program Files, gjøres ingenting. Mangler markøren <c>AutostartInitialisert</c>, slås autostart på og
    /// markøren settes. Ellers, hvis autostart er på med en annen sti, skrives Run-verdien om (riktig sti etter
    /// reinstallasjon). Har brukeren slått av, forblir det av.
    /// </summary>
    /// <param name="exePath">Full sti til exe-fila som kjører.</param>
    /// <returns><see langword="true"/> bare når autostart ble slått på ved første kjøring.</returns>
    public bool EnsureDefaultEnabled(string exePath)
    {
        if (!IsUnderProgramFiles(exePath))
        {
            return false;
        }

        if (!MarkerExists())
        {
            SetEnabled(true, exePath);
            using RegistryKey markerKey = Registry.CurrentUser.CreateSubKey(markerKeyPath, writable: true);
            markerKey.SetValue(MarkerName, 1, RegistryValueKind.DWord);
            return true;
        }

        if (IsEnabled() && !SamePath(Unquote(ReadRunValue()), exePath))
        {
            WriteRunValue(exePath);
        }

        return false;
    }

    private bool MarkerExists()
    {
        using RegistryKey? markerKey = Registry.CurrentUser.OpenSubKey(markerKeyPath);
        return markerKey?.GetValue(MarkerName) is not null;
    }

    private string? ReadRunValue()
    {
        using RegistryKey? runKey = Registry.CurrentUser.OpenSubKey(runKeyPath);
        return runKey?.GetValue(valueName) as string;
    }

    private void WriteRunValue(string exePath)
    {
        using RegistryKey runKey = Registry.CurrentUser.CreateSubKey(runKeyPath, writable: true);
        runKey.SetValue(valueName, "\"" + exePath + "\"", RegistryValueKind.String);
    }

    private void DeleteValue(string keyPath)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }

    private static bool IsUnderProgramFiles(string exePath)
    {
        string programFiles = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)));
        string fullExe = Path.GetFullPath(exePath);
        return fullExe.StartsWith(programFiles + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static string Unquote(string? value)
    {
        return (value ?? string.Empty).Trim().Trim('"');
    }

    private static bool SamePath(string a, string b)
    {
        if (a.Length == 0)
        {
            return false;
        }

        return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
    }
}
