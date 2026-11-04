namespace TndUtils.Timeouts;

/// <summary>
/// Leser og skriver ett tidsavbrudd på batteri (DC-verdien) i aktiv strømplan. AC-verdien røres aldri.
/// </summary>
public interface ITimeoutSettingStore
{
    /// <summary>
    /// Leser tidsavbruddet på batteri.
    /// </summary>
    /// <returns>Lest verdi i sekunder og feilkode.</returns>
    TimeoutReadResult ReadBattery();

    /// <summary>
    /// Skriver tidsavbruddet på batteri og tar det i bruk.
    /// </summary>
    /// <param name="seconds">Ny verdi i sekunder. <c>0</c> betyr aldri.</param>
    /// <returns>Feilkode fra Windows. 0 betyr OK.</returns>
    uint WriteBattery(uint seconds);
}
