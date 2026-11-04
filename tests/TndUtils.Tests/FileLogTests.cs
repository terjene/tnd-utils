using TndUtils.Infrastructure;

namespace TndUtils.Tests;

/// <summary>
/// Tester for den rullerende fil-loggen.
/// </summary>
public sealed class FileLogTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "TndUtils.Tests", Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Linjen får tidsstempel, to mellomrom og meldingen.
    /// </summary>
    [Fact]
    public void FileLog_Write_AppendsTimestampedLine()
    {
        string path = Path.Combine(_dir, "log.txt");
        FileLog log = new(path);

        log.Write("hei");

        string[] lines = File.ReadAllLines(path);
        Assert.Single(lines);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}  hei$", lines[0]);
    }

    /// <summary>
    /// Når fila er over grensen før skriving, flyttes den til log.1.txt og ny fil startes.
    /// </summary>
    [Fact]
    public void FileLog_Rolls_WhenOverMax()
    {
        string path = Path.Combine(_dir, "log.txt");
        string rolled = Path.Combine(_dir, "log.1.txt");
        FileLog log = new(path, maxBytes: 100);

        for (int i = 0; i < 10; i++)
        {
            log.Write($"melding nummer {i}");
        }

        Assert.True(File.Exists(rolled));
        Assert.True(new FileInfo(rolled).Length > 100);
        Assert.True(new FileInfo(path).Length <= 100);
    }

    /// <summary>
    /// Feiler rulleringen (log.1.txt er låst), skrives linjen likevel til log.txt.
    /// </summary>
    [Fact]
    public void FileLog_RollFails_StillAppends()
    {
        string path = Path.Combine(_dir, "log.txt");
        string rolled = Path.Combine(_dir, "log.1.txt");
        Directory.CreateDirectory(_dir);
        File.WriteAllText(path, new string('x', 200));
        FileLog log = new(path, maxBytes: 100);

        using (FileStream locked = new(rolled, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            log.Write("etter låst rullering");
        }

        Assert.Contains("etter låst rullering", File.ReadAllText(path));
    }

    /// <summary>
    /// Ugyldig sti gir ingen unntak.
    /// </summary>
    [Fact]
    public void FileLog_InvalidPath_DoesNotThrow()
    {
        FileLog log = new(Path.Combine(_dir, "ugyldig\0navn", "log.txt"));

        Exception? ex = Record.Exception(() => log.Write("hei"));

        Assert.Null(ex);
    }

    /// <summary>
    /// Standardstien ligger under LOCALAPPDATA.
    /// </summary>
    [Fact]
    public void FileLog_DefaultPath_IsUnderLocalAppData()
    {
        string expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TND Utils", "log.txt");

        Assert.Equal(expected, FileLog.DefaultPath);
    }

    /// <summary>
    /// Sletter testmappa.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }
}
