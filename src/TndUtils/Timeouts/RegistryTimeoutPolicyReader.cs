using System.Globalization;
using Microsoft.Win32;

namespace TndUtils.Timeouts;

/// <summary>
/// Leser policy-låsen for et tidsavbrudd på batteri fra registeret: gruppepolicy (<c>DCSettingIndex</c>) og
/// Intune/MDM (f.eks. <c>StandbyTimeoutOnBattery</c>). Gruppepolicy vinner hvis begge finnes.
/// Intune-verdien er ADMX-basert og kan være XML. Bare en DWORD eller en tekst med bare et tall tolkes som sekunder.
/// Kaster ved registerfeil — kalleren fanger og logger.
/// </summary>
/// <param name="root">Rotnøkkelen stiene er relative til (<c>HKLM</c> i appen).</param>
/// <param name="gpoPath">Stien til gruppepolicy-nøkkelen for innstillingen.</param>
/// <param name="mdmPath">Stien til MDM-nøkkelen for strøm.</param>
/// <param name="mdmValueName">Navnet på Intune-verdien for innstillingen.</param>
public sealed class RegistryTimeoutPolicyReader(RegistryKey root, string gpoPath, string mdmPath, string mdmValueName)
    : ITimeoutPolicyReader
{
    private const string DefaultMdmPath = @"SOFTWARE\Microsoft\PolicyManager\current\device\Power";
    private const string GpoValueName = "DCSettingIndex";
    private const string GpoSource = "Group Policy";
    private const string MdmSource = "Intune";

    /// <summary>
    /// Lager en leser mot de ekte policy-stiene i <c>HKLM</c> for innstillingen. Lesing krever ikke admin.
    /// </summary>
    /// <param name="setting">Innstillingen som gir gruppepolicy-stien og navnet på Intune-verdien.</param>
    /// <returns>En leser mot <c>HKLM</c>.</returns>
    public static RegistryTimeoutPolicyReader CreateDefault(TimeoutSetting setting) => new(
        Registry.LocalMachine,
        setting.GpoPath,
        DefaultMdmPath,
        setting.MdmValueName);

    /// <inheritdoc />
    public TimeoutPolicyLock? ReadBatteryLock()
    {
        using (RegistryKey? gpoKey = root.OpenSubKey(gpoPath))
        {
            object? gpoValue = gpoKey?.GetValue(GpoValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (gpoValue is not null)
            {
                uint? seconds = gpoValue is int dword ? unchecked((uint)dword) : null;
                return new TimeoutPolicyLock(seconds, GpoSource);
            }
        }

        using (RegistryKey? mdmKey = root.OpenSubKey(mdmPath))
        {
            object? mdmValue = mdmKey?.GetValue(mdmValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (mdmValue is not null)
            {
                return new TimeoutPolicyLock(ParseMdm(mdmValue), MdmSource);
            }
        }

        return null;
    }

    // DWORD eller tekst med bare et tall gir sekunder. ADMX-XML og alt annet gir lås uten verdi.
    private static uint? ParseMdm(object value) => value switch
    {
        int dword => unchecked((uint)dword),
        string text when uint.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out uint seconds) => seconds,
        _ => null,
    };
}
