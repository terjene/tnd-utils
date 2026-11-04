using Microsoft.Win32;
using TndUtils.Localization;

namespace TndUtils.Tests;

/// <summary>
/// Tester for valg av språk: overstyring i registeret og visningsspråket i Windows.
/// <see cref="UiLanguageSelector.ReadOverride"/> testes mot en egen testnøkkel i HKCU.
/// </summary>
[Collection(TestRegistryCollection.Name)]
public sealed class UiLanguageSelectorTests : IDisposable
{
    private const string TestRoot = @"Software\TndUtils.Tests";
    private const string KeyPath = TestRoot + @"\Language";

    /// <summary>
    /// Fjerner testnøklene fra eventuelle tidligere kjøringer.
    /// </summary>
    public UiLanguageSelectorTests()
    {
        Registry.CurrentUser.DeleteSubKeyTree(TestRoot, throwOnMissingSubKey: false);
    }

    /// <summary>
    /// Uten overstyring bestemmer primærspråket i Windows: norsk (0x14) gir norsk, alt annet engelsk.
    /// </summary>
    /// <param name="windowsUiLanguage">Visningsspråket i Windows (LANGID).</param>
    /// <param name="expected">Forventet språk.</param>
    [Theory]
    [InlineData((ushort)0x0414, UiLanguage.Norwegian)]
    [InlineData((ushort)0x0814, UiLanguage.Norwegian)]
    [InlineData((ushort)0x0409, UiLanguage.English)]
    [InlineData((ushort)0x0809, UiLanguage.English)]
    [InlineData((ushort)0x041D, UiLanguage.English)]
    public void Select_NoOverride_UsesWindowsLanguage(ushort windowsUiLanguage, UiLanguage expected) =>
        Assert.Equal(expected, UiLanguageSelector.Select(null, windowsUiLanguage));

    /// <summary>
    /// En kjent overstyring går foran Windows. Mellomrom og store/små bokstaver spiller ingen rolle.
    /// </summary>
    /// <param name="overrideValue">Verdien av <c>Language</c>.</param>
    /// <param name="windowsUiLanguage">Visningsspråket i Windows (LANGID).</param>
    /// <param name="expected">Forventet språk.</param>
    [Theory]
    [InlineData("en", (ushort)0x0414, UiLanguage.English)]
    [InlineData("nb", (ushort)0x0409, UiLanguage.Norwegian)]
    [InlineData("nn", (ushort)0x0409, UiLanguage.Norwegian)]
    [InlineData("no", (ushort)0x0409, UiLanguage.Norwegian)]
    [InlineData(" NB ", (ushort)0x0409, UiLanguage.Norwegian)]
    public void Select_KnownOverride_WinsOverWindows(string overrideValue, ushort windowsUiLanguage, UiLanguage expected) =>
        Assert.Equal(expected, UiLanguageSelector.Select(overrideValue, windowsUiLanguage));

    /// <summary>
    /// En ukjent eller tom overstyring faller tilbake på visningsspråket i Windows.
    /// </summary>
    /// <param name="overrideValue">Verdien av <c>Language</c>.</param>
    /// <param name="windowsUiLanguage">Visningsspråket i Windows (LANGID).</param>
    /// <param name="expected">Forventet språk.</param>
    [Theory]
    [InlineData("de", (ushort)0x0414, UiLanguage.Norwegian)]
    [InlineData("", (ushort)0x0414, UiLanguage.Norwegian)]
    [InlineData("de", (ushort)0x0409, UiLanguage.English)]
    public void Select_UnknownOverride_FallsBackToWindows(string overrideValue, ushort windowsUiLanguage, UiLanguage expected) =>
        Assert.Equal(expected, UiLanguageSelector.Select(overrideValue, windowsUiLanguage));

    /// <summary>
    /// Overstyringen alene: kjente verdier gir språket, alt annet gir <see langword="null"/>.
    /// </summary>
    /// <param name="overrideValue">Verdien av <c>Language</c>.</param>
    /// <param name="expected">Forventet språk, eller <see langword="null"/>.</param>
    [Theory]
    [InlineData("en", UiLanguage.English)]
    [InlineData(" NO ", UiLanguage.Norwegian)]
    [InlineData("nn", UiLanguage.Norwegian)]
    [InlineData("de", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ParseOverride_RecognizesOnlyKnownValues(string? overrideValue, UiLanguage? expected) =>
        Assert.Equal(expected, UiLanguageSelector.ParseOverride(overrideValue));

    /// <summary>
    /// Navnet på verdien er <c>Language</c>.
    /// </summary>
    [Fact]
    public void OverrideValueName_IsLanguage() => Assert.Equal("Language", UiLanguageSelector.OverrideValueName);

    /// <summary>
    /// Manglende nøkkel gir <see langword="null"/>.
    /// </summary>
    [Fact]
    public void ReadOverride_MissingKey_ReturnsNull() =>
        Assert.Null(UiLanguageSelector.ReadOverride(Registry.CurrentUser, KeyPath));

    /// <summary>
    /// Nøkkel uten verdien gir <see langword="null"/>.
    /// </summary>
    [Fact]
    public void ReadOverride_MissingValue_ReturnsNull()
    {
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath, writable: true))
        {
            key.SetValue("Annet", "en", RegistryValueKind.String);
        }

        Assert.Null(UiLanguageSelector.ReadOverride(Registry.CurrentUser, KeyPath));
    }

    /// <summary>
    /// REG_SZ-verdien leses som den står.
    /// </summary>
    [Fact]
    public void ReadOverride_String_ReturnsValue()
    {
        WriteValue("en", RegistryValueKind.String);

        Assert.Equal("en", UiLanguageSelector.ReadOverride(Registry.CurrentUser, KeyPath));
    }

    /// <summary>
    /// En verdi av feil type (DWORD) gir <see langword="null"/>.
    /// </summary>
    [Fact]
    public void ReadOverride_Dword_ReturnsNull()
    {
        WriteValue(1, RegistryValueKind.DWord);

        Assert.Null(UiLanguageSelector.ReadOverride(Registry.CurrentUser, KeyPath));
    }

    /// <summary>
    /// Sletter testnøklene.
    /// </summary>
    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(TestRoot, throwOnMissingSubKey: false);
    }

    private static void WriteValue(object value, RegistryValueKind kind)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath, writable: true);
        key.SetValue(UiLanguageSelector.OverrideValueName, value, kind);
    }
}
