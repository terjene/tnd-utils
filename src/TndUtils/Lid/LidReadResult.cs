namespace TndUtils.Lid;

/// <summary>
/// Resultatet av å lese lokk-valget på batteri.
/// </summary>
/// <param name="Value">Lest handling, eller <see langword="null"/> når verdien er ukjent eller ikke kunne leses.</param>
/// <param name="ErrorCode">Feilkode fra Windows. 0 betyr OK.</param>
public sealed record LidReadResult(LidAction? Value, uint ErrorCode);
