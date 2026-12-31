using System.Windows;
using System.Windows.Controls;

namespace Claudenete;

public partial class Central
{
    bool dailyAtiva;
    DateTime diaDaily = DateTime.Today;

    void ListarDaily()
    {
        var pastas = PastasAgenda(true);
        var pasta = Seletor(pagina, pastas, projeto);
        pasta.SelectionChanged += (_, _) => Tentar(() =>
        {
            projeto = ((PastaTrabalho)pasta.SelectedItem).Id;
            ListarAgenda();
        });
        var topo = Linha(pagina);
        void Dia(DateTime dia) { diaDaily = dia; ListarAgenda(); }
        Botao(topo, "‹", () => Dia(diaDaily.AddDays(-1))).ToolTip = "Dia anterior";
        Calendario(topo, diaDaily, Dia);
        Botao(topo, "›", () => Dia(diaDaily.AddDays(1))).ToolTip = "Próximo dia";
        Botao(topo, "Ontem", () => Dia(DateTime.Today.AddDays(-1)));
        Botao(topo, "Hoje", () => Dia(DateTime.Today));
        Botao(topo, "Horários", Horarios);
        var acoes = Linha(pagina);
        Botao(acoes, "+ Atividade", () => EditarDaily(null, false), true);
        Botao(acoes, "Preparar Daily", () => EditarDaily(null, true));
        Botao(acoes, "Fechar expediente", () => EditarDaily(null, true, true));
        var lista = new StackPanel();
        pagina.Children.Add(lista);

        void AtualizarDaily()
        {
            lista.Children.Clear();
            var registros = banco.Itens(true).Where(r => (projeto < 0 || r.Projeto == projeto) && r.Agenda!.Quando.Date == diaDaily
                && r.Agenda.Categoria is Categoria.Atividade or Categoria.Resumo).OrderByDescending(r => r.Alterado).ToList();
            if (registros.Count == 0)
            {
                var vazio = CartaoAgenda(lista);
                vazio.Children.Add(Rotulo("Ainda não há atividades neste dia", 17, true));
                vazio.Children.Add(Rotulo("Adicione uma atividade ou escolha outra data no calendário."));
            }
            foreach (var r in registros)
            {
                var card = CartaoAgenda(lista);
                string tipo = r.Agenda!.Categoria == Categoria.Resumo ? "Resumo" : "Atividade";
                if (r.Projeto > 0) tipo += "   ·   " + pastas.Find(p => p.Id == r.Projeto)?.Nome;
                card.Children.Add(Rotulo(tipo, 13, true));
                var titulo = Rotulo(r.Titulo, 18);
                titulo.FontWeight = FontWeights.SemiBold;
                card.Children.Add(titulo);
                if (r.Texto != "") card.Children.Add(Rotulo(r.Texto));
                if (r.Passos != "") card.Children.Add(Rotulo($"Próximos passos · {r.Passos}"));
                if (r.Esperado != "") card.Children.Add(Rotulo($"Impedimentos · {r.Esperado}"));
                var linha = Linha(card);
                Botao(linha, "Editar", () => EditarDaily(r, r.Agenda.Categoria == Categoria.Resumo));
                Botao(linha, "Copiar", () => Clipboard.SetText($"{r.Titulo}\n{r.Texto}" +
                    (r.Agenda.Categoria == Categoria.Resumo ? $"\nPróximos passos: {r.Passos}\nImpedimentos: {r.Esperado}" : "")));
                Botao(linha, "Excluir", () =>
                {
                    if (new ConfirmarExclusao(r) { Owner = this }.ShowDialog() == true) banco.Excluir(r);
                    AtualizarDaily();
                });
            }
            AtualizarLaterais(null);
        }
        atualizarLista = AtualizarDaily;
        AtualizarDaily();
    }

