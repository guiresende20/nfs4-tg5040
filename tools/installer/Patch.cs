// Os menus e o nfs4.ini do Modern Patch, lidos do .7z na memória. Os .exe e .dll dele não são extraídos nem gravados.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

namespace Nfs4Instalador
{
    public static class ModernPatch
    {
        public const string Pagina = "https://veg.by/en/projects/nfs4/";
        public const string Endereco = "https://veg.by/files/nfs4/nfs4_modern_patch.7z";
        const string Sha256 = "cb4d34ff0e8be17c4b236ac58857f89442dd9a937235e2c1bb4397fa1bd6e015";
        const int Limite = 4 << 20;

        public static List<Item> Baixar(string endereco, Andamento a)
        {
            Msg m = new Msg("Baixando o Modern Patch do site do autor", "Downloading the Modern Patch from its author's site");
            byte[] d;
            try
            {
                a.Passo(m, 0, 0);
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;     // TLS 1.2
                HttpWebRequest r = (HttpWebRequest)WebRequest.Create(endereco);
                r.UserAgent = "Mozilla/5.0";
                r.Timeout = r.ReadWriteTimeout = 20000;
                using (WebResponse w = r.GetResponse())
                using (Stream s = w.GetResponseStream()) d = LerTudo(s, a, m, w.ContentLength);
            }
            catch (WebException e) { throw Falhou(e.Message); }
            catch (IOException e) { throw Falhou(e.Message); }
            return Abrir(d);
        }

        static Erro Falhou(string porque)
        {
            return new Erro(Msg.F("Não consegui baixar o Modern Patch ({0}). Baixe pela página do autor e escolha o arquivo.",
                                  "Could not download the Modern Patch ({0}). Get it from the author's page and choose the file.", porque));
        }

        public static List<Item> DoArquivo(string arq)
        {
            using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) return Abrir(LerTudo(f, new Andamento(), null, 0));
        }

        static byte[] LerTudo(Stream s, Andamento a, Msg m, long total)
        {
            MemoryStream o = new MemoryStream();
            byte[] b = new byte[1 << 16];
            int n;
            while ((n = s.Read(b, 0, b.Length)) > 0)
            {
                o.Write(b, 0, n);
                if (o.Length > Limite) break;       // não é o arquivo: a conferência recusa
                if (m != null) a.Passo(m, o.Length, total);
            }
            return o.ToArray();
        }

