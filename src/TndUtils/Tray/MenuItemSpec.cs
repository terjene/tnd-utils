namespace TndUtils.Tray;

/// <summary>
/// Beskriver ett menypunkt som en modul bidrar med. Tekst <c>"-"</c> betyr skillelinje.
/// Et punkt med <see cref="Children"/> er en undermeny, og da brukes verken <see cref="OnClick"/> eller <see cref="Checked"/>.
/// </summary>
/// <param name="Text">Teksten i menyen.</param>
/// <param name="Checked">Om punktet har hake.</param>
/// <param name="Enabled">Om punktet kan velges. Grå linjer har <see langword="false"/>.</param>
/// <param name="OnClick">Hva som skjer når punktet velges, eller <see langword="null"/> for ingenting.</param>
/// <param name="Children">Punktene i undermenyen, eller <see langword="null"/> for et vanlig punkt. For en undermeny brukes verken <see cref="OnClick"/> eller <see cref="Checked"/>.</param>
public sealed record MenuItemSpec(
    string Text, bool Checked = false, bool Enabled = true, Action? OnClick = null, IReadOnlyList<MenuItemSpec>? Children = null)
{
    /// <summary>
    /// Skillelinje i menyen.
    /// </summary>
    public static MenuItemSpec Separator { get; } = new("-");
}
