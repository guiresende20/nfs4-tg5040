// Instalador do port de NFS4 High Stakes para o TrimUI Smart Pro. C# 5: compila com o csc que já vem no Windows.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Nfs4Instalador
{
    // um texto nos dois idiomas; o idioma vale na hora de mostrar
    public class Msg
    {
        public static bool Ingles;
        readonly string pt, en;
        public Msg(string pt, string en) { this.pt = pt; this.en = en; }
        public static Msg F(string pt, string en, params object[] a) { return new Msg(string.Format(pt, a), string.Format(en, a)); }
        public override string ToString() { return Ingles ? en : pt; }
    }

    public class Erro : Exception
    {
        public readonly Msg Texto;
        public Erro(Msg m) : base(m.ToString()) { Texto = m; }
        public Erro(string pt, string en) : this(new Msg(pt, en)) { }
    }

    public class Cancelado : Exception { }

    public enum Sinal { Verde, Amarelo, Vermelho }

    public class Avaliacao
    {
        public Sinal Sinal;
        public Msg Titulo;
        public List<Msg> Detalhes = new List<Msg>();
    }

    // quem mostra o andamento; Cancelar é lido entre um pedaço e outro
    public class Andamento
    {
        public volatile bool Cancelar;
        public Action<Msg, long, long> Mostrar;
        public void Passo(Msg m, long feito, long total)
        {
            if (Cancelar) throw new Cancelado();
            if (Mostrar != null) Mostrar(m, feito, total);
        }
    }

    // um arquivo a colocar no cartão. Tipo: P = do port (a atualização troca), D = dado do jogo (o reparo confere),
    // S = da pessoa (saves e ajustes: só é criado se não existir, nunca é trocado)
    public class Item
    {
        public string Caminho;      // com '/', relativo à pasta do CD ou a Roms/ports
        public long Tamanho;
        public string Sha1;
        public char Tipo;
        public Func<Stream> Abrir;
    }

    public static class Util
    {
        public static byte[] Recurso(string nome)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nome))
            {
                if (s == null) throw new InvalidOperationException("recurso " + nome);
                MemoryStream m = new MemoryStream();
                s.CopyTo(m);
                return m.ToArray();
            }
        }

        public static string Hex(byte[] b)
        {
            StringBuilder s = new StringBuilder(b.Length * 2);
            foreach (byte x in b) s.Append(x.ToString("x2"));
            return s.ToString();
        }

        public static string Sha1(byte[] b) { using (SHA1 h = SHA1.Create()) return Hex(h.ComputeHash(b)); }
        public static string Sha256(byte[] b) { using (SHA256 h = SHA256.Create()) return Hex(h.ComputeHash(b)); }

        // nomes vindos de uma ISO, de um zip ou do cartão não podem apontar para fora da pasta de destino
        public static bool NomeSeguro(string n)
        {
            if (n.Length == 0 || n == "." || n == ".." || n.EndsWith(".") || n.EndsWith(" ")) return false;
            foreach (char c in n)
                if (c < 32 || "\\/:*?\"<>|".IndexOf(c) >= 0) return false;
            string b = n.Split('.')[0].ToUpperInvariant();
            if (b == "CON" || b == "PRN" || b == "AUX" || b == "NUL") return false;
            return !(b.Length == 4 && (b.StartsWith("COM") || b.StartsWith("LPT")) && char.IsDigit(b[3]));
        }

        public static bool CaminhoSeguro(string c)
        {
            foreach (string p in c.Split('/')) if (!NomeSeguro(p)) return false;
            return true;
        }

        public static string Local(string raiz, string caminho)
        {
            if (!CaminhoSeguro(caminho)) throw new Erro(Msg.F("Nome de arquivo inválido: {0}", "Invalid file name: {0}", caminho));
            return Path.Combine(raiz, caminho.Replace('/', '\\'));
        }

        // linhas "a|b|c" de um recurso, sem os comentários
        public static IEnumerable<string[]> Linhas(string texto)
        {
            foreach (string l in texto.Split('\n'))
            {
                string t = l.Trim();
                if (t.Length > 0 && t[0] != '#') yield return t.Split('|');
            }
        }

        public static string Mb(long n) { return Math.Ceiling(n / 1048576.0).ToString("0") + " MB"; }
    }
}
