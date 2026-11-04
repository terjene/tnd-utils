using System.Buffers.Binary;

namespace TndUtils.Startup;

/// <summary>
/// Tolker og koder verdiene i <c>StartupApproved\Run</c>, samme format som Oppstart-fanen i Oppgavebehandling bruker.
/// </summary>
public static class StartupApproval
{
    private const int Length = 12;
    private const byte EnabledFlag = 0x02;
    private const byte DisabledFlag = 0x03;

    /// <summary>
    /// Avgjør om autostart er på. Manglende eller tom verdi regnes som på. Ellers er autostart av når laveste bit i første byte er satt.
    /// </summary>
    /// <param name="value">Binærverdien fra registeret, eller <see langword="null"/> hvis den mangler.</param>
    /// <returns><see langword="true"/> hvis autostart er på.</returns>
    public static bool IsEnabled(byte[]? value)
    {
        if (value is null || value.Length == 0)
        {
            return true;
        }

        return (value[0] & 1) == 0;
    }

    /// <summary>
    /// Lager 12-byte-verdien for på eller av. Ved av står tidspunktet som FILETIME (little-endian) i byte 4–11. Ved på er resten nuller.
    /// </summary>
    /// <param name="enabled">Om autostart skal være på.</param>
    /// <param name="now">Tidspunktet som lagres når autostart slås av.</param>
    /// <returns>Verdien som skal skrives til registeret.</returns>
    public static byte[] Encode(bool enabled, DateTimeOffset now)
    {
        byte[] bytes = new byte[Length];
        if (enabled)
        {
            bytes[0] = EnabledFlag;
        }
        else
        {
            bytes[0] = DisabledFlag;
            BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(4), now.ToFileTime());
        }

        return bytes;
    }
}
