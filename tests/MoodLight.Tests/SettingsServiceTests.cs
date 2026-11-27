using MoodLight.Core.Settings;

namespace MoodLight.Tests;

public class SettingsServiceTests
{
    [Fact]
    public void Missing_file_yields_defaults_without_warning()
    {
        using var dir = new TempDirectory();
        using var service = SettingsService.Load(dir.File("settings.json"));

        Assert.Null(service.LoadWarning);
        Assert.Equal(1.0, service.Current.Overlay.Scale);
        Assert.True(service.Current.Overlay.AlwaysOnTop);
        Assert.Null(service.Current.Overlay.Position);
        Assert.Equal("Ctrl+Alt+Shift+1", service.Current.Hotkeys[HotkeyAction.SetGreen]);
    }

    [Fact]
    public void Settings_round_trip_through_disk()
    {
        using var dir = new TempDirectory();
        var path = dir.File("settings.json");

        using (var service = SettingsService.Load(path))
        {
            var o = service.Current.Overlay;
            o.Scale = 1.5;
            o.Opacity = 0.8;
            o.Orientation = OverlayOrientation.Horizontal;
            o.IsPositionLocked = true;
            o.IsClickThrough = true;
            o.AnimationsEnabled = false;
            o.Position = new ScreenPosition(-1500, 320); // negative X: monitor left of primary
            service.Current.Hotkeys[HotkeyAction.SetRed] = "Ctrl+Shift+F9";
            service.Flush();
        }

        using var reloaded = SettingsService.Load(path);
        var r = reloaded.Current.Overlay;
        Assert.Equal(1.5, r.Scale);
        Assert.Equal(0.8, r.Opacity);
        Assert.Equal(OverlayOrientation.Horizontal, r.Orientation);
        Assert.True(r.IsPositionLocked);
        Assert.True(r.IsClickThrough);
        Assert.False(r.AnimationsEnabled);
        Assert.Equal(new ScreenPosition(-1500, 320), r.Position);
        Assert.Equal("Ctrl+Shift+F9", reloaded.Current.Hotkeys[HotkeyAction.SetRed]);
    }

    [Fact]
    public void Enums_are_stored_as_readable_text()
    {
        using var dir = new TempDirectory();
        var path = dir.File("settings.json");
        using (var service = SettingsService.Load(path))
        {
            service.Current.Overlay.Orientation = OverlayOrientation.Horizontal;
            service.Flush();
        }

        var json = File.ReadAllText(path);
        Assert.Contains("\"Horizontal\"", json);
        Assert.Contains("\"SetGreen\"", json);
        Assert.Contains("\"Ctrl+Alt+Shift+1\"", json); // not escaped as \u002B
    }

    [Fact]
    public void Corrupt_file_falls_back_to_defaults_keeps_a_copy_and_warns()
    {
        using var dir = new TempDirectory();
        var path = dir.File("settings.json");
        File.WriteAllText(path, "{ this is not json");

        using var service = SettingsService.Load(path);

        Assert.NotNull(service.LoadWarning);
        Assert.Equal(1.0, service.Current.Overlay.Scale);
        Assert.Single(Directory.GetFiles(dir.Path, "settings.json.*.corrupt"));
    }

    [Fact]
    public void Out_of_range_values_are_clamped_and_missing_hotkeys_restored()
    {
        using var dir = new TempDirectory();
        var path = dir.File("settings.json");
        File.WriteAllText(path, """
            {
              "version": 1,
              "overlay": { "scale": 50, "opacity": 0.01 },
              "hotkeys": { "SetGreen": "Ctrl+Alt+G" }
            }
            """);

        using var service = SettingsService.Load(path);

        Assert.Equal(OverlaySettings.MaxScale, service.Current.Overlay.Scale);
        Assert.Equal(OverlaySettings.MinOpacity, service.Current.Overlay.Opacity);
        Assert.Equal("Ctrl+Alt+G", service.Current.Hotkeys[HotkeyAction.SetGreen]);
        Assert.Equal("Ctrl+Alt+Shift+H", service.Current.Hotkeys[HotkeyAction.ToggleOverlay]);
    }

    [Fact]
    public async Task ScheduleSave_writes_after_debounce_and_leaves_no_temp_file()
    {
        using var dir = new TempDirectory();
        var path = dir.File("settings.json");
        using var service = SettingsService.Load(path, TimeSpan.FromMilliseconds(30));

        service.Current.Overlay.Scale = 2.0;
        service.ScheduleSave();
        service.Current.Overlay.Scale = 1.25; // later change wins
        service.ScheduleSave();

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!File.Exists(path) && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20);
        }

        Assert.True(File.Exists(path));
        Assert.False(File.Exists(path + ".tmp"));
        using var reloaded = SettingsService.Load(dir.File("settings.json"));
        Assert.Equal(1.25, reloaded.Current.Overlay.Scale);
    }
}
