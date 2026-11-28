using Microsoft.Win32;
using TndUtils.Policy;

namespace TndUtils.Timeouts;

/// <summary>
/// Leser policy-låsen for et tidsavbrudd på batteri fra registeret: gruppepolicy (<c>DCSettingIndex</c>) og
/// Intune/MDM (f.eks. <c>StandbyTimeoutOnBattery</c>). Gruppepolicy vinner hvis begge finnes.
/// Intune-verdien er ADMX-basert og kan være XML. Bare en DWORD eller en tekst med bare et tall tolkes som sekunder.
/// Selve lesingen gjøres av <see cref="RegistryPolicyReader"/>.
/// Kaster ved registerfeil — kalleren fanger og logger.
/// </summary>
/// <param name="root">Rotnøkkelen stiene er relative til (<c>HKLM</c> i appen).</param>
/// <param name="gpoPath">Stien til gruppepolicy-nøkkelen for innstillingen.</param>
/// <param name="mdmPath">Stien til MDM-nøkkelen for strøm.</param>
/// <param name="mdmValueName">Navnet på Intune-verdien for innstillingen.</param>
public sealed class RegistryTimeoutPolicyReader(RegistryKey root, string gpoPath, string mdmPath, string mdmValueName)
    : ITimeoutPolicyReader
{
    private readonly RegistryPolicyReader _reader = new(root, gpoPath, mdmPath, mdmValueName);

    /// <summary>
    /// Lager en leser mot de ekte policy-stiene i <c>HKLM</c> for innstillingen. Lesing krever ikke admin.
    /// </summary>
    /// <param name="setting">Innstillingen som gir gruppepolicy-stien og navnet på Intune-verdien.</param>
    /// <returns>En leser mot <c>HKLM</c>.</returns>
    public static RegistryTimeoutPolicyReader CreateDefault(TimeoutSetting setting) => new(
        Registry.LocalMachine,
        setting.GpoPath,
        RegistryPolicyReader.DefaultMdmPath,
        setting.MdmValueName);

    /// <inheritdoc />
    public TimeoutPolicyLock? ReadBatteryLock() =>
        _reader.Read() is RawPolicyLock found ? new TimeoutPolicyLock(found.Index, found.Source) : null;
}
