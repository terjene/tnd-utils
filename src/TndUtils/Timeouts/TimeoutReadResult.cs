namespace TndUtils.Timeouts;

/// <summary>
/// Resultatet av å lese et tidsavbrudd på batteri.
/// </summary>
/// <param name="Seconds">Lest verdi i sekunder (<c>0</c> betyr aldri), eller <see langword="null"/> når den ikke kunne leses.</param>
/// <param name="ErrorCode">Feilkode fra Windows. 0 betyr OK.</param>
public sealed record TimeoutReadResult(uint? Seconds, uint ErrorCode);
