// O cartão: o que ele tem, e colocar, atualizar, reparar e remover o jogo. Nunca formata nem apaga pastas inteiras.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Nfs4Instalador
{
    public enum Estado { Vazio, Incompleto, Instalado }

    public class Cartao
    {
        const string Jogo = "nfs4hs", Dados = "nfs4hs/gamedata/", Registro = "nfs4hs/instalacao.txt";
        public readonly string Raiz;
        public Avaliacao Avaliacao;
        public Estado Estado;
        public long LivreFalso = -1;            // testes: finge o espaço livre
        public int PararEm = -1;                // testes: morre depois de tantos arquivos, como um cabo solto
        string Ports { get { return Path.Combine(Raiz, "Roms\\ports"); } }

        public Cartao(string raiz) { Raiz = raiz; Examinar(); }

        // ---- avaliação ----

        public void Examinar()
        {
            Avaliacao v = Avaliacao = new Avaliacao { Sinal = Sinal.Vermelho, Titulo = new Msg("Este cartão não serve", "This card cannot be used") };
            Estado = Estado.Vazio;
            string versao;
            try
            {
                string arq = Path.Combine(Raiz, "spruce\\spruce");
                if (!File.Exists(arq))
                {
                    v.Detalhes.Add(new Msg("O SpruceOS não foi encontrado nele. Instale o Spruce no cartão antes.",
                                           "SpruceOS was not found on it. Install Spruce on the card first."));
                    return;
                }
                using (StreamReader r = new StreamReader(arq)) versao = (r.ReadLine() ?? "").Trim();
                if (versao.Length == 0 || versao.Length > 20) versao = "?";
                bool app = File.Exists(Path.Combine(Raiz, "App\\PortMaster\\launch.sh"));
                bool aberto = Directory.Exists(Path.Combine(Raiz, "Persistent\\portmaster\\PortMaster"));
                if (!app && !aberto)
                {
                    v.Detalhes.Add(new Msg("O PortMaster não foi encontrado. Ele vem com o Spruce: atualize ou reinstale o Spruce.",
                                           "PortMaster was not found. It comes with Spruce: update or reinstall Spruce."));
                    return;
                }
                if (versao == "4.7.0") { v.Sinal = Sinal.Verde; v.Titulo = new Msg("SpruceOS 4.7.0, versão testada", "SpruceOS 4.7.0, tested version"); }
                else
                {
                    v.Sinal = Sinal.Amarelo;
                    v.Titulo = Msg.F("SpruceOS {0}, versão não testada", "SpruceOS {0}, untested version", versao);
                    v.Detalhes.Add(new Msg("O jogo foi testado no Spruce 4.7.0. Deve funcionar em outras versões, mas não há garantia.",
                                           "The game was tested on Spruce 4.7.0. It should work on other versions, but there is no guarantee."));
                }
                if (!aberto)
                    v.Detalhes.Add(new Msg("Se o jogo não abrir, abra o PortMaster uma vez no aparelho e tente de novo.",
                                           "If the game does not open, open PortMaster once on the device and try again."));
                if (File.Exists(Util.Local(Ports, "nfs4hs/nfs4_sdl")) || Directory.Exists(Util.Local(Ports, "nfs4hs")))
                    Estado = TemDados() ? Estado.Instalado : Estado.Incompleto;
            }
            catch (IOException e) { v.Sinal = Sinal.Vermelho; v.Detalhes.Add(Msg.F("Não consegui ler o cartão: {0}", "Could not read the card: {0}", e.Message)); }
            catch (UnauthorizedAccessException e) { v.Sinal = Sinal.Vermelho; v.Detalhes.Add(Msg.F("Não consegui ler o cartão: {0}", "Could not read the card: {0}", e.Message)); }
        }

        bool TemDados()
        {
            foreach (string p in new[] { "DATA/CARS", "DATA/TRACKS", "SAVEDATA" }) if (!Directory.Exists(Util.Local(Ports, Dados + p))) return false;
            if (!File.Exists(Util.Local(Ports, Dados + "nfs4.ini"))) return false;
            bool inteiro;
            LerRegistro(out inteiro);
            return inteiro;
        }

        // ---- o que instalar ----

        static List<Item> DoPort()
        {
            List<Item> r = new List<Item>();
            using (ZipArchive z = new ZipArchive(new MemoryStream(Util.Recurso("nfs4hs.zip")), ZipArchiveMode.Read))
            {
                byte[] controles = null;
                foreach (ZipArchiveEntry e in z.Entries)
                {
                    if (e.FullName.EndsWith("/") || e.FullName.StartsWith(Dados)) continue;
                    MemoryStream m = new MemoryStream();
                    using (Stream s = e.Open()) s.CopyTo(m);
                    byte[] b = m.ToArray();
                    if (e.FullName == Jogo + "/controles.txt") { if (!Msg.Ingles) controles = b; continue; }
                    if (e.FullName == Jogo + "/controls.en.txt" && Msg.Ingles) controles = b;
                    r.Add(Novo(e.FullName, b, 'P'));
                    if (e.FullName == Jogo + "/cover.png") r.Add(Novo("Imgs/NFS4 High Stakes.png", b, 'S'));
                    if (e.FullName == Jogo + "/capa_diagnostico.png") r.Add(Novo("Imgs/NFS4 Diagnostico.png", b, 'S'));
                }
                r.Add(Novo(Jogo + "/controles.txt", controles, 'S'));
            }
            r.Add(Novo(Jogo + "/idioma.txt", Encoding.ASCII.GetBytes(Msg.Ingles ? "en\n" : "pt\n"), 'P'));
            return r;
        }

        static Item Novo(string c, byte[] b, char tipo)
        {
            return new Item { Caminho = c, Tamanho = b.Length, Sha1 = Util.Sha1(b), Tipo = tipo, Abrir = delegate { return new MemoryStream(b, false); } };
        }

        // os dados do CD com os menus do Modern Patch por cima
        static List<Item> DoJogo(Origem o, List<Item> patch)
        {
            Dictionary<string, Item> d = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
            foreach (Item i in o.Itens) d[i.Caminho] = i;
            foreach (Item i in patch)
            {
                Item velho;
                string c = d.TryGetValue(i.Caminho, out velho) ? velho.Caminho : i.Caminho.StartsWith("data/menus/") ? "DATA/MENUS/" + i.Caminho.Substring(11) : i.Caminho;
                d[i.Caminho] = new Item { Caminho = c, Tamanho = i.Tamanho, Sha1 = i.Sha1, Tipo = i.Tipo, Abrir = i.Abrir };
            }
            List<Item> r = new List<Item>();
            // itens novos: a origem é usada de novo se a pessoa tentar outra vez
            foreach (Item i in d.Values) r.Add(new Item { Caminho = Dados + i.Caminho, Tamanho = i.Tamanho, Sha1 = i.Sha1, Tipo = i.Tipo, Abrir = i.Abrir });
            r.Sort(delegate(Item a, Item b) { return string.CompareOrdinal(a.Caminho, b.Caminho); });
            return r;
        }

        // ---- operações ----

        // instala, retoma uma instalação interrompida e repara: deixa o cartão igual ao pedido, copiando só o que falta ou difere
        public Resultado Instalar(Origem o, List<Item> patch, Andamento a)
        {
            Exigir();
            if (o.Avaliacao.Sinal == Sinal.Vermelho) throw new Erro(o.Avaliacao.Detalhes[0]);
            string raizOrigem = Path.GetFullPath(o.Caminho);
            if (raizOrigem.StartsWith(Path.GetFullPath(Util.Local(Ports, Jogo)), StringComparison.OrdinalIgnoreCase))
                throw new Erro("A origem é a própria pasta do jogo no cartão. Escolha a ISO ou outra pasta.",
                               "The source is the game folder on the card itself. Choose the ISO or another folder.");
            Resultado r = new Resultado();
            r.Copia = GuardarSaves(a);
            List<Item> tudo = DoJogo(o, patch);
            tudo.AddRange(DoPort());
            Aplicar(tudo, a, r, true);
            List<string> dirs = new List<string>(o.Diretorios);
            dirs.AddRange(new[] { "SAVEDATA/CARS", "SAVEDATA/CARSPECS", "SAVEDATA/PRH", "SAVEDATA/SAVES" });    // uma cópia pode ter perdido as vazias
            foreach (string d in dirs) Directory.CreateDirectory(Util.Local(Ports, Dados + d));
            return r;
        }

        public Resultado Atualizar(Andamento a)
        {
            Exigir();
            if (Estado != Estado.Instalado)
                throw new Erro("O jogo está incompleto neste cartão. Use Reparar, com a ISO.", "The game is incomplete on this card. Use Repair, with the ISO.");
            Resultado r = new Resultado();
            r.Copia = GuardarSaves(a);
            Aplicar(DoPort(), a, r, false);
            return r;
        }

        void Exigir()
        {
            Examinar();
            if (Avaliacao.Sinal == Sinal.Vermelho) throw new Erro(Avaliacao.Detalhes[0]);
        }

        void Aplicar(List<Item> itens, Andamento a, Resultado r, bool comDados)
        {
            // o que já está certo no cartão fica como está
            List<Item> copiar = new List<Item>();
            long total = 0, feito = 0, falta = 0;
            foreach (Item i in itens) total += i.Tamanho;
            Msg m = new Msg("Vendo o que já está no cartão", "Checking what is already on the card");
            long bloco = Bloco();
            foreach (Item i in itens)
            {
                a.Passo(m, feito, total);
                FileInfo f = new FileInfo(Util.Local(Ports, i.Caminho));
                bool certo = f.Exists && (i.Tipo == 'S' || f.Length == i.Tamanho && Sha1DoCartao(f.FullName, a) == i.Sha1);
                feito += i.Tamanho;
                if (certo) { r.Iguais++; continue; }
                copiar.Add(i);
                falta += (i.Tamanho + bloco - 1) / bloco * bloco;       // o arquivo velho só sai depois que o novo está pronto
            }
            long livre = LivreFalso >= 0 ? LivreFalso : new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Raiz))).AvailableFreeSpace;
            if (falta + (16 << 20) > livre)
                throw new Erro(Msg.F("Não há espaço no cartão: são necessários {0} e há {1} livres.", "Not enough space on the card: {0} needed, {1} free.",
                                     Util.Mb(falta + (16 << 20)), Util.Mb(livre)));
            // o registro vai antes, como incompleto: se algo parar no meio, a próxima vez sabe
            Dictionary<string, Item> reg = NoRegistro();
            foreach (Item i in itens) reg[i.Caminho] = i;
            if (comDados) GravarRegistro(reg, false);
            m = new Msg("Copiando para o cartão", "Copying to the card");
            total = feito = 0;
            foreach (Item i in copiar) total += i.Tamanho;
            int n = 0;
            foreach (Item i in copiar)
            {
                if (n++ == PararEm) Environment.Exit(99);
                feito = Copiar(i, a, m, feito, total);
            }
            m = new Msg("Conferindo o que foi gravado", "Verifying what was written");
            feito = 0;
            foreach (Item i in copiar)
            {
                a.Passo(m, feito, total);
                if (Sha1DoCartao(Util.Local(Ports, i.Caminho), a) != i.Sha1)
                    throw new Erro(Msg.F("O cartão gravou errado o arquivo {0}. Ele pode estar com defeito: tente outro leitor ou outro cartão.",
                                         "The card stored the file {0} wrongly. It may be faulty: try another reader or another card.", i.Caminho));
                feito += i.Tamanho;
            }
            r.Copiados = copiar.Count;
            GravarRegistro(reg, true);
            Examinar();
        }

        long Copiar(Item i, Andamento a, Msg m, long feito, long total)
        {
            string dst = Util.Local(Ports, i.Caminho), tmp = dst + ".part";
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            byte[] b = new byte[1 << 20];
            bool ok = false;
            try
            {
                using (Stream s = i.Abrir())
                using (SHA1 h = SHA1.Create())
                using (FileStream d = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    int n;
                    a.Passo(m, feito, total);
                    while ((n = s.Read(b, 0, b.Length)) > 0)
                    {
                        h.TransformBlock(b, 0, n, null, 0);
                        d.Write(b, 0, n);
                        feito += n;
                        a.Passo(m, feito, total);
                    }
                    h.TransformFinalBlock(b, 0, 0);
                    if (Util.Hex(h.Hash) != i.Sha1)
                        throw new Erro(Msg.F("O arquivo {0} mudou ou não pôde ser lido direito na origem.", "The file {0} changed or could not be read properly from the source.", i.Caminho));
                    d.Flush(true);
                }
                if (File.Exists(dst)) { File.SetAttributes(dst, FileAttributes.Normal); File.Delete(dst); }
                File.Move(tmp, dst);
                ok = true;
            }
            finally { if (!ok) try { File.Delete(tmp); } catch (Exception) { } }
            return feito;
        }

        // ---- saves ----

        static readonly string[] Pessoais = { Jogo + "/controles.txt", Dados + "nfs4.ini" };

        // cópia no PC, conferida; null se não há o que guardar
        string GuardarSaves(Andamento a)
        {
            List<string> l = new List<string>();
            string sd = Util.Local(Ports, Dados + "SAVEDATA");
            if (Directory.Exists(sd)) foreach (string f in Directory.GetFiles(sd, "*", SearchOption.AllDirectories)) l.Add(f);
            foreach (string p in Pessoais) if (File.Exists(Util.Local(Ports, p))) l.Add(Util.Local(Ports, p));
            if (l.Count == 0) return null;
            string raiz = Util.Local(Ports, Jogo), dst = PastaDeCopias ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "NFS4 TrimUI");
            dst = Path.Combine(dst, "saves " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"));
            for (int k = 2; Directory.Exists(dst); k++) dst = dst.Split('(')[0].TrimEnd() + " (" + k + ")";
            Msg m = new Msg("Guardando uma cópia dos saves no PC", "Saving a copy of your saved games on the PC");
            for (int k = 0; k < l.Count; k++)
            {
                a.Passo(m, k, l.Count);
                string d = Path.Combine(dst, l[k].Substring(raiz.Length + 1));
                Directory.CreateDirectory(Path.GetDirectoryName(d));
                File.Copy(l[k], d);
                if (Util.Sha1(File.ReadAllBytes(d)) != Util.Sha1(File.ReadAllBytes(l[k])))
                    throw new Erro("A cópia dos saves não conferiu. Nada foi mudado no cartão.", "The copy of the saved games did not match. Nothing was changed on the card.");
            }
            return dst;
        }

        public static string PastaDeCopias;     // testes
