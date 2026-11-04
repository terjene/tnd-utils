namespace TndUtils.Infrastructure;

/// <summary>
/// Klokke som gir systemets faktiske tid.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