    void EditarDaily(Registro? original, bool resumo, bool fechar = false)
    {
        Limpar();
        fechar |= original?.Titulo.StartsWith("Fechamento · ") == true;
        string nome = fechar ? "Fechamento" : "Daily";
        string sugestao = "";
        if (resumo && original == null)
        {
            var referencia = fechar ? diaDaily : diaDaily.AddDays(-1);
            sugestao = string.Join("\n", banco.Itens(true)
                .Where(r => r.Agenda!.Categoria == Categoria.Atividade && r.Agenda.Quando.Date == referencia
                    && (projeto < 0 || projeto == r.Projeto))
                .Select(r => "• " + r.Titulo));
        }
        var r = original ?? new Registro(false, Math.Max(projeto, 0), resumo ? $"{nome} · {diaDaily:dd/MM/yyyy}" : "", sugestao)
        {
            Agenda = new(diaDaily, Frequencia.Unica, diaDaily.Day) { Categoria = resumo ? Categoria.Resumo : Categoria.Atividade }
        };
        pagina.Children.Add(Rotulo($"{(resumo ? nome : "Atividade")} · {diaDaily:dd/MM/yyyy}", 18, true));
        var pasta = Seletor(pagina, PastasAgenda(false), r.Projeto);
        var titulo = Campo(pagina, "Título", Limites.Titulo, r.Titulo);
        var feito = Campo(pagina, resumo ? fechar ? "O que foi concluído?" : "O que você fez no dia anterior?" : "Detalhes", Limites.Nota, r.Texto, 95);
        var planos = resumo ? Campo(pagina, "Quais são os próximos passos?", Limites.Passos, r.Passos, 76) : null;
        var bloqueios = resumo ? Campo(pagina, "Há algum impedimento?", Limites.Esperado, r.Esperado, 76) : null;
        ProtegerRascunho(() => titulo.Text != r.Titulo || feito.Text != r.Texto
            || ((PastaTrabalho)pasta.SelectedItem).Id != r.Projeto
            || (resumo && (planos!.Text != r.Passos || bloqueios!.Text != r.Esperado)));
        var acoes = Linha(pagina);
        Botao(acoes, fechar ? "Salvar fechamento" : "Salvar", () =>
        {
            var id = ((PastaTrabalho)pasta.SelectedItem).Id;
            banco.Salvar(r with { Projeto = id, Titulo = titulo.Text.Trim(), Texto = feito.Text,
                Passos = planos?.Text ?? "", Esperado = bloqueios?.Text ?? "" });
            if (projeto >= 0) projeto = id;
            ListarAgenda();
        }, true);
        Botao(acoes, "Cancelar", ListarAgenda);
    }

    void Horarios()
    {
        Limpar();
        var topo = Linha(pagina);
        Botao(topo, "‹ Voltar", ListarAgenda);
        Botao(topo, "+ Novo rito", () => EditarLembrete(null, true), true);
        pagina.Children.Add(Rotulo("Os três avisos abaixo são diários e usam o horário local. Mantenha a Claudenete aberta.", 13));
        var agenda = banco.Itens(true);
        void Horario(Categoria tipo, string titulo, int padrao)
        {
            var atual = agenda.SingleOrDefault(r => r.Agenda!.Categoria == tipo);
            var card = CartaoAgenda(pagina);
            var linha = Linha(card);
            var ativa = ChaveUI(linha, titulo, atual != null);
            ativa.Style = (Style)PainelAgentes.FindResource("Interruptor");
            ativa.MinWidth = 196;
            var hora = Relogio(linha, atual?.Agenda!.Quando.TimeOfDay ?? TimeSpan.FromHours(padrao), titulo);
            Botao(linha, "Aplicar", () =>
            {
                banco.Programar(tipo, ativa.IsChecked == true ? hora() : null, DateTime.Now);
                Avisar(titulo + (ativa.IsChecked == true ? " · horário salvo" : " · desligado"));
            });
        }
        Horario(Categoria.Convite, "Daily", 9);
        Horario(Categoria.Almoco, "Almoço", 12);
        Horario(Categoria.Fechamento, "Fim do expediente", 18);
        foreach (var r in agenda.Where(r => r.Agenda!.Categoria == Categoria.Personalizado))
        {
            var card = CartaoAgenda(pagina);
            card.Children.Add(Rotulo(r.Titulo, 16, true));
            card.Children.Add(Rotulo(r.Agenda!.Concluido ? "Concluído" : r.Agenda.Dispensado ? "Dispensado" : r.Agenda.Resumo));
            if (r.Texto != "") card.Children.Add(Rotulo(r.Texto));
            var linha = Linha(card);
            Botao(linha, "Editar", () => EditarLembrete(r, true));
            Botao(linha, "Excluir", () =>
            {
                if (new ConfirmarExclusao(r) { Owner = this }.ShowDialog() == true)
                {
                    banco.Excluir(r);
                    Horarios();
                }
            });
        }
    }
}
