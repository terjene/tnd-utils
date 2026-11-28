namespace TndUtils.Policy;

/// <summary>
/// Hvor en IT-policy-lås kommer fra.
/// </summary>
public enum PolicySource
{
    /// <summary>
    /// Gruppepolicy (<c>DCSettingIndex</c> under <c>SOFTWARE\Policies\Microsoft\Power\PowerSettings</c>).
    /// </summary>
    GroupPolicy,

    /// <summary>
    /// Intune/MDM (verdi under <c>SOFTWARE\Microsoft\PolicyManager\current\device\Power</c>).
    /// </summary>
    Intune,
}

/// <summary>
/// Gjør <see cref="PolicySource"/> om til tekst. Strengen lages bare her, i kanten.
/// </summary>
public static class PolicySourceExtensions
{
    /// <summary>
    /// Navnet på kilden slik det står i loggen: <c>Group Policy</c> eller <c>Intune</c>.
    /// </summary>
    /// <param name="source">Kilden.</param>
    /// <returns>Navnet på engelsk.</returns>
    public static string ToLogName(this PolicySource source) => source switch
    {
        PolicySource.GroupPolicy => "Group Policy",
        PolicySource.Intune => "Intune",
        _ => source.ToString(),
    };
}
