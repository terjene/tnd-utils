using TndUtils.Infrastructure;
using TndUtils.Tray;

namespace TndUtils.Tests;

/// <summary>
/// Tester for varsleren som sender videre til tray-verten når den finnes.
/// </summary>
public class ForwardingNotifierTests
{
    /// <summary>
    /// Med mål satt sendes varselet videre uendret.
    /// </summary>
    [Fact]
    public void Notify_WithTarget_Forwards()
    {
        List<string> log = [];
        RecordingNotifier target = new();
        ForwardingNotifier notifier = new(log.Add) { Target = target };

        notifier.Notify("Tittel", "Tekst");

        Assert.Equal([("Tittel", "Tekst")], target.Received);
        Assert.Empty(log);
    }

    /// <summary>
    /// Uten mål logges varselet i stedet for å forsvinne stille.
    /// </summary>
    [Fact]
    public void Notify_WithoutTarget_Logs()
    {
        List<string> log = [];
        ForwardingNotifier notifier = new(log.Add);

        notifier.Notify("Tittel", "Tekst");

        string line = Assert.Single(log);
        Assert.Equal("Notification before the tray icon existed (not shown): Tittel — Tekst", line);
    }

    private sealed class RecordingNotifier : INotifier
    {
        public List<(string Title, string Text)> Received { get; } = [];

        public void Notify(string title, string text) => Received.Add((title, text));
    }
}
