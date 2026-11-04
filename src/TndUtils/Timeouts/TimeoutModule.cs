using TndUtils.Tray;

namespace TndUtils.Timeouts;

/// <summary>
/// Tray-modulen for tidsavbrudd på batteri. Samler seksjonene (hvilemodus og skjerm) med én undermeny
/// og én tooltip-linje hver. Styrer ikke ikonet.
/// </summary>
public sealed class TimeoutModule : ITrayModule
{
    private readonly IReadOnlyList<TimeoutSection> _sections;

    /// <summary>
    /// Lager modulen og lytter på endringer i seksjonene.
    /// </summary>
    /// <param name="sections">Seksjonene i visningsrekkefølge.</param>
    public TimeoutModule(IReadOnlyList<TimeoutSection> sections)
    {
        _sections = sections;
        foreach (TimeoutSection section in sections)
        {
            section.StateChanged += OnSectionChanged;
        }
    }

    /// <summary>
    /// Alltid <see langword="null"/>: modulen styrer ikke ikonet.
    /// </summary>
    public TrayIconState? IconState => null;

    /// <summary>
    /// Seksjonenes tooltip-linjer i rekkefølge, skilt med <c>\n</c>.
    /// </summary>
    public string? Tooltip => string.Join("\n", _sections.Select(s => s.TooltipLine));

    /// <summary>
    /// Fyres når en av seksjonene er endret.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// Leser alle seksjonene på nytt.
    /// </summary>
    public void Refresh()
    {
        foreach (TimeoutSection section in _sections)
        {
            section.Refresh();
        }
    }

    /// <summary>
    /// Bygger ett menypunkt med undermeny per seksjon.
    /// </summary>
    /// <returns>Menypunktene i rekkefølge.</returns>
    public IReadOnlyList<MenuItemSpec> BuildMenu() => [.. _sections.Select(s => s.BuildMenuItem())];

    private void OnSectionChanged(object? sender, EventArgs e) => StateChanged?.Invoke(this, EventArgs.Empty);
}
