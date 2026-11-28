using System.Globalization;
using Microsoft.Win32;

namespace TndUtils.Policy;

/// <summary>
/// En policy-lås lest fra registeret, før verdien tolkes for den enkelte innstillingen.
/// </summary>
/// <param name="Index">Tallverdien policyen setter, eller <see langword="null"/> når den ikke kan tolkes.</param>
/// <param name="Source">Hvor låsen kommer fra.</param>
public readonly record struct RawPolicyLock(uint? Index, PolicySource Source);

/// <summary>
/// Felles lesing av en policy-lås på batteri fra registeret: gruppepolicy (<c>DCSettingIndex</c>) og
/// Intune/MDM (én navngitt verdi i strøm-nøkkelen). Gruppepolicy vinner hvis begge finnes.
/// Gruppepolicy-verdien tolkes bare som DWORD. Intune-verdien kan være ADMX-XML, så der tolkes
/// både en DWORD og en tekst med bare et tall. Alt annet gir lås uten verdi.
/// Kaster ved registerfeil — kalleren fanger og logger.
/// </summary>
/// <param name="root">Rotnøkkelen stiene er relative til (<c>HKLM</c> i appen).</param>
/// <param name="gpoPath">Stien til gruppepolicy-nøkkelen for innstillingen.</param>
/// <param name="mdmPath">Stien til MDM-nøkkelen for strøm.</param>
/// <param name="mdmValueName">Navnet på Intune-verdien for innstillingen.</param>
public sealed class RegistryPolicyReader(RegistryKey root, string gpoPath, string mdmPath, string mdmValueName)
{
    /// <summary>
    /// Stien til MDM-nøkkelen for strøm, relativ til <c>HKLM</c>.
    /// </summary>
    public const string DefaultMdmPath = @"SOFTWARE\Microsoft\PolicyManager\current\device\Power";

    private const string GpoValueName = "DCSettingIndex";

    /// <summary>
    /// Leser låsen.
    /// </summary>
    /// <returns>Låsen, eller <see langword="null"/> når innstillingen ikke er låst.</returns>
    public RawPolicyLock? Read()
    {
        using (RegistryKey? gpoKey = root.OpenSubKey(gpoPath))
        {
            object? gpoValue = gpoKey?.GetValue(GpoValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (gpoValue is not null)
            {
                uint? index = gpoValue is int dword ? unchecked((uint)dword) : null;
                return new RawPolicyLock(index, PolicySource.GroupPolicy);
            }
        }

        using (RegistryKey? mdmKey = root.OpenSubKey(mdmPath))
        {
            object? mdmValue = mdmKey?.GetValue(mdmValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (mdmValue is not null)
            {
                return new RawPolicyLock(ParseMdm(mdmValue), PolicySource.Intune);
            }
        }

        return null;
    }

    // DWORD eller tekst med bare et tall gir verdien. ADMX-XML og alt annet gir lås uten verdi.
    private static uint? ParseMdm(object value) => value switch
    {
        int dword => unchecked((uint)dword),
        string text when uint.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out uint index) => index,
        _ => null,
    };
}
