namespace TndUtils.Tray;

/// <summary>
/// Hvilket ikon tray-ikonet skal vise.
/// </summary>
public enum TrayIconState
{
    /// <summary>Lokk lukket på batteri gir hvilemodus.</summary>
    Sleep,

    /// <summary>Lokk lukket på batteri gjør ingenting, maskinen holdes våken.</summary>
    Awake,

    /// <summary>Lokk-valget er låst av IT-policy.</summary>
    Locked,

    /// <summary>Valget er ukjent, ikke lesbart eller en annen verdi.</summary>
    Unknown,
}