        static List<Item> Abrir(byte[] d)
        {
            if (Util.Sha256(d) != Sha256)
                throw new Erro("O arquivo do Modern Patch não é a versão testada (v0.1.0) ou veio corrompido. Por segurança, ele não foi usado.",
                               "The Modern Patch file is not the tested version (v0.1.0) or is damaged. To be safe, it was not used.");
            List<string[]> idx = new List<string[]>(Util.Linhas(Encoding.UTF8.GetString(Util.Recurso("patch_indice.txt"))));
            byte[] t = Lzma.Abrir(d, 32, 18209, 225002, 3, 0, 2);
            List<Item> r = new List<Item>();
            foreach (string[] l in idx)
            {
                byte[] p = new byte[int.Parse(l[2])];
                Buffer.BlockCopy(t, int.Parse(l[1]), p, 0, p.Length);
                if (Util.Sha1(p) != l[3]) throw new InvalidDataException(l[0]);
                r.Add(new Item { Caminho = l[0], Tamanho = p.Length, Sha1 = l[3], Tipo = l[0] == "nfs4.ini" ? 'S' : 'D', Abrir = delegate { return new MemoryStream(p, false); } });
            }
            return r;
        }
    }

    // decodificador LZMA mínimo, da especificação em domínio público de Igor Pavlov
    static class Lzma
    {
        class Faixa
        {
            readonly byte[] b; int i; uint range = 0xffffffff, code;
            public Faixa(byte[] b, int i) { this.b = b; this.i = i + 5; for (int k = 1; k < 5; k++) code = code << 8 | b[i + k]; }
            void Normal() { if (range < 1u << 24) { range <<= 8; code = code << 8 | b[i++]; } }
            public int Bit(ushort[] p, int k)
            {
                uint lim = (range >> 11) * p[k];
                int r;
                if (code < lim) { p[k] += (ushort)((2048 - p[k]) >> 5); range = lim; r = 0; }
                else { p[k] -= (ushort)(p[k] >> 5); code -= lim; range -= lim; r = 1; }
                Normal();
                return r;
            }
            public uint Direto(int n)
            {
                uint r = 0;
                while (n-- > 0) { range >>= 1; r <<= 1; if (code >= range) { code -= range; r |= 1; } Normal(); }
                return r;
            }
            public int Arvore(ushort[] p, int o, int n) { int m = 1; for (int k = 0; k < n; k++) m = m << 1 | Bit(p, o + m); return m - (1 << n); }
            public uint Inversa(ushort[] p, int o, int n) { int m = 1; uint r = 0; for (int k = 0; k < n; k++) { int x = Bit(p, o + m); m = m << 1 | x; r |= (uint)x << k; } return r; }
        }

        static ushort[] P(int n) { ushort[] p = new ushort[n]; for (int i = 0; i < n; i++) p[i] = 1024; return p; }

        class Tam
        {
            readonly ushort[] c = P(2), b = P(16 << 3), m = P(16 << 3), a = P(256);
            public int Ler(Faixa f, int ps)
            {
                if (f.Bit(c, 0) == 0) return f.Arvore(b, ps << 3, 3);
                if (f.Bit(c, 1) == 0) return 8 + f.Arvore(m, ps << 3, 3);
                return 16 + f.Arvore(a, 0, 8);
            }
        }

        public static byte[] Abrir(byte[] e, int ini, int tam, int saida, int lc, int lp, int pb)
        {
            byte[] o = new byte[saida];
            Faixa f = new Faixa(e, ini);
            ushort[] lit = P(0x300 << (lc + lp)), match = P(192), rep = P(12), g0 = P(12), g1 = P(12), g2 = P(12), l0 = P(192), slot = P(256), esp = P(128), ali = P(16);
            Tam tm = new Tam(), tr = new Tam();
            int s = 0, n = 0;
            uint r0 = 0, r1 = 0, r2 = 0, r3 = 0;
            while (n < saida)
            {
                int ps = n & ((1 << pb) - 1), k = (s << 4) + ps, len;
                if (f.Bit(match, k) == 0)
                {
                    int ant = n > 0 ? o[n - 1] : 0, q = 0x300 * (((n & ((1 << lp) - 1)) << lc) + (ant >> (8 - lc))), y = 1;
                    if (s >= 7)
                    {
                        int mb = o[n - (int)r0 - 1];
                        do { int x = mb >> 7 & 1; mb <<= 1; int z = f.Bit(lit, q + ((1 + x) << 8) + y); y = y << 1 | z; if (x != z) break; } while (y < 0x100);
                    }
                    while (y < 0x100) y = y << 1 | f.Bit(lit, q + y);
                    o[n++] = (byte)y;
                    s = s < 4 ? 0 : s < 10 ? s - 3 : s - 6;
                    continue;
                }
                if (f.Bit(rep, s) != 0)
                {
                    if (f.Bit(g0, s) == 0)
                    {
                        if (f.Bit(l0, k) == 0) { s = s < 7 ? 9 : 11; o[n] = o[n - (int)r0 - 1]; n++; continue; }
                    }
                    else
                    {
                        uint d;
                        if (f.Bit(g1, s) == 0) d = r1;
                        else { if (f.Bit(g2, s) == 0) d = r2; else { d = r3; r3 = r2; } r2 = r1; }
                        r1 = r0; r0 = d;
                    }
                    len = tr.Ler(f, ps);
                    s = s < 7 ? 8 : 11;
                }
                else
                {
                    r3 = r2; r2 = r1; r1 = r0;
                    len = tm.Ler(f, ps);
                    s = s < 7 ? 7 : 10;
                    int sl = f.Arvore(slot, Math.Min(len, 3) << 6, 6);
                    if (sl < 4) r0 = (uint)sl;
                    else
                    {
                        int nb = (sl >> 1) - 1;
                        r0 = (uint)(2 | sl & 1) << nb;
                        if (sl < 14) r0 += f.Inversa(esp, (int)r0 - sl, nb);
                        else { r0 += f.Direto(nb - 4) << 4; r0 += f.Inversa(ali, 0, 4); }
                    }
                }
                len += 2;
                if (r0 >= n || n + len > saida) throw new InvalidDataException("LZMA");
                while (len-- > 0) { o[n] = o[n - (int)r0 - 1]; n++; }
            }
            return o;
        }
    }
}
