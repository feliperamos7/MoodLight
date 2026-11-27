<img src="docs/icon.png" alt="" width="96" align="right">

# MoodLight — Semáforo Emocional

*[English below](#english)*

Overlay discreto para Windows 11 que ajuda a reconhecer e registrar o próprio estado emocional
durante o expediente: **verde** (estou bem), **amarelo** (em alerta), **vermelho** (emoções intensas).
Tudo roda localmente, sem rede, sem telemetria.

> Status: **Fase 1 (MVP) concluída**. Os registros em SQLite (Fase 2), o histórico/dashboard (Fase 3)
> e a janela de configurações/distribuição (Fase 4) ainda não foram implementados.

## Instalar (usuário final)
Baixe `MoodLight.exe` na página de **Releases** do repositório e execute. Não precisa instalar
o .NET nem ter permissão de administrador (Windows 10/11 x64). Como o executável não é assinado, o SmartScreen
pode mostrar "O Windows protegeu o computador": clique em *Mais informações → Executar assim mesmo*.
Os dados ficam só na sua máquina, em `%LOCALAPPDATA%\MoodLight`.

## Gerar o executável
```powershell
.\build.ps1 -Publish              # → publish\MoodLight.exe (~126 MB, self-contained)
```

## Executar (desenvolvimento)
```powershell
.\build.ps1                       # compila em Release e roda os testes
.\src\MoodLight.App\bin\Release\net10.0-windows\MoodLight.exe
```
Requer o SDK do .NET 10 (local em `.\.dotnet` ou instalado no sistema). Veja [docs/DECISIONS.md](docs/DECISIONS.md).

## Uso
| Ação | Como |
|---|---|
| Mudar estado | clicar na luz · menu da bandeja · Ctrl+Alt+Shift+1 (verde) / 2 (amarelo) / 3 (vermelho) / 4 (neutro) |
| Mover | arrastar o semáforo (quando não bloqueado) |
| Exibir/ocultar | Ctrl+Alt+Shift+H · bandeja |
| Bloquear posição | Ctrl+Alt+Shift+L · bandeja |
| Click-through | Ctrl+Alt+Shift+T · bandeja |
| Menu | botão direito no semáforo ou clique no ícone da bandeja |
| Encerrar | bandeja → Encerrar aplicativo |

Os atalhos podem ser alterados em `%LOCALAPPDATA%\MoodLight\settings.json` (a interface de
configuração vem na Fase 4).

## Documentação
- [Arquitetura](docs/ARCHITECTURE.md)
- [Decisões técnicas](docs/DECISIONS.md)

---

## English

MoodLight (Emotional Traffic Light) is a small, unobtrusive overlay for Windows that helps you notice and track
how you're feeling throughout the workday. Everything runs locally: no network, no telemetry.

### How to use
1. Download `MoodLight.exe` from the **Releases** page and run it. No installation, admin rights or .NET
   required (Windows 10/11 x64).
2. A small traffic light appears on your screen. Click a light, or use a hotkey, to set your current state:
   - 🟢 **Green**: I'm okay
   - 🟡 **Yellow**: I'm on alert
   - 🔴 **Red**: I'm feeling intense emotions
   - ⚪ **Neutral**: no state set
3. Drag the overlay wherever you like. It remembers its position the next time you open it.
4. Right-click the traffic light, or click the tray icon (next to the clock), for more options, including
   **Exit**.

### Hotkeys
| Action | Shortcut |
|---|---|
| Green / Yellow / Red / Neutral | Ctrl+Alt+Shift+1 / 2 / 3 / 4 |
| Show / hide overlay | Ctrl+Alt+Shift+H |
| Lock position | Ctrl+Alt+Shift+L |
| Click-through (clicks pass through the overlay) | Ctrl+Alt+Shift+T |

Hotkeys can be changed in `%LOCALAPPDATA%\MoodLight\settings.json`.

### Privacy
Everything stays on your computer, in `%LOCALAPPDATA%\MoodLight`. Nothing is sent anywhere.

### Notes
Windows SmartScreen may show a warning the first time you run the app, because the executable is not
code-signed. Click **More info → Run anyway**.
