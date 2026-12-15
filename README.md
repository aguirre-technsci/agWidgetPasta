# agWidgetPasta

Widget para Windows: um ícone na área de trabalho abre uma lista dos atalhos de uma pasta, com busca.

> Se o `Instalar` falhar, a mensagem do compilador mostra o arquivo e a linha: abra uma issue com ela.

Para instalar, dê dois cliques em `Instalar.cmd` (ele compila o programa; precisa do .NET Framework 4, que já vem no Windows 10 e 11). Para atualizar, `Atualizar.cmd`.
Trocar o ícone: `Icone.cmd`. Remover: `Desinstalar.cmd` (suas pastas ficam).

## Antivírus: adicione uma exclusão

O `Instalar` compila o programa na sua máquina e gera um `.exe` sem assinatura digital. Para descobrir onde o ícone está na área de trabalho, o programa pergunta à lista de ícones do Explorer: abre o processo `explorer.exe` com permissão de leitura e escrita de memória, reserva nele um pequeno buffer, lê a resposta e libera o buffer em seguida (`Native.IconRect`, em `src/Native.cs`). Nada mais do Explorer é alterado. É a técnica comum para ler itens de uma lista de outro programa, mas se parece com o que alguns vírus fazem. Um antivírus pode estranhar esse conjunto com o `.exe` sem assinatura. Para garantir que funcione, exclua a pasta onde ele é instalado.

No Microsoft Defender (exige administrador):

1. Abra **Segurança do Windows** e entre em **Proteção contra vírus e ameaças**.
2. Clique em **Gerenciar configurações** e depois em **Adicionar ou remover exclusões**.
3. Clique em **Adicionar uma exclusão**, escolha **Pasta** e informe `%LOCALAPPDATA%\agWidgetPasta` (rode o `Instalar.cmd` antes, para a pasta existir).

Em outro antivírus, procure por "exclusões" ou "exceções" e use a mesma pasta. Se ele bloquear já na instalação (a compilação), exclua também a pasta onde você extraiu o projeto.

Atenção: o antivírus deixa de vigiar o que for excluído, então só faça isso com uma cópia em que você confia. Não exclua o `powershell.exe`. No Defender, a exclusão vale para a proteção em tempo real; verificações agendadas ainda podem olhar a pasta.

Detalhes em [docs/BUILD.md](docs/BUILD.md). Para reportar uma vulnerabilidade, veja [SECURITY.md](SECURITY.md). Licença [MIT](LICENSE).
