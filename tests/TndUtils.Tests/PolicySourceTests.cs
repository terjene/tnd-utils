using TndUtils.Policy;

namespace TndUtils.Tests;

/// <summary>
/// Tester for teksten <see cref="PolicySource"/> får i loggen.
/// </summary>
public sealed class PolicySourceTests
{
    /// <summary>
    /// Kildene heter det samme i loggen som før de ble en enum.
    /// </summary>
    /// <param name="source">Kilden.</param>
    /// <param name="expected">Forventet navn i loggen.</param>
    [Theory]
    [InlineData(PolicySource.GroupPolicy, "Group Policy")]
    [InlineData(PolicySource.Intune, "Intune")]
    public void ToLogName_GivesLogName(PolicySource source, string expected)
    {
        Assert.Equal(expected, source.ToLogName());
    }
}
