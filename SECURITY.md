# Segurança

## Como reportar uma vulnerabilidade

Use os avisos privados de segurança do GitHub: na aba **Security** do repositório, clique em **Report a vulnerability**. Não abra uma issue pública com os detalhes, para que a correção saia antes de o problema ficar à vista de todos.

Ajuda incluir: a versão (ela aparece no `Atualizar` e em `Info.Version`, em `src/Core.cs`), o Windows usado, os passos para repetir e o que você esperava que acontecesse.

## O que vale reportar

- Execução de código ou apagamento de arquivos que o usuário não pediu.
- Falha no acesso ao `explorer.exe` (`Native.IconRect`, em `src/Native.cs`) que afete outros processos.
- Qualquer envio de dados para fora do computador. O programa não deveria ter acesso à rede (docs/RULES.md §2 e §3).

## Versões

Só a versão mais recente recebe correção.

## Aviso

Este é um projeto pessoal, sob a licença [MIT](LICENSE), sem garantia. O `.exe` é compilado na sua máquina, sem assinatura digital. Os detalhes do que o programa faz no Windows estão no [README](README.md) e em [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) §8.
