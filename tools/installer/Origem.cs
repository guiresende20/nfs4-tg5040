// De onde vêm os dados do jogo: um arquivo .iso, ou uma pasta (o CD no leitor, a ISO aberta no Windows, uma cópia)
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Nfs4Instalador
{
    // um pedaço de um arquivo, só leitura
    class Trecho : Stream
    {
        readonly FileStream f;
        readonly long ini, tam;
        long pos;
        public Trecho(string arq, long ini, long tam)
        {
            f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16, FileOptions.SequentialScan);
            this.ini = ini; this.tam = tam;
            f.Position = ini;
        }
        public override int Read(byte[] b, int o, int n)
        {
            n = (int)Math.Min(n, tam - pos);
            if (n <= 0) return 0;
            n = f.Read(b, o, n);
            pos += n;
            return n;
        }
        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return false; } }
        public override bool CanWrite { get { return false; } }
        public override long Length { get { return tam; } }
        public override long Position { get { return pos; } set { throw new NotSupportedException(); } }
        public override void Flush() { }
        public override long Seek(long a, SeekOrigin b) { throw new NotSupportedException(); }
        public override void SetLength(long v) { throw new NotSupportedException(); }
        public override void Write(byte[] b, int o, int n) { throw new NotSupportedException(); }
        protected override void Dispose(bool d) { if (d) f.Dispose(); base.Dispose(d); }
    }

    public class Origem
    {
        public string Caminho;
        public List<Item> Itens = new List<Item>();     // só DATA/ e SAVEDATA/
        public List<string> Diretorios = new List<string>();        // também os vazios: o jogo grava em SAVEDATA/SAVES
        public Avaliacao Avaliacao;

        // as pastas sem as quais o jogo não corre
        static readonly string[] Pastas = { "DATA/AUDIO", "DATA/CARS", "DATA/FEART", "DATA/GAMEART", "DATA/MENUS", "DATA/TEXT", "DATA/TRACKS" };

        static Erro Psx()
        {
            return new Erro("Esta é a versão de PlayStation (PSX). Ela não funciona: este é um port do jogo de Windows. Use a ISO do CD-ROM de PC.",
                            "This is the PlayStation (PSX) version. It does not work: this is a port of the Windows game. Use the ISO of the PC CD-ROM.");
        }

        static Erro Converter()
        {
            return new Erro("Este formato de imagem de CD não é aceito. Converta para ISO antes, ou abra a imagem no Windows e escolha a pasta.",
                            "This CD image format is not supported. Convert it to ISO first, or mount the image in Windows and choose the folder.");
        }

        static Erro NaoEhOJogo(string falta)
        {
            return new Erro(Msg.F("Não é o Need for Speed: High Stakes de PC, ou está incompleto: falta {0}.",
                                  "This is not the PC version of Need for Speed: High Stakes, or it is incomplete: {0} is missing.", falta));
        }

        // lê, compara com a edição testada e guarda a impressão digital de cada arquivo
        public static Origem Examinar(string caminho, Andamento a)
        {
            Origem o = new Origem { Caminho = caminho };
            try
            {
                if (Directory.Exists(caminho)) o.LerPasta(caminho);
                else if (File.Exists(caminho)) o.LerIso(caminho);
                else throw new Erro("Arquivo não encontrado.", "File not found.");
                o.Conferir(a);
            }
            catch (Erro e) { o.Recusar(e.Texto); }
            catch (IOException e) { o.Recusar(Msg.F("Não consegui ler: {0}", "Could not read it: {0}", e.Message)); }
            catch (UnauthorizedAccessException e) { o.Recusar(Msg.F("Não consegui ler: {0}", "Could not read it: {0}", e.Message)); }
            return o;
        }

        void Recusar(Msg porque)
        {
            Itens.Clear();
            Avaliacao = new Avaliacao { Sinal = Sinal.Vermelho, Titulo = new Msg("Não dá para usar", "Cannot be used") };
            Avaliacao.Detalhes.Add(porque);
        }

        static uint U32(byte[] b, int i) { return BitConverter.ToUInt32(b, i); }

        static byte[] Ler(FileStream f, long pos, int n)
        {
            byte[] b = new byte[n];
            int k = 0, r;
            f.Position = pos;
            while (k < n && (r = f.Read(b, k, n - k)) > 0) k += r;
            if (k < n) throw Incompleta();
            return b;
        }

        static Erro Incompleta()
        {
            return new Erro("A ISO está incompleta ou corrompida. Gere ou copie o arquivo de novo.",
                            "The ISO is incomplete or damaged. Create or copy the file again.");
        }

        void LerIso(string arq)
        {
            string ext = Path.GetExtension(arq).ToLowerInvariant();
            if (ext == ".cue" || ext == ".mds" || ext == ".ccd") throw Converter();
            using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                if (f.Length < 40 * 2352) throw Incompleta();
                byte[] ini = Ler(f, 0, 16);
                bool crua = ini[0] == 0 && ini[11] == 0;
                for (int i = 1; i < 11; i++) crua &= ini[i] == 0xff;
                if (crua)
                {   // setores de 2352 bytes (.bin): só para dizer o que é
                    string s = Encoding.ASCII.GetString(Ler(f, 16 * 2352, 2352));
                    if (s.IndexOf("PLAYSTATION", StringComparison.Ordinal) >= 0) throw Psx();
                    throw Converter();
                }
                byte[] d = Ler(f, 16 * 2048, 2048);
                if (Encoding.ASCII.GetString(d, 1, 5) != "CD001")
                {
                    if (ext != ".iso") throw Converter();
                    throw new Erro("Este arquivo não é uma ISO de CD-ROM válida.", "This file is not a valid CD-ROM ISO.");
                }
                if (Encoding.ASCII.GetString(d, 8, 32).StartsWith("PLAYSTATION")) throw Psx();
                Dictionary<string, bool> pastas = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                LerDir(f, arq, U32(d, 158), U32(d, 166), "", 0, pastas);
                Exigir(pastas);
            }
        }

        void LerDir(FileStream f, string arq, long setor, long tam, string pre, int nivel, Dictionary<string, bool> pastas)
        {
            if (nivel > 12 || tam > (16 << 20) || Itens.Count > 20000) throw Incompleta();
            byte[] b = Ler(f, setor * 2048, (int)tam);
            int i = 0;
            while (i < b.Length)
            {
                int n = b[i];
                if (n == 0) { i = (i / 2048 + 1) * 2048; continue; }
                if (n < 34 || i + n > b.Length || 33 + b[i + 32] > n) throw Incompleta();
                string nome = Encoding.GetEncoding(28591).GetString(b, i + 33, b[i + 32]).Split(';')[0];
                long s = U32(b, i + 2), t = U32(b, i + 10);
                bool dir = (b[i + 25] & 2) != 0;
                i += n;
                if (nome == "\0" || nome == "\x01") continue;
                nome = nome.TrimEnd('.');
                if (nivel == 0)
                {
                    if (nome.Equals("SYSTEM.CNF", StringComparison.OrdinalIgnoreCase)) throw Psx();
                    if (!dir || !(nome.Equals("DATA", StringComparison.OrdinalIgnoreCase) || nome.Equals("SAVEDATA", StringComparison.OrdinalIgnoreCase))) continue;
                }
                if (!Util.NomeSeguro(nome)) throw Incompleta();
                string c = pre + nome;
                if (dir) { pastas[c] = true; LerDir(f, arq, s, t, c + "/", nivel + 1, pastas); }
                else
                {
                    if (s * 2048 + t > f.Length) throw Incompleta();
                    long ini = s * 2048;
                    Juntar(c, t, delegate { return new Trecho(arq, ini, t); });
                }
            }
        }

        void LerPasta(string raiz)
        {
            // a pessoa pode ter escolhido a própria pasta DATA
            if (new DirectoryInfo(raiz).Name.Equals("DATA", StringComparison.OrdinalIgnoreCase) && Directory.GetParent(raiz) != null
                && !Directory.Exists(Path.Combine(raiz, "DATA")))
                raiz = Directory.GetParent(raiz).FullName;
            if (File.Exists(Path.Combine(raiz, "SYSTEM.CNF"))) throw Psx();
            Dictionary<string, bool> pastas = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (string p in new[] { "DATA", "SAVEDATA" })
                if (Directory.Exists(Path.Combine(raiz, p))) { pastas[p] = true; LerSub(Path.Combine(raiz, p), p + "/", pastas, 0); }
            Exigir(pastas);
        }

        void LerSub(string dir, string pre, Dictionary<string, bool> pastas, int nivel)
        {
            if (nivel > 12 || Itens.Count > 20000) throw NaoEhOJogo("DATA");
            foreach (FileInfo a in new DirectoryInfo(dir).GetFiles())
            {
                string cheio = a.FullName;
                Juntar(pre + a.Name, a.Length, delegate { return new FileStream(cheio, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16, FileOptions.SequentialScan); });
            }
            foreach (DirectoryInfo d in new DirectoryInfo(dir).GetDirectories())
            {
                if ((d.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                pastas[pre + d.Name] = true;
                LerSub(d.FullName, pre + d.Name + "/", pastas, nivel + 1);
            }
        }

        void Juntar(string c, long t, Func<Stream> abrir)
        {
            Itens.Add(new Item { Caminho = c, Tamanho = t, Tipo = c.StartsWith("SAVEDATA/", StringComparison.OrdinalIgnoreCase) ? 'S' : 'D', Abrir = abrir });
        }

        void Exigir(Dictionary<string, bool> pastas)
        {
            Diretorios.AddRange(pastas.Keys);
            foreach (string p in new[] { "DATA", "SAVEDATA" }) if (!pastas.ContainsKey(p)) throw NaoEhOJogo(p);
            foreach (string p in Pastas)
            {
                bool tem = false;
                foreach (Item i in Itens) if (i.Caminho.StartsWith(p + "/", StringComparison.OrdinalIgnoreCase)) { tem = true; break; }
                if (!tem) throw NaoEhOJogo(p);
            }
        }

        void Conferir(Andamento a)
        {
            Dictionary<string, string[]> sei = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] l in Util.Linhas(Encoding.UTF8.GetString(Util.Recurso("edicao_testada.txt")))) sei[l[0]] = l;
            long total = 0, feito = 0;
            foreach (Item i in Itens) total += i.Tamanho;
            Msg m = new Msg("Conferindo os arquivos do jogo", "Checking the game files");
            int iguais = 0, diferentes = 0, outros = 0;
            string exemplo = null;
            byte[] b = new byte[1 << 20];
            foreach (Item i in Itens)
            {
                using (SHA1 h = SHA1.Create())
                using (Stream s = i.Abrir())
                {
                    int n;
                    long lido = 0;
                    while ((n = s.Read(b, 0, b.Length)) > 0)
                    {
                        h.TransformBlock(b, 0, n, null, 0);
                        lido += n; feito += n;
                        a.Passo(m, feito, total);
                    }
                    h.TransformFinalBlock(b, 0, 0);
                    if (lido != i.Tamanho) throw Incompleta();
                    i.Sha1 = Util.Hex(h.Hash);
                }
                string[] l;
                if (!sei.TryGetValue(i.Caminho, out l)) outros++;
                else if (l[2] == i.Sha1) iguais++;
                else { diferentes++; exemplo = exemplo ?? i.Caminho; }
            }
            int faltam = sei.Count - iguais - diferentes;
            Avaliacao = new Avaliacao();
            if (diferentes == 0 && faltam == 0 && outros == 0)
            {
                Avaliacao.Sinal = Sinal.Verde;
                Avaliacao.Titulo = new Msg("Edição testada", "Tested edition");
                Avaliacao.Detalhes.Add(new Msg("Need for Speed: High Stakes para PC, relançamento Sold Out. Todos os arquivos conferem.",
                                               "Need for Speed: High Stakes for PC, Sold Out re-release. Every file matches."));
                return;
            }
            Avaliacao.Sinal = Sinal.Amarelo;
            Avaliacao.Titulo = new Msg("É o jogo de PC, mas esta edição não foi testada", "This is the PC game, but this edition is untested");
            Avaliacao.Detalhes.Add(Msg.F("Comparada com a edição testada: {0} arquivos iguais, {1} diferentes, {2} ausentes e {3} a mais.",
                                         "Compared with the tested edition: {0} files match, {1} differ, {2} are missing and {3} are extra.", iguais, diferentes, faltam, outros));
            if (exemplo != null && diferentes <= 5)
                Avaliacao.Detalhes.Add(Msg.F("Quase tudo confere, então a ISO pode estar corrompida ou modificada (ex.: {0}).",
                                             "Almost everything matches, so the ISO may be damaged or modified (e.g. {0}).", exemplo));
            Avaliacao.Detalhes.Add(new Msg("Pode funcionar. Você decide se continua.", "It may work. Whether to go on is up to you."));
        }
    }
}
