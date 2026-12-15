$ErrorActionPreference = 'Stop'
$app = Join-Path $env:LOCALAPPDATA 'agWidgetPasta'
$exe = Join-Path $app 'agWidgetPasta.exe'
# Até a 0.3.x o widget era um script PowerShell, em dois nomes de pasta
$oldApp = Join-Path $env:LOCALAPPDATA 'PastaAtalhos'
$oldScripts = @((Join-Path $app 'agWidgetPasta.ps1'), (Join-Path $oldApp 'PastaAtalhos.ps1'))
$oldScript = $oldScripts | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not (Test-Path -LiteralPath $exe) -and -not $oldScript) { Write-Host 'Ainda não está instalado. Use o Instalar.cmd.'; return }

$new = (Select-String -LiteralPath (Join-Path $PSScriptRoot 'Core.cs') -Pattern 'Version = "([^"]+)"' | Select-Object -First 1).Matches[0].Groups[1].Value
$installed = if (Test-Path -LiteralPath $exe) { (Get-Item -LiteralPath $exe).VersionInfo.FileVersion }
  else { $m = Select-String -LiteralPath $oldScript -Pattern "^\`$version = '([^']+)'" | Select-Object -First 1; if ($m) { $m.Matches[0].Groups[1].Value + ' (PowerShell)' } else { 'PowerShell' } }
Write-Host "Versão instalada: $installed  |  desta pasta: $new"

Write-Host 'Compilando o programa (alguns segundos)...'
& (Join-Path $PSScriptRoot 'Compilar.ps1') -Destino $app
Write-Host 'Programa atualizado.'

# Ícones personalizados da pasta antiga vêm para a nova. A pasta antiga não é apagada
$oldIcons = Join-Path $oldApp 'icones'
$newIcons = Join-Path $app 'icones'
if (Test-Path -LiteralPath $oldIcons) {
  New-Item -ItemType Directory $newIcons -Force | Out-Null
  Copy-Item -Path (Join-Path $oldIcons '*') -Destination $newIcons -Force
}

# Ícone da área de trabalho que ainda chama o PowerShell passa a chamar o .exe
$shell = New-Object -ComObject WScript.Shell
$count = 0
foreach ($icon in Get-ChildItem -LiteralPath ([Environment]::GetFolderPath('Desktop')) -Filter *.lnk) {
  $lnk = $shell.CreateShortcut($icon.FullName)
  if ($lnk.Arguments -match '(agWidgetPasta|PastaAtalhos)\.ps1' -and $lnk.Arguments -match '-Folder "([^"]*)"') {
    $folder = $Matches[1]
    $name = if ($lnk.Arguments -match '-Name "([^"]*)"') { $Matches[1] } else { $icon.BaseName }
    $lnk.TargetPath = $exe
    $lnk.Arguments = "-Folder `"$folder`" -Name `"$name`""
    $lnk.IconLocation = $lnk.IconLocation -replace [regex]::Escape($oldIcons), $newIcons.Replace('$', '$$')
    $lnk.Save()
    Write-Host "  $($icon.BaseName): passou a chamar o programa novo"
  }
  if ($lnk.TargetPath -ne $exe) { continue }
  $count++
  $folder = if ($lnk.Arguments -match '-Folder "([^"]*)"') { $Matches[1] } else { '' }
  $state = if ($folder -and (Test-Path -LiteralPath $folder)) { 'OK' } else { 'PASTA NÃO ENCONTRADA' }
  Write-Host "  $($icon.BaseName): $folder [$state]"
}
Write-Host "Widgets encontrados na área de trabalho: $count"
