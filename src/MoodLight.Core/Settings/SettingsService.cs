using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace MoodLight.Core.Settings;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    UseStringEnumConverter = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;

/// <summary>
/// Loads and saves <see cref="AppSettings"/> as JSON.
/// Saves are debounced (sliders can fire many changes per second) and written atomically
/// (temp file + move) so a crash never leaves a half-written file.
/// </summary>
public sealed class SettingsService : IDisposable
{
    // Relaxed escaping keeps the local file human-readable ("Ctrl+Alt+Shift+1" instead of "Ctrl+Alt+Shift+1").
    private static readonly JsonTypeInfo<AppSettings> TypeInfo = (JsonTypeInfo<AppSettings>)new JsonSerializerOptions(SettingsJsonContext.Default.Options)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    }.GetTypeInfo(typeof(AppSettings));

    private readonly string _filePath;
    private readonly TimeSpan _debounce;
    private readonly Lock _gate = new();
    private readonly Timer _timer;
    private string? _pendingJson;
    private bool _disposed;

    private SettingsService(string filePath, AppSettings settings, TimeSpan debounce)
    {
        _filePath = filePath;
        _debounce = debounce;
        Current = settings;
        _timer = new Timer(_ => WritePending(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public AppSettings Current { get; }

    /// <summary>Set when the file existed but could not be read; it is kept aside as *.corrupt.</summary>
    public string? LoadWarning { get; private init; }

    public static SettingsService Load(string filePath, TimeSpan? debounce = null)
    {
        AppSettings? settings = null;
        string? warning = null;

        if (File.Exists(filePath))
        {
            try
            {
                using var stream = File.OpenRead(filePath);
                settings = JsonSerializer.Deserialize(stream, TypeInfo);
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                warning = "Não foi possível ler as preferências salvas. As configurações padrão foram restauradas.";
                TryPreserveCorruptFile(filePath);
            }
        }

        settings ??= new AppSettings();
        settings.Normalize();
        return new SettingsService(filePath, settings, debounce ?? TimeSpan.FromMilliseconds(500)) { LoadWarning = warning };
    }

    /// <summary>Snapshots the current settings now and writes them after the debounce delay.</summary>
    public void ScheduleSave()
    {
        var json = Serialize();
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _pendingJson = json;
            _timer.Change(_debounce, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Writes the current settings immediately (used on exit).</summary>
    public void Flush()
    {
        var json = Serialize();
        lock (_gate)
        {
            _pendingJson = json;
        }
        WritePending();
    }

    public void Dispose()
    {
        if (_disposed) return;
        Flush();
        lock (_gate)
        {
            _disposed = true;
            _timer.Dispose();
        }
    }

    private string Serialize()
    {
        Current.Normalize();
        return JsonSerializer.Serialize(Current, TypeInfo);
    }

    private void WritePending()
    {
        lock (_gate)
        {
            if (_pendingJson is null) return;
            var json = _pendingJson;
            _pendingJson = null;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
                var temp = _filePath + ".tmp";
                File.WriteAllText(temp, json);
                File.Move(temp, _filePath, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Keep the data so the next save/flush retries. Preferences are not critical
                // enough to crash the app or interrupt the user.
                _pendingJson ??= json;
            }
        }
    }

    private static void TryPreserveCorruptFile(string filePath)
    {
        try
        {
            File.Copy(filePath, $"{filePath}.{DateTime.UtcNow:yyyyMMddHHmmss}.corrupt", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort only.
        }
    }
}
