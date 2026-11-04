using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Registry;

namespace TndUtils.Lid;

/// <summary>
/// Lokk-valget på batteri via Power-API-et i <c>powrprof.dll</c>: DC-verdien for <c>LIDACTION</c> i aktiv strømplan.
/// Klassen har med vilje ingen AC-metoder. Ingen admin trengs.
/// </summary>
public sealed class PowerLidSettingStore : ILidSettingStore
{
    private static readonly Guid SubButtons = new("4f971e89-eebd-4455-a8de-9e59040e7347");
    private static readonly Guid LidActionSetting = new("5ca83367-6e45-459f-a27b-476b1d01c936");

    /// <inheritdoc />
    public unsafe LidReadResult ReadBattery()
    {
        Guid* scheme = null;
        try
        {
            WIN32_ERROR schemeError = PInvoke.PowerGetActiveScheme(HKEY.Null, &scheme);
            if (schemeError != WIN32_ERROR.ERROR_SUCCESS)
            {
                return new LidReadResult(null, (uint)schemeError);
            }

            Guid subgroup = SubButtons;
            Guid setting = LidActionSetting;
            uint index = 0;
            uint readError = PInvoke.PowerReadDCValueIndex(HKEY.Null, scheme, &subgroup, &setting, &index);
            if (readError != 0)
            {
                return new LidReadResult(null, readError);
            }

            return new LidReadResult(ToAction(index), 0);
        }
        finally
        {
            Free(scheme);
        }
    }

    /// <inheritdoc />
    public unsafe uint WriteBattery(LidAction action)
    {
        Guid* scheme = null;
        try
        {
            WIN32_ERROR schemeError = PInvoke.PowerGetActiveScheme(HKEY.Null, &scheme);
            if (schemeError != WIN32_ERROR.ERROR_SUCCESS)
            {
                return (uint)schemeError;
            }

            Guid subgroup = SubButtons;
            Guid setting = LidActionSetting;
            uint writeError = PInvoke.PowerWriteDCValueIndex(HKEY.Null, scheme, &subgroup, &setting, (uint)action);
            if (writeError != 0)
            {
                return writeError;
            }

            return (uint)PInvoke.PowerSetActiveScheme(HKEY.Null, scheme);
        }
        finally
        {
            Free(scheme);
        }
    }

    /// <summary>
    /// Gjør en indeks om til en kjent handling. Indekser utenfor 0–3 gir <see langword="null"/>.
    /// </summary>
    /// <param name="index">Indeksen fra strømplanen.</param>
    /// <returns>Handlingen, eller <see langword="null"/> når indeksen er ukjent.</returns>
    internal static LidAction? ToAction(uint index) =>
        index <= (uint)LidAction.ShutDown ? (LidAction)index : null;

    private static unsafe void Free(Guid* scheme)
    {
        if (scheme is not null)
        {
            PInvoke.LocalFree((HLOCAL)scheme);
        }
    }
}
