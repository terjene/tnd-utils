namespace TndUtils.Tests;

/// <summary>
/// Røyktester som viser at testprosjektet når produksjonsassemblyen.
/// </summary>
public class SmokeTests
{
    /// <summary>
    /// Produksjonsassemblyen lastes og heter <c>TndUtils</c>.
    /// </summary>
    [Fact]
    public void Assembly_Loads()
    {
        string? name = typeof(TndUtils.Program).Assembly.GetName().Name;

        Assert.Equal("TndUtils", name);
    }
}
