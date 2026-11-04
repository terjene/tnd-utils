namespace TndUtils.Timeouts;

/// <summary>
/// Samlet tilstand for ett tidsavbrudd på batteri.
/// </summary>
/// <param name="Current">Gjeldende verdi i sekunder (<c>0</c> betyr aldri), eller <see langword="null"/> når den er ukjent.</param>
/// <param name="Lock">Policy-lås, eller <see langword="null"/> når valget ikke er låst.</param>
/// <param name="ReadError">Feilkode fra siste lesing. 0 betyr OK.</param>
public sealed record TimeoutStatus(uint? Current, TimeoutPolicyLock? Lock, uint ReadError);
