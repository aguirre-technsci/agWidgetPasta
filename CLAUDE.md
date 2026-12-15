# agWidgetPasta

Widget em C# (WPF) para Windows: um ícone abre a lista de atalhos de uma pasta. O `Instalar` compila o programa com o csc do próprio Windows.

## Leia nesta ordem antes de agir
1. docs/RULES.md
2. docs/STATE.md
3. docs/ARCHITECTURE.md

## Consulte quando a tarefa pedir
- docs/BUILD.md: instalar, rodar, testar, medir
- docs/UX.md: tela, teclas e textos
- docs/CHANGELOG.md: histórico

## Comandos
- Verificar: `powershell -ExecutionPolicy Bypass -File tests\Verificar.ps1`
- Compilar sem instalar: `powershell -File src\Compilar.ps1 -Destino %TEMP%\agw`

## Ao terminar
Siga a tabela de docs/RULES.md §6.
