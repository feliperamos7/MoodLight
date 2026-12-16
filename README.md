<img src="docs/icon.png" alt="" width="96" align="right">

# MoodLight — Semáforo Emocional

**Português** | [English](README.en.md)

Um semáforo discreto que fica na tela do Windows e ajuda você a perceber como está se sentindo durante
o expediente. Tudo roda no seu computador: sem rede e sem telemetria.

### [⬇ Baixar o MoodLight.exe](https://github.com/feliperamos7/MoodLight/releases/latest/download/MoodLight.exe)

Windows 10/11 de 64 bits · ~126 MB · [todas as versões](https://github.com/feliperamos7/MoodLight/releases)

## Como usar
1. Baixe o `MoodLight.exe` e abra. Não precisa instalar nada nem ter permissão de administrador.
2. Um pequeno semáforo aparece na tela. Clique em uma luz para indicar como você está:
   - 🟢 **Verde**: estou bem
   - 🟡 **Amarelo**: estou em alerta
   - 🔴 **Vermelho**: estou com emoções intensas
   - ⚪ **Neutro**: nenhum estado definido (pelo menu ou atalho)
3. Arraste o semáforo para onde preferir. Ele lembra a posição na próxima vez que você abrir.
4. Para ver mais opções, clique com o botão direito no semáforo ou clique no ícone da bandeja, perto do
   relógio. Para fechar, escolha **Encerrar aplicativo** no menu da bandeja.

> **O Windows mostrou um alerta?** O executável ainda não é assinado, então o SmartScreen pode exibir
> "O Windows protegeu o computador". Se você baixou o arquivo desta página, clique em
> **Mais informações → Executar assim mesmo**.

## Atalhos
| Ação | Atalho |
|---|---|
| Verde / Amarelo / Vermelho / Neutro | Ctrl+Alt+Shift+1 / 2 / 3 / 4 |
| Exibir ou ocultar o semáforo | Ctrl+Alt+Shift+H |
| Bloquear ou desbloquear a posição | Ctrl+Alt+Shift+L |
| Click-through (os cliques atravessam o semáforo) | Ctrl+Alt+Shift+T |

Para trocar os atalhos, edite `%LOCALAPPDATA%\MoodLight\settings.json`.

## Privacidade
Seus dados ficam só no seu computador, em `%LOCALAPPDATA%\MoodLight`. Nada é enviado para fora.

## Status do projeto
- [x] **Fase 1**: semáforo na tela, menu da bandeja e atalhos
- [ ] **Fase 2**: registro dos estados ao longo do tempo
- [ ] **Fase 3**: histórico e painel
- [ ] **Fase 4**: janela de configurações e distribuição

## Desenvolvimento
Requer o SDK do .NET 10, instalado no sistema ou em `.\.dotnet`.

```powershell
# Compila em Release e roda os testes
.\build.ps1

# Executa o app compilado
.\src\MoodLight.App\bin\Release\net10.0-windows\MoodLight.exe

# Gera o executável único em publish\MoodLight.exe
.\build.ps1 -Publish
```

Documentação: [Arquitetura](docs/ARCHITECTURE.md) · [Decisões técnicas](docs/DECISIONS.md)

## Política de assinatura de código (Code signing policy)
**Situação atual:** os executáveis ainda **não são assinados**. O projeto pretende solicitar a assinatura
gratuita para código aberto oferecida pelo [SignPath.io](https://about.signpath.io/), com certificado da
[SignPath Foundation](https://signpath.org/). Esta seção será atualizada se o pedido for aprovado.

- **Autor e revisor:** [Felipe Ramos](https://github.com/feliperamos7)
- **Aprovador das versões assinadas:** [Felipe Ramos](https://github.com/feliperamos7)
- **Origem:** só serão assinados executáveis gerados pelo GitHub Actions a partir do código deste repositório.
- **Privacidade:** este programa não transfere nenhuma informação para outros sistemas em rede.

## Licença
Distribuído sob a [licença MIT](LICENSE).
