using MoodLight.App.Services;
using MoodLight.Core.Models;
using MoodLight.Core.Settings;

namespace MoodLight.App.Resources;

/// <summary>All user-facing text (pt-BR), kept neutral and non-judgmental.</summary>
internal static class Strings
{
    public const string AppName = "Semáforo Emocional";

    public static string StateLabel(EmotionalState state) => state switch
    {
        EmotionalState.Green => "Verde",
        EmotionalState.Yellow => "Amarelo",
        EmotionalState.Red => "Vermelho",
        _ => "Neutro",
    };

    /// <summary>Text used by tooltips and screen readers for each light.</summary>
    public static string StateDescription(EmotionalState state) => state switch
    {
        EmotionalState.Green => "Verde — estou bem",
        EmotionalState.Yellow => "Amarelo — estou em alerta",
        EmotionalState.Red => "Vermelho — estou com emoções intensas",
        _ => "Estado neutro — nenhum estado registrado",
    };

    public static string TrayMenuState(EmotionalState state) => state switch
    {
        EmotionalState.Green => "Estou bem — Verde",
        EmotionalState.Yellow => "Estou em alerta — Amarelo",
        EmotionalState.Red => "Estou com emoções intensas — Vermelho",
        _ => "Estado neutro",
    };

    public static string TrayTooltip(EmotionalState state) =>
        state == EmotionalState.Neutral
            ? $"{AppName} — nenhum estado registrado"
            : $"{AppName} — {StateDescription(state)}";

    public const string ShowOverlay = "Exibir semáforo";
    public const string HideOverlay = "Ocultar semáforo";
    public const string LockPosition = "Bloquear posição";
    public const string ClickThrough = "Click-through (cliques atravessam o semáforo)";
    public const string ResetPosition = "Restaurar posição padrão";
    public const string Exit = "Encerrar aplicativo";

    public static string ActionLabel(HotkeyAction action) => action switch
    {
        HotkeyAction.SetGreen => "Estado verde",
        HotkeyAction.SetYellow => "Estado amarelo",
        HotkeyAction.SetRed => "Estado vermelho",
        HotkeyAction.SetNeutral => "Estado neutro",
        HotkeyAction.ToggleOverlay => "Exibir/ocultar semáforo",
        HotkeyAction.TogglePositionLock => "Bloquear/desbloquear posição",
        HotkeyAction.ToggleClickThrough => "Ativar/desativar click-through",
        _ => action.ToString(),
    };

    public const string HotkeyConflictTitle = "Alguns atalhos não estão disponíveis";

    public static string HotkeyConflictMessage(IEnumerable<HotkeyFailure> failures) =>
        string.Join("; ", failures.Select(f => f.Reason switch
        {
            HotkeyFailureReason.InvalidGesture => $"{ActionLabel(f.Action)}: combinação inválida ({f.GestureText})",
            HotkeyFailureReason.DuplicateInApp => $"{ActionLabel(f.Action)}: {f.GestureText} já usado por outra ação",
            _ => $"{ActionLabel(f.Action)}: {f.GestureText} já está em uso por outro programa",
        })) + ". As demais funções continuam disponíveis pela bandeja.";
}
