// Testes da lógica sem tela (Core.cs). Rodados por tests\Verificar.ps1.
using System;
using System.Collections.Generic;
using System.IO;
using AgWidgetPasta;

static class Tests
{
    static int fails;

    static void Check(string name, bool ok)
    {
        Console.WriteLine((ok ? "ok      " : "FALHOU  ") + name);
        if (!ok) fails++;
    }

    static string Temp()
    {
        string d = Path.Combine(Path.GetTempPath(), "agw-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return d;
    }

    static string Pick(string typed, out int shown)
    {
        string[] labels = { "Paint", "Pokémon", "Steam" };
        SearchResult r = Search.Run(labels, typed);
        shown = 0;
        foreach (bool v in r.Visible) if (v) shown++;
        return r.Pick >= 0 ? labels[r.Pick] : null;
    }

    static int Main()
    {
        // linha de comando
        Options o = Options.Parse(new string[] { "-Folder", "C:\\Jogos", "-Name", "Meus Jogos", "C:\\a b.txt", "D:\\c.lnk" }, "padrao");
        Check("linha de comando: pasta e nome", o.Folder == "C:\\Jogos" && o.Name == "Meus Jogos");
        Check("linha de comando: arquivos soltos", o.Dropped.Count == 2 && o.Dropped[0] == "C:\\a b.txt");
        Check("linha de comando: sem argumentos usa o padrão", Options.Parse(new string[0], "padrao").Folder == "padrao");

        // nomes dos atalhos
        Check(".env mantém o nome", Naming.ShortcutBase(Path.Combine("x", ".env"), false) == ".env");
        Check("arquivo perde a extensão", Naming.ShortcutBase(Path.Combine("x", "relatorio.docx"), false) == "relatorio");
        Check("pasta mantém o nome", Naming.ShortcutBase(Path.Combine("x", "Jogos.antigos"), true) == "Jogos.antigos");
        Check("rótulo de atalho sem extensão", Naming.Label(Path.Combine("x", "Steam.lnk")) == "Steam" && Naming.Label(Path.Combine("x", "nota.txt")) == "nota.txt");
        Check("nome novo sem caracteres inválidos", Naming.CleanNewName(" a/b:c? ") == "abc");

        string dir = Temp();
        try
        {
            string first = Naming.WritePath(dir, "relatorio", ".lnk", delegate(string d) { return false; });
            File.WriteAllText(first, "docx");
            string second = Naming.WritePath(dir, "relatorio", ".lnk", delegate(string d) { return false; });
            Check("segundo nome igual vira (2)", Path.GetFileName(second) == "relatorio (2).lnk");
            Check("item repetido é substituído", Naming.WritePath(dir, "relatorio", ".lnk", delegate(string d) { return true; }) == first);
            File.WriteAllText(second, "docx");
            Check("substitui o (2) quando é ele o repetido", Naming.WritePath(dir, "relatorio", ".lnk", delegate(string d) { return d == second; }) == second);

            // fixados
            File.WriteAllText(Path.Combine(dir, "b.lnk"), "");
            File.WriteAllText(Path.Combine(dir, "A.lnk"), "");
            Pins.Toggle(dir, "b.lnk");
            Check("fixar grava o nome", Pins.Has(Pins.Read(dir), "B.LNK"));
            List<string> list = Listing.Entries(dir);
            Check("fixado vem primeiro, depois por nome", Path.GetFileName(list[0]) == "b.lnk" && Path.GetFileName(list[1]) == "A.lnk");
            Check("lista não mostra o .fixados", list.TrueForAll(delegate(string p) { return Path.GetFileName(p) != ".fixados"; }));
            Pins.Rename(dir, "b.lnk", "c.lnk");
            Check("renomear troca o nome fixado", Pins.Has(Pins.Read(dir), "c.lnk") && !Pins.Has(Pins.Read(dir), "b.lnk"));
            Pins.Remove(dir, "c.lnk");
            Pins.Toggle(dir, "x.lnk");
            Check("fixar não deixa arquivo temporário", !File.Exists(Path.Combine(dir, ".fixados.novo")) && Pins.Has(Pins.Read(dir), "x.lnk"));
            Pins.Remove(dir, "x.lnk");
            Check("remover apaga o .fixados vazio", !File.Exists(Path.Combine(dir, ".fixados")));
        }
        finally { Directory.Delete(dir, true); }

        // atalho com destino ausente
        string rd = Temp();
        try
        {
            string real = Path.Combine(rd, "real.txt");
            File.WriteAllText(real, "x");
            Func<string, bool> notNet = delegate(string r) { return false; };
            Func<string, bool> isNet = delegate(string r) { return true; };
            Check("destino existente não some", !Reach.Gone(real, notNet));
            Check("destino apagado some", Reach.Gone(Path.Combine(rd, "sumiu.txt"), notNet));
            Check("pasta de destino existente não some", !Reach.Gone(rd, notNet));
            Check("atalho sem destino não some", !Reach.Gone("", notNet) && !Reach.Gone(null, notNet));
            Check("unidade de rede não é testada", !Reach.Gone(Path.Combine(rd, "sumiu.txt"), isNet));
            Check("caminho UNC não é testado", !Reach.Gone("\\\\servidor\\pasta\\a.exe", notNet));
            Check("variável de ambiente não some", !Reach.Gone("%windir%\\x.exe", notNet));
            string sep = Path.DirectorySeparatorChar.ToString();
            Directory.CreateDirectory(Path.Combine(rd, "Program Files (x86)"));
            File.WriteAllText(Path.Combine(rd, "Program Files (x86)", "a.exe"), "");
            Check("Program Files de 32 bits não some", !Reach.Gone(rd + sep + "Program Files" + sep + "a.exe", notNet));
        }
        finally { Directory.Delete(rd, true); }

        // comparação de conteúdo
        string sd = Temp();
        try
        {
            byte[] big = new byte[200000];
            for (int i = 0; i < big.Length; i++) big[i] = (byte)(i % 251);
            byte[] other = (byte[])big.Clone();
            other[150000] = (byte)(other[150000] ^ 1);
            string p1 = Path.Combine(sd, "a.bin"), p2 = Path.Combine(sd, "b.bin"), p3 = Path.Combine(sd, "c.bin"), p4 = Path.Combine(sd, "d.bin");
            File.WriteAllBytes(p1, big); File.WriteAllBytes(p2, big); File.WriteAllBytes(p3, other); File.WriteAllBytes(p4, new byte[10]);
            Check("mesmo conteúdo, maior que o bloco de leitura", Naming.SameContent(p1, p2));
            Check("conteúdo diferente no meio do arquivo", !Naming.SameContent(p1, p3));
            Check("tamanho diferente", !Naming.SameContent(p1, p4));
        }
        finally { Directory.Delete(sd, true); }

        // busca
        int shown;
        Check("\"po\" marca Pokémon", Pick("po", out shown) == "Pokémon");
        Check("\"poke\" ignora o acento", Pick("poke", out shown) == "Pokémon");
        Check("\"mon\" acha no meio e filtra", Pick("mon", out shown) == "Pokémon" && shown == 1);
        Check("começo do nome vence o meio", Pick("p", out shown) == "Paint" && shown == 2);
        Check("sem resultado não marca nada", Pick("zzz", out shown) == null && shown == 0);
        Check("busca vazia mostra tudo", Pick("", out shown) == null && shown == 3);

        // setas
        bool[] vis = { true, false, true, true };
        Check("seta para baixo marca o primeiro", Search.Move(vis, -1, 1) == 0);
        Check("seta para baixo pula o escondido", Search.Move(vis, 0, 1) == 2);
        Check("seta para baixo para no último", Search.Move(vis, 3, 1) == 3);
        Check("End vai ao último visível", Search.Move(vis, 0, 4) == 3);
        Check("Home vai ao primeiro", Search.Move(vis, 3, -4) == 0);

        Console.WriteLine(fails == 0 ? "Tudo certo." : fails + " falha(s)");
        return fails == 0 ? 0 : 1;
    }
}
