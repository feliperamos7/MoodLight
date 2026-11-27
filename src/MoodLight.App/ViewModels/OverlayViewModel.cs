using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoodLight.Core.Models;
using MoodLight.Core.Services;
using MoodLight.Core.Settings;

namespace MoodLight.App.ViewModels;

/// <summary>State and appearance of the floating traffic light.</summary>
public sealed partial class OverlayViewModel : ObservableObject
{
    // Design size in device-independent units (body 48 × 120 plus an 8-unit margin for the shadow).
    public const double BodyShortSide = 48;
    public const double BodyLongSide = 120;
    public const double ShadowMargin = 8;

    private readonly EmotionalStateService _stateService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGreenLit), nameof(IsYellowLit), nameof(IsRedLit))]
    private EmotionalState _currentState;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ViewWidth), nameof(ViewHeight))]
    private double _scale = 1.0;

    [ObservableProperty]
    private double _overlayOpacity = 1.0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ViewWidth), nameof(ViewHeight), nameof(StackOrientation))]
    private OverlayOrientation _orientation = OverlayOrientation.Vertical;

    [ObservableProperty]
    private bool _animationsEnabled = true;

    [ObservableProperty]
    private bool _glowEnabled = true;

    [ObservableProperty]
    private bool _isPositionLocked;

    public OverlayViewModel(EmotionalStateService stateService)
    {
        _stateService = stateService;
        _currentState = stateService.Current;
        _stateService.StateChanged += (_, e) => CurrentState = e.Current;
    }

    public bool IsGreenLit => CurrentState == EmotionalState.Green;
    public bool IsYellowLit => CurrentState == EmotionalState.Yellow;
    public bool IsRedLit => CurrentState == EmotionalState.Red;

    public Orientation StackOrientation =>
        Orientation == OverlayOrientation.Horizontal ? System.Windows.Controls.Orientation.Horizontal : System.Windows.Controls.Orientation.Vertical;

    private double DesignWidth => (Orientation == OverlayOrientation.Vertical ? BodyShortSide : BodyLongSide) + 2 * ShadowMargin;
    private double DesignHeight => (Orientation == OverlayOrientation.Vertical ? BodyLongSide : BodyShortSide) + 2 * ShadowMargin;

    public double ViewWidth => Math.Round(DesignWidth * Scale);
    public double ViewHeight => Math.Round(DesignHeight * Scale);

    public void ApplySettings(OverlaySettings settings)
    {
        Scale = settings.Scale;
        OverlayOpacity = settings.Opacity;
        Orientation = settings.Orientation;
        AnimationsEnabled = settings.AnimationsEnabled;
        GlowEnabled = settings.GlowEnabled;
        IsPositionLocked = settings.IsPositionLocked;
    }

    [RelayCommand]
    private void SetState(EmotionalState state) => _stateService.TrySetState(state, ChangeSource.Overlay);
}
