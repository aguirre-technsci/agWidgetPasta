param([string]$Folder = "$env:USERPROFILE\Documents\Atalhos", [string]$Name = "Atalhos", [switch]$Precompile,
  [Parameter(ValueFromRemainingArguments = $true)][string[]]$Dropped)
$version = '0.3.1'
# Medir a abertura: defina AGW_TRACE=1 e leia %TEMP%\agw-trace.txt
$sw = [Diagnostics.Stopwatch]::StartNew()
function Mark($what) { if ($env:AGW_TRACE) { Add-Content -LiteralPath (Join-Path $env:TEMP 'agw-trace.txt') -Value ('{0:HH:mm:ss.fff}  +{1,5} ms  {2}' -f (Get-Date), $sw.ElapsedMilliseconds, $what) } }
if ($env:AGW_TRACE) { Mark ('inicio do script (o PowerShell levou {0:N0} ms para chegar aqui)' -f ((Get-Date) - (Get-Process -Id $PID).StartTime).TotalMilliseconds) }
Add-Type -AssemblyName System.Windows.Forms
$cursor = [Windows.Forms.Cursor]::Position
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
Mark 'assemblies carregados'
$code = @'
using System; using System.Runtime.InteropServices; using System.Windows; using System.Windows.Interop; using System.Windows.Media.Imaging;
public static class ShellIcon {
  [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
  [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref PT p);
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, uint pid);
  [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr a, IntPtr size, int type, int protect);
  [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr p, IntPtr a, IntPtr size, int type);
  [DllImport("kernel32.dll")] static extern bool WriteProcessMemory(IntPtr p, IntPtr a, byte[] b, IntPtr size, IntPtr done);
  [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr p, IntPtr a, byte[] b, IntPtr size, IntPtr done);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  public static bool MouseDown() { return (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0; }
  public static int[] IconRect(string name) {
    IntPtr view = FindWindowEx(FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null), worker = IntPtr.Zero;
    while (view == IntPtr.Zero && (worker = FindWindowEx(IntPtr.Zero, worker, "WorkerW", null)) != IntPtr.Zero)
      view = FindWindowEx(worker, IntPtr.Zero, "SHELLDLL_DefView", null);
    IntPtr list = FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
    if (list == IntPtr.Zero) return null;
    uint pid; GetWindowThreadProcessId(list, out pid);
    IntPtr proc = OpenProcess(0x38, false, pid);
    if (proc == IntPtr.Zero) return null;
    IntPtr mem = VirtualAllocEx(proc, IntPtr.Zero, (IntPtr)4096, 0x3000, 4);
    try {
      if (mem == IntPtr.Zero) return null;
      IntPtr text = (IntPtr)(mem.ToInt64() + 512);
      int count = (int)SendMessage(list, 0x1004, IntPtr.Zero, IntPtr.Zero);
      for (int i = 0; i < count; i++) {
        byte[] item = new byte[96];
        BitConverter.GetBytes(text.ToInt64()).CopyTo(item, 24);
        BitConverter.GetBytes(260).CopyTo(item, 32);
        WriteProcessMemory(proc, mem, item, (IntPtr)item.Length, IntPtr.Zero);
        int len = (int)SendMessage(list, 0x1073, (IntPtr)i, mem);
        byte[] chars = new byte[520];
        ReadProcessMemory(proc, text, chars, (IntPtr)chars.Length, IntPtr.Zero);
        if (System.Text.Encoding.Unicode.GetString(chars, 0, Math.Max(0, Math.Min(len, 259)) * 2) != name) continue;
        byte[] rect = new byte[16];
        WriteProcessMemory(proc, mem, rect, (IntPtr)16, IntPtr.Zero);
        SendMessage(list, 0x100E, (IntPtr)i, mem);
        ReadProcessMemory(proc, mem, rect, (IntPtr)16, IntPtr.Zero);
        PT a = new PT { X = BitConverter.ToInt32(rect, 0), Y = BitConverter.ToInt32(rect, 4) };
        PT b = new PT { X = BitConverter.ToInt32(rect, 8), Y = BitConverter.ToInt32(rect, 12) };
        ClientToScreen(list, ref a); ClientToScreen(list, ref b);
        return new int[] { a.X, a.Y, b.X, b.Y };
      }
      return null;
    } finally {
      if (mem != IntPtr.Zero) VirtualFreeEx(proc, mem, IntPtr.Zero, 0x8000);
      CloseHandle(proc);
    }
  }
  [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
  [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }
  [DllImport("shell32.dll", CharSet=CharSet.Unicode, PreserveSig=false)]
  static extern void SHCreateItemFromParsingName(string path, IntPtr ctx, [In] ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IFactory item);
  [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
  public static BitmapSource Get(string path) {
    Guid iid = typeof(IFactory).GUID; IFactory f; IntPtr h;
    SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out f);
    SIZE s; s.cx = 48; s.cy = 48;
    if (f.GetImage(s, 5, out h) != 0) return null;
    try { return Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); }
    finally { DeleteObject(h); }
  }
}
'@
$refs = 'PresentationCore', 'WindowsBase', 'System.Xaml'
$md5 = [Security.Cryptography.MD5]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($code))
$dll = Join-Path $PSScriptRoot ('Native-' + [BitConverter]::ToString($md5, 0, 4).Replace('-', '') + '.dll')
try {
  if (-not (Test-Path -LiteralPath $dll)) { Add-Type -TypeDefinition $code -ReferencedAssemblies $refs -OutputAssembly $dll }
  Add-Type -LiteralPath $dll
} catch {
  # Sem a DLL em cache cada abertura recompila o C# (1 a 2 s). Avisa em vez de ficar lento em silêncio
  $script:nativeWarn = 'Abertura lenta: não consegui guardar o cache. Exclua a pasta do programa no antivírus (README).'
  Add-Type -TypeDefinition $code -ReferencedAssemblies $refs
}
Mark 'C# pronto'
if ($Precompile) {
  Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'Native-*.dll' | Where-Object { $_.FullName -ne $dll } | Remove-Item -ErrorAction SilentlyContinue
  if ($script:nativeWarn) { Write-Host "Aviso: $script:nativeWarn" }
  return
}

