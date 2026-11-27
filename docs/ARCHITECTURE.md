# Arquitetura

```
MoodLight.slnx
├─ src/MoodLight.Core      (net10.0, sem dependências de UI)
│  ├─ Models/          EmotionalState, ChangeSource
│  ├─ Services/        EmotionalStateService (fonte única do estado atual; ignora repetições)
│  ├─ Settings/        AppSettings, SettingsService (JSON), HotkeyGesture, HotkeyConfiguration
│  └─ Infrastructure/  AppPaths (%LOCALAPPDATA%\MoodLight)
├─ src/MoodLight.App       (net10.0-windows, WPF)
│  ├─ App.xaml(.cs)    raiz de composição, instância única, tratamento de exceções
│  ├─ Views/           OverlayWindow (janela flutuante, arraste, no-activate, click-through)
│  ├─ ViewModels/      OverlayViewModel (estado visual, tamanho, opacidade, orientação)
│  ├─ Controls/        SignalLight (luz vetorial com animação curta só na transição)
│  ├─ Services/        OverlayController, HotkeyService, TrayIconService, TrayIconRenderer, AppCoordinator
│  ├─ Infrastructure/  MessageWindow (HWND oculto), SingleInstanceGuard, TechnicalLog
│  ├─ Interop/         NativeMethods (todas as declarações Win32)
│  └─ Resources/       Palette, Strings (todos os textos pt-BR)
└─ tests/MoodLight.Tests   (xUnit, testa o Core)
```

## Fluxo de uma mudança de estado

```
Clique no overlay ─┐
Atalho global ─────┼─► EmotionalStateService.TrySetState(state, source)
Menu da bandeja ───┘        │ (ignora se já é o estado atual)
                            ▼
                    evento StateChanged(prev, current, source, utc)
                     ├─► OverlayViewModel → SignalLight anima 180 ms e para
                     ├─► AppCoordinator → ícone/tooltip da bandeja
                     └─► (Fase 2) gravação SQLite + sessões
```

## Princípios
- **Orientado a eventos**: nenhum timer periódico, polling ou loop de renderização. Os únicos timers são o
  debounce das preferências (one-shot) e as animações de 180 ms.
- **Thread única de UI**: overlay, atalhos (`WM_HOTKEY`) e bandeja chegam pelo dispatcher, então o estado não
  precisa de locks. E/S de arquivo acontece fora da UI (timer do debounce).
- **Win32 isolado**: P/Invoke apenas em `Interop/NativeMethods.cs`, usado por `Views`, `Services` e `Infrastructure` do App.
