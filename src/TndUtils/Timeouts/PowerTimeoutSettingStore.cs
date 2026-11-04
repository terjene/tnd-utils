using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Registry;

namespace TndUtils.Timeouts;

/// <summary>
/// Ett tidsavbrudd på batteri via Power-API-et i <c>powrprof.dll</c>: DC-verdien for innstillingen i aktiv strømplan.
/// Klassen har med vilje ingen AC-metoder. Ingen admin trengs.
/// </summary>
/// <param name="subgroup">GUID for undergruppen i strømplanen, f.eks. <c>SUB_SLEEP</c>.</param>
/// <param name="setting">GUID for innstillingen, f.eks. <c>STANDBYIDLE</c>.</param>
public sealed class PowerTimeoutSettingStore(Guid subgroup, Guid setting) : ITimeoutSettingStore
{
    /// <inheritdoc />
    public unsafe TimeoutReadResult ReadBattery()
    {
        Guid* scheme = null;
        try
        {
            WIN32_ERROR schemeError = PInvoke.PowerGetActiveScheme(HKEY.Null, &scheme);
            if (schemeError != WIN32_ERROR.ERROR_SUCCESS)
            {
                return new TimeoutReadResult(null, (uint)schemeError);
            }

            Guid subgroupGuid = subgroup;
            Guid settingGuid = setting;
            uint seconds = 0;
            uint readError = PInvoke.PowerReadDCValueIndex(HKEY.Null, scheme, &subgroupGuid, &settingGuid, &seconds);
            if (readError != 0)
            {
                return new TimeoutReadResult(null, readError);
            }

            return new TimeoutReadResult(seconds, 0);
        }
        finally
        {
            Free(scheme);
        }
    }

    /// <inheritdoc />
    public unsafe uint WriteBattery(uint seconds)
    {
        Guid* scheme = null;
        try
        {
            WIN32_ERROR schemeError = PInvoke.PowerGetActiveScheme(HKEY.Null, &scheme);
            if (schemeError != WIN32_ERROR.ERROR_SUCCESS)
            {
                return (uint)schemeError;
            }

            Guid subgroupGuid = subgroup;
            Guid settingGuid = setting;
            uint writeError = PInvoke.PowerWriteDCValueIndex(HKEY.Null, scheme, &subgroupGuid, &settingGuid, seconds);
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

    private static unsafe void Free(Guid* scheme)
    {
        if (scheme is not null)
        {
            PInvoke.LocalFree((HLOCAL)scheme);
        }
    }
}