$light = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -ErrorAction SilentlyContinue).AppsUseLightTheme -ne 0
$bg, $fg, $dim, $hover, $line = if ($light) { '#F9F9F9','#1A1A1A','#5D5D5D','#0F000000','#E5E5E5' } else { '#2C2C2C','#FFFFFF','#C5C5C5','#14FFFFFF','#434343' }
$accent = [Windows.SystemParameters]::WindowGlassColor.ToString()
$desktop = [Environment]::GetFolderPath('Desktop')
if (-not (Test-Path -LiteralPath (Join-Path $desktop "$Name.lnk"))) {
  $sh = New-Object -ComObject WScript.Shell
  foreach ($l in Get-ChildItem -LiteralPath $desktop -Filter *.lnk) {
    if ($sh.CreateShortcut($l.FullName).Arguments.Contains("-Folder `"$Folder`"")) { $Name = $l.BaseName; break }
  }
}
$anchor = $null
try { $anchor = [ShellIcon]::IconRect($Name) } catch {}
Mark 'icone na area de trabalho localizado'
[xml]$xaml = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
 WindowStyle="None" AllowsTransparency="True" Background="Transparent" ShowInTaskbar="False" Topmost="True"
 Width="304" SizeToContent="Height" AllowDrop="True" FontFamily="Segoe UI Variable Text, Segoe UI" FontSize="14">
 <Window.Resources>
  <Style TargetType="ListBoxItem">
   <Setter Property="Foreground" Value="$fg"/><Setter Property="Margin" Value="0,1"/><Setter Property="Focusable" Value="False"/>
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ListBoxItem">
    <Border x:Name="b" CornerRadius="4" Background="Transparent" Height="36">
     <Grid><Border x:Name="pill" Width="3" Height="16" CornerRadius="1.5" Background="$accent" HorizontalAlignment="Left" Visibility="Hidden"/>
      <ContentPresenter Margin="12,0" VerticalAlignment="Center"/></Grid></Border>
    <ControlTemplate.Triggers>
     <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="$hover"/></Trigger>
     <Trigger Property="IsSelected" Value="True"><Setter TargetName="b" Property="Background" Value="$hover"/><Setter TargetName="pill" Property="Visibility" Value="Visible"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="Button">
   <Setter Property="Foreground" Value="$fg"/>
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
    <Border x:Name="b" CornerRadius="4" Height="36" Padding="12,0" Background="Transparent"><ContentPresenter VerticalAlignment="Center"/></Border>
    <ControlTemplate.Triggers>
     <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="$hover"/></Trigger>
     <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="b" Property="Background" Value="$hover"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="ContextMenu">
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ContextMenu">
    <Border Background="$bg" BorderBrush="$line" BorderThickness="1" CornerRadius="8" Padding="4" MinWidth="200"><StackPanel IsItemsHost="True"/></Border>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="MenuItem">
   <Setter Property="Foreground" Value="$fg"/>
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="MenuItem">
    <Border x:Name="b" CornerRadius="4" Height="32" Padding="12,0" Background="Transparent"><ContentPresenter ContentSource="Header" VerticalAlignment="Center"/></Border>
    <ControlTemplate.Triggers><Trigger Property="IsHighlighted" Value="True"><Setter TargetName="b" Property="Background" Value="$hover"/></Trigger></ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
 </Window.Resources>
 <Border Margin="12" CornerRadius="8" Background="$bg" BorderBrush="$line" BorderThickness="1" Padding="4">
  <Border.Effect><DropShadowEffect BlurRadius="16" ShadowDepth="4" Direction="270" Opacity="0.28"/></Border.Effect>
  <DockPanel>
   <TextBlock x:Name="Title" DockPanel.Dock="Top" Foreground="$dim" FontSize="12" FontWeight="SemiBold" Margin="12,8,12,6" TextTrimming="CharacterEllipsis"/>
   <TextBox x:Name="Search" DockPanel.Dock="Top" Margin="0,0,0,4" Foreground="$fg" CaretBrush="$fg" SelectionBrush="$accent" AutomationProperties.Name="Pesquisar">
    <TextBox.Template>
     <ControlTemplate TargetType="TextBox">
      <Border CornerRadius="4" Height="36" Background="$hover">
       <Grid>
        <TextBlock Text="&#xE721;" FontFamily="Segoe Fluent Icons, Segoe MDL2 Assets" FontSize="14" Foreground="$dim" Width="20" Margin="12,0,0,0" HorizontalAlignment="Left" VerticalAlignment="Center"/>
        <TextBlock x:Name="Placeholder" Text="Pesquisar" Foreground="$dim" Margin="44,0,12,0" VerticalAlignment="Center" IsHitTestVisible="False" Visibility="Collapsed"/>
        <ScrollViewer x:Name="PART_ContentHost" Margin="42,0,10,0" VerticalAlignment="Center"/>
        <Border x:Name="Line" Height="2" VerticalAlignment="Bottom" Background="$accent" Margin="3,0" Visibility="Hidden"/>
       </Grid>
      </Border>
      <ControlTemplate.Triggers>
       <Trigger Property="Text" Value=""><Setter TargetName="Placeholder" Property="Visibility" Value="Visible"/></Trigger>
       <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Line" Property="Visibility" Value="Visible"/></Trigger>
      </ControlTemplate.Triggers>
     </ControlTemplate>
    </TextBox.Template>
   </TextBox>
   <StackPanel DockPanel.Dock="Bottom">
    <Border x:Name="Sep" Height="1" Background="$line" Margin="-4,4"/>
    <Button x:Name="Open" AutomationProperties.Name="Abrir no Explorador">
     <StackPanel Orientation="Horizontal"><TextBlock Text="&#xE838;" FontFamily="Segoe Fluent Icons, Segoe MDL2 Assets" FontSize="16" Width="20" Margin="0,0,12,0" VerticalAlignment="Center"/><TextBlock Text="Abrir no Explorador"/></StackPanel>
    </Button>
    <TextBlock x:Name="Hint" Foreground="$dim" FontSize="12" Margin="12,0,12,4" TextWrapping="Wrap">
     <TextBlock.Style><Style TargetType="TextBlock"><Style.Triggers><Trigger Property="Text" Value=""><Setter Property="Visibility" Value="Collapsed"/></Trigger></Style.Triggers></Style></TextBlock.Style>
    </TextBlock>
   </StackPanel>
   <ListBox x:Name="List" Background="Transparent" BorderThickness="0" Padding="0" MaxHeight="440" HorizontalContentAlignment="Stretch" ScrollViewer.HorizontalScrollBarVisibility="Disabled"/>
  </DockPanel>
 </Border>
</Window>
"@
$w = [Windows.Markup.XamlReader]::Load((New-Object Xml.XmlNodeReader $xaml))
$list = $w.FindName('List'); $hint = $w.FindName('Hint'); $title = $w.FindName('Title'); $title.Background = 'Transparent'
$search = $w.FindName('Search'); $list.Focusable = $false; $open = $w.FindName('Open')
$script:wsh = New-Object -ComObject WScript.Shell; $script:current = $Folder; $script:back = New-Object Collections.Stack
$script:renaming = $null; $script:target = $null; $script:asking = $false
$script:closing = $false
$animate = [Windows.SystemParameters]::ClientAreaAnimation
function Close-Popup { if (-not $script:closing) { $script:closing = $true; $w.Close() } }
function Open-Item($path) {
  $dir = Get-FolderTarget $path
  if ($dir) { $script:back.Push(@{ Dir = $script:current; Item = $path }); $script:current = $dir; Refresh-List; return }
  try { Invoke-Item -LiteralPath $path -ErrorAction Stop; Close-Popup }
  catch { $hint.Text = "Não foi possível abrir: $($_.Exception.Message)" }
}
function Get-Pins {
  $file = Join-Path $script:current '.fixados'
  if (Test-Path -LiteralPath $file) { @(Get-Content -LiteralPath $file -Encoding UTF8) } else { @() }
}
function Get-FolderTarget($path, [switch]$SkipNetwork) {
  if ([IO.Directory]::Exists($path)) { return $path }
  if ([IO.Path]::GetExtension($path) -eq '.lnk') {
    # 0x440000: arquivo do OneDrive só na nuvem; ler o atalho baixaria o arquivo
    if ($SkipNetwork -and ([int][IO.File]::GetAttributes($path) -band 0x440000)) { return }
    $to = $script:wsh.CreateShortcut($path).TargetPath
    if ($SkipNetwork -and "$to".StartsWith('\\')) { return }
    if ($to -and [IO.Directory]::Exists($to)) { return $to }
  }
}
function Update-List {
  $script:renaming = $null; $search.IsEnabled = $true; $search.Clear(); [void]$search.Focus()
  $list.Items.Clear(); $hint.Text = ''
  $title.Text = if ($script:back.Count) { [string][char]0x2039 + '  ' + (Split-Path $script:current -Leaf) } else { $Name }
  if (-not (Test-Path -LiteralPath $script:current -PathType Container)) { $hint.Text = "Pasta não encontrada: $script:current"; return }
  try { $files = @(Get-ChildItem -LiteralPath $script:current -ErrorAction Stop) }
  catch { $hint.Text = "Não foi possível ler a pasta: $($_.Exception.Message)"; return }
  $pins = Get-Pins
  foreach ($f in $files | Where-Object Name -ne '.fixados' | Sort-Object @{ e = { $pins -notcontains $_.Name } }, Name) {
    $label = if ($f.Extension -in '.lnk','.url') { $f.BaseName } else { $f.Name }
    $img = [Windows.Controls.Image]::new(); $img.Width = 20; $img.Height = 20; $img.Tag = $f.FullName
    $text = [Windows.Controls.TextBlock]::new(); $text.Text = $label; $text.VerticalAlignment = 'Center'; $text.Width = 200
    $text.TextTrimming = 'CharacterEllipsis'; $text.Margin = [Windows.Thickness]::new(12, 0, 0, 0)
    $icon = [Windows.Controls.Border]::new(); $icon.Width = 20; $icon.Height = 20; $icon.Child = $img
    $panel = [Windows.Controls.StackPanel]::new(); $panel.Orientation = 'Horizontal'
    [void]$panel.Children.Add($icon); [void]$panel.Children.Add($text)
    $mark = [Windows.Controls.TextBlock]::new(); $mark.Width = 16; $mark.TextAlignment = 'Right'; $mark.VerticalAlignment = 'Center'; $mark.Opacity = 0.7
    if ($pins -contains $f.Name) { $mark.Text = [string][char]0x2022 }
    [void]$panel.Children.Add($mark)
    $item = [Windows.Controls.ListBoxItem]::new(); $item.Content = $panel; $item.Tag = $f.FullName; $item.ToolTip = $label
    if ($animate) { $item.Opacity = 0 }
    [Windows.Automation.AutomationProperties]::SetName($item, $label)
    $item.Add_MouseLeftButtonUp({ if (-not $script:renaming) { Open-Item $this.Tag } })
    $item.Add_MouseRightButtonUp({ Show-Menu $this })
    [void]$list.Items.Add($item)
  }
  if ($list.Items.Count -eq 0) { $hint.Text = 'Pasta vazia. Copie um atalho ou programa e aperte Ctrl+V, ou use "Abrir no Explorador".' }
}
function Load-Icon($i) {
  try { $i.Content.Children[0].Child.Source = [ShellIcon]::Get($i.Tag) } catch {}
  try { if (Get-FolderTarget $i.Tag -SkipNetwork) { $i.Content.Children[2].Text = [string][char]0x203A } } catch {}
}
# Carregamento em dois tempos, para a entrada acontecer de uma vez só:
# 1) antes da cascata, as linhas visíveis ganham ícone e marcador até gastar 150 ms (o que cabe na primeira tela);
# 2) o resto espera a cascata acabar e vem uma linha por vez, fora da vista.
function Set-Icons {
  $clock = [Diagnostics.Stopwatch]::StartNew(); $later = [Collections.Generic.List[object]]::new()
  foreach ($item in $list.Items) {
    if ($item.Visibility -eq 'Visible' -and $clock.ElapsedMilliseconds -lt 150) { Load-Icon $item } else { $later.Add($item) }
  }
  Mark ('icones antes da cascata: {0} de {1} em {2} ms' -f ($list.Items.Count - $later.Count), $list.Items.Count, $clock.ElapsedMilliseconds)
  if ($script:iconTimer) { $script:iconTimer.Stop() }
  if (-not $later.Count) { return }
  $script:later = $later
  $script:iconTimer = New-Object Windows.Threading.DispatcherTimer -Property @{ Interval = [TimeSpan]::FromMilliseconds($(if ($animate) { 450 } else { 30 })) }
  $script:iconTimer.Add_Tick({
    $script:iconTimer.Stop()
    foreach ($item in $script:later) {
      [void]$w.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background, [Action[object]]{ param($i) Load-Icon $i }, $item)
    }
  })
  $script:iconTimer.Start()
}
# Cascata: primeiro prepara todas as animações, depois inicia todas juntas. Criar os objetos durante o início
# atrasava cada linha em relação à anterior e a escada se achatava em ~0,1 s (visto em vídeo).
function Show-Rows {
  if (-not $animate) { return }
  $all = [Collections.Generic.List[object]]::new()
  try {
    if (-not $script:ease) { $script:ease = [Windows.Media.Animation.CubicEase]::new(); $script:ease.Freeze() }
    $rows = [Collections.Generic.List[object]]::new(); $rows.Add($w.FindName('Title')); $rows.Add($search)
    $n = 0
    foreach ($it in $list.Items) { if ($it.Visibility -eq 'Visible' -and $n -lt 11) { $rows.Add($it); $n++ } else { $it.Opacity = 1 } }
    $rows.Add($w.FindName('Sep')); $rows.Add($w.FindName('Open'))
    $span = [Windows.Duration]::new([TimeSpan]::FromMilliseconds(200))
    $plan = [Collections.Generic.List[object]]::new(); $i = 0
    foreach ($row in $rows) {
      $all.Add($row)
      $begin = [TimeSpan]::FromMilliseconds($i * 20)
      $fade = [Windows.Media.Animation.DoubleAnimation]::new(0, 1, $span); $fade.EasingFunction = $script:ease; $fade.BeginTime = $begin
      $slide = [Windows.Media.Animation.DoubleAnimation]::new(-10, 0, $span); $slide.EasingFunction = $script:ease; $slide.BeginTime = $begin
      $move = [Windows.Media.TranslateTransform]::new(); $row.RenderTransform = $move
      $plan.Add(@($row, $move, $fade, $slide)); $i++
    }
    foreach ($p in $plan) {
      $p[0].BeginAnimation([Windows.UIElement]::OpacityProperty, $p[2])
      $p[1].BeginAnimation([Windows.Media.TranslateTransform]::YProperty, $p[3])
    }
  } catch {
    # nunca deixar a janela vazia por causa da animação
    foreach ($row in $all) { $row.BeginAnimation([Windows.UIElement]::OpacityProperty, $null); $row.Opacity = 1 }
    foreach ($it in $list.Items) { $it.Opacity = 1 }
    foreach ($n in 'Title', 'Sep', 'Open') { $w.FindName($n).Opacity = 1 }; $search.Opacity = 1
  }
}
function Refresh-List { Update-List; Set-Icons; Show-Rows }
function Go-Back {
  if (-not $script:back.Count) { return }
  $from = $script:back.Pop(); $script:current = $from.Dir; Refresh-List
  foreach ($item in $list.Items) { if ($item.Tag -eq $from.Item) { $item.IsSelected = $true; $list.ScrollIntoView($item); break } }
}
function Get-ShortcutBase($src, $isDir) {
  $leaf = Split-Path $src -Leaf
  if ($isDir) { return $leaf }
  $base = [IO.Path]::GetFileNameWithoutExtension($leaf)
  if ($base) { $base } else { $leaf }   # .env, .gitignore
}
# Primeiro nome livre: "x", "x (2)"... Nada se $same disser que o item já está lá
function Get-FreePath($dir, $base, $ext, [scriptblock]$same) {
  $n = 1; $dest = Join-Path $dir "$base$ext"
  while (Test-Path -LiteralPath $dest) {
    if (& $same $dest) { return }
    $n++; $dest = Join-Path $dir "$base ($n)$ext"
  }
  $dest
}
function Add-Items($paths, [switch]$Move) {
  if (-not (Test-Path -LiteralPath $script:current -PathType Container)) { return "Pasta não encontrada: $script:current" }
  $shell = New-Object -ComObject WScript.Shell
  $skipped = @()
  foreach ($src in $paths) {
    $isLink = [IO.Path]::GetExtension($src) -in '.lnk','.url'
    $base = Get-ShortcutBase $src (Test-Path -LiteralPath $src -PathType Container)
    if ($isLink) {
      $dest = Get-FreePath $script:current $base ([IO.Path]::GetExtension($src)) { param($d) (Get-FileHash -LiteralPath $d).Hash -eq (Get-FileHash -LiteralPath $src).Hash }
    } else {
      $dest = Get-FreePath $script:current $base '.lnk' { param($d) $shell.CreateShortcut($d).TargetPath -eq $src }
    }
    if (-not $dest) { $skipped += $base; continue }
    if ($isLink -and $Move) {
      # Sem permissão para tirar da origem (ex.: área de trabalho pública), copia
      try { Move-Item -LiteralPath $src -Destination $dest -ErrorAction Stop }
      catch { if (-not (Test-Path -LiteralPath $dest)) { Copy-Item -LiteralPath $src -Destination $dest } }
    }
    elseif ($isLink) { Copy-Item -LiteralPath $src -Destination $dest }
    else { $sc = $shell.CreateShortcut($dest); $sc.TargetPath = $src; $sc.Save() }
  }
  if ($skipped) { "Já existia e não foi adicionado: $($skipped -join ', ')" }
}
function Show-Menu($item) {
  $script:target = $item; $item.IsSelected = $true
  $pin.Header = if ((Get-Pins) -contains (Split-Path $item.Tag -Leaf)) { 'Desafixar do topo' } else { 'Fixar no topo' }
  $menu.PlacementTarget = $item; $menu.IsOpen = $true
}
function Switch-Pin {
  $leaf = Split-Path $script:target.Tag -Leaf
  $pins = @(Get-Pins)
  $pins = if ($pins -contains $leaf) { @($pins | Where-Object { $_ -ne $leaf }) } else { $pins + $leaf }
  $file = Join-Path $script:current '.fixados'
  if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force }
  if ($pins) { Set-Content -LiteralPath $file -Value $pins -Encoding UTF8; (Get-Item -LiteralPath $file).Attributes = 'Hidden' }
  Refresh-List
}
function Show-Location {
  $path = $script:target.Tag
  if ([IO.Path]::GetExtension($path) -eq '.lnk') {
    $to = (New-Object -ComObject WScript.Shell).CreateShortcut($path).TargetPath
    if ($to -and (Test-Path -LiteralPath $to)) { $path = $to }
  }
  Start-Process explorer.exe "/select,`"$path`""; Close-Popup
}
function Start-Rename {
  $path = $script:target.Tag
  $isDir = Test-Path -LiteralPath $path -PathType Container
  $old = if ($isDir) { Split-Path $path -Leaf } else { [IO.Path]::GetFileNameWithoutExtension($path) }
  $box = New-Object Windows.Controls.TextBox -Property @{ Text = $old; Width = 200; Margin = '12,0,0,0' }
  $script:renaming = @{ Path = $path; Box = $box; Ext = $(if ($isDir) { '' } else { [IO.Path]::GetExtension($path) }) }
  $search.IsEnabled = $false
  $script:target.Content.Children.RemoveAt(1); $script:target.Content.Children.Insert(1, $box)
  [void]$w.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Input, [Action]{ [void]$script:renaming.Box.Focus(); $script:renaming.Box.SelectAll() })
}
function Complete-Rename {
  $r = $script:renaming
  $new = ($r.Box.Text -replace '[\\/:*?"<>|]', '').Trim()
  $problem = ''
  if ($new -and ($new + $r.Ext) -cne (Split-Path $r.Path -Leaf)) {
    $pinned = (Get-Pins) -contains (Split-Path $r.Path -Leaf)
    try {
      Rename-Item -LiteralPath $r.Path -NewName ($new + $r.Ext) -ErrorAction Stop
      if ($pinned) { Add-Content -LiteralPath (Join-Path $script:current '.fixados') -Value ($new + $r.Ext) -Encoding UTF8 -Force }
    } catch { $problem = "Não foi possível renomear: $($_.Exception.Message)" }
  }
  Refresh-List; $hint.Text = $problem
}
function Remove-Target {
  $script:asking = $true   # a caixa de diálogo tira o foco; sem isto o widget fecharia
  try {
    Add-Type -AssemblyName Microsoft.VisualBasic
    $path = $script:target.Tag
    $isDir = Test-Path -LiteralPath $path -PathType Container
    $root = [IO.Path]::GetPathRoot($path)
    $noBin = $root.StartsWith('\\') -or ([IO.DriveInfo]$root).DriveType -ne 'Fixed'
    $what = if ($isDir) { 'a PASTA inteira' } elseif ([IO.Path]::GetExtension($path) -in '.lnk','.url') { 'o atalho' } else { 'o ARQUIVO' }
    $msg = "Mover para a Lixeira ${what} `"$(Split-Path $path -Leaf)`"?"
    if ($noBin) { $msg += "`n`nEsta unidade pode não ter Lixeira: a exclusão pode ser definitiva." }
    if ([Windows.MessageBox]::Show($w, $msg, $Name, 'YesNo', 'Warning', 'No') -ne 'Yes') { return }
    $kind = if ($isDir) { 'DeleteDirectory' } else { 'DeleteFile' }
    [Microsoft.VisualBasic.FileIO.FileSystem]::$kind($path, 'OnlyErrorDialogs', 'SendToRecycleBin')
    Refresh-List
  } catch { $hint.Text = "Não foi possível remover: $($_.Exception.Message)" }
  finally { $script:asking = $false; [void]$w.Activate(); [void]$search.Focus() }
}
function Find-Typed {
  if ($script:renaming) { return }
  $list.SelectedIndex = -1; $hint.Text = ''
  $typed = $search.Text.TrimStart()
  $compare = [Globalization.CultureInfo]::CurrentCulture.CompareInfo
  $first = $null; $prefix = $null
  foreach ($item in $list.Items) {
    $at = if ($typed) { $compare.IndexOf($item.ToolTip, $typed, [Globalization.CompareOptions]'IgnoreCase, IgnoreNonSpace') } else { 0 }
    $item.Visibility = if ($at -ge 0) { 'Visible' } else { 'Collapsed' }
    if ($typed -and $at -ge 0) {
      if (-not $first) { $first = $item }
      if ($at -eq 0 -and -not $prefix) { $prefix = $item }
    }
  }
  $pick = if ($prefix) { $prefix } else { $first }
  if ($pick) { $pick.IsSelected = $true; $list.ScrollIntoView($pick) }
  elseif ($typed) { $hint.Text = "Nada encontrado para `"$typed`"." }
}
function Move-Selection($step) {
  $shown = [Collections.Generic.List[object]]::new()
  foreach ($it in $list.Items) { if ($it.Visibility -eq 'Visible') { $shown.Add($it) } }
  if (-not $shown.Count) { return }
  $i = [Math]::Max(0, [Math]::Min($shown.IndexOf($list.SelectedItem) + $step, $shown.Count - 1))
  $list.SelectedItem = $shown[$i]; $list.ScrollIntoView($shown[$i])
}
$menu = New-Object Windows.Controls.ContextMenu
$entries = foreach ($entry in 'Fixar no topo', 'Renomear', 'Abrir local do arquivo', 'Mover para a Lixeira') {
  $mi = New-Object Windows.Controls.MenuItem -Property @{ Header = $entry }; [void]$menu.Items.Add($mi); $mi
}
$menu.Style = $w.FindResource([Windows.Controls.ContextMenu])
foreach ($mi in $entries) { $mi.Style = $w.FindResource([Windows.Controls.MenuItem]) }
$pin = $entries[0]
$menu.Add_Closed({ if (-not $script:renaming) { [void]$search.Focus() } })
$pin.Add_Click({ Switch-Pin }); $entries[1].Add_Click({ Start-Rename }); $entries[2].Add_Click({ Show-Location }); $entries[3].Add_Click({ Remove-Target })
$title.Add_MouseLeftButtonUp({ Go-Back })
$search.Add_TextChanged({ Find-Typed })
$open.Add_Click({ Start-Process explorer.exe "`"$($script:current)`""; Close-Popup })
$w.Add_PreviewKeyDown({ param($s, $e)
  if ($script:renaming) {
    if ($e.Key -eq 'Return') { $e.Handled = $true; Complete-Rename }
    elseif ($e.Key -eq 'Escape') { $e.Handled = $true; Refresh-List }
    return
  }
  if ($e.Key -eq 'Escape') { if ($search.Text) { $e.Handled = $true; $search.Clear() } else { Close-Popup } }
  # Com texto na barra, Backspace e Delete editam a busca. IsRepeat: segurar para apagar não volta de pasta.
  elseif ($e.Key -eq 'Back') { if (-not $search.Text) { $e.Handled = $true; if (-not $e.IsRepeat) { Go-Back } } }
  elseif ($e.Key -eq 'Down') { $e.Handled = $true; Move-Selection 1 }
  elseif ($e.Key -eq 'Up') { $e.Handled = $true; Move-Selection -1 }
  elseif ($e.Key -eq 'PageDown') { $e.Handled = $true; Move-Selection 10 }
  elseif ($e.Key -eq 'PageUp') { $e.Handled = $true; Move-Selection -10 }
  elseif ($e.Key -eq 'Home' -and -not $search.Text) { $e.Handled = $true; Move-Selection (-$list.Items.Count) }
  elseif ($e.Key -eq 'End' -and -not $search.Text) { $e.Handled = $true; Move-Selection $list.Items.Count }
  elseif ($e.Key -eq 'Return' -and $list.SelectedItem -and -not $open.IsKeyboardFocused) { $e.Handled = $true; Open-Item $list.SelectedItem.Tag }
  elseif ($e.Key -eq 'F2' -and $list.SelectedItem) { $script:target = $list.SelectedItem; Start-Rename }
  elseif ($e.Key -eq 'Delete' -and $list.SelectedItem -and -not $search.Text) { $script:target = $list.SelectedItem; Remove-Target }
  elseif ($e.Key -eq 'Apps' -and $list.SelectedItem) { $e.Handled = $true; Show-Menu $list.SelectedItem }
  elseif ($e.Key -eq 'V' -and [Windows.Input.Keyboard]::Modifiers -eq 'Control' -and [Windows.Clipboard]::ContainsFileDropList()) {
    $e.Handled = $true
    try { $note = Add-Items ([Windows.Clipboard]::GetFileDropList()); Refresh-List; $hint.Text = [string]$note }
    catch { $hint.Text = "Não foi possível colar: $($_.Exception.Message)" }
  }
})
# Clicar fora fecha. Com o botão apertado pode ser um arrasto vindo para cá: espera soltar
function Test-MouseDown { try { [ShellIcon]::MouseDown() } catch { $false } }
$watch = New-Object Windows.Threading.DispatcherTimer -Property @{ Interval = [TimeSpan]::FromMilliseconds(250) }
$script:released = 0
$watch.Add_Tick({
  if (Test-MouseDown) { $script:released = 0; return }
  if (++$script:released -ge 2) { $watch.Stop(); if (-not $w.IsActive) { Close-Popup } }
})
$w.Add_Deactivated({
  if ($script:asking) { return }
  if (Test-MouseDown) { $script:released = 0; $watch.Start() } else { Close-Popup }
})
$w.Add_Drop({ param($s, $e)
  $watch.Stop()
  if ($script:renaming -or -not $e.Data.GetDataPresent([Windows.DataFormats]::FileDrop)) { return }
  try { $note = Add-Items $e.Data.GetData([Windows.DataFormats]::FileDrop); Refresh-List; $hint.Text = [string]$note }
  catch { $hint.Text = "Não foi possível adicionar: $($_.Exception.Message)" }
  [void]$w.Activate()
})
$w.Add_SizeChanged({
  if ($script:max) { $w.Top = [Math]::Max($script:min.Y, [Math]::Min($w.Top, $script:max.Y - $w.ActualHeight)) }
})
$w.Add_Closing({ $script:closing = $true })
$w.Add_Loaded({
  $m = [Windows.PresentationSource]::FromVisual($w).CompositionTarget.TransformFromDevice
  if ($anchor) { $cursor = New-Object Drawing.Point $anchor[0], $anchor[1] }
  $area = [Windows.Forms.Screen]::FromPoint($cursor).WorkingArea
  $script:min = $min = $m.Transform((New-Object Windows.Point $area.Left, $area.Top))
  $script:max = $max = $m.Transform((New-Object Windows.Point $area.Right, $area.Bottom))
  if ($anchor) {
    # ao lado do ícone; os 12 px são a margem da sombra
    $a = $m.Transform((New-Object Windows.Point $anchor[0], $anchor[1]))
    $b = $m.Transform((New-Object Windows.Point $anchor[2], $anchor[3]))
    $left = $b.X - 8; $top = $a.Y - 12
    if ($left + $w.ActualWidth -gt $max.X) { $left = $a.X - $w.ActualWidth + 8 }
  } else {
    $at = $m.Transform((New-Object Windows.Point $cursor.X, $cursor.Y))
    $left = $at.X; $top = $at.Y
    $hint.Text = 'Não localizei o ícone na área de trabalho.'
  }
  $w.Left = [Math]::Max($min.X, [Math]::Min($left, $max.X - $w.ActualWidth))
  $w.Top = [Math]::Max($min.Y, [Math]::Min($top, $max.Y - $w.ActualHeight))
  [void]$w.Activate(); [void]$search.Focus()
})
$dropError = $null
if ($Dropped) { try { $dropError = Add-Items $Dropped -Move } catch { $dropError = "Não foi possível adicionar: $($_.Exception.Message)" } }
$title.Text = $Name
if ($animate) { foreach ($n in 'Title', 'Search', 'Sep', 'Open') { $w.FindName($n).Opacity = 0 } }
# A janela só aparece quando as linhas e os ícones da primeira tela estão prontos: antes ela abria vazia,
# esperava e crescia de tamanho (visto em vídeo). O que for digitado nesse intervalo é mantido.
$w.Opacity = 0
Mark 'janela montada, vai abrir'
$w.Add_Loaded({
  [void]$w.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Input, [Action]{
    try {
      $typed = $search.Text; $keep = $hint.Text
      Update-List
      $own = $hint.Text
      if ($typed) { $search.Text = $typed; $search.CaretIndex = $typed.Length }
      if (-not $hint.Text) { $hint.Text = [string](@($dropError, $own, $keep, $script:nativeWarn) | Where-Object { $_ } | Select-Object -First 1) }
      Mark 'linhas criadas'
      Set-Icons
      $w.UpdateLayout()
    } finally {
      Show-Rows
      $w.Opacity = 1
      Mark 'janela visivel, cascata iniciada'
    }
  })
})
[void]$w.ShowDialog()
