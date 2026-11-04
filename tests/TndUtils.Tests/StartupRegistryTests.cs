using Microsoft.Win32;
using TndUtils.Startup;

namespace TndUtils.Tests;

/// <summary>
/// Tester for autostart per bruker mot egne testnøkler i HKCU. De ekte Run- og StartupApproved-nøklene røres ikke.
/// </summary>
[Collection(TestRegistryCollection.Name)]
public sealed class StartupRegistryTests : IDisposable
{
    private const string TestRoot = @"Software\TndUtils.Tests";
    private const string RunKeyPath = TestRoot + @"\Run";
    private const string ApprovedKeyPath = TestRoot + @"\StartupApproved";
    private const string MarkerKeyPath = TestRoot + @"\Marker";
    private const string MarkerName = "AutostartInitialisert";
    private const string ValueName = "TND Utils";

    private static readonly string ProgramFilesExe = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "TND Utils", "TndUtils.exe");

    private readonly StartupRegistry _registry = new(ValueName, RunKeyPath, ApprovedKeyPath, MarkerKeyPath);

    /// <summary>
    /// Fjerner testnøklene fra eventuelle tidligere kjøringer.
    /// </summary>
    public StartupRegistryTests()
    {
        Registry.CurrentUser.DeleteSubKeyTree(TestRoot, throwOnMissingSubKey: false);
    }

    /// <summary>
    /// På skriver Run-verdien i anførselstegn og godkjenningsbytene. Av sletter begge.
    /// </summary>
    [Fact]
    public void StartupRegistry_RoundTrip()
    {
        string exe = @"C:\Et sted\TndUtils.exe";

        _registry.SetEnabled(true, exe);

        Assert.True(_registry.IsEnabled());
        Assert.Equal("\"" + exe + "\"", ReadValue(RunKeyPath) as string);
        Assert.Equal(RegistryValueKind.String, ReadKind(RunKeyPath));
        Assert.Equal(StartupApproval.Encode(true, DateTimeOffset.UtcNow), ReadValue(ApprovedKeyPath) as byte[]);
        Assert.Equal(RegistryValueKind.Binary, ReadKind(ApprovedKeyPath));

        _registry.SetEnabled(false, exe);

        Assert.False(_registry.IsEnabled());
        Assert.Null(ReadValue(RunKeyPath));
        Assert.Null(ReadValue(ApprovedKeyPath));
    }

    /// <summary>
    /// Av når nøklene ikke finnes, kaster ikke.
    /// </summary>
    [Fact]
    public void SetEnabled_FalseWhenMissing_DoesNotThrow()
    {
        Exception? ex = Record.Exception(() => _registry.SetEnabled(false, ProgramFilesExe));

        Assert.Null(ex);
        Assert.False(_registry.IsEnabled());
    }

    /// <summary>
    /// Run-verdi uten godkjenningsverdi regnes som på.
    /// </summary>
    [Fact]
    public void IsEnabled_RunValueWithoutApproval_True()
    {
        WriteRun("\"" + ProgramFilesExe + "\"");

        Assert.True(_registry.IsEnabled());
    }

    /// <summary>
    /// Run-verdi med godkjenning 0x03 (slått av i Oppgavebehandling) regnes som av.
    /// </summary>
    [Fact]
    public void IsEnabled_ApprovalDisabled_False()
    {
        WriteRun("\"" + ProgramFilesExe + "\"");
        WriteApproval(StartupApproval.Encode(false, DateTimeOffset.UtcNow));

        Assert.False(_registry.IsEnabled());
    }

    /// <summary>
    /// Uten Run-verdi er autostart av, selv om godkjenningen sier på.
    /// </summary>
    [Fact]
    public void IsEnabled_NoRunValue_False()
    {
        WriteApproval(StartupApproval.Encode(true, DateTimeOffset.UtcNow));

        Assert.False(_registry.IsEnabled());
    }

    /// <summary>
    /// Exe utenfor Program Files (f.eks. utviklerbygg) gjør ingenting.
    /// </summary>
    [Fact]
    public void EnsureDefault_OutsideProgramFiles_DoesNothing()
    {
        bool changed = _registry.EnsureDefaultEnabled(@"C:\Users\noen\repos\TndUtils\TndUtils.exe");

        Assert.False(changed);
        Assert.Null(Registry.CurrentUser.OpenSubKey(TestRoot));
    }

    /// <summary>
    /// En mappe som bare begynner likt som Program Files, regnes ikke som innenfor.
    /// </summary>
    [Fact]
    public void EnsureDefault_SiblingOfProgramFiles_DoesNothing()
    {
        string programFiles = Path.TrimEndingDirectorySeparator(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));

        bool changed = _registry.EnsureDefaultEnabled(programFiles + @"X\TndUtils.exe");

        Assert.False(changed);
        Assert.Null(Registry.CurrentUser.OpenSubKey(TestRoot));
    }

    /// <summary>
    /// Første kjøring fra Program Files slår på autostart og setter markøren.
    /// </summary>
    [Fact]
    public void EnsureDefault_FirstRunInProgramFiles_EnablesAndSetsMarker()
    {
        bool changed = _registry.EnsureDefaultEnabled(ProgramFilesExe);

        Assert.True(changed);
        Assert.True(_registry.IsEnabled());
        Assert.Equal("\"" + ProgramFilesExe + "\"", ReadValue(RunKeyPath) as string);
        Assert.Equal(1, ReadMarker());
    }

    /// <summary>
    /// Har brukeren slått av etter første kjøring, forblir det av.
    /// </summary>
    [Fact]
    public void EnsureDefault_MarkerSet_UserDisabled_StaysDisabled()
    {
        _registry.EnsureDefaultEnabled(ProgramFilesExe);
        _registry.SetEnabled(false, ProgramFilesExe);

        bool changed = _registry.EnsureDefaultEnabled(ProgramFilesExe);

        Assert.False(changed);
        Assert.False(_registry.IsEnabled());
        Assert.Null(ReadValue(RunKeyPath));
    }

    /// <summary>
    /// Er autostart på med en annen sti (f.eks. etter reinstallasjon), skrives Run-verdien om.
    /// </summary>
    [Fact]
    public void EnsureDefault_PathChanged_UpdatesRunValue()
    {
        _registry.EnsureDefaultEnabled(ProgramFilesExe);
        string newExe = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "TND Utils 2", "TndUtils.exe");

        bool changed = _registry.EnsureDefaultEnabled(newExe);

        Assert.False(changed);
        Assert.True(_registry.IsEnabled());
        Assert.Equal("\"" + newExe + "\"", ReadValue(RunKeyPath) as string);
    }

    /// <summary>
    /// Sletter testnøklene.
    /// </summary>
    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(TestRoot, throwOnMissingSubKey: false);
    }

    private static object? ReadValue(string keyPath)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath);
        return key?.GetValue(ValueName);
    }

    private static RegistryValueKind ReadKind(string keyPath)
    {
        using RegistryKey key = Registry.CurrentUser.OpenSubKey(keyPath)!;
        return key.GetValueKind(ValueName);
    }

    private static object? ReadMarker()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(MarkerKeyPath);
        return key?.GetValue(MarkerName);
    }

    private static void WriteRun(string value)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
        key.SetValue(ValueName, value, RegistryValueKind.String);
    }

    private static void WriteApproval(byte[] value)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ApprovedKeyPath, writable: true);
        key.SetValue(ValueName, value, RegistryValueKind.Binary);
    }
}
