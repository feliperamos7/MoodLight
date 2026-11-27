using System.Runtime.InteropServices;
using System.Windows.Threading;
using MoodLight.App.Infrastructure;
using MoodLight.App.Interop;

namespace MoodLight.App.Services;

public sealed record TrayMenuItem(string Text, Action? Execute = null, bool IsChecked = false, bool IsEnabled = true)
{
    public static TrayMenuItem Separator { get; } = new(string.Empty);
    public bool IsSeparator => ReferenceEquals(this, Separator);
}

/// <summary>
/// Notification-area icon through Shell_NotifyIcon with a native popup menu.
/// Native menus close reliably when clicking elsewhere and cost nothing while hidden.
/// </summary>
internal sealed class TrayIconService : IDisposable
{
    private const uint IconId = 1;
    private const int CallbackMessage = NativeMethods.WM_APP + 1;

    private readonly MessageWindow _window;
    private readonly Func<IReadOnlyList<TrayMenuItem>> _menuProvider;
    private readonly Dispatcher _dispatcher;
    private readonly int _taskbarCreatedMessage;
    private IntPtr _icon;
    private string _tooltip = string.Empty;
    private bool _added;

    public TrayIconService(MessageWindow window, Func<IReadOnlyList<TrayMenuItem>> menuProvider)
    {
        _window = window;
        _menuProvider = menuProvider;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _taskbarCreatedMessage = NativeMethods.RegisterWindowMessageW("TaskbarCreated");
        _window.AddHook(WndProc);
    }

    public void Show(IntPtr icon, string tooltip)
    {
        _icon = icon;
        _tooltip = tooltip;
        Add();
    }

    public void Update(IntPtr icon, string tooltip)
    {
        _icon = icon;
        _tooltip = tooltip;
        if (!_added) return;
        var data = CreateData(NativeMethods.NIF_ICON | NativeMethods.NIF_TIP | NativeMethods.NIF_SHOWTIP);
        NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_MODIFY, ref data);
    }

    /// <summary>Silent balloon, used only for problems the user must know about (e.g. hotkey conflicts).</summary>
    public void ShowInfo(string title, string text)
    {
        if (!_added) return;
        var data = CreateData(NativeMethods.NIF_INFO);
        data.szInfoTitle = Truncate(title, 63);
        data.szInfo = Truncate(text, 255);
        data.dwInfoFlags = NativeMethods.NIIF_INFO | NativeMethods.NIIF_NOSOUND;
        NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_MODIFY, ref data);
    }

    /// <summary>Shows the same menu at the mouse cursor (used by a right-click on the overlay).</summary>
    public void ShowMenuAtCursor()
    {
        NativeMethods.GetCursorPos(out var point);
        ShowMenu(point.X, point.Y);
    }

    public void Dispose()
    {
        if (_added)
        {
            var data = CreateData(0);
            NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_DELETE, ref data);
            _added = false;
        }
        _window.RemoveHook(WndProc);
    }

    private void Add()
    {
        var data = CreateData(NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP | NativeMethods.NIF_SHOWTIP);
        _added = NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_ADD, ref data);
        if (_added)
        {
            data.uTimeoutOrVersion = NativeMethods.NOTIFYICON_VERSION_4;
            NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_SETVERSION, ref data);
        }
    }

    private NativeMethods.NOTIFYICONDATAW CreateData(uint flags) => new()
    {
        cbSize = Marshal.SizeOf<NativeMethods.NOTIFYICONDATAW>(),
        hWnd = _window.Handle,
        uID = IconId,
        uFlags = flags,
        uCallbackMessage = CallbackMessage,
        hIcon = _icon,
        szTip = Truncate(_tooltip, 127),
        szInfo = string.Empty,
        szInfoTitle = string.Empty,
    };

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == _taskbarCreatedMessage)
        {
            // Explorer restarted: the icon is gone and must be added again.
            _added = false;
            Add();
            return IntPtr.Zero;
        }

        if (msg != CallbackMessage) return IntPtr.Zero;

        // NOTIFYICON_VERSION_4: LOWORD(lParam) = event, wParam = anchor coordinates.
        var evt = NativeMethods.LowWord(lParam);
        if (evt is NativeMethods.WM_CONTEXTMENU or NativeMethods.NIN_SELECT or NativeMethods.NIN_KEYSELECT)
        {
            handled = true;
            ShowMenu(NativeMethods.LowWord(wParam), NativeMethods.HighWord(wParam));
        }
        return IntPtr.Zero;
    }

    private void ShowMenu(int x, int y)
    {
        var items = _menuProvider();
        var menu = NativeMethods.CreatePopupMenu();
        try
        {
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item.IsSeparator)
                {
                    NativeMethods.AppendMenuW(menu, NativeMethods.MF_SEPARATOR, UIntPtr.Zero, null);
                    continue;
                }

                var flags = NativeMethods.MF_STRING;
                if (item.IsChecked) flags |= NativeMethods.MF_CHECKED;
                if (!item.IsEnabled || item.Execute is null) flags |= NativeMethods.MF_GRAYED;
                NativeMethods.AppendMenuW(menu, flags, (UIntPtr)(uint)(i + 1), item.Text);
            }

            // Required so the menu closes when the user clicks elsewhere (documented Win32 quirk).
            NativeMethods.SetForegroundWindow(_window.Handle);
            var align = NativeMethods.GetSystemMetrics(NativeMethods.SM_MENUDROPALIGNMENT) != 0 ? NativeMethods.TPM_RIGHTALIGN : 0;
            var command = NativeMethods.TrackPopupMenuEx(
                menu,
                NativeMethods.TPM_RETURNCMD | NativeMethods.TPM_NONOTIFY | NativeMethods.TPM_RIGHTBUTTON | NativeMethods.TPM_BOTTOMALIGN | align,
                x, y, _window.Handle, IntPtr.Zero);
            NativeMethods.PostMessageW(_window.Handle, NativeMethods.WM_NULL, IntPtr.Zero, IntPtr.Zero);

            if (command > 0 && command <= items.Count && items[(int)command - 1].Execute is { } execute)
            {
                // Leave the window procedure before acting.
                _dispatcher.BeginInvoke(execute);
            }
        }
        finally
        {
            NativeMethods.DestroyMenu(menu);
        }
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
