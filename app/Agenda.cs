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
        Abrir(false, Daily, destino);
    }

    internal void VerAgenda(Registro r)
    {
        if (!ConcluirEdicao()) throw new InvalidOperationException("Salve ou cancele a edição aberta na Central.");
        if (r.Agenda!.Convite)
        {
            AbrirDailyHoje(-1);
            if (r.Agenda.Categoria is Categoria.Personalizado or Categoria.Almoco) Horarios();
        }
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
                string estado = a.Concluido ? "Concluído" : a.Dispensado ? "Dispensado" : a.Adiado != null ? $"Adiado até {a.Adiado:dd/MM HH:mm}"
                    : a.Quando <= DateTime.Now ? "Pendente" : "Agendado";
                var card = CartaoAgenda(lista);
                card.Children.Add(Rotulo($"{estado}   ·   {a.Resumo}", 13, true));
                card.Children.Add(Rotulo(r.Titulo, 18));
                if (r.Projeto > 0) card.Children.Add(Rotulo(pastas.Find(p => p.Id == r.Projeto)?.Nome ?? "", 13));
                if (r.Texto != "") card.Children.Add(Rotulo(r.Texto));
                var acoes = Linha(card);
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

    void EditarLembrete(Registro? original, bool rito = false)
    {
        Limpar();
        var r = original ?? new Registro(false, Math.Max(projeto, 0), "", "");
        var pasta = Seletor(pagina, PastasAgenda(false), r.Projeto);
        var titulo = Campo(pagina, rito ? "Nome do rito" : "Lembrete", Limites.TituloLembrete, r.Titulo);
        var inicio = r.Agenda?.Quando ?? DateTime.Now.AddMinutes(30);
        var dia = inicio.Date;
        pagina.Children.Add(Rotulo("Data, horário e repetição", 13));
        var seletores = Linha(pagina);
        Calendario(seletores, dia, valor => dia = valor);
        var hora = Relogio(seletores, inicio.TimeOfDay, "Aviso");
        var repeticao = Caixa(seletores, frequencias, (int)(r.Agenda?.Frequencia ?? (rito ? Frequencia.Diaria : Frequencia.Unica)), 135);
        System.Windows.Automation.AutomationProperties.SetName(repeticao, "Repetição");
        var texto = Campo(pagina, "Descrição", Limites.TextoLembrete, r.Texto, 74);
        var inicial = (pasta.SelectedIndex, dia, hora(), repeticao.SelectedIndex);
        ProtegerRascunho(() => titulo.Text != r.Titulo || texto.Text != r.Texto
            || inicial != (pasta.SelectedIndex, dia, hora(), repeticao.SelectedIndex));
        var linha = Linha(pagina);
        Botao(linha, r.Agenda?.Concluido == true ? "Reagendar" : "Salvar", () =>
        {
            var quando = dia + hora();
            var freq = (Frequencia)repeticao.SelectedIndex;
            var agenda = r.Agenda is { Concluido: false } a && a.Quando == quando && freq == a.Frequencia
                ? a : new Compromisso(quando, freq, quando.Day)
                    { Categoria = rito ? Categoria.Personalizado : Categoria.Lembrete };
            long id = ((PastaTrabalho)pasta.SelectedItem).Id;
            banco.Salvar(r with { Projeto = id, Titulo = titulo.Text.Trim(), Texto = texto.Text, Agenda = agenda });
            if (rito) { Horarios(); return; }
            if (projeto >= 0) projeto = id;
            ListarAgenda();
        }, true);
        Botao(linha, "Cancelar", rito ? Horarios : ListarAgenda);
    }
}
