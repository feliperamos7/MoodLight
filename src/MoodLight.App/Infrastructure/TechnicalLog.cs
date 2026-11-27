using System.IO;

namespace MoodLight.App.Infrastructure;

/// <summary>
/// Minimal technical error log (exceptions only). It must NEVER receive emotional states,
/// notes or anything typed by the user — only exception types, messages and stack traces.
/// </summary>
internal static class TechnicalLog
{
    private const long MaxBytes = 512 * 1024;
    private static readonly Lock Gate = new();
    private static string? _filePath;

    public static void Initialize(string logDirectory)
    {
        _filePath = Path.Combine(logDirectory, "errors.log");
    }

    public static void Error(string context, Exception exception)
    {
        if (_filePath is null) return;
        lock (Gate)
        {
            try
            {
                var info = new FileInfo(_filePath);
                if (info.Exists && info.Length > MaxBytes)
                {
                    File.Move(_filePath, _filePath + ".old", overwrite: true);
                }
                File.AppendAllText(_filePath, $"[{DateTime.UtcNow:O}] {context}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
