namespace TndUtils.Timeouts;

/// <summary>
/// Et tidsavbrudd på batteri er låst av IT-policy.
/// </summary>
/// <param name="Seconds">Verdien policyen setter i sekunder, eller <see langword="null"/> når den ikke kan tolkes.</param>
/// <param name="Source">Hvor låsen kommer fra: <c>"Group Policy"</c> eller <c>"Intune"</c>.</param>
public sealed record TimeoutPolicyLock(uint? Seconds, string Source);
