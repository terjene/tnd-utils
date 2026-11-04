using Microsoft.Win32;

namespace TndUtils.Localization;

/// <summary>
/// Velger språk ved oppstart: overstyringen <c>Language</c> i registeret går foran visningsspråket i Windows.
/// </summary>
public static class UiLanguageSelector
{
    /// <summary>
    /// Navnet på REG_SZ-verdien som overstyrer språket.
    /// </summary>
    public const string OverrideValueName = "Language";

    private const int PrimaryLanguageMask = 0x3FF;
    private const int LangNorwegian = 0x14;

    /// <summary>
    /// Velger språk. <c>en</c> gir engelsk, og <c>nb</c>, <c>nn</c> eller <c>no</c> gir norsk (mellomrom og
    /// store/små bokstaver spiller ingen rolle). Ellers gir primærspråket <c>0x14</c> (LANG_NORWEGIAN) i Windows norsk,
    /// og alt annet engelsk.
    /// </summary>
    /// <param name="overrideValue">Verdien av <c>Language</c>, eller <see langword="null"/> når den mangler.</param>
    /// <param name="windowsUiLanguage">Visningsspråket i Windows (LANGID fra <c>GetUserDefaultUILanguage</c>).</param>
    /// <returns>Språket som skal brukes.</returns>
    public static UiLanguage Select(string? overrideValue, ushort windowsUiLanguage)
    {
        if (ParseOverride(overrideValue) is UiLanguage chosen)
        {
            return chosen;
        }

        return (windowsUiLanguage & PrimaryLanguageMask) == LangNorwegian
            ? UiLanguage.Norwegian
            : UiLanguage.English;
    }

    /// <summary>
    /// Tolker overstyringen alene: <c>en</c> gir engelsk, og <c>nb</c>, <c>nn</c> eller <c>no</c> gir norsk
    /// (mellomrom og store/små bokstaver spiller ingen rolle).
    /// </summary>
    /// <param name="overrideValue">Verdien av <c>Language</c>, eller <see langword="null"/> når den mangler.</param>
    /// <returns>Språket, eller <see langword="null"/> når verdien mangler eller ikke gjenkjennes.</returns>
    public static UiLanguage? ParseOverride(string? overrideValue) =>
        overrideValue?.Trim().ToLowerInvariant() switch
        {
            "en" => UiLanguage.English,
            "nb" or "nn" or "no" => UiLanguage.Norwegian,
            _ => null,
        };

    /// <summary>
    /// Leser overstyringen <c>Language</c> under <paramref name="keyPath"/>.
    /// </summary>
    /// <param name="root">Rotnøkkelen, f.eks. <see cref="Registry.CurrentUser"/>.</param>
    /// <param name="keyPath">Stien til nøkkelen, relativ til <paramref name="root"/>.</param>
    /// <returns>Verdien som tekst, eller <see langword="null"/> når nøkkel eller verdi mangler eller verdien ikke er REG_SZ.</returns>
    /// <exception cref="System.Security.SecurityException">Mangler tilgang til nøkkelen.</exception>
    /// <exception cref="IOException">Registerfeil ved lesing.</exception>
    public static string? ReadOverride(RegistryKey root, string keyPath)
    {
        using RegistryKey? key = root.OpenSubKey(keyPath);
        if (key?.GetValue(OverrideValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string value)
        {
            return null;
        }

        return key.GetValueKind(OverrideValueName) == RegistryValueKind.String ? value : null;
    }
}
