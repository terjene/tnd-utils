namespace TndUtils.Lid;

/// <summary>
/// Leser og skriver lokk-valget på batteri (DC-verdien) i aktiv strømplan. AC-verdien røres aldri.
/// </summary>
public interface ILidSettingStore
{
    /// <summary>
    /// Leser lokk-valget på batteri.
    /// </summary>
    /// <returns>Lest handling og feilkode. Ukjent indeks gir <see langword="null"/> med feilkode 0.</returns>
    LidReadResult ReadBattery();

    /// <summary>
    /// Skriver lokk-valget på batteri og tar det i bruk.
    /// </summary>
    /// <param name="action">Handlingen som skal gjelde når lokket lukkes på batteri.</param>
    /// <returns>Feilkode fra Windows. 0 betyr OK.</returns>
    uint WriteBattery(LidAction action);
}
