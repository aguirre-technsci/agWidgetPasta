// A janela (WPF). A lógica que não precisa de tela está em Core.cs e as chamadas ao Windows em Native.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace AgWidgetPasta
{
    // Medir a abertura: defina AGW_TRACE=1 e leia %TEMP%\agw-trace.txt
    static class Probe
    {
        static Stopwatch clock = Stopwatch.StartNew();
        static bool on = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AGW_TRACE"));

        public static void Mark(string what)
        {
            if (!on) return;
            try
            {
                string line = string.Format("{0:HH:mm:ss.fff}  +{1,5} ms  {2}\r\n", DateTime.Now, clock.ElapsedMilliseconds, what);
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "agw-trace.txt"), line, Encoding.UTF8);
            }
            catch (Exception) { }
        }

        public static void Start()
        {
            if (!on) return;
            double ms = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
            Mark(string.Format("inicio do programa (o processo levou {0:N0} ms para chegar aqui)", ms));
        }
    }

    static class Icons
    {
        public static BitmapSource Get(string path)
        {
            IntPtr h = Native.IconHandle(path);
            if (h == IntPtr.Zero) return null;
            try
            {
                BitmapSource b = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                b.Freeze();
                return b;
            }
            finally { Native.FreeBitmap(h); }
        }
    }

    // Em método próprio para o Microsoft.VisualBasic só carregar quando alguém apagar algo
    static class Recycler
    {
        public static void Delete(string path, bool isDir)
        {
            if (isDir)
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            else
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Probe.Start();
            try
            {
                string home = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
                Options opt = Options.Parse(args, Path.Combine(home, "Documents\\Atalhos"));
                int[] cursor = Native.CursorPos();
                Application app = new Application();
                Widget widget = new Widget(opt, cursor);
                app.DispatcherUnhandledException += widget.OnUnhandled;
                app.Run(widget.Window);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "agWidgetPasta", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }

    class BackEntry
    {
        public string Dir, Item;
        public BackEntry(string dir, string item) { Dir = dir; Item = item; }
    }

    class Renaming
    {
        public string Full, Ext;
        public TextBox Box;
    }

    class Widget
    {
        readonly Options opt;
        readonly int[] cursor;
        string name, current;
        int[] anchor;
        Window w;
        ListBox list;
        TextBlock hint, title;
        TextBox search;
        Button open;
        ContextMenu menu;
        MenuItem pinItem;
        readonly Stack<BackEntry> back = new Stack<BackEntry>();
        Renaming renaming;
        ListBoxItem target;
        bool asking, closing, animate, haveArea;
        Point min, max;
        DispatcherTimer watch, iconTimer;
        int released;
        List<ListBoxItem> later;
        CubicEase ease;
        string dropError;

        public Window Window { get { return w; } }

        public Widget(Options o, int[] cursorPos)
        {
            opt = o; cursor = cursorPos; current = o.Folder; name = o.Name;
            ResolveName();
            try { anchor = Native.IconRect(name); } catch (Exception) { anchor = null; }
            Probe.Mark("icone na area de trabalho localizado");

            LoadWindow();
            animate = SystemParameters.ClientAreaAnimation;
            BuildMenu();
            Hook();

            if (opt.Dropped.Count > 0)
            {
                try { dropError = AddItems(opt.Dropped, true); }
                catch (Exception ex) { dropError = "Não foi possível adicionar: " + ex.Message; }
            }
            title.Text = name;
            if (animate) { title.Opacity = 0; search.Opacity = 0; Find("Sep").Opacity = 0; open.Opacity = 0; }
            // A janela só aparece quando as linhas e os ícones da primeira tela estão prontos. O que for digitado nesse intervalo é mantido.
            w.Opacity = 0;
            Probe.Mark("janela montada, vai abrir");
            w.Loaded += delegate { Position(); w.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(Build)); };
        }

        public void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            if (hint != null) hint.Text = "Erro: " + e.Exception.Message;
            if (w != null) w.Opacity = 1;
        }

        // ---------- montagem ----------

        FrameworkElement Find(string id) { return (FrameworkElement)w.FindName(id); }

        void ResolveName()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            if (File.Exists(Path.Combine(desktop, name + ".lnk"))) return;
            // Ícone renomeado na área de trabalho: acha pelo -Folder que ele passa
            string needle = "-Folder \"" + opt.Folder + "\"";
            foreach (string l in Directory.GetFiles(desktop, "*.lnk"))
            {
                try { if (Lnk.Arguments(l).Contains(needle)) { name = Path.GetFileNameWithoutExtension(l); return; } }
                catch (Exception) { }
            }
        }

        void LoadWindow()
        {
            bool light = true;
            try
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", null);
                light = !(v is int && (int)v == 0);
            }
            catch (Exception) { }
            string[] c = light
                ? new string[] { "#F9F9F9", "#1A1A1A", "#5D5D5D", "#0F000000", "#E5E5E5" }
                : new string[] { "#2C2C2C", "#FFFFFF", "#C5C5C5", "#14FFFFFF", "#434343" };
            string xaml;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("agWidgetPasta.Window.xaml"))
            using (StreamReader r = new StreamReader(s, Encoding.UTF8)) xaml = r.ReadToEnd();
            xaml = xaml.Replace("$bg", c[0]).Replace("$fg", c[1]).Replace("$dim", c[2]).Replace("$hover", c[3]).Replace("$line", c[4])
                       .Replace("$accent", SystemParameters.WindowGlassColor.ToString());
            w = (Window)XamlReader.Parse(xaml);
            list = (ListBox)Find("List"); hint = (TextBlock)Find("Hint"); title = (TextBlock)Find("Title");
            title.Background = Brushes.Transparent;   // para o texto receber o clique de voltar
            search = (TextBox)Find("Search"); open = (Button)Find("Open");
            list.Focusable = false;
        }

        void BuildMenu()
        {
            menu = new ContextMenu();
            string[] heads = { "Fixar no topo", "Renomear", "Abrir local do arquivo", "Mover para a Lixeira" };
            List<MenuItem> items = new List<MenuItem>();
            foreach (string h in heads)
            {
                MenuItem mi = new MenuItem(); mi.Header = h;
                menu.Items.Add(mi); items.Add(mi);
            }
            // fora da janela, o menu não herda os estilos dela
            menu.Style = (Style)w.FindResource(typeof(ContextMenu));
            foreach (MenuItem mi in items) mi.Style = (Style)w.FindResource(typeof(MenuItem));
            pinItem = items[0];
            menu.Closed += delegate { if (renaming == null) search.Focus(); };
            items[0].Click += delegate { SwitchPin(); };
            items[1].Click += delegate { StartRename(); };
            items[2].Click += delegate { ShowLocation(); };
            items[3].Click += delegate { RemoveTarget(); };
        }

        void Hook()
        {
            title.MouseLeftButtonUp += delegate { GoBack(); };
            search.TextChanged += delegate { FindTyped(); };
            open.Click += delegate { Process.Start("explorer.exe", "\"" + current + "\""); ClosePopup(); };
            w.PreviewKeyDown += OnKey;
            w.Closing += delegate { closing = true; };

            // Clicar fora fecha. Com o botão apertado pode ser um arrasto vindo para cá: espera soltar.
            // Soltou com o cursor fora da janela: fecha na hora. Soltou sobre ela: dá tempo de o Drop chegar.
            watch = new DispatcherTimer(); watch.Interval = TimeSpan.FromMilliseconds(20);
            watch.Tick += delegate
            {
                if (MouseDown()) { released = 0; return; }
                released++;
                if (w.IsActive) { watch.Stop(); return; }
                if (released >= (CursorOverWindow() ? 12 : 1)) { watch.Stop(); ClosePopup(); }
            };
            w.Deactivated += delegate
            {
                if (asking) return;
                if (MouseDown()) { released = 0; watch.Start(); } else ClosePopup();
            };
            w.Drop += OnDrop;
            w.SizeChanged += delegate
            {
                if (haveArea) w.Top = Math.Max(min.Y, Math.Min(w.Top, max.Y - w.ActualHeight));
            };
        }

        // Cursor sobre a janela? Na dúvida diz que sim, e o fechamento espera como antes
        bool CursorOverWindow()
        {
            try
            {
                int[] c = Native.CursorPos();
                Point p = PresentationSource.FromVisual(w).CompositionTarget.TransformFromDevice.Transform(new Point(c[0], c[1]));
                return p.X >= w.Left && p.X <= w.Left + w.ActualWidth && p.Y >= w.Top && p.Y <= w.Top + w.ActualHeight;
            }
            catch (Exception) { return true; }
        }

        static bool MouseDown()
        {
            try { return Native.MouseDown(); } catch (Exception) { return false; }
        }

        void Position()
        {
            Matrix m = PresentationSource.FromVisual(w).CompositionTarget.TransformFromDevice;
            int cx = anchor != null ? anchor[0] : cursor[0], cy = anchor != null ? anchor[1] : cursor[1];
            int[] area = null;
            try { area = Native.WorkAreaAt(cx, cy); } catch (Exception) { }
            if (area == null) area = new int[] { -32000, -32000, 32000, 32000 };
            min = m.Transform(new Point(area[0], area[1]));
            max = m.Transform(new Point(area[2], area[3]));
            haveArea = true;
            double left, top;
            if (anchor != null)
            {
                // ao lado do ícone; os 12 px são a margem da sombra
                Point a = m.Transform(new Point(anchor[0], anchor[1]));
                Point b = m.Transform(new Point(anchor[2], anchor[3]));
                left = b.X - 8; top = a.Y - 12;
                if (left + w.ActualWidth > max.X) left = a.X - w.ActualWidth + 8;
            }
            else
            {
                Point at = m.Transform(new Point(cursor[0], cursor[1]));
                left = at.X; top = at.Y;
                hint.Text = "Não localizei o ícone na área de trabalho.";
            }
            w.Left = Math.Max(min.X, Math.Min(left, max.X - w.ActualWidth));
            w.Top = Math.Max(min.Y, Math.Min(top, max.Y - w.ActualHeight));
            w.Activate(); search.Focus();
        }

        void Build()
        {
            try
            {
                string typed = search.Text, keep = hint.Text;
                UpdateList();
                string own = hint.Text;
                if (typed.Length > 0) { search.Text = typed; search.CaretIndex = typed.Length; }
                if (hint.Text.Length == 0)
                {
                    foreach (string t in new string[] { dropError, own, keep })
                        if (!string.IsNullOrEmpty(t)) { hint.Text = t; break; }
                }
                Probe.Mark("linhas criadas");
                SetIcons();
                w.UpdateLayout();
            }
            finally
            {
                ShowRows();
                w.Opacity = 1;
                Probe.Mark("janela visivel, cascata iniciada");
            }
        }

        // ---------- lista ----------

        void ClosePopup()
        {
            if (closing) return;
            closing = true;
            if (!animate || w.Opacity < 0.05) { w.Close(); return; }
            // Saída curta (100 ms), mais rápida que a entrada: a janela sobe 6 px e some, o inverso da chegada.
            // Fora do alcance do mouse desde o primeiro quadro, para um segundo clique cair na área de trabalho.
            try
            {
                w.IsHitTestVisible = false;
                if (ease == null) { ease = new CubicEase(); ease.Freeze(); }
                Duration span = new Duration(TimeSpan.FromMilliseconds(100));
                FrameworkElement root = (FrameworkElement)w.Content;
                TranslateTransform move = new TranslateTransform(); root.RenderTransform = move;
                DoubleAnimation fade = new DoubleAnimation(w.Opacity, 0, span); fade.EasingFunction = ease;
                DoubleAnimation slide = new DoubleAnimation(0, -6, span); slide.EasingFunction = ease;
                fade.Completed += delegate { try { w.Close(); } catch (Exception) { } };
                move.BeginAnimation(TranslateTransform.YProperty, slide);
                w.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            catch (Exception) { w.Close(); }
        }

        static string Leaf(string path)
        {
            string l = Path.GetFileName(path.TrimEnd('\\', '/'));
            return l.Length > 0 ? l : path;
        }

        string FolderTarget(string path, bool skipNetwork)
        {
            if (Directory.Exists(path)) return path;
            if (string.Equals(Path.GetExtension(path), ".lnk", StringComparison.OrdinalIgnoreCase))
            {
                // 0x440000: arquivo do OneDrive só na nuvem; ler o atalho baixaria o arquivo
                if (skipNetwork && ((int)File.GetAttributes(path) & 0x440000) != 0) return null;
                string to = Lnk.Target(path);
                if (skipNetwork && to != null && to.StartsWith("\\\\")) return null;
                if (!string.IsNullOrEmpty(to) && Directory.Exists(to)) return to;
            }
            return null;
        }

        void OpenItem(string path)
        {
            string dir = FolderTarget(path, false);
            if (dir != null) { back.Push(new BackEntry(current, path)); current = dir; RefreshList(); return; }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(path);
                psi.UseShellExecute = true;
                Process.Start(psi);
                ClosePopup();
            }
            catch (Exception ex) { hint.Text = "Não foi possível abrir: " + ex.Message; }
        }

        ListBoxItem MakeItem(string path, List<string> pins)
        {
            string label = Naming.Label(path);
            Image img = new Image(); img.Width = 20; img.Height = 20;
            Border icon = new Border(); icon.Width = 20; icon.Height = 20; icon.Child = img;
            TextBlock text = new TextBlock();
            text.Text = label; text.VerticalAlignment = VerticalAlignment.Center; text.Width = 200;
            text.TextTrimming = TextTrimming.CharacterEllipsis; text.Margin = new Thickness(12, 0, 0, 0);
            TextBlock mark = new TextBlock();
            mark.Width = 16; mark.TextAlignment = TextAlignment.Right; mark.VerticalAlignment = VerticalAlignment.Center; mark.Opacity = 0.7;
            if (Pins.Has(pins, Path.GetFileName(path))) mark.Text = "\u2022";
            StackPanel panel = new StackPanel(); panel.Orientation = Orientation.Horizontal;
            panel.Children.Add(icon); panel.Children.Add(text); panel.Children.Add(mark);
            ListBoxItem item = new ListBoxItem();
            item.Content = panel; item.Tag = path; item.ToolTip = label;
            if (animate) item.Opacity = 0;
            AutomationProperties.SetName(item, label);
            item.MouseLeftButtonUp += delegate { if (renaming == null) OpenItem(path); };
            item.MouseRightButtonUp += delegate { ShowMenu(item); };
            return item;
        }

        static bool IsNetworkRoot(string root)
        {
            try { return new DriveInfo(root).DriveType == DriveType.Network; } catch (Exception) { return false; }
        }

        // Só atalhos .lnk têm destino; qualquer falha em ler o atalho conta como "presente" (mostra mesmo assim)
        static bool IsGone(string path)
        {
            if (!string.Equals(Path.GetExtension(path), ".lnk", StringComparison.OrdinalIgnoreCase)) return false;
            try
            {
                if (((int)File.GetAttributes(path) & 0x440000) != 0) return false;   // só na nuvem: ler baixaria o arquivo
                return Reach.Gone(Lnk.Target(path), IsNetworkRoot);
            }
            catch (Exception) { return false; }
        }

        void UpdateList()
        {
            renaming = null; search.IsEnabled = true;
            list.Items.Clear(); search.Clear(); search.Focus(); hint.Text = "";
            title.Text = back.Count > 0 ? "\u2039  " + Leaf(current) : name;
            if (!Directory.Exists(current)) { hint.Text = "Pasta não encontrada: " + current; return; }
            List<string> entries;
            try { entries = Listing.Entries(current); }
            catch (Exception ex) { hint.Text = "Não foi possível ler a pasta: " + ex.Message; return; }
            // atalhos para HD externo desconectado (ou destino apagado) não entram na lista
            int gone = 0;
            if (!current.StartsWith("\\\\"))
                entries.RemoveAll(delegate(string p) { if (!IsGone(p)) return false; gone++; return true; });
            List<string> pins = Pins.Read(current);
            foreach (string p in entries) list.Items.Add(MakeItem(p, pins));
            if (list.Items.Count == 0 && gone > 0) hint.Text = "Nenhum atalho disponível: " + gone + " apontam para um disco ou pasta que não está conectado.";
            else if (list.Items.Count == 0) hint.Text = "Pasta vazia. Copie um atalho ou programa e aperte Ctrl+V, ou use \"Abrir no Explorador\".";
        }

        void LoadIcon(ListBoxItem item)
        {
            StackPanel p = (StackPanel)item.Content;
            string path = (string)item.Tag;
            try { ((Image)((Border)p.Children[0]).Child).Source = Icons.Get(path); } catch (Exception) { }
            try { if (FolderTarget(path, true) != null) ((TextBlock)p.Children[2]).Text = "\u203A"; } catch (Exception) { }
        }

        // Carregamento em dois tempos, para a entrada acontecer de uma vez só:
        // 1) antes da cascata, as linhas visíveis ganham ícone e marcador até gastar 150 ms (o que cabe na primeira tela);
        // 2) o resto espera a cascata acabar e vem uma linha por vez, fora da vista.
        void SetIcons()
        {
            Stopwatch clock = Stopwatch.StartNew();
            List<ListBoxItem> rest = new List<ListBoxItem>();
            foreach (ListBoxItem item in list.Items)
            {
                if (item.Visibility == Visibility.Visible && clock.ElapsedMilliseconds < 150) LoadIcon(item); else rest.Add(item);
            }
            Probe.Mark(string.Format("icones antes da cascata: {0} de {1} em {2} ms", list.Items.Count - rest.Count, list.Items.Count, clock.ElapsedMilliseconds));
            if (iconTimer != null) iconTimer.Stop();
            if (rest.Count == 0) return;
            later = rest;
            iconTimer = new DispatcherTimer();
            iconTimer.Interval = TimeSpan.FromMilliseconds(animate ? 450 : 30);
            iconTimer.Tick += delegate
            {
                iconTimer.Stop();
                foreach (ListBoxItem item in later)
                {
                    ListBoxItem it = item;
                    w.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { LoadIcon(it); }));
                }
            };
            iconTimer.Start();
        }

        // Cascata: primeiro prepara todas as animações, depois inicia todas juntas. Criar os objetos durante o início
        // atrasava cada linha em relação à anterior e a escada se achatava.
        void ShowRows()
        {
            if (!animate) return;
            try
            {
                if (ease == null) { ease = new CubicEase(); ease.Freeze(); }
                List<UIElement> rows = new List<UIElement>();
                rows.Add(title); rows.Add(search);
                int n = 0;
                foreach (ListBoxItem it in list.Items)
                {
                    if (it.Visibility == Visibility.Visible && n < 11) { rows.Add(it); n++; } else it.Opacity = 1;
                }
                rows.Add(Find("Sep")); rows.Add(open);
                Duration span = new Duration(TimeSpan.FromMilliseconds(200));
                List<object[]> plan = new List<object[]>();
                int i = 0;
                foreach (UIElement row in rows)
                {
                    TimeSpan begin = TimeSpan.FromMilliseconds(i * 20);
                    DoubleAnimation fade = new DoubleAnimation(0, 1, span); fade.EasingFunction = ease; fade.BeginTime = begin;
                    DoubleAnimation slide = new DoubleAnimation(-10, 0, span); slide.EasingFunction = ease; slide.BeginTime = begin;
                    TranslateTransform move = new TranslateTransform(); row.RenderTransform = move;
                    plan.Add(new object[] { row, move, fade, slide });
                    i++;
                }
                foreach (object[] p in plan)
                {
                    ((UIElement)p[0]).BeginAnimation(UIElement.OpacityProperty, (DoubleAnimation)p[2]);
                    ((TranslateTransform)p[1]).BeginAnimation(TranslateTransform.YProperty, (DoubleAnimation)p[3]);
                }
            }
            catch (Exception)
            {
                // nunca deixar a janela vazia por causa da animação
                foreach (UIElement e in new UIElement[] { title, search, Find("Sep"), open })
                {
                    e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 1;
                }
                foreach (ListBoxItem it in list.Items) { it.BeginAnimation(UIElement.OpacityProperty, null); it.Opacity = 1; }
            }
        }

        void RefreshList() { UpdateList(); SetIcons(); ShowRows(); }

        void GoBack()
        {
            if (back.Count == 0) return;
            BackEntry from = back.Pop();
            current = from.Dir;
            RefreshList();
            foreach (ListBoxItem item in list.Items)
            {
                if ((string)item.Tag == from.Item) { item.IsSelected = true; list.ScrollIntoView(item); break; }
            }
        }

        // ---------- busca ----------

        void FindTyped()
        {
            if (renaming != null) return;
            list.SelectedIndex = -1; hint.Text = "";
            string typed = search.Text.TrimStart();
            List<string> labels = new List<string>();
            foreach (ListBoxItem it in list.Items) labels.Add((string)it.ToolTip);
            SearchResult r = Search.Run(labels, typed);
            for (int i = 0; i < list.Items.Count; i++)
                ((ListBoxItem)list.Items[i]).Visibility = r.Visible[i] ? Visibility.Visible : Visibility.Collapsed;
            if (r.Pick >= 0)
            {
                ListBoxItem pick = (ListBoxItem)list.Items[r.Pick];
                pick.IsSelected = true; list.ScrollIntoView(pick);
            }
            else if (typed.Length > 0) hint.Text = "Nada encontrado para \"" + typed + "\".";
        }

        void MoveSelection(int step)
        {
            bool[] vis = new bool[list.Items.Count];
            for (int i = 0; i < vis.Length; i++) vis[i] = ((ListBoxItem)list.Items[i]).Visibility == Visibility.Visible;
            int to = Search.Move(vis, list.SelectedIndex, step);
            if (to < 0 || to >= vis.Length) return;
            list.SelectedIndex = to;
            list.ScrollIntoView(list.Items[to]);
        }

        // ---------- ações sobre os itens ----------

        // Cria os atalhos na pasta atual. Devolve um aviso (ou "") com o que não entrou.
        string AddItems(IEnumerable<string> paths, bool move)
        {
            if (!Directory.Exists(current)) return "Pasta não encontrada: " + current;
            foreach (string src in paths)
            {
                string source = src;
                bool isLink = Naming.IsLink(src);
                string baseName = Naming.ShortcutBase(src, Directory.Exists(src));
                // Atalho com o mesmo nome substitui o que já está na pasta. Para um arquivo ou pasta
                // que vira atalho, só substitui se apontar para o mesmo lugar; senão entra como "x (2)".
                string dest;
                if (isLink)
                    dest = Naming.WritePath(current, baseName, Path.GetExtension(src), delegate(string d) { return true; });
                else
                    dest = Naming.WritePath(current, baseName, ".lnk", delegate(string d)
                    { try { return string.Equals(Lnk.Target(d), source, StringComparison.OrdinalIgnoreCase); } catch (Exception) { return false; } });
                if (isLink && string.Equals(Path.GetFullPath(src), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase)) continue;
                if (isLink && move)
                {
                    // Sem permissão para tirar da origem (ex.: área de trabalho pública), copia por cima
                    try { Clear(dest); File.Move(src, dest); Native.ShellMoved(src, dest); }
                    catch (Exception) { Clear(dest); File.Copy(src, dest, true); }
                }
                else if (isLink) { Clear(dest); File.Copy(src, dest, true); }
                else Lnk.Create(dest, src);
            }
            return "";
        }

        // Tira o somente-leitura de um arquivo que vai ser substituído; File.Move exige o destino livre
        static void Clear(string dest)
        {
            if (!File.Exists(dest)) return;
            File.SetAttributes(dest, FileAttributes.Normal);
            File.Delete(dest);
        }

        void ShowMenu(ListBoxItem item)
        {
            target = item; item.IsSelected = true;
            pinItem.Header = Pins.Has(Pins.Read(current), Path.GetFileName((string)item.Tag)) ? "Desafixar do topo" : "Fixar no topo";
            menu.PlacementTarget = item; menu.IsOpen = true;
        }

        void SwitchPin()
        {
            Pins.Toggle(current, Path.GetFileName((string)target.Tag));
            RefreshList();
        }

        void ShowLocation()
        {
            string path = (string)target.Tag;
            if (string.Equals(Path.GetExtension(path), ".lnk", StringComparison.OrdinalIgnoreCase))
            {
                string to = Lnk.Target(path);
                if (!string.IsNullOrEmpty(to) && (File.Exists(to) || Directory.Exists(to))) path = to;
            }
            Process.Start("explorer.exe", "/select,\"" + path + "\"");
            ClosePopup();
        }

        void StartRename()
        {
            string path = (string)target.Tag;
            bool isDir = Directory.Exists(path);
            TextBox box = new TextBox();
            box.Text = isDir ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);
            box.Width = 200; box.Margin = new Thickness(12, 0, 0, 0);
            renaming = new Renaming();
            renaming.Full = path; renaming.Box = box; renaming.Ext = isDir ? "" : Path.GetExtension(path);
            search.IsEnabled = false;
            StackPanel panel = (StackPanel)target.Content;
            panel.Children.RemoveAt(1); panel.Children.Insert(1, box);
            w.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { box.Focus(); box.SelectAll(); }));
        }

        void CompleteRename()
        {
            Renaming r = renaming;
            string fresh = Naming.CleanNewName(r.Box.Text);
            string oldLeaf = Path.GetFileName(r.Full);
            string problem = "";
            if (fresh.Length > 0 && !string.Equals(fresh + r.Ext, oldLeaf, StringComparison.Ordinal))
            {
                try
                {
                    string dest = Path.Combine(current, fresh + r.Ext);
                    if (Directory.Exists(r.Full)) Directory.Move(r.Full, dest); else File.Move(r.Full, dest);
                    Pins.Rename(current, oldLeaf, fresh + r.Ext);
                }
                catch (Exception ex) { problem = "Não foi possível renomear: " + ex.Message; }
            }
            RefreshList();
            hint.Text = problem;
        }

        void RemoveTarget()
        {
            asking = true;   // a caixa de diálogo tira o foco; sem isto o widget fecharia
            try
            {
                string path = (string)target.Tag;
                bool isDir = Directory.Exists(path);
                string root = Path.GetPathRoot(path);
                bool noBin = root.StartsWith("\\\\") || new DriveInfo(root).DriveType != DriveType.Fixed;
                string what = isDir ? "a PASTA inteira" : (Naming.IsLink(path) ? "o atalho" : "o ARQUIVO");
                string msg = "Mover para a Lixeira " + what + " \"" + Path.GetFileName(path) + "\"?";
                if (noBin) msg += "\n\nEsta unidade pode não ter Lixeira: a exclusão pode ser definitiva.";
                if (MessageBox.Show(w, msg, name, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                Recycler.Delete(path, isDir);
                Pins.Remove(current, Path.GetFileName(path));
                RefreshList();
            }
            catch (Exception ex) { hint.Text = "Não foi possível remover: " + ex.Message; }
            finally { asking = false; w.Activate(); search.Focus(); }
        }

        // ---------- teclado e arrasto ----------

        void OnKey(object sender, KeyEventArgs e)
        {
            if (renaming != null)
            {
                if (e.Key == Key.Return) { e.Handled = true; CompleteRename(); }
                else if (e.Key == Key.Escape) { e.Handled = true; RefreshList(); }
                return;
            }
            ListBoxItem sel = list.SelectedItem as ListBoxItem;
            bool empty = search.Text.Length == 0;
            if (e.Key == Key.Escape) { if (!empty) { e.Handled = true; search.Clear(); } else ClosePopup(); }
            // Com texto na barra, Backspace e Delete editam a busca. IsRepeat: segurar para apagar não volta de pasta.
            else if (e.Key == Key.Back) { if (empty) { e.Handled = true; if (!e.IsRepeat) GoBack(); } }
            else if (e.Key == Key.Down) { e.Handled = true; MoveSelection(1); }
            else if (e.Key == Key.Up) { e.Handled = true; MoveSelection(-1); }
            else if (e.Key == Key.PageDown) { e.Handled = true; MoveSelection(10); }
            else if (e.Key == Key.PageUp) { e.Handled = true; MoveSelection(-10); }
            else if (e.Key == Key.Home && empty) { e.Handled = true; MoveSelection(-list.Items.Count); }
            else if (e.Key == Key.End && empty) { e.Handled = true; MoveSelection(list.Items.Count); }
            else if (e.Key == Key.Return && sel != null && !open.IsKeyboardFocused) { e.Handled = true; OpenItem((string)sel.Tag); }
            else if (e.Key == Key.F2 && sel != null) { target = sel; StartRename(); }
            else if (e.Key == Key.Delete && sel != null && empty) { target = sel; RemoveTarget(); }
            else if (e.Key == Key.Apps && sel != null) { e.Handled = true; ShowMenu(sel); }
            else if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && Clipboard.ContainsFileDropList())
            {
                e.Handled = true;
                try
                {
                    List<string> files = new List<string>();
                    foreach (string f in Clipboard.GetFileDropList()) files.Add(f);
                    string note = AddItems(files, false);
                    RefreshList(); hint.Text = note;
                }
                catch (Exception ex) { hint.Text = "Não foi possível colar: " + ex.Message; }
            }
        }

        void OnDrop(object sender, DragEventArgs e)
        {
            watch.Stop();
            if (renaming != null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            try
            {
                string note = AddItems((string[])e.Data.GetData(DataFormats.FileDrop), false);
                RefreshList(); hint.Text = note;
            }
            catch (Exception ex) { hint.Text = "Não foi possível adicionar: " + ex.Message; }
            w.Activate();
        }
    }
}
