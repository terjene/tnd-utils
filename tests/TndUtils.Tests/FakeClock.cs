using TndUtils.Infrastructure;

namespace TndUtils.Tests;

/// <summary>
/// Klokke for tester der tiden settes eller flyttes fram manuelt.
/// </summary>
public sealed class FakeClock : IClock
{
    /// <summary>
    /// Gjeldende tid. Kan settes fritt av testen.
    /// </summary>
    public DateTimeOffset UtcNow { get; set; } = new DateTimeOffset(2026, 11, 3, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Flytter klokka fram med <paramref name="duration"/>.
    /// </summary>
    /// <param name="duration">Hvor langt klokka flyttes.</param>
    public void Advance(TimeSpan duration)
    {
        UtcNow += duration;
    }
}
