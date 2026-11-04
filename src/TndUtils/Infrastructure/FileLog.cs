using System.Globalization;
using System.Security;

namespace TndUtils.Infrastructure;

/// <summary>
/// Enkel tekstlogg som rulleres til <c>{navn}.1.txt</c> når fila blir for stor. Kaster aldri, slik at logging ikke kan velte appen.
/// </summary>
/// <param name="path">Full sti til loggfila.</param>
/// <param name="maxBytes">Største størrelse før fila rulleres.</param>
public sealed class FileLog(string path, long maxBytes = 1_048_576)
{
    private readonly Lock _gate = new();

    /// <summary>
    /// Standardstien: <c>%LOCALAPPDATA%\TND Utils\log.txt</c>. Den gamle <c>logg.txt</c> fra før 0.3.0 blir liggende urørt.
    /// </summary>
    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TND Utils", "log.txt");

    /// <summary>
    /// Skriver én linje på formen <c>yyyy-MM-dd HH:mm:ss  {melding}</c>. Mappa lages hvis den mangler. Feil svelges.
    /// </summary>
    /// <param name="message">Meldingen som skal logges.</param>
    public void Write(string message)
    {
        string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message + Environment.NewLine;

        lock (_gate)
        {
            try
            {
                string? directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                TryRoll();
                File.AppendAllText(path, line);
            }
            catch (Exception ex) when (IsSwallowed(ex))
            {
                // Logging skal aldri velte appen.
            }
        }
    }

    /// <summary>
    /// Ruller fila hvis den er for stor. Feiler rulleringen (f.eks. låst <c>.1.txt</c>), svelges feilen,
    /// så linjen likevel skrives.
    /// </summary>
    private void TryRoll()
    {
        try
        {
            FileInfo file = new(path);
            if (file.Exists && file.Length > maxBytes)
            {
                File.Move(path, RolledPath(path), overwrite: true);
            }
        }
        catch (Exception ex) when (IsSwallowed(ex))
        {
            // Prøver igjen ved neste skriving.
        }
    }

    private static bool IsSwallowed(Exception ex)
    {
        return ex is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or SecurityException;
    }

    private static string RolledPath(string path)
    {
        string directory = Path.GetDirectoryName(path) ?? string.Empty;
        return Path.Combine(directory, Path.GetFileNameWithoutExtension(path) + ".1" + Path.GetExtension(path));
    }
}