#if TESTE
        public static string PastaDeTeste;
#endif

        // ---- remover ----

        public Resultado Remover(Andamento a)
        {
            Resultado r = new Resultado();
            r.Copia = GuardarSaves(a);
            Dictionary<string, Item> reg = NoRegistro();
            // instalação feita à mão (mesmo que o port já tenha sido atualizado por aqui): os arquivos conhecidos da edição testada e do patch
            bool temDados = false;
            foreach (Item i in reg.Values) temDados |= i.Tipo == 'D';
            if (!temDados)
            {
                foreach (string[] l in Util.Linhas(Encoding.UTF8.GetString(Util.Recurso("edicao_testada.txt")))) reg[Dados + l[0]] = new Item { Caminho = Dados + l[0], Tipo = 'D' };
                foreach (string[] l in Util.Linhas(Encoding.UTF8.GetString(Util.Recurso("patch_indice.txt")))) reg[Dados + l[0]] = new Item { Caminho = Dados + l[0], Tipo = 'D' };
            }
            foreach (Item i in DoPort()) reg[i.Caminho] = i;
            List<string> l2 = new List<string>();
            foreach (Item i in reg.Values)
            {
                string c = Util.Local(Ports, i.Caminho);
                if (!File.Exists(c)) continue;
                // uma capa que a pessoa trocou fica
                if (i.Caminho.StartsWith("Imgs/") && Util.Sha1(File.ReadAllBytes(c)) != i.Sha1) continue;
                l2.Add(c);
            }
            // o que o próprio jogo e o diagnóstico criam
            string j = Util.Local(Ports, Jogo);
            Achar(l2, j, "log.txt", false); Achar(l2, j, "perfil.txt", false); Achar(l2, j, "instalacao.txt*", false); Achar(l2, j, "*.part", true);
            Achar(l2, Path.Combine(j, "diagnostico"), "*", true);
            Achar(l2, Path.Combine(j, "gamedata"), "nfs4_sdl*.log", false); Achar(l2, Path.Combine(j, "gamedata"), "sdl3thrash.log", false);
            Achar(l2, Path.Combine(j, "gamedata"), "COPIE_O_JOGO_AQUI.txt", false);
            Achar(l2, Path.Combine(j, "gamedata\\SAVEDATA"), "*", true);        // já estão na cópia
            Msg m = new Msg("Removendo", "Removing");
            HashSet<string> ja = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int k = 0; k < l2.Count; k++)
            {
                a.Passo(m, k, l2.Count);
                if (!ja.Add(l2[k])) continue;
                File.SetAttributes(l2[k], FileAttributes.Normal);
                File.Delete(l2[k]);
                r.Removidos++;
            }
            if (Directory.Exists(j))
            {
                Podar(j);
                if (Directory.Exists(j)) r.Ficaram = Directory.GetFiles(j, "*", SearchOption.AllDirectories).Length;
            }
            Examinar();
            return r;
        }

        static void Achar(List<string> l, string dir, string filtro, bool sub)
        {
            if (Directory.Exists(dir)) l.AddRange(Directory.GetFiles(dir, filtro, sub ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
        }

        // só pastas vazias
        static void Podar(string d)
        {
            foreach (string s in Directory.GetDirectories(d)) Podar(s);
            if (Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d);
        }

        // ---- registro do que foi instalado ----

        Dictionary<string, Item> NoRegistro() { bool x; return LerRegistro(out x); }

        Dictionary<string, Item> LerRegistro(out bool inteiro)
        {
            Dictionary<string, Item> r = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
            string arq = Util.Local(Ports, Registro);
            inteiro = true;                     // sem registro: instalação feita à mão
            if (!File.Exists(arq)) return r;
            string t = File.ReadAllText(arq, Encoding.UTF8);
            inteiro = t.StartsWith("# completa");
            foreach (string[] l in Util.Linhas(t))
            {
                long n;
                if (l.Length != 4 || l[0].Length != 1 || !long.TryParse(l[2], out n) || !Util.CaminhoSeguro(l[1])
                    || !(l[1].StartsWith(Jogo + "/") || l[1].StartsWith("Imgs/NFS4 ") || l[1].StartsWith("NFS4 ") && l[1].IndexOf('/') < 0)) continue;
                r[l[1]] = new Item { Tipo = l[0][0], Caminho = l[1], Tamanho = n, Sha1 = l[3] };
            }
            return r;
        }

        void GravarRegistro(Dictionary<string, Item> reg, bool inteiro)
        {
            StringBuilder s = new StringBuilder(inteiro ? "# completa\n" : "# incompleta\n");
            s.Append("# instalador do NFS4 para TrimUI: tipo|arquivo|tamanho|SHA-1\n");
            foreach (Item i in reg.Values) s.Append(i.Tipo).Append('|').Append(i.Caminho).Append('|').Append(i.Tamanho).Append('|').Append(i.Sha1).Append('\n');
            byte[] b = new UTF8Encoding(false).GetBytes(s.ToString());
            Copiar(Novo(Registro, b, 'P'), new Andamento(), null, 0, 0);
        }

        // ---- leitura sem o cache do Windows: confere o cartão, não a memória ----

        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string n, uint acesso, uint divide, IntPtr s, uint modo, uint op, IntPtr t);
        [DllImport("kernel32", SetLastError = true)]
        static extern bool ReadFile(SafeFileHandle h, IntPtr b, int n, out int lidos, IntPtr o);
        [DllImport("kernel32")] static extern IntPtr VirtualAlloc(IntPtr e, IntPtr n, uint t, uint p);
        [DllImport("kernel32")] static extern bool VirtualFree(IntPtr e, IntPtr n, uint t);
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool GetDiskFreeSpace(string raiz, out uint setores, out uint bytes, out uint livres, out uint total);

        long Bloco()
        {
            uint s, b, l, t;
            return GetDiskFreeSpace(Path.GetPathRoot(Path.GetFullPath(Raiz)), out s, out b, out l, out t) && s * b > 0 ? (long)s * b : 131072;
        }

        static string Sha1DoCartao(string arq, Andamento a)
        {
            const int N = 1 << 20;
            using (SafeFileHandle h = CreateFile(arq, 0x80000000, 3, IntPtr.Zero, 3, 0x20000000 | 0x08000000, IntPtr.Zero))
            using (SHA1 sha = SHA1.Create())
            {
                if (h.IsInvalid) throw new IOException(new Win32Exception(Marshal.GetLastWin32Error()).Message + " (" + arq + ")");
                IntPtr m = VirtualAlloc(IntPtr.Zero, (IntPtr)N, 0x3000, 4);
                byte[] b = new byte[N];
                try
                {
                    for (; ; )
                    {
                        int n;
                        if (!ReadFile(h, m, N, out n, IntPtr.Zero)) throw new IOException(new Win32Exception(Marshal.GetLastWin32Error()).Message + " (" + arq + ")");
                        if (n == 0) break;
                        Marshal.Copy(m, b, 0, n);
                        sha.TransformBlock(b, 0, n, null, 0);
                        if (n < N) break;           // o fim: outra leitura sairia de um ponto desalinhado, e nem todo sistema de arquivos aceita
                        if (a.Cancelar) throw new Cancelado();
                    }
                }
                finally { VirtualFree(m, IntPtr.Zero, 0x8000); }
                sha.TransformFinalBlock(b, 0, 0);
                return Util.Hex(sha.Hash);
            }
        }
    }

    public class Resultado
    {
        public int Copiados, Iguais, Removidos, Ficaram;
        public string Copia;                    // onde ficou a cópia dos saves
    }
}
