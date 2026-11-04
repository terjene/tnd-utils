namespace TndUtils.Infrastructure;

/// <summary>
/// Oppdager at en verdi appen skrev ble endret tilbake av noe annet kort tid etter at appen selv satte den.
/// </summary>
/// <typeparam name="T">Typen til verdien som følges, for eksempel lokk-valget eller et tidsavbrudd i sekunder.</typeparam>
/// <param name="clock">Klokka som brukes for å måle tid siden egen skriving.</param>
/// <param name="window">Hvor lenge etter egen skriving en annen verdi regnes som tilbakestilling. Grensen er inkludert.</param>
public sealed class ExternalChangeDetector<T>(IClock clock, TimeSpan window)
    where T : struct
{
    private T? _ownValue;
    private DateTimeOffset _ownWriteAt;

    /// <summary>
    /// Registrerer at appen selv har skrevet <paramref name="value"/>.
    /// </summary>
    /// <param name="value">Verdien appen skrev.</param>
    public void RecordOwnWrite(T value)
    {
        _ownValue = value;
        _ownWriteAt = clock.UtcNow;
    }

    /// <summary>
    /// Sjekker om observert verdi er en tilbakestilling av appens egen skriving.
    /// Gir <see langword="true"/> bare én gang per skriving.
    /// </summary>
    /// <param name="observed">Verdien som ble lest, eller <see langword="null"/> når den ikke kunne leses.</param>
    /// <returns>
    /// <see langword="true"/> når egen skriving er innenfor vinduet og <paramref name="observed"/> er en annen kjent verdi.
    /// Ulesbar verdi (<see langword="null"/>) gir <see langword="false"/>.
    /// </returns>
    public bool IsRevert(T? observed)
    {
        if (_ownValue is not T own || observed is not T seen)
        {
            return false;
        }

        if (clock.UtcNow - _ownWriteAt > window)
        {
            _ownValue = null;
            return false;
        }

        if (EqualityComparer<T>.Default.Equals(seen, own))
        {
            return false;
        }

        _ownValue = null;
        return true;
    }
}
