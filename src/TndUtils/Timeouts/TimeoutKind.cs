namespace TndUtils.Timeouts;

/// <summary>
/// Hvilken tidsavbrudd-innstilling på batteri en tekst gjelder.
/// </summary>
public enum TimeoutKind
{
    /// <summary>Hvilemodus på batteri (<c>STANDBYIDLE</c>).</summary>
    Sleep,

    /// <summary>Skjerm av på batteri (<c>VIDEOIDLE</c>).</summary>
    Display,
}
