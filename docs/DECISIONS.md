# Decisões técnicas

Registro das decisões relevantes, com o motivo. Datas em 2026-11-27 salvo indicação.

## D1 — SDK do .NET local ao projeto
A máquina tinha apenas runtimes (.NET 10.0.15), sem SDK. Por escolha do usuário, o SDK 10.0.404 foi
instalado com o script oficial `dotnet-install.ps1` em `.\.dotnet` (sem admin, sem PATH, sem alterar o sistema).
Para remover: apagar a pasta `.dotnet`. O `build.ps1` usa esse SDK quando existir, senão o `dotnet` global.

## D2 — Dois projetos + testes
- `MoodLight.Core` (`net10.0`, sem WPF): modelos, estado emocional, preferências, atalhos (parsing/validação).
  Tudo o que é regra de negócio fica aqui para ser testável sem UI.
- `MoodLight.App` (`net10.0-windows`, WPF): overlay, bandeja, atalhos globais, interop Win32.
- `MoodLight.Tests` (xUnit): testa o Core.

## D3 — Composição manual em vez de container de DI
O grafo de objetos tem menos de 10 serviços. As dependências são injetadas por construtor e montadas em
`App.OnStartup`. Um container não simplificaria nada e aumentaria o tempo de inicialização.

## D4 — Renderização por software no processo inteiro
Medido em Release, com o overlay visível e ocioso:

| Modo | Memória privada | CPU ocioso |
|---|---|---|
| Hardware (padrão do WPF) | ~122 MB | 0 ms / 5 s |
| `RenderMode.SoftwareOnly` só na janela | ~109 MB | 0 ms / 5 s |
| `RenderOptions.ProcessRenderMode = SoftwareOnly` | **~62 MB** | 0 ms / 5 s |

O WPF inicializa o Direct3D no processo mesmo sem renderizar. Para um overlay de 64×136 px e janelas 2D
simples, o rasterizador de software é suficiente e sem diferença visível. Se o dashboard (Fase 3) mostrar
lentidão real, a decisão será revista.

## D5 — Overlay que nunca rouba o foco
- `ShowActivated=False` + `WS_EX_NOACTIVATE` + resposta `MA_NOACTIVATE` a `WM_MOUSEACTIVATE`.
- `WS_EX_TOOLWINDOW` (e sem `WS_EX_APPWINDOW`): fora da barra de tarefas e do Alt+Tab.
- As luzes são `Button` (para acessibilidade/UI Automation), mas `Focusable=False`.
- O arraste é feito manualmente em **pixels físicos** (`GetCursorPos` + `SetWindowPos(SWP_NOACTIVATE)`) em vez de
  `DragMove()`, que passa pelo loop modal de movimento do Windows e se comporta mal em janelas não ativáveis.
  Clique e arraste são diferenciados pelo limiar padrão do sistema (`MinimumHorizontalDragDistance`).

## D6 — Posição salva em pixels físicos
Com DPI Per-Monitor V2 (`app.manifest`), coordenadas de tela físicas são únicas em todos os monitores, inclusive
com escalas diferentes. A posição é validada ao iniciar (`MonitorFromPoint`) e ao mudar a configuração de vídeo
(`WM_DISPLAYCHANGE`). Se o monitor não existir mais, o overlay volta à borda direita do monitor principal.

## D7 — Modos de interação como duas flags
`IsPositionLocked` e `IsClickThrough` são independentes e persistidos. Modo interativo = nenhuma das duas.
Bloqueado = só a primeira. Click-through = `WS_EX_TRANSPARENT` (os cliques atravessam por completo). Nesse modo o
estado muda pelos atalhos ou pela bandeja, e o modo é desligado por **Ctrl+Alt+Shift+T** ou pelo menu da bandeja.
O atalho Ctrl+Alt+Shift+T não constava na lista sugerida e foi adicionado para garantir a saída do click-through.

## D8 — Atalhos globais só com `RegisterHotKey`
Não há hook de teclado: o Windows entrega apenas `WM_HOTKEY` das combinações registradas. `MOD_NOREPEAT` evita
repetição ao segurar a tecla. Combinações sem Ctrl/Alt/Win são rejeitadas, porque bloqueariam a digitação
normal. Duplicatas internas são detectadas antes do registro. Combinações usadas por outro programa são
informadas uma única vez por um balão silencioso da bandeja. As preferências ficam em texto legível (`"Ctrl+Alt+Shift+1"`).
Os padrões usam **Ctrl+Alt+Shift**: no teclado ABNT2, Ctrl+Alt equivale a AltGr, e Ctrl+Alt+1..4 impediria
digitar ¹ ² ³ £ em qualquer programa enquanto o app estivesse aberto.

## D9 — Bandeja nativa (`Shell_NotifyIcon`) em vez de WinForms `NotifyIcon`
Evita carregar o WinForms inteiro (memória e tempo de inicialização). O menu é nativo (`TrackPopupMenuEx`), que
fecha corretamente ao clicar fora e não custa nada enquanto oculto. O ícone é desenhado em vetor (WPF), convertido
em `HICON` e cacheado por estado. A mensagem `TaskbarCreated` é tratada, então o ícone volta se o Explorer reiniciar.
Clique direito no overlay abre o mesmo menu.

## D10 — Instância única
`Mutex` nomeado na sessão (`Local\...`). Uma segunda execução sinaliza um `EventWaitHandle`, e a primeira instância
exibe o overlay. A espera usa `RegisterWaitForSingleObject`, sem polling.

## D11 — Preferências em JSON com gravação atômica e debounce
`System.Text.Json` com source generator (sem reflexão na inicialização). Cada mudança tira um instantâneo e grava
500 ms depois (sliders não geram dezenas de escritas). A gravação usa arquivo temporário + `File.Move`, então uma
queda não corrompe o arquivo. Um arquivo corrompido é preservado como `*.corrupt`, e o app volta aos padrões com aviso.

## D12 — Sempre inicia em estado neutro
Abrir o app conta como retomada após interrupção, então o estado não é restaurado: o app não assume como o usuário está.

## D14 — Distribuição: arquivo único self-contained, sem compressão
`.\build.ps1 -Publish` gera `publish\MoodLight.exe` (win-x64, inclui o runtime e as DLLs nativas do WPF).
Medido em Release:

| Variante | Tamanho | Memória privada | Inicialização |
|---|---|---|---|
| Sem compressão | 125,6 MB | **62,6 MB** | ~0,5 s |
| `EnableCompressionInSingleFile` | 58,9 MB | 118,4 MB | ~0,6 s |

A compressão descompacta os assemblies para a memória e dobra o consumo, então foi descartada.
O executável **não vai para o git**: passa do limite de 100 MB por arquivo do GitHub. Ele é anexado a um
GitHub Release, que aceita até 2 GB por arquivo. O executável não é assinado, então o SmartScreen avisa na primeira execução.

## D13 — Log técnico mínimo
`logs\errors.log` recebe apenas exceções (tipo, mensagem, stack), com rotação em 512 KB. Nunca recebe estados,
observações ou qualquer texto do usuário.
