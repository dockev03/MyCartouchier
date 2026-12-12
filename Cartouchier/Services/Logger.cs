using System.Text;

namespace Cartouchier.Services;

/// <summary>Journal texte simple (cartouchier.log). Ne lève jamais d'exception.</summary>
public static class Logger
{
    private const long MaxBytes = 2 * 1024 * 1024;
    private static readonly object Gate = new();

    public static void Info(string message) => Write("INFO ", message);

    public static void Error(string message, Exception? ex = null)
        => Write("ERREUR", ex is null ? message : $"{message}{Environment.NewLine}{ex}");

    private static readonly HashSet<string> Seen = new();

    /// <summary>Journalise une erreur répétitive (ex. dessin à 20 Hz) une seule fois par clé.</summary>
    public static void ErrorOnce(string key, string message, Exception? ex = null)
    {
        lock (Gate)
        {
            if (!Seen.Add(key)) return;
        }
        Error(message, ex);
    }

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                var path = AppPaths.LogFile;
                var info = new FileInfo(path);
                if (info.Exists && info.Length > MaxBytes)
                    File.Move(path, path + ".old", overwrite: true);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}", Encoding.UTF8);
            }
        }
        catch
        {
            // Le journal ne doit jamais faire planter l'application.
        }
    }
}
