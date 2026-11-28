using Microsoft.Win32;
using TndUtils.Policy;

namespace TndUtils.Lid;

/// <summary>
/// Leser policy-låsen for lokk-valget på batteri fra registeret: gruppepolicy (<c>DCSettingIndex</c>) og
/// Intune/MDM (<c>SelectLidCloseActionOnBattery</c>). Gruppepolicy vinner hvis begge finnes.
/// Selve lesingen gjøres av <see cref="RegistryPolicyReader"/>.
/// Kaster ved registerfeil — kalleren fanger og logger.
/// </summary>
/// <param name="root">Rotnøkkelen stiene er relative til (<c>HKLM</c> i appen).</param>
/// <param name="gpoPath">Stien til gruppepolicy-nøkkelen for <c>LIDACTION</c>.</param>
/// <param name="mdmPath">Stien til MDM-nøkkelen for strøm.</param>
public sealed class RegistryLidPolicyReader(RegistryKey root, string gpoPath, string mdmPath) : ILidPolicyReader
{
    private const string MdmValueName = "SelectLidCloseActionOnBattery";

    private readonly RegistryPolicyReader _reader = new(root, gpoPath, mdmPath, MdmValueName);

    /// <summary>
    /// Lager en leser mot de ekte policy-stiene i <c>HKLM</c>. Lesing krever ikke admin.
    /// </summary>
    /// <returns>En leser mot <c>HKLM</c>.</returns>
    public static RegistryLidPolicyReader CreateDefault() => new(
        Registry.LocalMachine,
        @"SOFTWARE\Policies\Microsoft\Power\PowerSettings\5CA83367-6E45-459F-A27B-476B1D01C936",
        RegistryPolicyReader.DefaultMdmPath);

    /// <inheritdoc />
    public PolicyLock? ReadBatteryLock()
    {
        RawPolicyLock? raw = _reader.Read();
        if (raw is not RawPolicyLock found)
        {
            return null;
        }

        LidAction? action = found.Index is uint index ? PowerLidSettingStore.ToAction(index) : null;
        return new PolicyLock(action, found.Source);
    }
}
