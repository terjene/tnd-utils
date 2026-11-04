namespace TndUtils.Timeouts;

/// <summary>
/// Leser om IT-policy låser et tidsavbrudd på batteri.
/// </summary>
public interface ITimeoutPolicyReader
{
    /// <summary>
    /// Leser policy-låsen for tidsavbruddet på batteri.
    /// </summary>
    /// <returns>Låsen, eller <see langword="null"/> når ingen policy styrer valget.</returns>
    TimeoutPolicyLock? ReadBatteryLock();
}
