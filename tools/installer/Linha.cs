// Linha de comando, só para os testes (tools/installer/testar.sh): aceita uma pasta no lugar do cartão. Não vai no .exe público.
using System;
using System.Collections.Generic;

namespace Nfs4Instalador
{
    static class Linha
    {
        static int Main(string[] v)
        {
            Dictionary<string, string> o = new Dictionary<string, string>();
            for (int i = 1; i + 1 < v.Length; i += 2) o[v[i]] = v[i + 1];
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            Msg.Ingles = o.ContainsKey("--idioma") && o["--idioma"] == "en";
            if (o.ContainsKey("--copias")) Cartao.PastaDeCopias = o["--copias"];
            Andamento a = new Andamento();
            string ult = null;
            long cancela = o.ContainsKey("--cancelar-em") ? long.Parse(o["--cancelar-em"]) : -1;
            a.Mostrar = delegate(Msg m, long f, long t)
            {
                if (m.ToString() != ult) { ult = m.ToString(); Console.WriteLine(".. " + ult); }
                if (cancela >= 0 && f > cancela && ult.StartsWith("Copiando")) a.Cancelar = true;
            };
            try
            {
                Origem org = o.ContainsKey("--origem") ? Origem.Examinar(o["--origem"], a) : null;
                if (org != null) Mostrar("origem", org.Avaliacao);
                if (v[0] == "origem") return (int)org.Avaliacao.Sinal;
                if (v[0] == "patch") { Console.WriteLine("patch: " + Patch(o, a).Count + " arquivos"); return 0; }
                Cartao c = new Cartao(o["--cartao"]);
                Mostrar("cartao", c.Avaliacao); Console.WriteLine("estado: " + c.Estado);
                if (o.ContainsKey("--livre")) c.LivreFalso = long.Parse(o["--livre"]);
                if (o.ContainsKey("--parar-em")) c.PararEm = int.Parse(o["--parar-em"]);
                Resultado r;
                switch (v[0])
                {
                    case "cartao": return (int)c.Avaliacao.Sinal;
                    case "instalar": r = c.Instalar(org, Patch(o, a), a); break;
                    case "retentar":            // cancela no meio e instala de novo com a mesma origem, como a janela faz
                        List<Item> p = Patch(o, a);
                        try { c.Instalar(org, p, a); throw new InvalidOperationException("não cancelou"); } catch (Cancelado) { Console.WriteLine("cancelou"); }
                        cancela = -1; a.Cancelar = false;
                        r = c.Instalar(org, p, a); break;
                    case "atualizar": r = c.Atualizar(a); break;
                    case "remover": r = c.Remover(a); break;
                    default: throw new ArgumentException(v[0]);
                }
                Console.WriteLine("ok: copiados {0}, iguais {1}, removidos {2}, ficaram {3}, saves {4}; estado: {5}", r.Copiados, r.Iguais, r.Removidos, r.Ficaram, r.Copia ?? "-", c.Estado);
                return 0;
            }
            catch (Erro e) { Console.WriteLine("ERRO: " + e.Texto); return 10; }
            catch (Cancelado) { Console.WriteLine("CANCELADO"); return 11; }
        }

        static List<Item> Patch(Dictionary<string, string> o, Andamento a)
        {
            return o.ContainsKey("--patch") ? ModernPatch.DoArquivo(o["--patch"]) : ModernPatch.Baixar(o.ContainsKey("--url") ? o["--url"] : ModernPatch.Endereco, a);
        }

        static void Mostrar(string q, Avaliacao v)
        {
            Console.WriteLine("{0}: {1}: {2}", q, v.Sinal, v.Titulo);
            foreach (Msg m in v.Detalhes) Console.WriteLine("   " + m);
        }
    }
}
