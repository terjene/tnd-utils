using Microsoft.Win32;
using TndUtils.Policy;
using TndUtils.Timeouts;

namespace TndUtils.Tests;

/// <summary>
/// Tester for policy-leseren for tidsavbrudd mot egne testnøkler i <c>HKCU\Software\TndUtils.Tests\TimeoutPolicy</c>.
/// De ekte policy-nøklene i HKLM røres ikke.
/// </summary>
[Collection(TestRegistryCollection.Name)]
public sealed class RegistryTimeoutPolicyReaderTests : IDisposable
{
    private const string TestRoot = @"Software\TndUtils.Tests\TimeoutPolicy";
    private const string GpoPath = TestRoot + @"\Gpo";
    private const string MdmPath = TestRoot + @"\Mdm";
    private const string MdmValueName = "StandbyTimeoutOnBattery";

    private readonly RegistryTimeoutPolicyReader _reader = new(Registry.CurrentUser, GpoPath, MdmPath, MdmValueName);

    /// <summary>
    /// Fjerner testnøklene fra eventuelle tidligere kjøringer.
    /// </summary>
    public RegistryTimeoutPolicyReaderTests()
    {
        Registry.CurrentUser.DeleteSubKeyTree(TestRoot, throwOnMissingSubKey: false);
    }

    /// <summary>
    /// Uten policy-nøkler er det ingen lås.
    /// </summary>
    [Fact]
    public void NoKeys_ReturnsNull()
    {
        Assert.Null(_reader.ReadBatteryLock());
    }

    /// <summary>
    /// Gruppepolicy med <c>DCSettingIndex</c> = 600 låser til 600 sekunder.
    /// </summary>
    [Fact]
    public void Gpo_DcDword_ReturnsLockWithSeconds()
    {
        SetValue(GpoPath, "DCSettingIndex", 600, RegistryValueKind.DWord);

        Assert.Equal(new TimeoutPolicyLock(600u, PolicySource.GroupPolicy), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Gruppepolicy som bare setter <c>ACSettingIndex</c> låser ikke batteri-valget.
    /// </summary>
    [Fact]
    public void Gpo_OnlyAc_ReturnsNull()
    {
        SetValue(GpoPath, "ACSettingIndex", 600, RegistryValueKind.DWord);

        Assert.Null(_reader.ReadBatteryLock());
    }

    /// <summary>
    /// Intune-verdi som tekst med bare et tall tolkes som sekunder.
    /// </summary>
    [Fact]
    public void Mdm_NumericString_ReturnsLockWithSeconds()
    {
        SetValue(MdmPath, MdmValueName, "900", RegistryValueKind.String);

        Assert.Equal(new TimeoutPolicyLock(900u, PolicySource.Intune), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Intune-verdi som DWORD tolkes som sekunder.
    /// </summary>
    [Fact]
    public void Mdm_Dword_ReturnsLockWithSeconds()
    {
        SetValue(MdmPath, MdmValueName, 900, RegistryValueKind.DWord);

        Assert.Equal(new TimeoutPolicyLock(900u, PolicySource.Intune), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Når både gruppepolicy og Intune låser, vinner gruppepolicy.
    /// </summary>
    [Fact]
    public void Both_GpoWins()
    {
        SetValue(GpoPath, "DCSettingIndex", 600, RegistryValueKind.DWord);
        SetValue(MdmPath, MdmValueName, "900", RegistryValueKind.String);

        Assert.Equal(new TimeoutPolicyLock(600u, PolicySource.GroupPolicy), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Intune-verdi som er ADMX-XML låser, men uten tolkbar verdi.
    /// </summary>
    [Fact]
    public void Mdm_AdmxXml_ReturnsLockWithoutSeconds()
    {
        SetValue(MdmPath, MdmValueName, "<enabled/><data id=\"EnterDCStandbyTimeOut\" value=\"300\"/>", RegistryValueKind.String);

        Assert.Equal(new TimeoutPolicyLock(null, PolicySource.Intune), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// En annen Intune-verdi i samme nøkkel (her lokk-valget) låser ikke denne innstillingen.
    /// </summary>
    [Fact]
    public void Mdm_OtherSettingsValue_IsIgnored()
    {
        SetValue(MdmPath, "SelectLidCloseActionOnBattery", 1, RegistryValueKind.DWord);

        Assert.Null(_reader.ReadBatteryLock());
    }

    /// <summary>
    /// Sletter testnøklene.
    /// </summary>
    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(TestRoot, throwOnMissingSubKey: false);
    }

    private static void SetValue(string keyPath, string name, object value, RegistryValueKind kind)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
        key.SetValue(name, value, kind);
    }
}
