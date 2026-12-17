# Mudanças

## [Não lançado]

### Corrigido
- Soltar um atalho que já existe na pasta não copiava nem movia: era pulado com "Já existia" e a origem ficava na área de trabalho. Agora atalho com o mesmo nome substitui o da pasta e sai da origem. Arquivo ou pasta que vira atalho só substitui se apontar para o mesmo lugar; apontando para outro, entra como "x (2)". Não compilado nem testado no Windows.
- Atalho movido da área de trabalho para o ícone do widget só sumia de lá depois do F5: `File.Move` não avisa o Explorer. Agora `Native.ShellMoved` envia `SHChangeNotify` (apagado na origem, criado no destino, pasta atualizada). Não compilado nem testado no Windows.

### Alterado
- Barra de rolagem própria: fina (3 px em repouso, 6 px com o mouse em cima), arredondada, na cor do tema, sem setas.
- Saída animada ao fechar: a janela sobe 6 px e some em 100 ms (antes era um corte de um quadro, quase sem transição, contra ~420 ms da entrada). Fica sem clique desde o primeiro quadro. Respeita "animações" desligado no Windows. Não compilado nem testado no Windows.
- Clicar fora fecha o widget logo após soltar o botão (antes esperava 0,5 a 0,75 s por causa da checagem de arrasto). Soltar sobre a janela mantém a espera, para o arquivo arrastado não se perder. Não compilado nem testado no Windows.

### 2026-12-15 · 0.4.1
Não compilado nem aberto no Windows (checklist no STATE).

#### Adicionado
- Atalhos `.lnk` cujo destino não está do outro lado (HD externo desconectado, arquivo ou pasta apagados) deixam de aparecer na lista; voltam sozinhos quando o disco volta. Destino em rede (`\\servidor\...` ou unidade mapeada), sem caminho ou na nuvem do OneDrive continua aparecendo, para não travar nem baixar arquivo (D-14).
- `Reach.Gone` em `Core.cs` e 8 casos em `tests/Tests.cs`.

#### Corrigido (revisão antes de publicar)
- `Naming.SameContent` compara em blocos de 64 KB, em vez de ler os dois arquivos inteiros na memória.
- `Pins.Write` grava `.fixados.novo` e só então troca o antigo: uma falha no meio não perde os fixados.
- `Desinstalar` lista o que não conseguiu remover e só diz "Desinstalado" quando tudo saiu.
- 4 casos novos em `tests/Tests.cs` (38 no total).

#### Alterado (revisão antes de publicar)
- `src/agWidgetPasta.ps1` (0.3.1) foi para `legado/`, como já dizia RULES §3.
- README e ARCHITECTURE §8 descrevem com precisão o acesso ao Explorer (abre o processo com escrita, reserva e libera um buffer) e os limites de 64 bits.
- README ganhou o aviso de que a 0.4.x ainda não foi testada no Windows.
- `SECURITY.md` (reporte pelos avisos privados de segurança do GitHub).
- `Compilar.ps1` passa `/codepage:65001`: os `.cs` são UTF-8 sem BOM e têm acentos, e assim o csc não depende de adivinhar a codificação.
- Docs: cabeçalho do ARCHITECTURE e aviso do BUILD na 0.4.x; seções de BUILD e UX renumeradas sem saltos.

### 2026-12-15 · 0.4.0
Falta compilar e verificar no Windows (checklist no STATE). Foco: abrir mais rápido, tirando o PowerShell do caminho.

#### Alterado
- O widget passou de PowerShell para C# (WPF), compilado pelo `Instalar`/`Atualizar` com o csc do Windows (D-11). O ícone chama o `.exe` direto, sem `conhost`, `powershell.exe` nem `ExecutionPolicy Bypass`.
- Código dividido em `Core.cs` (lógica testável), `Native.cs`, `App.cs` e `Window.xaml`; a janela e o comportamento são os mesmos da 0.3.1.
- `Atualizar` passa para o `.exe` os ícones da área de trabalho que ainda chamavam o script e leva os ícones personalizados da pasta `PastaAtalhos`. `Desinstalar` limpa também os restos da versão PowerShell.
- WinForms deixou de ser carregado: cursor e área da tela vêm de chamadas diretas ao Windows.
- `app.manifest` declara DPI do sistema e execução sem administrador.
- A versão PowerShell 0.3.1 foi para `legado/` (só consulta).

#### Removido
- O cache `Native-*.dll`, o `-Precompile` e o aviso de abertura lenta: o `.exe` já nasce compilado.

#### Corrigido
- Renomear ou apagar um item fixado atualiza o `.fixados` (D-13).
- Erro não previsto na janela vira aviso em vez de fechar o programa.

#### Adicionado
- `src/Compilar.ps1`, `tests/Tests.cs` (26 casos sobre o `Core.cs`, rodados no Mono; antes eram em PowerShell) e, no `Verificar.ps1`, a compilação completa quando roda no Windows.

### 2026-12-14 · 0.3.1
Falta verificar no Windows (checklist no STATE). Foco: abrir mais rápido. Nada medido ainda.

#### Alterado
- A janela fica invisível até as linhas e os ícones da primeira tela estarem prontos, e então aparece já no tamanho final com a cascata (antes abria vazia, esperava e crescia). O que se digita nesse intervalo é mantido.
- Cascata: as animações são preparadas antes e iniciadas juntas (antes o tempo de criá-las comprimia a escada para ~0,1 s). 200 ms por linha, 20 ms entre linhas; só as 11 primeiras linhas visíveis animam.
- Animação de entrada mantida como na 0.3.0 (a versão sem animação foi testada e não mudou o tempo). Carregamento em dois tempos: as linhas da primeira tela já têm ícone e marcador de pasta (`›`) quando a cascata começa (até 150 ms); o resto vem depois da cascata, fora da vista.
- `Instalar` e `Atualizar` geram o cache do C# (`Native-*.dll`); DLLs antigas são apagadas.
- Ícones sem miniatura, em 48 px.
- Linhas criadas sem `New-Object`; `Move-Selection` sem pipeline.
- Atalho `.lnk` só na nuvem (OneDrive) não é lido na abertura.

#### Adicionado
- Aviso na janela quando o cache do C# não pôde ser gravado (cada abertura recompilaria).
- `AGW_TRACE=1` grava os tempos em `%TEMP%\agw-trace.txt`.

### 2026-12-14 · 0.3.0
Falta verificar no Windows (checklist no STATE).

#### Adicionado
- `LICENSE` (D-08).
- Instruções de exclusão no antivírus no README (D-10).
- Migração da instalação antiga no `Atualizar` e no `Desinstalar`.

#### Alterado
- Nome do projeto e do programa instalado (D-09).

### 2026-12-14 · 0.2.0
Falta verificar no Windows (checklist no STATE).

#### Adicionado
- Barra de pesquisa visível, que filtra e acha no meio do nome.
- Arrastar arquivos para a janela aberta.
- Número da versão no `Atualizar`.
- `tests/Verificar.ps1` e documentação.

#### Alterado
- Scripts em `src/` (D-06).
- Animação de entrada mais curta.
- Voltar de uma pasta a deixa marcada.

#### Corrigido
- Backspace apaga a busca em vez de voltar de pasta.
- Apagar pede confirmação.
- Arquivos de mesmo nome viram `nome (2)`; `.env` mantém o nome.
- `Instalar` não diz "Pronto" depois de erro.
- Janela não sai da tela ao crescer.
- Pasta sumida é avisada em vez de recriada.
- Home, End, Page Up, Page Down e Enter em "Abrir no Explorador".
- Atalho para rede desligada não é sondado na abertura.
