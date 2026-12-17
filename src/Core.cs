// Lógica sem tela e sem Windows: dá para testar em qualquer sistema (tests/Tests.cs).
// Compatível com C# 5 (o csc que vem com o Windows): sem $"", sem ?. e sem membros com =>.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

[assembly: AssemblyTitle("agWidgetPasta")]
[assembly: AssemblyVersion(AgWidgetPasta.Info.Version)]
[assembly: AssemblyFileVersion(AgWidgetPasta.Info.Version)]

namespace AgWidgetPasta
{
    public static class Info
    {
        public const string Version = "0.4.1";
    }

    // Linha de comando: -Folder <pasta> -Name <nome> [arquivos soltos no ícone]
    public class Options
    {
        public string Folder;
        public string Name = "Atalhos";
        public List<string> Dropped = new List<string>();

        public static Options Parse(string[] args, string defaultFolder)
        {
            Options o = new Options();
            o.Folder = defaultFolder;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-Folder", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) o.Folder = args[++i];
                else if (string.Equals(args[i], "-Name", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) o.Name = args[++i];
                else if (args[i].Length > 0) o.Dropped.Add(args[i]);
            }
            return o;
        }
    }

    public static class Naming
    {
        static string Clean(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c.ToString(), "");
            return s;
        }

        // Nome do atalho criado para um arquivo ou pasta. ".env" mantém o nome inteiro.
        public static string ShortcutBase(string src, bool isDir)
        {
            string leaf = Path.GetFileName(src.TrimEnd('\\', '/'));
            if (leaf.Length == 0) leaf = Clean(src);   // raiz de unidade, ex.: D:\
            if (isDir) return leaf;
            string b = Path.GetFileNameWithoutExtension(leaf);
            return b.Length > 0 ? b : leaf;
        }

        // Onde gravar: o primeiro nome livre ("x", "x (2)"...) ou o do item que "replace" manda substituir.
        public static string WritePath(string dir, string baseName, string ext, Func<string, bool> replace)
        {
            int n = 1;
            string dest = Path.Combine(dir, baseName + ext);
            while (File.Exists(dest) || Directory.Exists(dest))
            {
                if (replace(dest)) return dest;
                n++;
                dest = Path.Combine(dir, baseName + " (" + n + ")" + ext);
            }
            return dest;
        }

        public static bool IsLink(string path)
        {
            string e = Path.GetExtension(path);
            return string.Equals(e, ".lnk", StringComparison.OrdinalIgnoreCase) || string.Equals(e, ".url", StringComparison.OrdinalIgnoreCase);
        }

        // O que aparece na lista: atalhos sem a extensão
        public static string Label(string path)
        {
            return IsLink(path) ? Path.GetFileNameWithoutExtension(path) : Path.GetFileName(path);
        }

        public static string CleanNewName(string typed)
        {
            return Regex.Replace(typed ?? "", "[\\\\/:*?\"<>|]", "").Trim();
        }

        // Compara em blocos de 64 KB, para não carregar um arquivo grande inteiro na memória
        public static bool SameContent(string a, string b)
        {
            if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
            using (FileStream x = File.OpenRead(a))
            using (FileStream y = File.OpenRead(b))
            {
                byte[] bx = new byte[65536], by = new byte[65536];
                while (true)
                {
                    int n = ReadFull(x, bx);
                    if (n != ReadFull(y, by)) return false;
                    if (n == 0) return true;
                    for (int i = 0; i < n; i++) if (bx[i] != by[i]) return false;
                }
            }
        }

