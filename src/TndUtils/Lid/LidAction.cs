namespace TndUtils.Lid;

/// <summary>
/// Hva Windows gjør når lokket lukkes. Verdiene er indeksene for <c>LIDACTION</c> i strømplanen.
/// </summary>
public enum LidAction : uint
{
    /// <summary>Ikke gjør noe.</summary>
    DoNothing = 0,

    /// <summary>Hvilemodus.</summary>
    Sleep = 1,

    /// <summary>Dvalemodus.</summary>
    Hibernate = 2,

    /// <summary>Avslutt.</summary>
    ShutDown = 3,
}
