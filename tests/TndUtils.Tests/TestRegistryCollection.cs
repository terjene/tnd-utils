namespace TndUtils.Tests;

/// <summary>
/// Testklasser som bruker nøkler under <c>HKCU\Software\TndUtils.Tests</c>. De kjøres etter hverandre,
/// fordi <see cref="StartupRegistryTests"/> sletter hele treet og sjekker at det ikke finnes.
/// </summary>
[CollectionDefinition(Name)]
public sealed class TestRegistryCollection
{
    /// <summary>Navnet på samlingen.</summary>
    public const string Name = "HKCU TndUtils.Tests";
}
