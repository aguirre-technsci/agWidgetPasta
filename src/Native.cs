// Chamadas ao Windows: posição do ícone, ícones do Explorer, mouse e atalhos (.lnk).
using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace AgWidgetPasta
{
    public static class Native
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public int dwFlags; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref PT p);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out PT p);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(PT pt, int flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFO mi);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr a, IntPtr size, int type, int protect);
        [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr p, IntPtr a, IntPtr size, int type);
        [DllImport("kernel32.dll")] static extern bool WriteProcessMemory(IntPtr p, IntPtr a, byte[] b, IntPtr size, IntPtr done);
        [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr p, IntPtr a, byte[] b, IntPtr size, IntPtr done);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int evt, uint flags, string item1, string item2);

        // File.Move não avisa o Explorer; sem isto a área de trabalho só atualiza com F5.
        // Chame depois de mover (from = origem, to = destino) ou de criar (from = null).
        public static void ShellMoved(string from, string to)
        {
            const uint PATH = 0x0005 | 0x2000;   // SHCNF_PATHW | SHCNF_FLUSHNOWAIT
            try
            {
                if (from != null) SHChangeNotify(0x00000004, PATH, from, null);          // SHCNE_DELETE
                if (to != null) SHChangeNotify(0x00000002, PATH, to, null);              // SHCNE_CREATE
                string dir = System.IO.Path.GetDirectoryName(from ?? to);
                if (dir != null) SHChangeNotify(0x00001000, PATH, dir, null);            // SHCNE_UPDATEDIR
            }
            catch (Exception) { }   // só cosmético: nunca derruba a ação
        }

        // Botão esquerdo ou direito apertado (pode ser um arrasto vindo de outro programa)
        public static bool MouseDown()
        {
            return (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0;
        }

        public static int[] CursorPos()
        {
            PT p;
            GetCursorPos(out p);
            return new int[] { p.X, p.Y };
        }

        // Área útil (sem a barra de tarefas) do monitor que contém o ponto: left, top, right, bottom
        public static int[] WorkAreaAt(int x, int y)
        {
            PT p; p.X = x; p.Y = y;
            IntPtr mon = MonitorFromPoint(p, 2);   // 2 = o monitor mais próximo
            MONITORINFO mi = new MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            if (mon == IntPtr.Zero || !GetMonitorInfo(mon, ref mi)) return null;
            return new int[] { mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Right, mi.rcWork.Bottom };
        }

        // Retângulo do ícone "name" na área de trabalho, em pixels de tela: left, top, right, bottom.
        // Pergunta à lista do Explorer: reserva um buffer no processo dele, grava e lê nele e o libera (o único jeito de saber onde o ícone está).
        public static int[] IconRect(string name)
        {
            IntPtr view = FindWindowEx(FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null), worker = IntPtr.Zero;
            while (view == IntPtr.Zero && (worker = FindWindowEx(IntPtr.Zero, worker, "WorkerW", null)) != IntPtr.Zero)
                view = FindWindowEx(worker, IntPtr.Zero, "SHELLDLL_DefView", null);
            IntPtr list = FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
            if (list == IntPtr.Zero) return null;
            uint pid; GetWindowThreadProcessId(list, out pid);
            IntPtr proc = OpenProcess(0x38, false, pid);
            if (proc == IntPtr.Zero) return null;
            IntPtr mem = VirtualAllocEx(proc, IntPtr.Zero, (IntPtr)4096, 0x3000, 4);
            try
            {
                if (mem == IntPtr.Zero) return null;
                IntPtr text = (IntPtr)(mem.ToInt64() + 512);
                int count = (int)SendMessage(list, 0x1004, IntPtr.Zero, IntPtr.Zero);   // LVM_GETITEMCOUNT
                for (int i = 0; i < count; i++)
                {
                    byte[] item = new byte[96];
                    BitConverter.GetBytes(text.ToInt64()).CopyTo(item, 24);
                    BitConverter.GetBytes(260).CopyTo(item, 32);
                    WriteProcessMemory(proc, mem, item, (IntPtr)item.Length, IntPtr.Zero);
                    int len = (int)SendMessage(list, 0x1073, (IntPtr)i, mem);            // LVM_GETITEMTEXTW
                    byte[] chars = new byte[520];
                    ReadProcessMemory(proc, text, chars, (IntPtr)chars.Length, IntPtr.Zero);
                    if (System.Text.Encoding.Unicode.GetString(chars, 0, Math.Max(0, Math.Min(len, 259)) * 2) != name) continue;
                    byte[] rect = new byte[16];
                    WriteProcessMemory(proc, mem, rect, (IntPtr)16, IntPtr.Zero);
                    SendMessage(list, 0x100E, (IntPtr)i, mem);                           // LVM_GETITEMRECT
                    ReadProcessMemory(proc, mem, rect, (IntPtr)16, IntPtr.Zero);
                    PT a = new PT(); a.X = BitConverter.ToInt32(rect, 0); a.Y = BitConverter.ToInt32(rect, 4);
                    PT b = new PT(); b.X = BitConverter.ToInt32(rect, 8); b.Y = BitConverter.ToInt32(rect, 12);
                    ClientToScreen(list, ref a); ClientToScreen(list, ref b);
                    return new int[] { a.X, a.Y, b.X, b.Y };
                }
                return null;
            }
            finally
            {
                if (mem != IntPtr.Zero) VirtualFreeEx(proc, mem, IntPtr.Zero, 0x8000);
                CloseHandle(proc);
            }
        }

        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr ctx, [In] ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IFactory item);

        // Ícone do Explorer em 48 px (flags 5: aceita maior e só ícone, sem miniatura). Devolve um HBITMAP, ou 0.
        public static IntPtr IconHandle(string path)
        {
            Guid iid = typeof(IFactory).GUID; IFactory f; IntPtr h;
            SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out f);
            SIZE s; s.cx = 48; s.cy = 48;
            return f.GetImage(s, 5, out h) == 0 ? h : IntPtr.Zero;
        }

        public static void FreeBitmap(IntPtr h) { DeleteObject(h); }
    }

    // Atalhos .lnk pelo WScript.Shell (o mesmo que o PowerShell usava), por chamadas tardias
    public static class Lnk
    {
        static object shell;

        static object Shell()
        {
            if (shell == null) shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            return shell;
        }

        static object Open(string path)
        {
            object s = Shell();
            return s.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, s, new object[] { path });
        }

        static string Get(object o, string prop)
        {
            return (string)o.GetType().InvokeMember(prop, BindingFlags.GetProperty, null, o, null);
        }

        static void Set(object o, string prop, string value)
        {
            o.GetType().InvokeMember(prop, BindingFlags.SetProperty, null, o, new object[] { value });
        }

        public static string Target(string lnk) { return Get(Open(lnk), "TargetPath"); }
        public static string Arguments(string lnk) { return Get(Open(lnk), "Arguments"); }

        public static void Create(string lnk, string target)
        {
            object l = Open(lnk);
            Set(l, "TargetPath", target);
            l.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
        }
    }
}
