using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Claudenete;

public partial class Central
{
    bool agendaAtiva;
    static readonly string[] frequencias = ["Uma vez", "Diário", "Semanal", "Mensal"];

    void AbrirDailyHoje(long destino)
    {
        if (!ConcluirEdicao()) return;
        diaDaily = DateTime.Today;
        filtroOrigem = 0;
        Abrir(false, Daily, destino);
    }

    internal void VerAgenda(Registro r)
    {
        if (!ConcluirEdicao()) throw new InvalidOperationException("Salve ou cancele a edição aberta na Central.");
        if (r.Agenda!.Convite) AbrirDailyHoje(-1);
        else Abrir(false, Lembretes, r.Projeto);
    }

    List<PastaTrabalho> PastasAgenda(bool todos)
    {
        var lista = Escopos(todos, false);
        int i = todos ? 1 : 0;
        lista[i] = new(0, "Sem projeto", "", false);
        return lista;
    }

    void ListarAgenda()
    {
        Limpar();
        if (dailyAtiva) { ListarDaily(); return; }
        var pastas = PastasAgenda(true);
        var escolha = Seletor(pagina, pastas, projeto);
        escolha.SelectionChanged += (_, _) => Tentar(() =>
        {
            projeto = ((PastaTrabalho)escolha.SelectedItem).Id;
            ListarAgenda();
        });
        var topo = Linha(pagina);
        Botao(topo, "+ Novo lembrete", () => EditarLembrete(null), true);
        var origem = Caixa(topo, ["Todas as origens", "Manual", .. Caderno.Agentes], 0, 170);
        var mostrar = ChaveUI(topo, "Incluir concluídos", false);
        mostrar.Style = (Style)PainelAgentes.FindResource("Interruptor");
        var lista = new StackPanel();
        pagina.Children.Add(lista);
        var proximo = DateTime.MaxValue;
        void AtualizarAgenda()
        {
            proximo = DateTime.MaxValue;
            lista.Children.Clear();
            var registros = banco.Itens(true).Where(r => r.Agenda!.Categoria == Categoria.Lembrete && (projeto < 0 || projeto == r.Projeto)
                && (origem.SelectedIndex == 0 || r.Origem == (string)origem.SelectedItem)
                && (mostrar.IsChecked == true || !r.Agenda!.Concluido)).OrderBy(r => r.Agenda!.Vencimento);
            foreach (var r in registros)
            {
                var a = r.Agenda!;
                if (!a.Concluido && a.Vencimento > DateTime.Now && a.Vencimento < proximo)
                    proximo = a.Vencimento;
                string estado = a.Concluido ? "Concluído" : a.Adiado != null ? $"Adiado até {a.Adiado:dd/MM HH:mm}"
                    : a.Quando <= DateTime.Now ? "Pendente" : "Agendado";
                lista.Children.Add(Rotulo($"{estado} · {a.Resumo}", 14, true));
                lista.Children.Add(Rotulo($"#{r.Id}  {r.Titulo}", 18));
                lista.Children.Add(Rotulo($"{pastas.Find(p => p.Id == r.Projeto)?.Nome} · {r.Origem}", 13));
                if (r.Texto != "") lista.Children.Add(Rotulo(r.Texto));
                var acoes = Linha(lista);
                if (!a.Concluido)
                {
                    Botao(acoes, "Concluir", () => { banco.Resolver(r, DateTime.Now); AtualizarAgenda(); }, true);
                    if (a.Vencimento <= DateTime.Now)
                        Botao(acoes, "Adiar 5 min", () => { banco.Resolver(r, DateTime.Now, 5); AtualizarAgenda(); });
                }
                Botao(acoes, "Editar", () => EditarLembrete(r));
                Botao(acoes, "Excluir", () =>
                {
                    if (new ConfirmarExclusao(r) { Owner = this }.ShowDialog() == true) banco.Excluir(r);
                    AtualizarAgenda();
                });
            }
            if (lista.Children.Count == 0) lista.Children.Add(Rotulo("Nenhum lembrete para estes filtros."));
            AtualizarLaterais(null);
        }
        origem.SelectionChanged += (_, _) => Tentar(AtualizarAgenda);
        mostrar.Click += (_, _) => Tentar(AtualizarAgenda);
        atualizarLista = AtualizarAgenda;
        atualizarNoHorario = () => DateTime.Now >= proximo;
        AtualizarAgenda();
    }

    void ProtegerRascunho(Func<bool> mudou)
    {
        concluir = () =>
        {
            if (!mudou()) return true;
            Avisar("Salve ou cancele a edição antes de sair.");
            return false;
        };
    }

    void EditarLembrete(Registro? original)
    {
        Limpar();
        var r = original ?? new Registro(false, Math.Max(projeto, 0), "", "");
        var pasta = Seletor(pagina, PastasAgenda(false), r.Projeto);
        var titulo = Campo(pagina, "Lembrete", Limites.Titulo, r.Titulo);
        var data = Campo(pagina, "Data e hora local (dd/mm/aaaa hh:mm)", 16,
            (r.Agenda?.Quando ?? DateTime.Now.AddMinutes(30)).ToString("dd'/'MM'/'yyyy HH:mm", CultureInfo.InvariantCulture));
        pagina.Children.Add(Rotulo("Repetição"));
        var repeticao = Caixa(pagina, frequencias, (int)(r.Agenda?.Frequencia ?? Frequencia.Unica));
        var texto = Campo(pagina, "Detalhes", Limites.Nota, r.Texto, 96);
        var inicial = (pasta.SelectedIndex, data.Text, repeticao.SelectedIndex);
        ProtegerRascunho(() => titulo.Text != r.Titulo || texto.Text != r.Texto
            || inicial != (pasta.SelectedIndex, data.Text, repeticao.SelectedIndex));
        var linha = Linha(pagina);
        Botao(linha, r.Agenda?.Concluido == true ? "Reagendar" : "Salvar", () =>
        {
            if (!DateTime.TryParseExact(data.Text, "dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var quando))
                throw new ArgumentException("Informe uma data e hora válidas, como 31/12/2026 14:30.");
            var freq = (Frequencia)repeticao.SelectedIndex;
            var agenda = r.Agenda is { Concluido: false } a && a.Quando == quando && freq == a.Frequencia
                ? a : new Compromisso(quando, freq, quando.Day);
            long id = ((PastaTrabalho)pasta.SelectedItem).Id;
            banco.Salvar(r with { Projeto = id, Titulo = titulo.Text.Trim(), Texto = texto.Text, Agenda = agenda });
            if (projeto >= 0) projeto = id;
            ListarAgenda();
        }, true);
        Botao(linha, "Cancelar", ListarAgenda);
    }
}
