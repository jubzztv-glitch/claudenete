using System.IO;
#if LINUX
using Avalonia.Controls;
using Avalonia.Platform.Storage;
#else
using System.Windows.Controls;
#endif

namespace Claudenete;

public partial class Central
{
    void HistoricoRitos(long? rito = null)
    {
        Limpar();
        var topo = Linha(pagina);
        Botao(topo, "‹ Ritos", ListarAgenda);
        Botao(topo, "Exportar", () => ExportarRitos(rito));
        var busca = Campo(pagina, "Buscar no histórico", Limites.Busca);
        var itens = banco.Itens(true).Where(Caderno.RegistroRito).ToList();
        var meses = itens.Select(i => i.Agenda!.Quando.ToString("yyyy-MM")).Distinct().OrderDescending().ToArray();
        var mes = Caixa(pagina, ["Todos os meses", .. meses.Select(m => DateTime.ParseExact(m, "yyyy-MM", Brasil).ToString("MMMM yyyy", Brasil))]);
        var lista = new StackPanel();
        pagina.Children.Add(lista);
        int limite = 30;
        var pastas = banco.Projetos();
        void Mostrar()
        {
            int exibidos = 0;
            lista.Children.Clear();
            foreach (var r in itens.OrderByDescending(r => r.Agenda!.Quando))
            {
                var ata = RelatorioRitos.Registro(r, pastas);
                if (rito != null && ata.Rito != rito || !RelatorioRitos.Incluir(r, ata, projeto)
                    || mes.SelectedIndex > 0 && ata.Data.ToString("yyyy-MM") != meses[mes.SelectedIndex - 1]) continue;
                string resumo = ata.Filtrar(projeto).Conteudo();
                if (!(ata.Nome + " " + resumo).Contains((busca.Text ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                if (++exibidos > limite)
                {
                    Botao(Linha(lista), "Mostrar mais", () => { limite += 30; Mostrar(); });
                    break;
                }
                var card = CartaoAgenda(lista);
                card.Children.Add(Rotulo($"{ata.Data:dd/MM/yyyy}   ·   {ata.Nome}" + (r.Fixada ? "   ·   Protegido" : ""), 16, true));
                var conteudo = Rotulo(resumo);
                conteudo.MaxHeight = 54;
                card.Children.Add(conteudo);
                var acoes = Linha(card);
                Botao(acoes, "Abrir", () =>
                {
                    var origem = Ritos(banco.Itens(true)).Find(x => Caderno.ChaveRito(x) == ata.Rito);
                    if (r.Ata != null && origem != null)
                    {
                        datasRitos[ata.Rito] = ata.Data;
                        AbrirEncontro(origem, ata.Data, r);
                    }
                    else
                    {
                        Limpar();
                        Botao(Linha(pagina), "‹ Histórico", () => HistoricoRitos(rito));
                        pagina.Children.Add(Rotulo(ata.Nome + " · " + DataAmigavel(ata.Data), 18, true));
                        pagina.Children.Add(Rotulo(resumo));
                    }
                });
                Botao(acoes, "Copiar", () => Copiar(resumo));
                Botao(acoes, r.Fixada ? "Desproteger" : "Proteger", () =>
                {
                    var alterado = banco.Salvar(r with { Fixada = !r.Fixada }, "Proteção do histórico");
                    itens[itens.IndexOf(r)] = alterado;
                    Mostrar();
                });
                if (!r.Fixada) Botao(acoes, "Excluir", () =>
                {
#if LINUX
                    Excluir(r, () => { itens.Remove(r); Mostrar(); });
#else
                    if (new ConfirmarExclusao(r) { Owner = this }.ShowDialog() == true)
                    {
                        banco.Excluir(r);
                        itens.Remove(r);
                        Mostrar();
                    }
#endif
                });
            }
            if (lista.Children.Count == 0) lista.Children.Add(Rotulo("Nenhum registro encontrado."));
        }
        busca.TextChanged += (_, _) => Tentar(Mostrar);
        mes.SelectionChanged += (_, _) => Tentar(Mostrar);
        Mostrar();
    }

    void ExportarRitos(long? rito = null)
    {
        Limpar();
        Botao(Linha(pagina), "‹ Ritos", ListarAgenda);
        pagina.Children.Add(Rotulo("Exportar histórico", 18, true));
        var pastas = banco.Projetos();
        var dados = banco.Itens(true).Where(Caderno.RegistroRito).Select(r => (r, ata: RelatorioRitos.Registro(r, pastas))).ToList();
        var nomes = dados.Select(x => x.ata).DistinctBy(a => a.Rito).ToList();
        var seletor = Caixa(pagina, ["Todos os ritos", .. nomes.Select(x => x.Nome)], nomes.FindIndex(a => a.Rito == rito) + 1);
        var pasta = Seletor(pagina, PastasAgenda(true), projeto);
        var inicio = DateTime.Today.AddMonths(-1);
        var fim = DateTime.Today;
        pagina.Children.Add(Rotulo("De", 13));
        Calendario(Linha(pagina), inicio, d => inicio = d);
        pagina.Children.Add(Rotulo("Até", 13));
        Calendario(Linha(pagina), fim, d => fim = d);
        var formato = Caixa(pagina, ["PDF", "Markdown", "CSV", "JSON"]);
        Botao(Linha(pagina), "Exportar", () =>
        {
            if (fim < inicio) throw new ArgumentException("O fim deve ser igual ou posterior ao início.");
            var id = ((PastaTrabalho)pasta.SelectedItem!).Id;
            var lista = dados.Where(x => x.ata.Data >= inicio && x.ata.Data <= fim
                && (seletor.SelectedIndex == 0 || nomes[seletor.SelectedIndex - 1].Rito == x.ata.Rito)
                && RelatorioRitos.Incluir(x.r, x.ata, id))
                .Select(x => x.ata.Filtrar(id)).OrderBy(a => a.Data).ToList();
            if (lista.Count == 0) throw new ArgumentException("Nenhum registro no período selecionado.");
            var ext = new[] { "pdf", "md", "csv", "json" }[formato.SelectedIndex];
            var nome = $"ritos-{inicio:yyyyMMdd}-{fim:yyyyMMdd}.{ext}";
#if LINUX
            SalvarRelatorio(nome, ext, lista);
#else
            var dlg = new Microsoft.Win32.SaveFileDialog { FileName = nome,
                DefaultExt = "." + ext, Filter = $"{formato.SelectedItem}|*.{ext}" };
            if (dlg.ShowDialog(this) != true) return;
            RelatorioRitos.Gravar(dlg.FileName, lista);
            Avisar("Exportação concluída.");
#endif
        }, true);
    }
#if LINUX
    async void SalvarRelatorio(string nome, string ext, List<Ata> lista)
    {
        try
        {
            var arquivo = await StorageProvider.SaveFilePickerAsync(new()
            {
                SuggestedFileName = nome, DefaultExtension = ext,
                FileTypeChoices = [new(ext.ToUpperInvariant()) { Patterns = ["*." + ext] }]
            });
            if (arquivo == null) return;
            var destino = arquivo.TryGetLocalPath() ?? throw new IOException("Escolha um arquivo local.");
            RelatorioRitos.Gravar(destino, lista);
            Avisar("Exportação concluída.");
        }
        catch (Exception ex) { Avisar("Não foi possível concluir. " + ex.Message); }
    }
#endif
}
