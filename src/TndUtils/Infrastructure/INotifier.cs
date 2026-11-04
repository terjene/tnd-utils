namespace TndUtils.Infrastructure;

/// <summary>
/// Viser varsler til brukeren.
/// </summary>
public interface INotifier
{
    /// <summary>
    /// Viser et varsel.
    /// </summary>
    /// <param name="title">Tittelen på varselet.</param>
    /// <param name="text">Teksten i varselet.</param>
    void Notify(string title, string text);
}
