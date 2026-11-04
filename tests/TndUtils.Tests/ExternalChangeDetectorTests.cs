using TndUtils.Infrastructure;
using TndUtils.Lid;

namespace TndUtils.Tests;

/// <summary>
/// Tester for deteksjon av at en verdi appen skrev ble endret tilbake utenfra.
/// </summary>
public class ExternalChangeDetectorTests
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Annen verdi innenfor vinduet etter egen skriving regnes som tilbakestilling.
    /// </summary>
    [Fact]
    public void IsRevert_WithinWindow_ChangedValue_True()
    {
        FakeClock clock = new();
        ExternalChangeDetector<LidAction> detector = new(clock, Window);
        detector.RecordOwnWrite(LidAction.DoNothing);
        clock.Advance(TimeSpan.FromMinutes(5));

        Assert.True(detector.IsRevert(LidAction.Sleep));
    }

    /// <summary>
    /// Samme verdi som egen skriving er ingen tilbakestilling.
    /// </summary>
    [Fact]
    public void IsRevert_SameValue_False()
    {
        FakeClock clock = new();
        ExternalChangeDetector<LidAction> detector = new(clock, Window);
        detector.RecordOwnWrite(LidAction.DoNothing);
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.False(detector.IsRevert(LidAction.DoNothing));
    }

    /// <summary>
    /// Endring etter at vinduet er ute regnes ikke som tilbakestilling.
    /// </summary>
    [Fact]
    public void IsRevert_AfterWindow_False()
    {
        FakeClock clock = new();
        ExternalChangeDetector<LidAction> detector = new(clock, Window);
        detector.RecordOwnWrite(LidAction.DoNothing);
        clock.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));

        Assert.False(detector.IsRevert(LidAction.Sleep));
    }

    /// <summary>
    /// Endring nøyaktig ved vindusgrensen regnes som innenfor vinduet.
    /// </summary>
    [Fact]
    public void IsRevert_AtWindowBoundary_True()
    {
        FakeClock clock = new();
        ExternalChangeDetector<LidAction> detector = new(clock, Window);
        detector.RecordOwnWrite(LidAction.DoNothing);
        clock.Advance(Window);

        Assert.True(detector.IsRevert(LidAction.Sleep));
    }

    /// <summary>
    /// Etter én tilbakestilling varsles det ikke igjen for samme skriving.
    /// </summary>
    [Fact]
    public void IsRevert_OnlyOnce()
    {
        FakeClock clock = new();
        ExternalChangeDetector<LidAction> detector = new(clock, Window);
        detector.RecordOwnWrite(LidAction.DoNothing);
        clock.Advance(TimeSpan.FromMinutes(2));

        Assert.True(detector.IsRevert(LidAction.Sleep));
        Assert.False(detector.IsRevert(LidAction.Sleep));
    }

    /// <summary>
    /// Uten egen skriving er ingen endring en tilbakestilling.
    /// </summary>
    [Fact]
    public void IsRevert_NoOwnWrite_False()
    {
        FakeClock clock = new();
        ExternalChangeDetector<LidAction> detector = new(clock, Window);

        Assert.False(detector.IsRevert(LidAction.Sleep));
    }

    /// <summary>
    /// Verdi som ikke kunne leses er ikke bevist tilbakestilling.
    /// </summary>
    [Fact]
    public void IsRevert_UnreadableValue_False()
    {
        FakeClock clock = new();
        ExternalChangeDetector<LidAction> detector = new(clock, Window);
        detector.RecordOwnWrite(LidAction.DoNothing);
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.False(detector.IsRevert(null));
    }

    /// <summary>
    /// Detektoren virker også for tallverdier, som tidsavbrudd i sekunder.
    /// </summary>
    [Fact]
    public void Uint_OwnWriteThenDifferentValue_IsRevert()
    {
        FakeClock clock = new();
        ExternalChangeDetector<uint> detector = new(clock, TimeSpan.FromMinutes(10));
        detector.RecordOwnWrite(2700u);
        Assert.False(detector.IsRevert(2700u));
        Assert.True(detector.IsRevert(600u));
        Assert.False(detector.IsRevert(600u));
    }
}
