$ErrorActionPreference = 'Stop'
try {
Add-Type -AssemblyName System.Windows.Forms
$dialog = New-Object Windows.Forms.FolderBrowserDialog
$dialog.Description = 'Escolha a pasta onde ficarão os atalhos'
$dialog.SelectedPath = [Environment]::GetFolderPath('MyDocuments')
if ($dialog.ShowDialog() -ne 'OK') { return }
$folder = $dialog.SelectedPath.TrimEnd('\'); if ($folder.EndsWith(':')) { $folder += '\.' }
$default = Split-Path $folder -Leaf
if ($default -in '', '.') { $default = 'Atalhos' }
$desktop = [Environment]::GetFolderPath('Desktop')
while ($true) {
  $name = ((Read-Host "Nome do widget (Enter = $default)") -replace '[\\/:*?"<>|]', '').Trim()
  if (-not $name) { $name = $default }
  if (-not (Test-Path -LiteralPath (Join-Path $desktop "$name.lnk"))) { break }
  if ((Read-Host "Já existe '$name' na área de trabalho. Substituir? (s/N)") -eq 's') { break }
}
$app = Join-Path $env:LOCALAPPDATA 'agWidgetPasta'
Write-Host 'Compilando o programa (alguns segundos)...'
& (Join-Path $PSScriptRoot 'Compilar.ps1') -Destino $app
$s = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $desktop "$name.lnk"))
$s.TargetPath = Join-Path $app 'agWidgetPasta.exe'
$s.Arguments = "-Folder `"$folder`" -Name `"$name`""
$s.IconLocation = "$env:SystemRoot\System32\shell32.dll,3"
$s.Save()
Write-Host "Pronto: o ícone '$name' está na área de trabalho."
} catch { Write-Host "A instalação FALHOU: $($_.Exception.Message)" }
