using System.Security;
using System.Text.Json;
using Microsoft.Win32;

namespace MouseBorder;

internal sealed record AppSettings
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "MouseBorder";
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MouseBorder", "settings.json");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public bool Enabled { get; init; } = true;
    public string Color { get; init; } = "#22C55E";
    public int Thickness { get; init; } = 3;
    public int Duration { get; init; } = 10;
    public int Opacity { get; init; } = 100;
    public bool StartWithWindows { get; init; }

    internal static AppSettings Load()
    {
        var settings = new AppSettings();
        try
        {
            settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions) ?? settings;
        }
        catch (Exception error) when (IsStorageError(error) || error is JsonException)
        {
            // A missing, unreadable or malformed file defaults to a usable tray app.
        }

        bool startsWithWindows = false;
        try
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey);
            startsWithWindows = run?.GetValue(RunValue) is string;
        }
        catch (Exception error) when (IsStorageError(error))
        {
            // Settings remain available when a Windows policy blocks the Run key.
        }

        return settings with
        {
            Color = settings.Color is { Length: 7 } hex && hex[0] == '#' && hex.Skip(1).All(Uri.IsHexDigit) ? hex : "#22C55E",
            Thickness = Math.Clamp(settings.Thickness, 1, 32),
            Duration = Math.Clamp(settings.Duration, 1, 120),
            Opacity = Math.Clamp(settings.Opacity, 5, 100),
            StartWithWindows = startsWithWindows,
        };
    }

    internal void Save(bool updateStartup)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temporary = FilePath + $".{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, JsonOptions));
            using var run = updateStartup ? Registry.CurrentUser.CreateSubKey(RunKey) : null;
            string? previous = run?.GetValue(RunValue) as string;
            if (run is not null)
                WriteStartup(run, StartWithWindows ? $"\"{Application.ExecutablePath}\"" : null);

            try
            {
                File.Move(temporary, FilePath, overwrite: true);
            }
            catch
            {
                if (run is not null)
                    WriteStartup(run, previous);
                throw;
            }
        }
        finally
        {
            try
            {
                File.Delete(temporary);
            }
            catch (Exception error) when (IsStorageError(error))
            {
                // Preserve the original save error if temporary-file cleanup fails.
            }
        }
    }

    internal static bool IsStorageError(Exception error) => error is IOException or UnauthorizedAccessException or SecurityException;

    private static void WriteStartup(RegistryKey run, string? command)
    {
        if (command is null)
            run.DeleteValue(RunValue, throwOnMissingValue: false);
        else
            run.SetValue(RunValue, command, RegistryValueKind.String);
    }
}
