using System.IO;
using System.Text;
using System.Text.Json;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Claudenete;

internal static class RelatorioRitos
{
    public static Ata Registro(Registro r, List<PastaTrabalho> pastas) =>
        r.Agenda!.Categoria == Categoria.Atividade
            ? new(0, "Atividades", r.Agenda.Quando.Date, [], [],
                [new(r.Id, r.Projeto, pastas.Find(p => p.Id == r.Projeto)?.Nome ?? PastaTrabalho.SemVinculo, r.Titulo, r.Texto)], true)
            : Caderno.LerAta(r);

    public static bool Incluir(Registro r, Ata ata, long projeto) => projeto < 0 || (r.Projeto == projeto && (projeto != 0 || ata.Atividades.Length == 0))
        || ata.Atividades.Any(a => a.Projeto == projeto);

    static string Csv(string texto)
    {
        if (texto.TrimStart().FirstOrDefault() is '=' or '-' or '+' or '@') texto = "'" + texto;
        return "\"" + texto.Replace("\"", "\"\"") + "\"";
    }

    public static void Gravar(string caminho, List<Ata> atas)
    {
        var ext = Path.GetExtension(caminho).ToLowerInvariant();
        if (ext == ".pdf") { Pdf(caminho, atas); return; }
        var texto = ext switch
        {
            ".md" => string.Join("\n\n", atas.Select(a => $"## {a.Nome} · {a.Data:dd/MM/yyyy}\n\n{a.Conteudo()}")),
            ".json" => JsonSerializer.Serialize(atas, new JsonSerializerOptions { WriteIndented = true }),
            ".csv" => "Data;Rito;Situação;Conteúdo\r\n" + string.Join("\r\n", atas.Select(a =>
                $"{a.Data:yyyy-MM-dd};{Csv(a.Nome)};{(a.Finalizada ? "Concluído" : "Rascunho")};{Csv(a.Conteudo())}")),
            _ => throw new ArgumentException("Formato inválido.")
        };
        File.WriteAllText(caminho, texto, new UTF8Encoding(ext == ".csv"));
    }

    static void Pdf(string caminho, List<Ata> atas)
    {
        using var documento = new PdfDocument();
        documento.Info.Title = "Histórico de ritos";
#if LINUX
        PdfSharp.Fonts.GlobalFontSettings.FontResolver ??= new FonteRelatorio();
        const string familia = "Inter";
#else
        const string familia = "Segoe UI";
#endif
        var titulo = new XFont(familia, 14, XFontStyleEx.Bold);
        var fonte = new XFont(familia, 10);
        var verde = new XSolidBrush(XColor.FromArgb(16, 73, 79));
        XGraphics g = null!;
        double y = 0;
        void Pagina()
        {
            g?.Dispose();
            var pagina = documento.AddPage();
            pagina.Size = PdfSharp.PageSize.A4;
            g = XGraphics.FromPdfPage(pagina);
            g.DrawString("CLAUDENETE    /    HISTÓRICO DE RITOS", fonte, verde, 44, 38);
            g.DrawString(documento.PageCount.ToString(), fonte, verde, 530, 804);
            g.DrawLine(XPens.LightGray, 44, 50, 550, 50);
            y = 80;
        }
        void Escrever(string texto, bool destaque)
        {
            var estilo = destaque ? titulo : fonte;
            foreach (var linha in texto.Replace("\r", "").Replace("\t", "    ").Split('\n'))
            {
                string restante = linha;
                do
                {
                    if (y > (destaque ? 740 : 775)) Pagina();
                    int n = Math.Min(150, restante.Length);
                    while (n > 1 && g.MeasureString(restante[..n], estilo).Width > 505) n--;
                    if (n < restante.Length && restante.LastIndexOf(' ', n) is int espaco && espaco > 0) n = espaco;
                    if (n > 1 && char.IsHighSurrogate(restante[n - 1])) n--;
                    g.DrawString(restante[..n], estilo, destaque ? verde : XBrushes.Black, 44, y);
                    y += destaque ? 22 : 15;
                    restante = restante[n..].TrimStart();
                } while (restante.Length > 0);
            }
        }
        Pagina();
        foreach (var ata in atas)
        {
            Escrever($"{ata.Data:dd/MM/yyyy}    {ata.Nome}", true);
            Escrever(ata.Conteudo(), false);
            y += 18;
        }
        g.Dispose();
        documento.Save(caminho);
    }
}
