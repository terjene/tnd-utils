using System.Globalization;
using Microsoft.Win32;

namespace TndUtils.Lid;

/// <summary>
/// Leser policy-låsen for lokk-valget på batteri fra registeret: gruppepolicy (<c>DCSettingIndex</c>) og
/// Intune/MDM (<c>SelectLidCloseActionOnBattery</c>). Gruppepolicy vinner hvis begge finnes.
/// Kaster ved registerfeil — kalleren fanger og logger.
/// </summary>
/// <param name="root">Rotnøkkelen stiene er relative til (<c>HKLM</c> i appen).</param>
/// <param name="gpoPath">Stien til gruppepolicy-nøkkelen for <c>LIDACTION</c>.</param>
/// <param name="mdmPath">Stien til MDM-nøkkelen for strøm.</param>
public sealed class RegistryLidPolicyReader(RegistryKey root, string gpoPath, string mdmPath) : ILidPolicyReader
{
    private const string GpoValueName = "DCSettingIndex";
    private const string MdmValueName = "SelectLidCloseActionOnBattery";
    private const string GpoSource = "Group Policy";
    private const string MdmSource = "Intune";

    /// <summary>
    /// Lager en leser mot de ekte policy-stiene i <c>HKLM</c>. Lesing krever ikke admin.
    /// </summary>
    /// <returns>En leser mot <c>HKLM</c>.</returns>
    public static RegistryLidPolicyReader CreateDefault() => new(
        Registry.LocalMachine,
        @"SOFTWARE\Policies\Microsoft\Power\PowerSettings\5CA83367-6E45-459F-A27B-476B1D01C936",
        @"SOFTWARE\Microsoft\PolicyManager\current\device\Power");

    /// <inheritdoc />
    public PolicyLock? ReadBatteryLock()
    {
        using (RegistryKey? gpoKey = root.OpenSubKey(gpoPath))
        {
            object? gpoValue = gpoKey?.GetValue(GpoValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (gpoValue is not null)
            {
                LidAction? action = gpoValue is int dword ? ToAction(unchecked((uint)dword)) : null;
                return new PolicyLock(action, GpoSource);
            }
        }

        using (RegistryKey? mdmKey = root.OpenSubKey(mdmPath))
        {
            object? mdmValue = mdmKey?.GetValue(MdmValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (mdmValue is not null)
            {
                return new PolicyLock(ParseMdm(mdmValue), MdmSource);
            }
        }

        return null;
    }

    private static LidAction? ParseMdm(object value) => value switch
    {
        int dword => ToAction(unchecked((uint)dword)),
        string text when uint.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out uint index) => ToAction(index),
        _ => null,
    };

    private static LidAction? ToAction(uint index) => PowerLidSettingStore.ToAction(index);
}
