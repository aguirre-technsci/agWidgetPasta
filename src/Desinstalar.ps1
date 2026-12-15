$apps = @((Join-Path $env:LOCALAPPDATA 'agWidgetPasta'), (Join-Path $env:LOCALAPPDATA 'PastaAtalhos'))
$exe = Join-Path $apps[0] 'agWidgetPasta.exe'
$scripts = @((Join-Path $apps[0] 'agWidgetPasta.ps1'), (Join-Path $apps[1] 'PastaAtalhos.ps1'))   # até a 0.3.x
$shell = New-Object -ComObject WScript.Shell
$icons = @(Get-ChildItem -LiteralPath ([Environment]::GetFolderPath('Desktop')) -Filter *.lnk |
  Where-Object { $l = $shell.CreateShortcut($_.FullName)
    $l.TargetPath -eq $exe -or ($scripts | Where-Object { $l.Arguments -like "*$([WildcardPattern]::Escape($_))*" }) })

$present = @(@($exe) + $scripts | Where-Object { Test-Path -LiteralPath $_ })
if (-not $icons -and -not $present) { Write-Host 'Nada para desinstalar.'; return }
Write-Host 'Será removido:'
$icons | ForEach-Object { Write-Host "  Ícone: $($_.BaseName)" }
$present | ForEach-Object { Write-Host "  Programa: $_" }
Write-Host 'Suas pastas de atalhos NÃO serão apagadas.'
if ((Read-Host 'Continuar? (s/N)') -ne 's') { Write-Host 'Cancelado.'; return }

$failed = @()
foreach ($item in @($icons | ForEach-Object { $_.FullName }) + $present) {
  try { Remove-Item -LiteralPath $item -ErrorAction Stop } catch { $failed += "$item ($($_.Exception.Message))" }
}
foreach ($app in $apps) {
  Remove-Item (Join-Path $app 'icones') -Recurse -Force -ErrorAction SilentlyContinue
  Remove-Item (Join-Path $app 'Native-*.dll') -ErrorAction SilentlyContinue   # cache da 0.3.x
  if ((Test-Path -LiteralPath $app) -and -not (Get-ChildItem -LiteralPath $app -Force)) { Remove-Item -LiteralPath $app }
}
if ($failed) {
  Write-Host 'Não consegui remover:'
  $failed | ForEach-Object { Write-Host "  $_" }
  Write-Host 'Feche o widget, se estiver aberto, e rode o Desinstalar de novo.'
} else { Write-Host 'Desinstalado.' }
