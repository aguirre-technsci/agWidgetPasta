# Como rodar

Aviso: nas versões 0.4.x o C# foi verificado só em Mono (Core.cs) e contra um stub do WPF (App.cs). Compilar de verdade e abrir a janela só acontecem no Windows.

## 1. Pré-requisitos
Windows 10 ou 11 com .NET Framework 4.x (já vem). O compilador é o `csc.exe` em `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`.

## 2. Instalar
`Instalar.cmd`: escolher a pasta e o nome; ele compila o programa (alguns segundos) e cria o ícone.
Atualizar: `Atualizar.cmd` mostra as duas versões, recompila e passa para o `.exe` os ícones criados pela versão PowerShell.

## 3. Compilar e rodar sem instalar
`powershell -File src\Compilar.ps1 -Destino %TEMP%\agw`
`%TEMP%\agw\agWidgetPasta.exe -Folder C:\MinhaPasta -Name Teste`
Erro de compilação: a mensagem do csc aparece no terminal com arquivo e linha.

## 4. Desempenho
Antes: quase 2 s no PowerShell (medido pelo autor na 0.3.x). Para medir a 0.4.x: `set AGW_TRACE=1` no terminal, rodar o `.exe` do §3 nesse mesmo terminal (o ícone da área de trabalho não herda a variável) e ler `%TEMP%\agw-trace.txt`. A primeira linha diz quanto o processo levou para iniciar; as outras, o tempo de cada etapa. Testar com pasta de 20 e de 500 itens.

## 5. Testes
`powershell -ExecutionPolicy Bypass -File tests\Verificar.ps1`
No Windows inclui a compilação completa. Fora do Windows (com `mcs`/`mono`) confere o `App.cs` contra `tests/stub-wpf.cs`, um stub mínimo do WPF escrito de memória: pega erro de nome e de tipo, mas já deixou passar um `using` errado (o stub estava errado igual ao código) e só a compilação no Windows vale de verdade. Não prova nada sobre a janela, o mouse, os atalhos reais ou a Lixeira.

## 6. Problemas comuns
| Sintoma | Causa provável |
|---|---|
| `Instalar` mostra "Falha ao compilar" | erro no código (mande a mensagem) ou antivírus bloqueando a pasta |
| "Feche o widget aberto" | o `.exe` está em uso: feche o widget e rode de novo |
| "Não localizei o ícone" | widget aberto fora da área de trabalho, ou ícones ocultos |
| "Pasta não encontrada" | pasta movida, ou unidade desconectada |
| o ícone não abre nada | programa removido ou bloqueado pelo antivírus |
