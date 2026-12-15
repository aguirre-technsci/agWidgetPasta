Add-Type -AssemblyName System.Windows.Forms
$exe = Join-Path $env:LOCALAPPDATA 'agWidgetPasta\agWidgetPasta.exe'
$shell = New-Object -ComObject WScript.Shell
$icons = @(Get-ChildItem -LiteralPath ([Environment]::GetFolderPath('Desktop')) -Filter *.lnk |
  Where-Object { $shell.CreateShortcut($_.FullName).TargetPath -eq $exe })
if (-not $icons) { Write-Host 'Nenhum widget na área de trabalho.'; return }
for ($i = 0; $i -lt $icons.Count; $i++) { Write-Host "  $($i + 1). $($icons[$i].BaseName)" }
$n = 0
if (-not [int]::TryParse((Read-Host 'Número do widget'), [ref]$n) -or $n -lt 1 -or $n -gt $icons.Count) { Write-Host 'Cancelado.'; return }
$dialog = New-Object Windows.Forms.OpenFileDialog
$dialog.Filter = 'Ícone ou programa (*.ico;*.exe)|*.ico;*.exe'
if ($dialog.ShowDialog() -ne 'OK') { return }
# guarda uma cópia, para o ícone não sumir se o original for movido
$keep = Join-Path $env:LOCALAPPDATA 'agWidgetPasta\icones'
New-Item -ItemType Directory $keep -Force | Out-Null
$source = $dialog.FileName
if ($source -like '*.ico') {
  $copy = Join-Path $keep "$([guid]::NewGuid()).ico"; Copy-Item -LiteralPath $source -Destination $copy; $source = $copy
}
$lnk = $shell.CreateShortcut($icons[$n - 1].FullName)
$lnk.IconLocation = "$source,0"
$lnk.Save()
Write-Host 'Ícone trocado.'
