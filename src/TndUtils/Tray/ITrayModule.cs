namespace TndUtils.Tray;

/// <summary>
/// En modul i tray-appen. Bidrar med menypunkter og eventuelt ikon og tooltip.
/// </summary>
public interface ITrayModule
{
    /// <summary>
    /// Leser tilstanden på nytt.
    /// </summary>
    void Refresh();

    /// <summary>
    /// Bygger modulens menypunkter ut fra gjeldende tilstand.
    /// </summary>
    /// <returns>Menypunktene i rekkefølge.</returns>
    IReadOnlyList<MenuItemSpec> BuildMenu();

    /// <summary>
    /// Ikonet modulen ønsker, eller <see langword="null"/> når modulen ikke styrer ikonet.
    /// </summary>
    TrayIconState? IconState { get; }

    /// <summary>
    /// Modulens bidrag til tooltip: én eller flere linjer, settes sammen med de andre modulenes.
    /// <see langword="null"/> eller tom tekst når modulen ikke har noe å vise.
    /// </summary>
    string? Tooltip { get; }

    /// <summary>
    /// Fyres når modulens tilstand er endret.
    /// </summary>
    event EventHandler? StateChanged;
}
