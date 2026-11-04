namespace TndUtils.Lid;

/// <summary>
/// Leser om IT-policy låser lokk-valget på batteri.
/// </summary>
public interface ILidPolicyReader
{
    /// <summary>
    /// Leser policy-låsen for lokk-valget på batteri.
    /// </summary>
    /// <returns>Låsen, eller <see langword="null"/> når ingen policy styrer valget.</returns>
    PolicyLock? ReadBatteryLock();
}
