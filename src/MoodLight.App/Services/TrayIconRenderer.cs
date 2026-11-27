using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MoodLight.App.Interop;
using MoodLight.App.Resources;
using MoodLight.Core.Models;

namespace MoodLight.App.Services;

/// <summary>
/// Draws the tray icon (a tiny traffic light reflecting the current state) as vector graphics
/// and converts it to a native HICON. Icons are created once per state and cached.
/// </summary>
internal sealed class TrayIconRenderer : IDisposable
{
    private readonly Dictionary<EmotionalState, IntPtr> _cache = [];

    public IntPtr GetIcon(EmotionalState state)
    {
        if (!_cache.TryGetValue(state, out var handle))
        {
            handle = CreateIcon(state);
            _cache[state] = handle;
        }
        return handle;
    }

    public void Dispose()
    {
        foreach (var handle in _cache.Values)
        {
            NativeMethods.DestroyIcon(handle);
        }
        _cache.Clear();
    }

    private static IntPtr CreateIcon(EmotionalState state)
    {
        var size = Math.Max(16, NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSMICON));
        var pixels = Render(state, size);

        var color = NativeMethods.CreateBitmap(size, size, 1, 32, pixels);
        var mask = NativeMethods.CreateBitmap(size, size, 1, 1, new byte[((size + 15) / 16) * 2 * size]);
        try
        {
            var info = new NativeMethods.ICONINFO { fIcon = true, hbmColor = color, hbmMask = mask };
            return NativeMethods.CreateIconIndirect(ref info);
        }
        finally
        {
            NativeMethods.DeleteObject(color);
            NativeMethods.DeleteObject(mask);
        }
    }

    private static byte[] Render(EmotionalState state, int size)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            double s = size;
            var bodyWidth = Math.Round(s * 0.58);
            var bodyRect = new Rect((s - bodyWidth) / 2, 0.5, bodyWidth, s - 1);
            var body = new SolidColorBrush(Palette.Body);
            var border = new Pen(new SolidColorBrush(Color.FromRgb(0x71, 0x71, 0x7A)), Math.Max(1, s / 24));
            dc.DrawRoundedRectangle(body, border, bodyRect, bodyWidth * 0.3, bodyWidth * 0.3);

            var lampRadius = bodyWidth * 0.29;
            var cx = s / 2;
            var step = (bodyRect.Height - lampRadius * 2) / 2 * 0.86;
            var top = bodyRect.Top + bodyRect.Height / 2 - step;

            var lamps = new[] { EmotionalState.Red, EmotionalState.Yellow, EmotionalState.Green };
            for (var i = 0; i < lamps.Length; i++)
            {
                var lit = lamps[i] == state;
                var fill = lit ? Palette.ColorFor(lamps[i]) : Color.FromRgb(0x52, 0x52, 0x5B);
                dc.DrawEllipse(new SolidColorBrush(fill), null, new Point(cx, top + i * step), lampRadius, lampRadius);
            }
        }

        var target = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        var straight = new FormatConvertedBitmap(target, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[size * size * 4];
        straight.CopyPixels(pixels, size * 4, 0);
        return pixels;
    }
}
