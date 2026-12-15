# Compila o widget com o csc.exe do .NET Framework (já vem no Windows). Nada para baixar.
# Uso: Compilar.ps1 -Destino <pasta>   (gera <pasta>\agWidgetPasta.exe)
param([Parameter(Mandatory = $true)][string]$Destino)
$ErrorActionPreference = 'Stop'
$net = Join-Path $env:WINDIR 'Microsoft.NET'
$csc = @('Framework64', 'Framework') | ForEach-Object { Join-Path $net "$_\v4.0.30319\csc.exe" } |
  Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw 'Não achei o csc.exe do .NET Framework 4 em %WINDIR%\Microsoft.NET.' }

# Os caminhos das DLLs do WPF são pedidos ao próprio Windows
function Get-Ref($asm) {
  Add-Type -AssemblyName $asm
  ([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $asm } | Select-Object -First 1).Location
}
$refs = 'PresentationFramework', 'PresentationCore', 'WindowsBase', 'System.Xaml', 'Microsoft.VisualBasic' |
  ForEach-Object { '/r:' + (Get-Ref $_) }

New-Item -ItemType Directory $Destino -Force | Out-Null
$exe = Join-Path $Destino 'agWidgetPasta.exe'
$tmp = Join-Path $Destino 'agWidgetPasta.novo.exe'
$old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'   # o csc escreve avisos que o Stop trataria como erro
$out = & $csc /nologo /target:winexe /optimize+ /codepage:65001 "/out:$tmp" "/win32manifest:$PSScriptRoot\app.manifest" `
  "/resource:$PSScriptRoot\Window.xaml,agWidgetPasta.Window.xaml" @refs `
  "$PSScriptRoot\Core.cs" "$PSScriptRoot\Native.cs" "$PSScriptRoot\App.cs" 2>&1
$code = $LASTEXITCODE; $ErrorActionPreference = $old
if ($code -ne 0) {
  Remove-Item -LiteralPath $tmp -ErrorAction SilentlyContinue
  throw "Falha ao compilar:`n$($out -join "`n")"
}
try { Move-Item -LiteralPath $tmp -Destination $exe -Force }
catch { Remove-Item -LiteralPath $tmp -ErrorAction SilentlyContinue; throw 'Não consegui substituir o programa. Feche o widget aberto e tente de novo.' }
