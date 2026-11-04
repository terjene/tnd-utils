using TndUtils.Infrastructure;

namespace TndUtils.Tray;

/// <summary>
/// Varsler som sender videre til et mål som settes etter at modulene er laget. Løser rekkefølgen i oppstarten:
/// modulene trenger en <see cref="INotifier"/> i konstruktøren, mens <see cref="TrayHost"/> (som viser varslene)
/// trenger modulene i sin. Varsler før målet er satt, logges i stedet for å forsvinne stille.
/// </summary>
/// <param name="log">Skriver en linje til loggen.</param>
internal sealed class ForwardingNotifier(Action<string> log) : INotifier
{
    /// <summary>
    /// Varsleren som faktisk viser varslene, eller <see langword="null"/> før den finnes.
    /// </summary>
    public INotifier? Target { get; set; }

    /// <summary>
    /// Sender varselet til <see cref="Target"/>, eller logger det når målet ikke er satt.
    /// </summary>
    /// <param name="title">Tittelen på varselet.</param>
    /// <param name="text">Teksten i varselet.</param>
    public void Notify(string title, string text)
    {
        if (Target is null)
        {
            log($"Notification before the tray icon existed (not shown): {title} — {text}");
            return;
        }

        Target.Notify(title, text);
    }
}
