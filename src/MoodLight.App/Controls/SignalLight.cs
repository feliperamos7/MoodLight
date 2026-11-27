using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using MoodLight.App.Resources;

namespace MoodLight.App.Controls;

/// <summary>
/// One light of the traffic light. A Button so screen readers get an Invoke pattern,
/// but never focusable (the overlay must not take keyboard focus).
/// Animates only while switching on/off; nothing runs while idle.
/// </summary>
[TemplatePart(Name = PartLamp, Type = typeof(Ellipse))]
[TemplatePart(Name = PartGlow, Type = typeof(Ellipse))]
public sealed class SignalLight : Button
{
    private const string PartLamp = "PART_Lamp";
    private const string PartGlow = "PART_Glow";
    private static readonly Duration AnimationDuration = new(TimeSpan.FromMilliseconds(180));

    public static readonly DependencyProperty IsLitProperty = DependencyProperty.Register(
        nameof(IsLit), typeof(bool), typeof(SignalLight), new PropertyMetadata(false, (d, _) => ((SignalLight)d).UpdateVisual(animate: true)));

    public static readonly DependencyProperty LitColorProperty = DependencyProperty.Register(
        nameof(LitColor), typeof(Color), typeof(SignalLight), new PropertyMetadata(Colors.White, (d, _) => ((SignalLight)d).RebuildGlow()));

    public static readonly DependencyProperty AnimationsEnabledProperty = DependencyProperty.Register(
        nameof(AnimationsEnabled), typeof(bool), typeof(SignalLight), new PropertyMetadata(true));

    public static readonly DependencyProperty GlowEnabledProperty = DependencyProperty.Register(
        nameof(GlowEnabled), typeof(bool), typeof(SignalLight), new PropertyMetadata(true, (d, _) => ((SignalLight)d).UpdateVisual(animate: false)));

    private readonly SolidColorBrush _lampBrush = new(Palette.InactiveLight);
    private Ellipse? _lamp;
    private Ellipse? _glow;

    static SignalLight()
    {
        FocusableProperty.OverrideMetadata(typeof(SignalLight), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(SignalLight), new FrameworkPropertyMetadata(false));
    }

    public bool IsLit
    {
        get => (bool)GetValue(IsLitProperty);
        set => SetValue(IsLitProperty, value);
    }

    public Color LitColor
    {
        get => (Color)GetValue(LitColorProperty);
        set => SetValue(LitColorProperty, value);
    }

    public bool AnimationsEnabled
    {
        get => (bool)GetValue(AnimationsEnabledProperty);
        set => SetValue(AnimationsEnabledProperty, value);
    }

    public bool GlowEnabled
    {
        get => (bool)GetValue(GlowEnabledProperty);
        set => SetValue(GlowEnabledProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _lamp = GetTemplateChild(PartLamp) as Ellipse;
        _glow = GetTemplateChild(PartGlow) as Ellipse;
        if (_lamp is not null) _lamp.Fill = _lampBrush;
        RebuildGlow();
        UpdateVisual(animate: false);
    }

    private void RebuildGlow()
    {
        if (_glow is null) return;
        var c = LitColor;
        var brush = new RadialGradientBrush
        {
            GradientStops =
            {
                new GradientStop(Color.FromArgb(0x90, c.R, c.G, c.B), 0.45),
                new GradientStop(Color.FromArgb(0x30, c.R, c.G, c.B), 0.72),
                new GradientStop(Color.FromArgb(0x00, c.R, c.G, c.B), 1.0),
            },
        };
        brush.Freeze();
        _glow.Fill = brush;
        UpdateVisual(animate: false);
    }

    private void UpdateVisual(bool animate)
    {
        AutomationProperties.SetItemStatus(this, IsLit ? "Ativo" : "Inativo");
        if (_lamp is null) return;

        var targetColor = IsLit ? LitColor : Palette.InactiveLight;
        var targetGlow = IsLit && GlowEnabled ? 1.0 : 0.0;
        var useAnimation = animate && AnimationsEnabled && IsLoaded;

        // Base values are set first; animations use FillBehavior.Stop so no clock stays alive afterwards.
        var fromColor = _lampBrush.Color;
        _lampBrush.Color = targetColor;
        var fromGlow = _glow?.Opacity ?? 0;
        if (_glow is not null) _glow.Opacity = targetGlow;

        if (!useAnimation)
        {
            _lampBrush.BeginAnimation(SolidColorBrush.ColorProperty, null);
            _glow?.BeginAnimation(OpacityProperty, null);
            return;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        _lampBrush.BeginAnimation(SolidColorBrush.ColorProperty,
            new ColorAnimation(fromColor, targetColor, AnimationDuration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
        _glow?.BeginAnimation(OpacityProperty,
            new DoubleAnimation(fromGlow, targetGlow, AnimationDuration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
    }
}
