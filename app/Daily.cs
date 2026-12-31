using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Claudenete;

public partial class Central
{
    bool dailyAtiva;
    DateTime diaDaily = DateTime.Today;
    int filtroOrigem;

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
        Botao(topo, "‹", () => Dia(diaDaily.AddDays(-1)));
        topo.Children.Add(Rotulo($" {diaDaily:dd/MM/yyyy}  ", 17, true));
        Botao(topo, "›", () => Dia(diaDaily.AddDays(1)));
        Botao(topo, "Hoje", () => Dia(DateTime.Today));
        var origem = Caixa(topo, ["Todas as origens", "Manual", .. Caderno.Agentes], filtroOrigem, 170);
        Botao(topo, "Horários", Horarios);
        var acoes = Linha(pagina);
        Botao(acoes, "+ Atividade", () => EditarDaily(null, false), true);
        Botao(acoes, "Preparar Daily", () => EditarDaily(null, true));
        Botao(acoes, "Fechar expediente", () => EditarDaily(null, true, true));
        var lista = new StackPanel();
        pagina.Children.Add(lista);

        bool Incluir(Registro r) => (projeto < 0 || r.Projeto == projeto)
            && (origem.SelectedIndex == 0 || r.Origem == (string)origem.SelectedItem);

        void AtualizarDaily()
        {
            lista.Children.Clear();
            var registros = banco.Itens(true).Where(r => Incluir(r) && r.Agenda!.Quando.Date == diaDaily
                && r.Agenda.Categoria is Categoria.Atividade or Categoria.Resumo).OrderByDescending(r => r.Alterado).ToList();
            var notas = banco.Itens().Where(r => !r.Bug && !r.Excluido && Incluir(r)
                && (r.Criado.ToLocalTime().Date == diaDaily || r.Alterado.ToLocalTime().Date == diaDaily)).ToList();
            lista.Children.Add(Rotulo("Atividades e resumos", 18, true));
            if (registros.Count == 0) lista.Children.Add(Rotulo("Nenhum registro para este dia e estes filtros."));
            foreach (var r in registros)
            {
                lista.Children.Add(Rotulo($"#{r.Id}  {r.Titulo}", 16));
                lista.Children.Add(Rotulo($"{pastas.Find(p => p.Id == r.Projeto)?.Nome} · {r.Origem}", 13, true));
                if (r.Texto != "") lista.Children.Add(Rotulo(r.Texto));
                if (r.Agenda!.Categoria == Categoria.Resumo)
                {
                    lista.Children.Add(Rotulo($"Próximos passos · {r.Passos}"));
                    lista.Children.Add(Rotulo($"Impedimentos · {r.Esperado}"));
                }
                var linha = Linha(lista);
                Botao(linha, "Editar", () => EditarDaily(r, r.Agenda.Categoria == Categoria.Resumo));
                Botao(linha, "Copiar", () => Clipboard.SetText($"{r.Titulo}\n{r.Texto}" +
                    (r.Agenda.Categoria == Categoria.Resumo ? $"\nPróximos passos: {r.Passos}\nImpedimentos: {r.Esperado}" : "")));
                Botao(linha, "Excluir", () =>
                {
                    if (new ConfirmarExclusao(r) { Owner = this }.ShowDialog() == true) banco.Excluir(r);
                    AtualizarDaily();
                });
            }
            lista.Children.Add(Rotulo("Anotações do dia", 18, true));
            if (notas.Count == 0) lista.Children.Add(Rotulo("Nenhuma anotação criada ou atualizada neste dia."));
            foreach (var n in notas)
                Botao(Linha(lista), $"#{n.Id} · {n.Titulo}", () => Abrir(false, Notas, n.Projeto, n.Id));
            AtualizarLaterais(null);
        }
        origem.SelectionChanged += (_, _) =>
        {
            filtroOrigem = origem.SelectedIndex;
            Tentar(AtualizarDaily);
        };
        atualizarLista = AtualizarDaily;
        AtualizarDaily();
    }

    void EditarDaily(Registro? original, bool resumo, bool fechar = false)
    {
        Limpar();
        string nome = fechar ? "Fechamento" : "Daily";
        string sugestao = "";
        if (resumo && original == null)
        {
            string[] origens = ["", "Manual", .. Caderno.Agentes];
            sugestao = string.Join("\n", banco.Itens(true)
                .Where(r => r.Agenda!.Categoria == Categoria.Atividade && r.Agenda.Quando.Date == diaDaily
                    && (projeto < 0 || projeto == r.Projeto) && (filtroOrigem == 0 || r.Origem == origens[filtroOrigem]))
                .Select(r => "• " + r.Titulo));
        }
        var r = original ?? new Registro(false, Math.Max(projeto, 0), resumo ? $"{nome} · {diaDaily:dd/MM/yyyy}" : "", sugestao)
        {
            Agenda = new(diaDaily, Frequencia.Unica, diaDaily.Day) { Categoria = resumo ? Categoria.Resumo : Categoria.Atividade }
        };
        pagina.Children.Add(Rotulo($"{(resumo ? nome : "Atividade")} · {diaDaily:dd/MM/yyyy}", 18, true));
        var pasta = Seletor(pagina, PastasAgenda(false), r.Projeto);
        var titulo = Campo(pagina, "Título", Limites.Titulo, r.Titulo);
        var feito = Campo(pagina, resumo ? "O que foi concluído?" : "Detalhes", Limites.Nota, r.Texto, 95);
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
            filtroOrigem = 0;
            ListarAgenda();
        }, true);
        Botao(acoes, "Cancelar", ListarAgenda);
    }

    void Horarios()
    {
        Limpar();
        pagina.Children.Add(Rotulo("Convites diários no horário local", 18, true));
        pagina.Children.Add(Rotulo("Com a Claudenete aberta, você recebe um convite por dia para cada horário ativado. A Daily manual funciona sem IA."));
        var agenda = banco.Itens(true);
        void Horario(Categoria tipo, string titulo, string padrao)
        {
            var atual = agenda.SingleOrDefault(r => r.Agenda!.Categoria == tipo);
            var linha = Linha(pagina);
            var ativa = ChaveUI(linha, titulo, atual != null);
            ativa.Style = (Style)PainelAgentes.FindResource("Interruptor");
            var hora = new TextBox { Background = Fundo, Foreground = Claro, CaretBrush = Claro, BorderBrush = Destaque, MaxLength = 5, Width = 80, Padding = new Thickness(8), Margin = new Thickness(4),
                Text = atual?.Agenda!.Quando.ToString("HH:mm", CultureInfo.InvariantCulture) ?? padrao };
            linha.Children.Add(hora);
            Botao(linha, "Aplicar", () =>
            {
                if (!TimeOnly.TryParseExact(hora.Text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var h) && ativa.IsChecked == true)
                    throw new ArgumentException("Use o formato 09:30.");
                banco.Programar(tipo, ativa.IsChecked == true ? h.ToTimeSpan() : null, DateTime.Now);
                Avisar(titulo + (ativa.IsChecked == true ? $" · agendado às {hora.Text}" : " · desligado"));
            });
        }
        Horario(Categoria.Convite, "Daily", "09:00");
        Horario(Categoria.Fechamento, "Fechamento do expediente", "18:00");
        Botao(Linha(pagina), "‹ Voltar", ListarAgenda);
    }
}
