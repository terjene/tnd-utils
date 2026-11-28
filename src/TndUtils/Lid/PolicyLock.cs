using TndUtils.Policy;

namespace TndUtils.Lid;

/// <summary>
/// Lokk-valget på batteri er låst av IT-policy.
/// </summary>
/// <param name="Action">Handlingen policyen setter, eller <see langword="null"/> når den ikke kan tolkes.</param>
/// <param name="Source">Hvor låsen kommer fra.</param>
public sealed record PolicyLock(LidAction? Action, PolicySource Source);
