# MoodLight — Semáforo Emocional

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
