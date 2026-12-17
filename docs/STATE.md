# Estado

Atualizar a cada entrega. Última atualização: 2026-12-15 (0.4.1).

## Resumo
0.4.0: o widget foi reescrito de PowerShell para C# (WPF) compilado pelo `Instalar` (D-11). Verificado sem Windows: a lógica (`Core.cs`) compila e passa nos testes em Mono; `App.cs` e `Native.cs` compilam contra um stub do WPF. Nada foi compilado nem aberto no Windows. Meta: abrir bem abaixo dos ~2 s do PowerShell (estimativa 0,4 a 0,8 s, não medida).

## Próximos passos
1. Rodar o `Instalar` ou `Atualizar` no Windows. Se o csc reclamar, o erro mostra arquivo e linha.
2. Passar o checklist abaixo.
3. Medir com `AGW_TRACE=1` (BUILD §4) e comparar com os ~2 s.
4. Pasta com centenas de itens: as linhas ainda são criadas todas de uma vez.
5. `IconRect` varre a lista inteira do Explorer; `LVM_HITTEST` no cursor seria 1 consulta. Só vale se o trace mostrar custo.
6. Pasta fixada mostra `›` no lugar do `•` (o marcador de pasta sobrescreve o de fixado).
7. Monitores com escalas diferentes: posição ao lado do ícone pode errar (ARCHITECTURE §8).
8. 0.4.1: `UpdateList` lê o destino de cada `.lnk` antes de criar as linhas, e `LoadIcon` lê de novo. Se o trace mostrar custo, guardar o destino em um dicionário e reaproveitar.

## Decisões em aberto
| ID | Pergunta | Quando decidir |
|---|---|---|
| A-01 | Qual licença? | Decidida (D-08) |
| A-02 | Nome do projeto: PastaAtalhos ou WidgetPasta? | Decidida (D-09) |
| A-03 | Abrir ao lado do mouse, sem ler a memória do Explorer? | Decidida (D-10) |

## Checklist manual (Windows)
- [ ] `Instalar.cmd` compila sem erro e cria o ícone; o ícone abre a janela
- [ ] Soltar um atalho que já existe na pasta (mesmo nome): ele substitui o da pasta e some da origem, sem aviso de "já existia"
- [ ] Barra de rolagem fina (3 px) e arredondada, sem setas; com o mouse em cima engrossa para 6 px e clareia
- [ ] Soltar um atalho da área de trabalho no ícone do widget: o atalho some de lá na hora, sem F5
- [ ] `tests\Verificar.ps1` termina em "Tudo certo", incluindo "compilação completa"
- [ ] Abertura medida com `AGW_TRACE=1`, comparada com ~2 s
- [ ] Na abertura, as linhas entram já com ícone; numa pasta grande, o `›` e os ícones fora da tela chegam sem travar a cascata
- [ ] Digitar logo ao clicar no ícone: o texto aparece e filtra quando a janela surge
- [ ] A janela surge no tamanho final (sem painel vazio que cresce) e a escada é visível, de cima para baixo
- [ ] Posição ao lado do ícone certa (escala 100% e acima); se não achar o ícone, abre no cursor e avisa
- [ ] Digitar "po", apagar, digitar outra coisa
- [ ] Delete e menu "Lixeira": pergunta antes, "Não" não apaga, widget continua aberto
- [ ] Clicar fora fecha logo ao soltar o botão (sem atraso perceptível)
- [ ] Ao fechar (clique fora, Esc, Enter), a janela sobe e some em ~100 ms; com animações desligadas no Windows, fecha seco
- [ ] Arrastar um arquivo do Explorador para a janela copia o atalho (e clicar fora ainda fecha)
- [ ] Soltar arquivos no ícone adiciona (atalhos `.lnk` são movidos)
- [ ] Entrar em pasta grande perto do rodapé: janela não sai da tela
- [ ] Voltar deixa a pasta marcada
- [ ] Home, End, Page Up, Page Down e Tab até "Abrir no Explorador"
- [ ] Atalho para um HD externo: com o disco desconectado a linha some; ao reconectar e reabrir, volta. Com todos ausentes, aparece o aviso na barra
- [ ] Colar dois arquivos de mesmo nome e extensões diferentes
- [ ] Renomear e fixar; renomear um fixado mantém o fixo
- [ ] `Atualizar` sobre a instalação PowerShell: ícones passam a abrir o `.exe`, inclusive com ícone personalizado
- [ ] Icone, Desinstalar
- [ ] Com a exclusão do README, o antivírus não bloqueia
