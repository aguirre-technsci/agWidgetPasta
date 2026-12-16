# Arquitetura

Status em 2026-12-15: versão 0.4.1 codificada; não compilada nem executada no Windows. Verificado aqui: Core.cs compilado e testado em Mono; App.cs conferido contra um stub do WPF (só nomes e tipos).

## 1. Ambiente alvo
| Item | Valor |
|---|---|
| Sistema | Windows 10 (1809+) ou 11 [PREMISSA] |
| Runtime | .NET Framework 4.x e WPF (vêm no Windows); o csc.exe do .NET Framework compila o programa na instalação |
| Permissão | usuário comum |

## 2. Visão geral
```
ícone (.lnk) -> agWidgetPasta.exe -> janela WPF -> abre o item
```

## 3. Componentes
| Arquivo (`src/`) | Função | Depende de |
|---|---|---|
| Core.cs | lógica sem tela: linha de comando, nomes de atalho, busca, itens fixados, ordem da lista | só o .NET |
| Native.cs | posição do ícone, ícones do Explorer, mouse, monitor, atalhos `.lnk` | API do Windows, WScript.Shell |
| App.cs, Window.xaml | a janela e as ações | WPF, Core, Native |
| app.manifest | declara DPI do sistema e execução sem administrador | |
| Compilar.ps1 | compila os `.cs` em `agWidgetPasta.exe` com o csc do Windows | .NET Framework 4 |
| Instalar.ps1 | compila e cria o ícone | Compilar.ps1 |
| Atualizar.ps1 | recompila e migra ícones da versão PowerShell | Compilar.ps1 |
| Icone.ps1 | troca o ícone de um widget | ícones criados pelo Instalar |
| Desinstalar.ps1 | remove ícones e programa (inclui restos da versão PowerShell) | idem |

Fronteira: os scripts não mexem nas pastas de atalhos do usuário.

## 4. Layout
`*.cmd` na raiz, `src/` código e scripts, `tests/` verificação, `docs/` contexto, `legado/` a versão PowerShell 0.3.1 (`legado/agWidgetPasta.ps1`, só consulta).

## 5. Dados
| Dado | Onde |
|---|---|
| Programa instalado | `%LOCALAPPDATA%\agWidgetPasta\agWidgetPasta.exe` |
| Ícones escolhidos | `%LOCALAPPDATA%\agWidgetPasta\icones\` |
| Itens fixados | `.fixados` (oculto) em cada pasta |

Não há cache em disco: o `.exe` já nasce compilado.

## 6. Interface de linha de comando
`agWidgetPasta.exe -Folder <pasta> -Name <nome> [arquivos soltos no ícone]`
Variável `AGW_TRACE=1`: grava os tempos de abertura em `%TEMP%\agw-trace.txt`.

## 7. Erros
| Situação | Comportamento |
|---|---|
| pasta não existe ou sem acesso | avisa na janela; não cria outra |
| item não abre, não renomeia ou não apaga | avisa na janela |
| ícone não localizado | abre no cursor e avisa |
| instalação ou compilação falha | para no primeiro erro e mostra a mensagem do compilador |
| erro não previsto na janela | aviso na janela, sem fechar |
| erro ao abrir | caixa de mensagem com o erro (o programa não tem console) |

## 8. Parte de maior risco (não verificada no Windows)
- Posição ao lado do ícone: pergunta à lista de ícones do Explorer (`Native.IconRect`): abre o `explorer.exe` com permissão de leitura e escrita de memória, reserva um buffer nele (`VirtualAllocEx`), grava e lê nesse buffer (`WriteProcessMemory`, `ReadProcessMemory`) e o libera. Os deslocamentos da estrutura `LVITEM` valem para Windows de 64 bits; em 32 bits o ícone não é achado e a janela abre no cursor. Antivírus pode desconfiar de um `.exe` sem assinatura que faz isso.
- Compilação na instalação: depende do csc.exe e das DLLs do WPF do Windows; o código foi conferido só contra um stub, então o primeiro erro de compilação real aparece no `Instalar`.
- Manifesto DPI do sistema: posição certa em um monitor ou em vários com a mesma escala; escalas diferentes entre monitores não tratadas.
- Arrastar para a janela: ao perder o foco com o botão apertado, um temporizador (20 ms) espera soltar. Soltou fora da janela: fecha na hora; soltou sobre ela: espera ~240 ms para o Drop chegar.

## 9. Testes
`tests/Verificar.ps1` confere sintaxe dos scripts, XAML, manifesto, compila e roda `tests/Tests.cs` (Core.cs) e, no Windows, faz a compilação completa; fora dele confere o App.cs contra `tests/stub-wpf.cs`. Tela, mouse, COM e Lixeira: checklist no STATE.

## 10. Decisões
| ID | Decisão | Motivo |
|---|---|---|
| D-01 | busca filtra e acha no meio do nome, priorizando o começo | achar sem saber como o nome começa |
| D-02 | Backspace e Delete editam a busca quando há texto | evitar apagar atalho sem querer |
| D-03 | confirmação nativa antes de apagar | os itens podem ser arquivos reais |
| D-04 | arrastar para a janela copia | não tirar nada da origem |
| D-05 | manter o encaixe ao lado do ícone | é o comportamento atual |
| D-06 | scripts em `src/`, `.cmd` na raiz | dois cliques continuam à vista |
| D-08 | licença MIT | escolha do autor |
| D-09 | nome agWidgetPasta; `Atualizar` migra a instalação antiga | escolha do autor, sem quebrar ícones existentes |
| D-10 | antivírus: documentar a exclusão no README, sem mudar o encaixe | escolha do autor |
| D-11 | widget em C# (WPF) compilado na instalação pelo csc do Windows, no lugar de PowerShell | o PowerShell e o antivírus no script eram o piso de ~2 s; Rust descartado pelo autor |
| D-12 | manter WPF e o mesmo visual | custo menor que refazer a interface; WinForms perderia cantos e animação |
| D-13 | fixados acompanham renomear e apagar | o `.fixados` acumulava nomes antigos |
| D-14 | atalho `.lnk` com destino ausente fica fora da lista; rede, sem caminho e nuvem do OneDrive não são testados | HD externo desconectado deixava linhas mortas; testar rede caída travaria a abertura |

## 11. Fora de escopo
Ver RULES §2.
