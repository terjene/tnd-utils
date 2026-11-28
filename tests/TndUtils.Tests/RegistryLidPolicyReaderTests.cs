using Microsoft.Win32;
using TndUtils.Lid;
using TndUtils.Policy;

namespace TndUtils.Tests;

/// <summary>
/// Tester for policy-leseren mot egne testnøkler i <c>HKCU\Software\TndUtils.Tests\Policy</c>.
/// De ekte policy-nøklene i HKLM røres ikke.
/// </summary>
[Collection(TestRegistryCollection.Name)]
public sealed class RegistryLidPolicyReaderTests : IDisposable
{
    private const string TestRoot = @"Software\TndUtils.Tests\Policy";
    private const string GpoPath = TestRoot + @"\Gpo";
    private const string MdmPath = TestRoot + @"\Mdm";

    private readonly RegistryLidPolicyReader _reader = new(Registry.CurrentUser, GpoPath, MdmPath);

    /// <summary>
    /// Fjerner testnøklene fra eventuelle tidligere kjøringer.
    /// </summary>
    public RegistryLidPolicyReaderTests()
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
    /// Gruppepolicy med <c>DCSettingIndex</c> = 0 låser til «Ikke gjør noe».
    /// </summary>
    [Fact]
    public void Gpo_Dc0_ReturnsLockDoNothingGruppepolicy()
    {
        SetValue(GpoPath, "DCSettingIndex", 0, RegistryValueKind.DWord);

        Assert.Equal(new PolicyLock(LidAction.DoNothing, PolicySource.GroupPolicy), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Vanlig i bedrifter: gruppepolicyen setter bare <c>ACSettingIndex</c>, så batteri-valget er fritt.
    /// </summary>
    [Fact]
    public void Gpo_OnlyAc_ReturnsNull()
    {
        SetValue(GpoPath, "ACSettingIndex", 0, RegistryValueKind.DWord);

        Assert.Null(_reader.ReadBatteryLock());
    }

    /// <summary>
    /// Gruppepolicy med feil verditype låser, men handlingen er ukjent.
    /// </summary>
    [Fact]
    public void Gpo_NotDword_ReturnsLockWithNullAction()
    {
        SetValue(GpoPath, "DCSettingIndex", "1", RegistryValueKind.String);

        Assert.Equal(new PolicyLock(null, PolicySource.GroupPolicy), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Gruppepolicy med indeks utenfor 0–3 låser, men handlingen er ukjent.
    /// </summary>
    [Fact]
    public void Gpo_IndexOutOfRange_ReturnsLockWithNullAction()
    {
        SetValue(GpoPath, "DCSettingIndex", 4, RegistryValueKind.DWord);

        Assert.Equal(new PolicyLock(null, PolicySource.GroupPolicy), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Intune-verdi som ikke kan tolkes, låser med ukjent handling.
    /// </summary>
    [Fact]
    public void Mdm_Unparsable_ReturnsLockWithNullActionIntune()
    {
        SetValue(MdmPath, "SelectLidCloseActionOnBattery", "ikke et tall", RegistryValueKind.String);

        Assert.Equal(new PolicyLock(null, PolicySource.Intune), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Intune-verdi som DWORD tolkes som handling.
    /// </summary>
    [Fact]
    public void Mdm_Dword1_ReturnsLockSleepIntune()
    {
        SetValue(MdmPath, "SelectLidCloseActionOnBattery", 1, RegistryValueKind.DWord);

        Assert.Equal(new PolicyLock(LidAction.Sleep, PolicySource.Intune), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Intune-verdi som tekst med et tall tolkes som handling.
    /// </summary>
    [Fact]
    public void Mdm_NumericString_ReturnsLockIntune()
    {
        SetValue(MdmPath, "SelectLidCloseActionOnBattery", "0", RegistryValueKind.String);

        Assert.Equal(new PolicyLock(LidAction.DoNothing, PolicySource.Intune), _reader.ReadBatteryLock());
    }

    /// <summary>
    /// Finnes både gruppepolicy og Intune, vinner gruppepolicyen.
    /// </summary>
    [Fact]
    public void Both_GpoWins()
    {
        SetValue(GpoPath, "DCSettingIndex", 0, RegistryValueKind.DWord);
        SetValue(MdmPath, "SelectLidCloseActionOnBattery", 1, RegistryValueKind.DWord);

        Assert.Equal(new PolicyLock(LidAction.DoNothing, PolicySource.GroupPolicy), _reader.ReadBatteryLock());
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
