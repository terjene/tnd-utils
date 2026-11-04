namespace TndUtils.Infrastructure;

/// <summary>
/// Kilde for gjeldende tid, så tidsavhengig logikk kan testes.
/// </summary>
public interface IClock
{
    /// <summary>
    /// Gjeldende tid i UTC.
    /// </summary>
    DateTimeOffset UtcNow { get; }
}
