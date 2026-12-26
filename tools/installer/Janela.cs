// A janela: início, cartão, jogo, cópia e fim. Todo o trabalho roda fora da thread da janela.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("NFS4 High Stakes - TrimUI Smart Pro")]
[assembly: AssemblyDescription("Instalador / Installer")]
[assembly: AssemblyVersion("0.1.0.0")]

namespace Nfs4Instalador
{
    // a barra de andamento: um carro numa estrada
    class Estrada : Control
    {
        readonly Image carro = Janela.Arte("carrinho.png");
        public double Parte = 0;
        public Estrada() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); SetStyle(ControlStyles.Selectable, false); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int h = Height, faixa = h * 34 / 100, y = h - faixa, lc = h * 220 / 70;
            using (Brush b = new SolidBrush(Color.FromArgb(38, 38, 52))) g.FillRectangle(b, 0, y, Width, faixa);
            using (Brush b = new SolidBrush(Color.FromArgb(200, 200, 212)))
            { g.FillRectangle(b, 0, y, Width, Math.Max(1, h / 45)); g.FillRectangle(b, 0, h - Math.Max(1, h / 45), Width, Math.Max(1, h / 45)); }
            int x = (int)((Width - lc) * Math.Max(0, Math.Min(1, Parte)));
            using (Brush feito = new SolidBrush(Janela.Ouro)) using (Brush falta = new SolidBrush(Color.FromArgb(92, 92, 110)))
                for (int k = 0, p = h * 36 / 100; k < Width; k += p) g.FillRectangle(k < x + lc / 2 ? feito : falta, k, y + faixa / 2 - h / 40, p * 6 / 10, Math.Max(2, h / 20));
            g.DrawImage(carro, x, h - faixa / 2 - h * 88 / 100, lc, h);
        }
    }

    class Janela : Form
    {
        public static readonly Color Fundo = Color.FromArgb(20, 18, 32), Caixa = Color.FromArgb(34, 31, 52), Texto = Color.FromArgb(240, 240, 246), Fraco = Color.FromArgb(178, 176, 198),
            Ouro = Color.FromArgb(255, 206, 84), Verde = Color.FromArgb(92, 214, 140), Amarelo = Color.FromArgb(255, 206, 84), Vermelho = Color.FromArgb(255, 112, 112);
        enum Tela { Inicio, Cartao, Jogo, Copia, Fim }
        enum Acao { Instalar, Reparar, Atualizar, Remover }

        readonly float esc;
        readonly PictureBox arte = new PictureBox();
        readonly FlowLayoutPanel meio = new FlowLayoutPanel();
        readonly Label passo = new Label(), titulo = new Label();
        readonly Button idioma = new Button(), voltar = new Button(), seguir = new Button();
        readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer(), espera = new System.Windows.Forms.Timer();
        Tela tela = Tela.Inicio;
        Acao acao;
        bool aparelho, aceitaAmarelo, procurando, procurarDeNovo, fecharDepois;
        List<Cartao> cartoes = new List<Cartao>();
        Cartao cartao;
        Origem origem;
        List<Item> patch;
        Erro patchFalhou;
        // trabalho em andamento
        Thread trabalho;
        Andamento andamento;
        Msg agora; long feito, total; DateTime inicioPasso;
        readonly object trava = new object();
        Estrada estrada; Label textoPasso, textoTempo;
        Resultado resultado; Msg falha;

        public Janela(float escala)
        {
            esc = escala;
            Text = "NFS4 High Stakes - TrimUI Smart Pro";
            Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(P(960), P(640));
            BackColor = Fundo; ForeColor = Texto;
            Font = Letra(15, false);
            arte.SetBounds(0, 0, P(400), P(640)); arte.SizeMode = PictureBoxSizeMode.StretchImage;
            passo.SetBounds(P(432), P(24), P(380), P(22)); passo.ForeColor = Ouro; passo.Font = Letra(13, true);
            idioma.SetBounds(P(832), P(18), P(100), P(30)); Estilo(idioma, false); idioma.Font = Letra(13, false);
            titulo.SetBounds(P(430), P(50), P(502), P(68)); titulo.Font = Letra(24, true); titulo.UseMnemonic = false;
            meio.SetBounds(P(432), P(120), P(510), P(440)); meio.FlowDirection = FlowDirection.TopDown; meio.WrapContents = false; meio.AutoScroll = true;
            voltar.SetBounds(P(432), P(580), P(120), P(40)); Estilo(voltar, false);
            seguir.SetBounds(P(732), P(580), P(200), P(40)); Estilo(seguir, true);
            Controls.AddRange(new Control[] { passo, titulo, meio, voltar, seguir, idioma, arte });
            idioma.Click += delegate { Msg.Ingles = !Msg.Ingles; Mostrar(tela); };
            voltar.Click += delegate { Voltar(); };
            seguir.Click += delegate { Seguir(); };
            relogio.Interval = 40; relogio.Tick += delegate { Pintar(); };
            espera.Interval = 1500; espera.Tick += delegate { espera.Stop(); if (tela == Tela.Cartao) Procurar(); };
            Mostrar(Tela.Inicio);
        }

        int P(int n) { return (int)Math.Round(n * esc); }
        Font Letra(float px, bool forte) { return new Font("Segoe UI", px * esc, forte ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
        static string T(string pt, string en) { return Msg.Ingles ? en : pt; }
        public static Image Arte(string nome) { return Image.FromStream(new MemoryStream(Util.Recurso(nome))); }
        static Color Cor(Sinal s) { return s == Sinal.Verde ? Verde : s == Sinal.Amarelo ? Amarelo : Vermelho; }

        void Estilo(Button b, bool principal)
        {
            b.FlatStyle = FlatStyle.Flat; b.UseVisualStyleBackColor = false; b.Cursor = Cursors.Hand; b.Font = Letra(15, principal); b.UseMnemonic = false;
            b.BackColor = principal ? Color.FromArgb(196, 24, 44) : Caixa; b.ForeColor = Color.White;
            b.FlatAppearance.BorderColor = principal ? Color.FromArgb(236, 84, 84) : Color.FromArgb(92, 86, 128);
            b.FlatAppearance.MouseOverBackColor = principal ? Color.FromArgb(222, 40, 58) : Color.FromArgb(54, 49, 82);
            EventHandler cor = delegate { b.BackColor = !principal ? Caixa : b.Enabled ? Color.FromArgb(196, 24, 44) : Color.FromArgb(70, 40, 54); };
            b.EnabledChanged += cor;
            // desligado, o Windows escreveria em cinza-escuro, ilegível neste fundo
            b.Paint += delegate(object o, PaintEventArgs e)
            {
                if (b.Enabled) return;
                Rectangle r = Rectangle.Inflate(b.ClientRectangle, -2, -2);
                using (Brush f = new SolidBrush(b.BackColor)) e.Graphics.FillRectangle(f, r);
                TextRenderer.DrawText(e.Graphics, b.Text, b.Font, r, Color.FromArgb(188, 160, 172), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
        }

        // ---- peças do meio ----

        const int L = 486;

        Label Frase(string s, Color c, float px, bool forte, int abaixo)
        {
            Label l = new Label { AutoSize = true, MaximumSize = new Size(P(L), 0), Text = s, ForeColor = c, Font = Letra(px, forte), Margin = new Padding(0, 0, 0, P(abaixo)), UseMnemonic = false };
            meio.Controls.Add(l);
            return l;
        }

        // caixa com uma faixa de cor à esquerda
        void Aviso(Color c, string cabeca, params string[] linhas)
        {
            Panel p = new Panel { BackColor = Caixa, Width = P(L), Margin = new Padding(0, 0, 0, P(12)) };
            int y = P(10);
            for (int i = -1; i < linhas.Length; i++)
            {
                string s = i < 0 ? cabeca : linhas[i];
                if (string.IsNullOrEmpty(s)) continue;
                Label l = new Label { AutoSize = true, MaximumSize = new Size(P(L - 34), 0), Text = s, ForeColor = i < 0 ? c : Texto, Font = Letra(i < 0 ? 16 : 14, i < 0), Location = new Point(P(18), y), UseMnemonic = false };
                p.Controls.Add(l);
                y += l.PreferredHeight + P(5);
            }
            p.Height = y + P(5);
            p.Controls.Add(new Panel { BackColor = c, Bounds = new Rectangle(0, 0, P(5), p.Height) });
            meio.Controls.Add(p);
        }

        Button Botao(string s, int larg, Action f)
        {
            Button b = new Button { Text = s, Size = new Size(P(larg), P(36)), Margin = new Padding(0, 0, P(10), P(12)) };
            Estilo(b, false);
            b.Click += delegate { f(); };
            return b;
        }

        void Fila(params Control[] cs)
        {
            FlowLayoutPanel f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            f.Controls.AddRange(cs);
            meio.Controls.Add(f);
        }

        T_ Marca<T_>(T_ b, string s, bool ligada, Action<bool> f) where T_ : ButtonBase
        {
            b.Text = s; b.AutoSize = true; b.MaximumSize = new Size(P(L), 0); b.Margin = new Padding(P(2), 0, 0, P(8)); b.Font = Letra(15, false); b.UseMnemonic = false; b.Cursor = Cursors.Hand;
            CheckBox c = b as CheckBox; RadioButton r = b as RadioButton;
            if (c != null) { c.Checked = ligada; c.CheckedChanged += delegate { f(c.Checked); }; }
            else { r.Checked = ligada; r.CheckedChanged += delegate { if (r.Checked) f(true); }; }
            return b;
        }

        // ---- telas ----

        void Mostrar(Tela t)
        {
            bool outra = t != tela || arte.Image == null;
            tela = t;
            SuspendLayout(); meio.SuspendLayout();
            while (meio.Controls.Count > 0) meio.Controls[0].Dispose();
            idioma.Text = T("English", "Português");
            idioma.Visible = t != Tela.Copia;
            voltar.Text = T("Voltar", "Back"); voltar.Visible = t == Tela.Cartao || t == Tela.Jogo;
            seguir.Visible = seguir.Enabled = true; seguir.Text = T("Continuar", "Continue");
            string[] nomes = Msg.Ingles ? new[] { "START", "CARD", "GAME", "COPY", "DONE" } : new[] { "INÍCIO", "CARTÃO", "JOGO", "CÓPIA", "FIM" };
            passo.Text = string.Format("{0}/5   {1}", (int)t + 1, nomes[(int)t]);
            if (outra) { Image velha = arte.Image; arte.Image = Arte(t == Tela.Inicio ? "inicio.jpg" : t == Tela.Cartao ? "cartao.jpg" : t == Tela.Jogo ? "jogo.jpg" : t == Tela.Fim && falha == null ? "fim.jpg" : "copia.jpg"); if (velha != null) velha.Dispose(); }
            switch (t)
            {
                case Tela.Inicio: DesenharInicio(); break;
                case Tela.Cartao: DesenharCartao(); break;
                case Tela.Jogo: DesenharJogo(); break;
                case Tela.Copia: DesenharCopia(); break;
                default: DesenharFim(); break;
            }
            meio.ResumeLayout(); ResumeLayout();
        }

        void DesenharInicio()
        {
            titulo.Text = T("High Stakes no seu TrimUI Smart Pro", "High Stakes on your TrimUI Smart Pro");
            Aviso(Ouro, T("É um port do jogo de Windows (PC)", "This is a port of the Windows (PC) game"),
                T("Você precisa do CD-ROM de PC de Need for Speed: High Stakes, ou da ISO dele. Na Europa, o jogo se chama Road Challenge.",
                  "You need the PC CD-ROM of Need for Speed: High Stakes, or its ISO. In Europe the game is called Road Challenge."),
                T("Edição testada: o relançamento Sold Out. Outras de PC podem funcionar.", "Tested edition: the Sold Out re-release. Other PC editions may work."));
            Aviso(Vermelho, T("ISO de PlayStation não funciona", "PlayStation ISOs do not work"),
                T("O jogo de PSX tem o mesmo nome, mas é outro programa.", "The PSX game has the same name, but it is a different program."));
            Frase(T("Também é preciso: o cartão do aparelho com o SpruceOS (testado: 4.7.0), 600 MB livres e internet.",
                    "You also need: the card from the device with SpruceOS (tested: 4.7.0), 600 MB free and internet access."), Texto, 14, false, 10);
            Frase(T("Versão beta, feita por fãs e sem ligação com a Electronic Arts. Nenhum arquivo do jogo vem neste programa.",
                    "Beta version, made by fans and not affiliated with Electronic Arts. No game file comes with this program."), Fraco, 13, false, 12);
            meio.Controls.Add(Marca(new CheckBox(), T("Meu aparelho é o TrimUI Smart Pro (TG5040)", "My device is the TrimUI Smart Pro (TG5040)"), aparelho, delegate(bool v) { aparelho = v; seguir.Enabled = v; }));
            seguir.Text = T("Começar", "Start"); seguir.Enabled = aparelho;
        }

        void DesenharCartao()
        {
            titulo.Text = T("Escolha o cartão do aparelho", "Choose the card from the device");
            if (procurando) Frase(T("Procurando cartões…", "Looking for cards…"), Fraco, 15, false, 12);
            else if (cartoes.Count == 0)
                Aviso(Amarelo, T("Nenhum cartão encontrado", "No card found"),
                    T("Desligue o aparelho, ponha o cartão dele em um leitor e ligue o leitor no PC.", "Turn the device off, put its card in a reader and connect the reader to the PC."));
            else
            {
                Panel g = Grupo();
                foreach (Cartao c in cartoes)
                {
                    Cartao k = c;
                    Por(g, Marca(new RadioButton(), Nome(c), c == cartao, delegate { cartao = k; acao = Padrao(k); BeginInvoke((Action)delegate { Mostrar(Tela.Cartao); }); }));
                }
                meio.Controls.Add(g);
            }
            Fila(Botao(T("Procurar de novo", "Search again"), 170, Procurar));
            bool pode = cartao != null && cartao.Avaliacao.Sinal != Sinal.Vermelho;
            if (cartao != null)
            {
                Avaliacao v = cartao.Avaliacao;
                Aviso(Cor(v.Sinal), v.Titulo.ToString(), v.Detalhes.ConvertAll(delegate(Msg m) { return m.ToString(); }).ToArray());
            }
            if (pode)
            {
                Frase(cartao.Estado == Estado.Vazio ? T("O jogo ainda não está neste cartão.", "The game is not on this card yet.")
                    : cartao.Estado == Estado.Instalado ? T("O jogo já está neste cartão. O que você quer fazer?", "The game is already on this card. What do you want to do?")
                    : T("Há uma instalação incompleta neste cartão.", "There is an incomplete installation on this card."), Texto, 15, true, 8);
                Panel g = Grupo();
                if (cartao.Estado == Estado.Vazio) Opcao(g, Acao.Instalar, T("Instalar", "Install"));
                if (cartao.Estado == Estado.Instalado) Opcao(g, Acao.Atualizar, T("Atualizar o port (não precisa da ISO)", "Update the port (no ISO needed)"));
                if (cartao.Estado != Estado.Vazio)
                {
                    Opcao(g, Acao.Reparar, cartao.Estado == Estado.Incompleto ? T("Continuar de onde parou (com a ISO)", "Continue where it stopped (with the ISO)") : T("Reparar os arquivos (com a ISO)", "Repair the files (with the ISO)"));
                    Opcao(g, Acao.Remover, T("Remover o jogo", "Remove the game"));
                }
                meio.Controls.Add(g);
            }
            seguir.Enabled = pode && !procurando;
        }

        // cada grupo de opções precisa do seu painel, senão uma escolha desmarca a outra
        Panel Grupo() { return new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(0, 0, 0, P(4)) }; }
        static void Por(Panel g, Control c) { g.Controls.Add(c); }
        void Opcao(Panel g, Acao a, string s) { Por(g, Marca(new RadioButton(), s, acao == a, delegate { acao = a; })); }
        static Acao Padrao(Cartao c) { return c.Estado == Estado.Vazio ? Acao.Instalar : c.Estado == Estado.Incompleto ? Acao.Reparar : Acao.Atualizar; }

        static string Nome(Cartao c)
        {
            try
            {
                DriveInfo d = new DriveInfo(c.Raiz);
                return string.Format("{0}  {1}  ({2:0.#} GB, {3} {4:0.#} GB)", d.Name.TrimEnd('\\'), d.VolumeLabel, d.TotalSize / 1e9, T("livres", "free"), d.AvailableFreeSpace / 1e9);
            }
            catch (Exception) { return c.Raiz; }
        }

        void DesenharJogo()
        {
            titulo.Text = T("Escolha o jogo de PC", "Choose the PC game");
            Frase(T("A ISO do CD-ROM de PC, o próprio CD no leitor, ou uma pasta com DATA e SAVEDATA.", "The ISO of the PC CD-ROM, the CD itself in the drive, or a folder with DATA and SAVEDATA."), Texto, 15, false, 12);
            Fila(Botao(T("Escolher ISO…", "Choose ISO…"), 170, EscolherIso), Botao(T("Escolher CD ou pasta…", "Choose CD or folder…"), 220, EscolherPasta));
            if (origem == null)
            {
                Aviso(Ouro, T("Qual ISO serve?", "Which ISO works?"),
                    T("Need for Speed: High Stakes (ou Road Challenge) para PC, em .iso.", "Need for Speed: High Stakes (or Road Challenge) for PC, as .iso."),
                    T("Não servem: PlayStation, .bin/.cue, .mdf e .nrg. Os três últimos podem ser convertidos para ISO.", "These do not work: PlayStation, .bin/.cue, .mdf and .nrg. The last three can be converted to ISO."));
                Frase(T("Depois, o programa baixa os menus do Modern Patch, de VEG, do site do autor.", "After that, the program downloads the menus of the Modern Patch, by VEG, from its author's site."), Fraco, 13, false, 10);
                seguir.Enabled = false;
                return;
            }
            Frase(origem.Caminho, Fraco, 13, false, 8);
            Avaliacao v = origem.Avaliacao;
            Aviso(Cor(v.Sinal), v.Titulo.ToString(), v.Detalhes.ConvertAll(delegate(Msg m) { return m.ToString(); }).ToArray());
            if (v.Sinal != Sinal.Vermelho)
            {
                if (patch != null) Aviso(Verde, T("Modern Patch pronto", "Modern Patch ready"));
                else
                {
                    Aviso(Amarelo, T("Falta o Modern Patch", "The Modern Patch is missing"), patchFalhou != null ? patchFalhou.Texto.ToString() : T("O download foi cancelado.", "The download was cancelled."));
                    Fila(Botao(T("Tentar de novo", "Try again"), 130, BaixarPatch), Botao(T("Abrir a página", "Open the page"), 140, delegate { try { Process.Start(ModernPatch.Pagina); } catch (Exception) { } }),
                         Botao(T("Escolher o .7z…", "Choose the .7z…"), 150, EscolherPatch));
                }
                if (v.Sinal == Sinal.Amarelo)
                    meio.Controls.Add(Marca(new CheckBox(), T("Quero continuar com esta edição", "I want to continue with this edition"), aceitaAmarelo, delegate(bool x) { aceitaAmarelo = x; seguir.Enabled = PodeCopiar(); }));
            }
            seguir.Text = acao == Acao.Reparar ? T("Reparar", "Repair") : T("Instalar", "Install");
            seguir.Enabled = PodeCopiar();
        }

        bool PodeCopiar() { return origem != null && patch != null && (origem.Avaliacao.Sinal == Sinal.Verde || origem.Avaliacao.Sinal == Sinal.Amarelo && aceitaAmarelo); }

        void DesenharCopia()
        {
            titulo.Text = T("Trabalhando…", "Working…");
            textoPasso = Frase(" ", Texto, 16, false, 26);
            estrada = new Estrada { Size = new Size(P(L), P(84)), Margin = new Padding(0, 0, 0, P(16)), BackColor = Fundo };
            meio.Controls.Add(estrada);
            textoTempo = Frase(" ", Ouro, 15, true, 30);
            Aviso(Ouro, T("Não tire o cartão nem desligue o PC", "Do not remove the card or turn off the PC"),
                T("Se algo interromper, rode o instalador de novo: ele continua de onde parou.", "If something interrupts it, run the installer again: it continues where it stopped."));
            seguir.Text = T("Cancelar", "Cancel");
            Pintar();
        }

        void DesenharFim()
        {
            seguir.Text = T("Fechar", "Close");
            if (falha != null)
            {
                titulo.Text = T("Não terminou", "It did not finish");
                Aviso(Vermelho, T("O que aconteceu", "What happened"), falha.ToString());
                Frase(T("Seus saves não foram apagados.", "Your saved games were not deleted."), Texto, 15, false, 10);
                voltar.Visible = true;
                return;
            }
            bool tirou = acao == Acao.Remover;
            titulo.Text = tirou ? T("Jogo removido", "Game removed") : acao == Acao.Atualizar ? T("Port atualizado", "Port updated") : acao == Acao.Reparar ? T("Tudo certo no cartão", "The card is all set") : T("Pronto para correr!", "Ready to race!");
            if (tirou)
                Aviso(Verde, string.Format(T("{0} arquivos removidos", "{0} files removed"), resultado.Removidos),
                    resultado.Ficaram > 0 ? string.Format(T("{0} arquivos que não são do port ficaram em Roms/ports/nfs4hs.", "{0} files that do not belong to the port were left in Roms/ports/nfs4hs."), resultado.Ficaram) : null);
            else
            {
                Aviso(Verde, resultado.Copiados == 0 ? T("Nada precisava ser trocado", "Nothing needed to be replaced")
                    : string.Format(T("{0} arquivos gravados e conferidos no cartão", "{0} files written to the card and verified"), resultado.Copiados));
                Aviso(Ouro, T("Agora, no aparelho", "Now, on the device"),
                    T("1. Ejete o cartão no Windows antes de tirar.", "1. Eject the card in Windows before you take it out."),
                    T("2. No Spruce, abra PORTS e escolha NFS4 High Stakes.", "2. In Spruce, open PORTS and choose NFS4 High Stakes."),
                    T("3. A capa aparece na lista depois da primeira vez.", "3. The cover shows up in the list after the first time."),
                    T("Se não abrir: abra o PortMaster uma vez e tente de novo. NFS4 Diagnostico mostra tela, som e botões.", "If it does not open: open PortMaster once and try again. NFS4 Diagnostico tests the screen, sound and buttons."));
                Frase(T("No jogo, Options > Graphics e o botão X abrem as opções do TrimUI.", "In the game, Options > Graphics and the X button open the TrimUI options."), Texto, 14, false, 10);
            }
            if (resultado.Copia != null)
            {
                Frase(T("Uma cópia dos seus saves ficou no PC:", "A copy of your saved games is on the PC:") + "\n" + resultado.Copia, Fraco, 13, false, 8);
                Fila(Botao(T("Abrir a pasta", "Open the folder"), 150, delegate { try { Process.Start(resultado.Copia); } catch (Exception) { } }));
            }
        }

        // ---- navegação ----

        void Voltar()
        {
            if (tela == Tela.Cartao) Mostrar(Tela.Inicio);
            else { falha = null; Mostrar(Tela.Cartao); Procurar(); }
        }

        void Seguir()
        {
            switch (tela)
            {
                case Tela.Inicio: Mostrar(Tela.Cartao); Procurar(); break;
                case Tela.Cartao:
                    if (acao == Acao.Remover)
                    {
                        if (MessageBox.Show(this, string.Format(T("Remover o jogo do cartão {0}? Os saves são copiados para o PC antes.", "Remove the game from the card {0}? Your saved games are copied to the PC first."), cartao.Raiz),
                            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                            Rodar(delegate(Andamento a) { resultado = cartao.Remover(a); }, Tela.Fim);
                    }
                    else if (acao == Acao.Atualizar) Rodar(delegate(Andamento a) { resultado = cartao.Atualizar(a); }, Tela.Fim);
                    else Mostrar(Tela.Jogo);
                    break;
                case Tela.Jogo: Rodar(delegate(Andamento a) { resultado = cartao.Instalar(origem, patch, a); }, Tela.Fim); break;
                case Tela.Copia: if (andamento != null) { andamento.Cancelar = true; seguir.Enabled = false; } break;
                default: Close(); break;
            }
        }

        void EscolherIso()
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = T("Imagem de CD de PC", "PC CD image") + " (*.iso)|*.iso|" + T("Todos os arquivos", "All files") + "|*.*" })
                if (d.ShowDialog(this) == DialogResult.OK) Examinar(d.FileName);
        }

        void EscolherPasta()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog { ShowNewFolderButton = false, Description = T("Escolha o CD ou a pasta que contém DATA e SAVEDATA", "Choose the CD or the folder that contains DATA and SAVEDATA") })
                if (d.ShowDialog(this) == DialogResult.OK) Examinar(d.SelectedPath);
        }

        void EscolherPatch()
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = "nfs4_modern_patch.7z|*.7z" })
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    try { patch = ModernPatch.DoArquivo(d.FileName); patchFalhou = null; }
                    catch (Erro e) { patchFalhou = e; }
                    catch (IOException e) { patchFalhou = new Erro(e.Message, e.Message); }
                    catch (UnauthorizedAccessException e) { patchFalhou = new Erro(e.Message, e.Message); }
                    Mostrar(Tela.Jogo);
                }
        }

        void Examinar(string caminho)
        {
            aceitaAmarelo = false;
            Rodar(delegate(Andamento a) { origem = null; origem = Origem.Examinar(caminho, a); if (origem.Avaliacao.Sinal != Sinal.Vermelho) TentarPatch(a); }, Tela.Jogo);
        }

        void BaixarPatch() { Rodar(TentarPatch, Tela.Jogo); }

        void TentarPatch(Andamento a)
        {
            if (patch != null) return;
            try { patch = ModernPatch.Baixar(ModernPatch.Endereco, a); patchFalhou = null; }
            catch (Erro e) { patchFalhou = e; }
        }

        // ---- procura de cartões ----

        void Procurar()
        {
            if (procurando) { procurarDeNovo = true; return; }
            procurando = true;
            string antes = cartao == null ? null : cartao.Raiz;
            Mostrar(Tela.Cartao);
            Thread t = new Thread((ThreadStart)delegate
            {
                List<Cartao> l = new List<Cartao>();
                foreach (string r in Unidades()) try { l.Add(new Cartao(r)); } catch (Exception) { }
                Avisar(delegate
                {
                    procurando = false;
                    cartoes = l; cartao = null;
                    foreach (Cartao c in l) if (c.Raiz == antes) cartao = c;
                    if (cartao == null) foreach (Cartao c in l) if (c.Avaliacao.Sinal != Sinal.Vermelho) { cartao = c; break; }
                    if (cartao == null && l.Count > 0) cartao = l[0];
                    if (cartao != null) acao = Padrao(cartao);
                    if (tela == Tela.Cartao) Mostrar(Tela.Cartao);
                    if (procurarDeNovo) { procurarDeNovo = false; if (tela == Tela.Cartao) Procurar(); }
                });
            });
            t.IsBackground = true; t.Start();
        }

        static IEnumerable<string> Unidades()
        {
#if TESTE
            if (Cartao.PastaDeTeste != null) { yield return Cartao.PastaDeTeste; yield break; }
#endif
            foreach (DriveInfo d in DriveInfo.GetDrives())
                if (d.DriveType == DriveType.Removable && d.IsReady) yield return d.RootDirectory.FullName;
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x219 && tela == Tela.Cartao) { espera.Stop(); espera.Start(); }      // WM_DEVICECHANGE: cartão posto ou tirado
        }

        // ---- trabalho em segundo plano ----

        [DllImport("kernel32")] static extern uint SetThreadExecutionState(uint f);

        void Rodar(Action<Andamento> f, Tela depois)
        {
            if (trabalho != null) return;
            Andamento a = andamento = new Andamento();
            lock (trava) { agora = null; feito = total = 0; }
            a.Mostrar = delegate(Msg m, long x, long y)
            {
                lock (trava) { if (agora == null || m.ToString() != agora.ToString()) { agora = m; inicioPasso = DateTime.UtcNow; } feito = x; total = y; }
            };
            falha = null; resultado = null;
            Mostrar(Tela.Copia);
            relogio.Start();
            trabalho = new Thread((ThreadStart)delegate
            {
                Msg deu = null; bool cancelou = false;
                SetThreadExecutionState(0x80000001);        // o PC não dorme no meio da cópia
                try { f(a); }
                catch (Cancelado) { cancelou = true; }
                catch (Erro e) { deu = e.Texto; }
                catch (Exception e)
                {
                    deu = Msg.F("Parou no meio: {0} Confira se o cartão está bem encaixado e tente de novo; o instalador continua de onde parou.",
                                "It stopped halfway: {0} Check that the card is firmly connected and try again; the installer continues where it stopped.", e.Message);
                }
                Avisar(delegate
                {
                    trabalho = null; andamento = null; relogio.Stop();
                    if (fecharDepois) { Close(); return; }
                    if (cancelou && depois == Tela.Fim) deu = new Msg("Você cancelou. O que já foi copiado continua no cartão, e da próxima vez o instalador segue dali.",
                                                                      "You cancelled. What was already copied is still on the card, and next time the installer goes on from there.");
                    if (deu != null) { falha = deu; Mostrar(Tela.Fim); }
                    else Mostrar(depois);
                    Activate();
                });
            });
            trabalho.IsBackground = true; trabalho.Start();
        }

        void Avisar(Action f) { try { BeginInvoke(f); } catch (InvalidOperationException) { } }

        void Pintar()
        {
            if (tela != Tela.Copia || estrada == null || estrada.IsDisposed) return;
            Msg m; long f, t; DateTime i;
            lock (trava) { m = agora; f = feito; t = total; i = inicioPasso; }
            double p = t > 0 ? Math.Min(1, (double)f / t) : 0;
            Troca(textoPasso, m == null ? T("Preparando…", "Getting ready…") : m + "…");
            string s = t > 0 ? (int)(p * 100) + "%" : " ";
            double seg = (DateTime.UtcNow - i).TotalSeconds;
            if (p > .02 && p < 1 && seg > 4)
            {
                int falta = (int)(seg / p * (1 - p)) + 1;
                s += "   " + (falta >= 90 ? string.Format(T("faltam uns {0} minutos", "about {0} minutes left"), (falta + 30) / 60) : string.Format(T("faltam uns {0} segundos", "about {0} seconds left"), falta));
            }
            Troca(textoTempo, s);
            if (p != estrada.Parte) { estrada.Parte = p; estrada.Invalidate(); }
        }

        static void Troca(Label l, string s) { if (l.Text != s) l.Text = s; }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (trabalho != null && !fecharDepois)
            {
                e.Cancel = true;
                if (e.CloseReason != CloseReason.UserClosing || MessageBox.Show(this, T("Parar agora? Da próxima vez, o instalador continua de onde parou.", "Stop now? Next time, the installer continues where it stopped."),
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                {
                    if (trabalho == null) { e.Cancel = false; return; }     // terminou enquanto a pergunta estava aberta
                    fecharDepois = true; andamento.Cancelar = true; seguir.Enabled = false;
                }
            }
            base.OnFormClosing(e);
        }

#if TESTE
        // fotografa todas as telas fora da área visível e acusa o que não coube
        static void Esperar(Func<bool> ate) { DateTime f = DateTime.UtcNow.AddSeconds(50); while (!ate() && DateTime.UtcNow < f) { Application.DoEvents(); Thread.Sleep(15); } if (!ate()) throw new TimeoutException(); }

        static int falhas;
        void Foto(string dir, string nome)
        {
            Application.DoEvents(); Refresh();
            string n = nome + (Msg.Ingles ? "_en" : "_pt") + "_" + (int)(esc * 100);
            using (Bitmap b = new Bitmap(ClientSize.Width, ClientSize.Height)) using (Bitmap w = new Bitmap(Width, Height))
            {
                DrawToBitmap(w, new Rectangle(0, 0, Width, Height));
                Point o = PointToScreen(Point.Empty);
                using (Graphics g = Graphics.FromImage(b)) g.DrawImage(w, Left - o.X, Top - o.Y);
                b.Save(Path.Combine(dir, n + ".png"));
            }
            string mal = "";
            if (meio.VerticalScroll.Visible || meio.HorizontalScroll.Visible) mal += " rolagem";
            foreach (Button b in new[] { idioma, voltar, seguir }) if (b.Visible && TextRenderer.MeasureText(b.Text, b.Font).Width > b.Width) mal += " " + b.Text;
            foreach (Control f in meio.Controls) foreach (Control b in f.Controls) if (b is Button && TextRenderer.MeasureText(b.Text, b.Font).Width > b.Width) mal += " " + b.Text;
            if (titulo.GetPreferredSize(new Size(titulo.Width, 0)).Height > titulo.Height) mal += " titulo";
            if (mal != "") falhas++;
            Console.WriteLine((mal == "" ? "ok    " : "NAO COUBE:" + mal + " ") + n);
        }

        static int Fotos(string dir, string cartaoTeste, string iso, string isoRuim, string pastaAmarela)
        {
            Cartao.PastaDeTeste = cartaoTeste; Cartao.PastaDeCopias = Path.Combine(dir, "copias");
            foreach (float e in new[] { 1f, 1.5f })
                using (Janela j = new Janela(e))
                {
                    j.StartPosition = FormStartPosition.Manual; j.Location = new Point(-9000, -9000); j.ShowInTaskbar = false; j.Show();
                    Action<string> duas = delegate(string n) { Msg.Ingles = false; j.Mostrar(j.tela); j.Foto(dir, n); Msg.Ingles = true; j.Mostrar(j.tela); j.Foto(dir, n); Msg.Ingles = false; j.Mostrar(j.tela); };
                    Action parar = delegate { Esperar(delegate { return j.trabalho == null && j.tela != Tela.Copia; }); };
                    duas("1_inicio");
                    j.aparelho = true; j.Seguir(); Esperar(delegate { return !j.procurando; });
                    duas("2_cartao");
                    List<Cartao> l = j.cartoes; Cartao c = j.cartao;
                    j.cartoes = new List<Cartao>(); j.cartao = null; duas("2_sem_cartao"); j.cartoes = l; j.cartao = c;
                    {
                        j.Seguir(); duas("3_jogo");
                        j.Examinar(isoRuim); parar(); duas("3_psx");
                        j.Examinar(pastaAmarela); parar(); duas("3_amarela");
                        List<Item> pt = j.patch; j.patch = null; j.patchFalhou = new Erro("Não consegui baixar o Modern Patch (O nome remoto não pôde ser resolvido: 'veg.by'). Baixe pela página do autor e escolha o arquivo.", "Could not download the Modern Patch (The remote name could not be resolved: 'veg.by'). Get it from the author's page and choose the file.");
                        duas("3_amarela_sem_patch"); j.patch = pt; j.patchFalhou = null;
                        j.Examinar(iso); parar(); duas("3_verde");
                        // cancela no meio, volta e tenta de novo pelos botões, com a mesma origem
                        Func<bool> meioDaCopia = delegate { lock (j.trava) return j.agora != null && j.agora.ToString().StartsWith("Copiando") && j.feito > j.total / 3 || j.trabalho == null; };
                        j.Seguir(); Esperar(meioDaCopia); j.Seguir(); parar(); duas("5_cancelado");
                        j.Voltar(); Esperar(delegate { return !j.procurando; }); duas("2_incompleto"); j.Seguir(); duas("3_retomar");
                        j.Seguir(); Esperar(meioDaCopia); j.Pintar(); j.Foto(dir, "4_copia"); parar(); duas("5_pronto");
                        if (Directory.Exists(cartaoTeste + "\\Roms\\ports\\nfs4hs\\gamedata\\nfs4hs") || j.resultado == null || new Cartao(cartaoTeste).Estado != Estado.Instalado) { falhas++; Console.WriteLine("FALHA: tentar de novo"); }
                        j.Mostrar(Tela.Cartao); j.Procurar(); Esperar(delegate { return !j.procurando; }); c = j.cartao; duas("2_instalado");
                        j.Seguir(); parar(); duas("5_atualizado");
                        j.falha = null; j.Mostrar(Tela.Cartao); j.acao = Acao.Remover;
                        j.Rodar(delegate(Andamento a) { j.resultado = c.Remover(a); }, Tela.Fim); parar(); duas("5_removido");
                        j.falha = Msg.F("Parou no meio: {0} Confira se o cartão está bem encaixado e tente de novo; o instalador continua de onde parou.", "It stopped halfway: {0} Check that the card is firmly connected and try again; the installer continues where it stopped.", "O dispositivo não está pronto.");
                        j.Mostrar(Tela.Fim); duas("5_falha");
                    }
                }
            return falhas == 0 ? 0 : 1;
        }
#endif

        [STAThread]
        static int Main(string[] v)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Msg.Ingles = !CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("pt");
#if TESTE
            return Fotos(v[0], v[1], v[2], v[3], v[4]);
#else
            float dpi;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
            Rectangle w = Screen.PrimaryScreen.WorkingArea;
            Application.Run(new Janela(Math.Max(.75f, Math.Min(dpi, Math.Min((w.Height - 48) / 640f, (w.Width - 16) / 960f)))));
            return 0;
#endif
        }
    }
}
