# Regras

## 1. Princípio geral
Antes de escrever código: precisa existir? Já existe no projeto? O Windows ou o .NET já fazem? Cabe em uma linha? Só então o mínimo que resolve.
Nunca se corta: confirmação antes de apagar, mensagem de erro, segurança, acessibilidade.
O trabalho real do projeto: abrir um atalho rápido.

## 2. Não construir [PREMISSA]
- Dependência externa, módulo de terceiros ou runtime extra.
- Serviço ou processo residente, inicialização com o Windows.
- Acesso à rede pelo programa, telemetria, atualização automática.
- Tela de configurações.

Tirar um item daqui exige uma decisão em ARCHITECTURE §10 e uma linha no CHANGELOG.

## 3. Código
- O widget é C# 5 (o csc que vem com o Windows): sem `$"..."`, sem `?.`, sem membros com `=>`. Lógica sem tela vai em `Core.cs`, chamadas ao Windows em `Native.cs`, janela em `App.cs` e `Window.xaml`.
- Os scripts de instalação são Windows PowerShell 5.1 (sem sintaxe do PowerShell 7). `.ps1` em UTF-8 com BOM; `.ps1` e `.cmd` com CRLF.
- Textos para o usuário em português; nomes no código em inglês.
- `.cmd` fica na raiz e só chama o `.ps1` de mesmo nome em `src/`.
- A pasta `legado/` guarda a versão PowerShell 0.3.1, só para consulta: não é instalada nem mantida.
- Nenhum dado sai do computador.

## 4. Segurança
- Apagar sempre pergunta antes, e o padrão é "Não".
- Arrastar para a janela e colar copiam; só soltar no ícone move atalhos.
- Nunca rodar como administrador.

## 5. Testes
Lógica nova sem tela vai em `Core.cs` e ganha um caso em `tests/Tests.cs`. O resto entra no checklist do STATE.

## 6. Quando atualizar o quê
| Mudou | Atualizar |
|---|---|
| qualquer entrega | CHANGELOG, STATE |
| versão | `Info.Version` em `src/Core.cs` e CHANGELOG |
| tecla, texto ou comportamento na tela | UX |
| arquivo, pasta, dado gravado ou decisão | ARCHITECTURE |
| como instalar, rodar ou testar | BUILD e, se preciso, README |

## 7. Evidência
Nada é "funciona" sem execução. O que não rodou no Windows é "não verificado".
