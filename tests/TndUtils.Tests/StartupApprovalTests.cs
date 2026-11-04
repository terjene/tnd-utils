using TndUtils.Startup;

namespace TndUtils.Tests;

/// <summary>
/// Tester for tolkning og koding av StartupApproved-bytene.
/// </summary>
public class StartupApprovalTests
{
    /// <summary>
    /// Manglende verdi betyr at autostart er på.
    /// </summary>
    [Fact]
    public void IsEnabled_Null_True()
    {
        Assert.True(StartupApproval.IsEnabled(null));
    }

    /// <summary>
    /// Tom verdi betyr at autostart er på.
    /// </summary>
    [Fact]
    public void IsEnabled_Empty_True()
    {
        Assert.True(StartupApproval.IsEnabled([]));
    }

    /// <summary>
    /// Første byte 0x02 betyr på.
    /// </summary>
    [Fact]
    public void IsEnabled_02_True()
    {
        Assert.True(StartupApproval.IsEnabled(Value(0x02)));
    }

    /// <summary>
    /// Første byte 0x06 (lavbit av) betyr på.
    /// </summary>
    [Fact]
    public void IsEnabled_06_True()
    {
        Assert.True(StartupApproval.IsEnabled(Value(0x06)));
    }

    /// <summary>
    /// Første byte 0x03 betyr av.
    /// </summary>
    [Fact]
    public void IsEnabled_03_False()
    {
        Assert.False(StartupApproval.IsEnabled(Value(0x03)));
    }

    /// <summary>
    /// Første byte 0x07 (lavbit på) betyr av.
    /// </summary>
    [Fact]
    public void IsEnabled_07_False()
    {
        Assert.False(StartupApproval.IsEnabled(Value(0x07)));
    }

    /// <summary>
    /// Koding av «på» gir 12 byte: 0x02 og resten nuller.
    /// </summary>
    [Fact]
    public void Encode_Enabled_Is02AndZeros()
    {
        byte[] bytes = StartupApproval.Encode(true, new DateTimeOffset(2026, 11, 3, 12, 0, 0, TimeSpan.Zero));

        Assert.Equal(12, bytes.Length);
        Assert.Equal(0x02, bytes[0]);
        Assert.All(bytes[1..], b => Assert.Equal(0, b));
    }

    /// <summary>
    /// Koding av «av» gir 0x03 og tidspunktet som FILETIME i byte 4–11.
    /// </summary>
    [Fact]
    public void Encode_Disabled_Is03WithFileTime()
    {
        DateTimeOffset now = new(2026, 11, 3, 12, 0, 0, TimeSpan.Zero);

        byte[] bytes = StartupApproval.Encode(false, now);

        Assert.Equal(12, bytes.Length);
        Assert.Equal(0x03, bytes[0]);
        Assert.Equal(new byte[] { 0, 0, 0 }, bytes[1..4]);
        Assert.Equal(BitConverter.GetBytes(now.ToFileTime()), bytes[4..12]);
    }

    private static byte[] Value(byte first)
    {
        byte[] value = new byte[12];
        value[0] = first;
        return value;
    }
}