        static int ReadFull(Stream s, byte[] buf)
        {
            int total = 0;
            while (total < buf.Length)
            {
                int r = s.Read(buf, total, buf.Length - total);
                if (r == 0) break;
                total += r;
            }
            return total;
        }
    }

    public class SearchResult
    {
        public bool[] Visible;
        public int Pick = -1;   // índice marcado, ou -1
    }

    public static class Search
    {
        // Mostra só o que contém o texto (sem acento nem maiúsculas); marca primeiro quem começa com ele
        public static SearchResult Run(IList<string> labels, string typed)
        {
            SearchResult r = new SearchResult();
            r.Visible = new bool[labels.Count];
            typed = (typed ?? "").TrimStart();
            if (typed.Length == 0)
            {
                for (int i = 0; i < labels.Count; i++) r.Visible[i] = true;
                return r;
            }
            CompareInfo ci = CultureInfo.CurrentCulture.CompareInfo;
            int first = -1, prefix = -1;
            for (int i = 0; i < labels.Count; i++)
            {
                int at = ci.IndexOf(labels[i], typed, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);
                if (at < 0) continue;
                r.Visible[i] = true;
                if (first < 0) first = i;
                if (at == 0 && prefix < 0) prefix = i;
            }
            r.Pick = prefix >= 0 ? prefix : first;
            return r;
        }

        // Move a marcação entre os itens visíveis; "current" e o retorno são índices da lista inteira
        public static int Move(bool[] visible, int current, int step)
        {
            List<int> shown = new List<int>();
            for (int i = 0; i < visible.Length; i++) if (visible[i]) shown.Add(i);
            if (shown.Count == 0) return current;
            int at = Math.Max(0, Math.Min(shown.IndexOf(current) + step, shown.Count - 1));
            return shown[at];
        }
    }

    // Itens fixados: um nome por linha em ".fixados" (oculto), em cada pasta
    public static class Pins
    {
        public const string FileName = ".fixados";
        public const string TempSuffix = ".novo";

        public static List<string> Read(string folder)
        {
            string file = Path.Combine(folder, FileName);
            List<string> names = new List<string>();
            if (!File.Exists(file)) return names;
            foreach (string line in File.ReadAllLines(file, Encoding.UTF8)) if (line.Trim().Length > 0) names.Add(line.Trim());
            return names;
        }

        public static bool Has(List<string> pins, string name)
        {
            foreach (string p in pins) if (string.Equals(p, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static void Write(string folder, List<string> names)
        {
            string file = Path.Combine(folder, FileName);
            string tmp = file + TempSuffix;   // grava o novo antes de apagar o antigo: uma falha no meio não perde os fixados
            if (names.Count == 0) { if (File.Exists(file)) File.Delete(file); return; }
            try
            {
                if (File.Exists(tmp)) File.Delete(tmp);
                File.WriteAllLines(tmp, names.ToArray(), new UTF8Encoding(true));
                if (File.Exists(file)) File.Delete(file);
                File.Move(tmp, file);
            }
            catch (Exception)
            {
                try { if (File.Exists(file) && File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { }
                throw;
            }
            try { File.SetAttributes(file, FileAttributes.Hidden); } catch (Exception) { }
        }

        public static void Toggle(string folder, string name)
        {
            List<string> pins = Read(folder);
            if (Has(pins, name)) pins.RemoveAll(delegate(string p) { return string.Equals(p, name, StringComparison.OrdinalIgnoreCase); });
            else pins.Add(name);
            Write(folder, pins);
        }

        public static void Rename(string folder, string oldName, string newName)
        {
            List<string> pins = Read(folder);
            if (!Has(pins, oldName)) return;
            pins.RemoveAll(delegate(string p) { return string.Equals(p, oldName, StringComparison.OrdinalIgnoreCase); });
            pins.Add(newName);
            Write(folder, pins);
        }

        public static void Remove(string folder, string name)
        {
            List<string> pins = Read(folder);
            if (pins.RemoveAll(delegate(string p) { return string.Equals(p, name, StringComparison.OrdinalIgnoreCase); }) > 0) Write(folder, pins);
        }
    }

    // Atalho cujo destino não está do outro lado (HD externo desconectado, arquivo apagado): some da lista.
    // Na dúvida, mostra: só some quando dá para afirmar que o destino não existe.
    public static class Reach
    {
        static bool Exists(string p) { return File.Exists(p) || Directory.Exists(p); }

        public static bool Gone(string target, Func<string, bool> isNetwork)
        {
            if (string.IsNullOrEmpty(target)) return false;          // sem caminho (loja, item do shell): não dá para saber
            if (target.IndexOf('%') >= 0) return false;              // variável de ambiente não expandida
            if (target.StartsWith("\\\\")) return false;               // \\servidor\pasta: testar travaria se a rede caiu
            string root = Path.GetPathRoot(target);
            if (string.IsNullOrEmpty(root)) return false;            // caminho relativo
            if (isNetwork(root)) return false;                       // unidade de rede mapeada: idem
            if (Exists(target)) return false;
            // o WScript.Shell pode devolver "Program Files" para um programa de 32 bits que está em "Program Files (x86)"
            string sep = Path.DirectorySeparatorChar.ToString();
            string pf = sep + "Program Files" + sep;
            int at = target.IndexOf(pf, StringComparison.OrdinalIgnoreCase);
            if (at >= 0 && Exists(target.Substring(0, at) + sep + "Program Files (x86)" + sep + target.Substring(at + pf.Length))) return false;
            return true;
        }
    }

    public static class Listing
    {
        // Itens visíveis da pasta (sem ocultos/sistema nem o ".fixados"), fixados primeiro e depois por nome
        public static List<string> Entries(string folder)
        {
            List<string> all = new List<string>();
            foreach (string p in Directory.GetFileSystemEntries(folder))
            {
                string leaf = Path.GetFileName(p);
                if (leaf == Pins.FileName || leaf == Pins.FileName + Pins.TempSuffix) continue;
                try
                {
                    FileAttributes a = File.GetAttributes(p);
                    if ((a & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                }
                catch (Exception) { }   // não deu para ler os atributos: mostra mesmo assim
                all.Add(p);
            }
            Order(all, Pins.Read(folder));
            return all;
        }

        public static void Order(List<string> paths, List<string> pins)
        {
            paths.Sort(delegate(string a, string b)
            {
                bool pa = Pins.Has(pins, Path.GetFileName(a)), pb = Pins.Has(pins, Path.GetFileName(b));
                if (pa != pb) return pa ? -1 : 1;
                return string.Compare(Path.GetFileName(a), Path.GetFileName(b), StringComparison.CurrentCultureIgnoreCase);
            });
        }
    }
}
