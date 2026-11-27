using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using MoodLight.App.Infrastructure;
using MoodLight.App.Services;
using MoodLight.App.ViewModels;
using MoodLight.Core.Infrastructure;
using MoodLight.Core.Services;
using MoodLight.Core.Settings;

namespace MoodLight.App;

/// <summary>
/// Composition root. Dependencies are wired by hand: the object graph is small and a container
/// would only add startup cost and indirection.
/// </summary>
public partial class App : Application
{
    private SingleInstanceGuard? _instanceGuard;
    private SettingsService? _settings;
    private OverlayController? _overlay;
    private AppCoordinator? _coordinator;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceGuard = SingleInstanceGuard.Acquire();
        if (!_instanceGuard.IsFirstInstance)
        {
            _instanceGuard.SignalFirstInstance();
            _instanceGuard.Dispose();
            _instanceGuard = null;
            Shutdown();
            return;
        }

        // Software rendering for the whole process: the UI is a tiny overlay plus simple 2D windows,
        // and skipping Direct3D initialization measured ~60 MB less private memory (122 → 62 MB)
        // with idle CPU still at 0. See docs/DECISIONS.md.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

        var paths = AppPaths.Default;
        paths.EnsureCreated();
        TechnicalLog.Initialize(paths.LogDirectory);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            TechnicalLog.Error("Unhandled exception", (Exception)args.ExceptionObject);

        _settings = SettingsService.Load(paths.SettingsFile);
        var stateService = new EmotionalStateService(TimeProvider.System);
        var overlayViewModel = new OverlayViewModel(stateService);
        _overlay = new OverlayController(_settings, overlayViewModel);
        _coordinator = new AppCoordinator(_settings, stateService, _overlay, () => Shutdown());
        _coordinator.Start();

        _instanceGuard.ListenForActivation(() => Dispatcher.BeginInvoke(() => _coordinator?.OnSecondInstance()));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Order matters: stop inputs first, then save, then release the instance lock.
        _coordinator?.Dispose();
        _overlay?.Dispose();
        _settings?.Dispose();
        _instanceGuard?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        TechnicalLog.Error("UI thread exception", e.Exception);
        // Keep the app alive: losing the overlay is worse for the user than a failed action.
        e.Handled = true;
    }
}
