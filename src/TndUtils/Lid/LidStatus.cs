namespace TndUtils.Lid;

/// <summary>
/// Samlet tilstand for lokk-valget på batteri.
/// </summary>
/// <param name="Current">Gjeldende handling, eller <see langword="null"/> når den er ukjent.</param>
/// <param name="Lock">Policy-lås, eller <see langword="null"/> når valget ikke er låst.</param>
/// <param name="ReadError">Feilkode fra siste lesing. 0 betyr OK.</param>
public sealed record LidStatus(LidAction? Current, PolicyLock? Lock, uint ReadError);
