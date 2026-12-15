# Confere o que não precisa da janela: sintaxe dos scripts, XAML, testes do Core.cs e, no Windows, a compilação completa.
# Uso: powershell -ExecutionPolicy Bypass -File tests\Verificar.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$src = Join-Path $root 'src'
$script:fails = 0
function Check($name, $ok) { if ($ok) { "ok      $name" } else { $script:fails++; "FALHOU  $name" } }

foreach ($f in Get-ChildItem -LiteralPath $src -Filter *.ps1) {
  $t = $null; $e = $null
  [void][Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$t, [ref]$e)
  Check "sintaxe $($f.Name)" (-not $e)
}
Check 'Window.xaml bem formado' ([bool]((Get-Content -Raw -LiteralPath (Join-Path $src 'Window.xaml')) -as [xml]))
Check 'app.manifest bem formado' ([bool]((Get-Content -Raw -LiteralPath (Join-Path $src 'app.manifest')) -as [xml]))

$onWindows = [bool]$env:WINDIR
$net = if ($onWindows) { Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe' }
$compiler = if ($onWindows -and (Test-Path -LiteralPath $net)) { $net } else { (Get-Command mcs -ErrorAction SilentlyContinue).Source }
if (-not $compiler) { Check 'testes do Core.cs (sem compilador C# aqui)' $false }
else {
  $tmp = Join-Path ([IO.Path]::GetTempPath()) "agw-verificar-$(Get-Random)"
  New-Item -ItemType Directory $tmp | Out-Null
  try {
    $exe = Join-Path $tmp 'tests.exe'
    & $compiler /nologo "/out:$exe" (Join-Path $src 'Core.cs') (Join-Path $PSScriptRoot 'Tests.cs') | Out-Null
    Check 'Core.cs e Tests.cs compilam' ($LASTEXITCODE -eq 0)
    if ($LASTEXITCODE -eq 0) {
      if ($onWindows) { & $exe } else { & mono $exe }
      Check 'testes do Core.cs' ($LASTEXITCODE -eq 0)
    }
    if (-not $onWindows) {   # sem WPF: confere nomes e tipos do App.cs contra um stub (tests\stub-wpf.cs)
      & $compiler /nologo -langversion:5 -nowarn:0436,0108 -target:library "/out:$tmp\app.dll" (Join-Path $PSScriptRoot 'stub-wpf.cs') (Join-Path $src 'Core.cs') (Join-Path $src 'Native.cs') (Join-Path $src 'App.cs') | Out-Null
      Check 'App.cs e Native.cs conferem com o stub do WPF' ($LASTEXITCODE -eq 0)
    }
    if ($onWindows) {   # compilação completa, com o WPF
      try { & (Join-Path $src 'Compilar.ps1') -Destino $tmp; Check 'compilação completa (Compilar.ps1)' (Test-Path (Join-Path $tmp 'agWidgetPasta.exe')) }
      catch { Check "compilação completa: $($_.Exception.Message)" $false }
    }
  } finally { Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue }
}
if ($script:fails) { "$script:fails falha(s)"; exit 1 } else { 'Tudo certo.' }
