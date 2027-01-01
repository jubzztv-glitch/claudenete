#if LINUX
using Avalonia.Controls;
#else
using System.Windows;
using System.Windows.Controls;
#endif

namespace Claudenete;

public partial class Central
{
    bool agendaAtiva;

    void AbrirDailyHoje(long destino)
    {
        if (!ConcluirEdicao()) return;
        datasRitos.Clear();
        Abrir(false, Daily, destino);
    }

    internal void VerAgenda(Registro r)
    {
        if (!ConcluirEdicao()) throw new InvalidOperationException("Salve ou cancele a edição aberta na Central.");
        if (r.Agenda!.Convite)
        {
            AbrirDailyHoje(-1);
            var plano = PlanoAtual(r);
            if (plano.Modelo == Modelo.Aviso) return;
            // A Daily prepara o dia de hoje. Os outros são da data do aviso, mesmo que ele apareça atrasado.
            var dia = plano.Modelo == Modelo.Daily ? DataAtual(plano) : r.Agenda.Quando.Date;
            datasRitos[Caderno.ChaveRito(r)] = dia;
            AbrirEncontro(r, dia);
        }
        else Abrir(false, Lembretes, r.Projeto);
    }

    List<PastaTrabalho> PastasAgenda(bool todos) => Escopos(todos, false);

    void ListarAgenda()
    {
        Limpar();
        TituloPagina.Text = (string)(dailyAtiva ? Daily : Lembretes).Content!; // Dados e armazenamento troca o título
        if (dailyAtiva) { ListarDaily(); return; }
        var pastas = PastasAgenda(true);
        void Escolher(long id) { projeto = id; ListarAgenda(); }
        var (_, contar) = CabecalhoProjeto(pastas, false, Escolher, ("lembrete", "lembretes"),
            r => r.Agenda!.Categoria == Categoria.Lembrete && !r.Agenda.Concluido);
        var topo = Linha(pagina);
        Botao(topo, "+ Novo lembrete", () => EditarLembrete(null), true);
        var origem = Caixa(topo, ["Todas as origens", "Manual", .. Caderno.Agentes], 0, 170);
        var mostrar = ChaveUI(topo, "Incluir concluídos", false);
#if !LINUX
        mostrar.Style = (Style)PainelAgentes.FindResource("Interruptor");
#endif
        var lista = new StackPanel();
        pagina.Children.Add(lista);
        var proximo = DateTime.MaxValue;
        void AtualizarAgenda()
        {
            proximo = DateTime.MaxValue;
            lista.Children.Clear();
            var conhecidos = banco.Projetos();
            var itens = banco.Itens(true);
            var filtrados = itens.Where(r => r.Agenda!.Categoria == Categoria.Lembrete
                && (origem.SelectedIndex == 0 || r.Origem == (string?)origem.SelectedItem)
                && (mostrar.IsChecked == true || !r.Agenda!.Concluido)).OrderBy(r => r.Agenda!.Vencimento).ToList();
            foreach (var r in filtrados.Where(r => projeto < 0 || projeto == r.Projeto))
            {
                var a = r.Agenda!;
                if (!a.Concluido && a.Vencimento > DateTime.Now && a.Vencimento < proximo)
                    proximo = a.Vencimento;
                string estado = a.Concluido ? "Concluído" : a.Dispensado ? "Dispensado" : a.Adiado != null ? $"Adiado até {a.Adiado:dd/MM HH:mm}"
                    : a.Quando <= DateTime.Now ? "Pendente" : "Agendado";
                var card = CartaoAgenda(lista);
                card.Children.Add(Rotulo($"{estado}   ·   {a.Resumo}", 13, true));
                card.Children.Add(Rotulo(r.Titulo, 18));
                if (r.Projeto > 0) card.Children.Add(Rotulo(conhecidos.Find(p => p.Id == r.Projeto)?.Nome ?? "", 13));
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
#if LINUX
                    Excluir(r, AtualizarAgenda);
#else
                    if (new ConfirmarExclusao(r) { Owner = this }.ShowDialog() == true) banco.Excluir(r);
                    AtualizarAgenda();
#endif
                });
            }
            if (lista.Children.Count == 0) SemResultado(lista, "Nenhum lembrete para estes filtros.", filtrados, () => Escolher(-1));
            contar(itens);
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
        var titulo = Campo(pagina, "Lembrete", Limites.TituloLembrete, r.Titulo);
        var repeticao = EditorPlano(r.Agenda, false);
        var texto = Campo(pagina, "Descrição", Limites.TextoLembrete, r.Texto, 74);
        var inicial = (pasta.SelectedIndex, repeticao());
        (Plano, TimeSpan)? avisado = null;
        // Um aviso só por data: o segundo clique salva. Editar o texto de um atrasado não pergunta nada.
        bool DataConfirmada()
        {
            var (plano, hora) = repeticao();
            bool agendar = r.Agenda is not { Concluido: false } || (plano, hora) != inicial.Item2;
            if (!agendar || plano.Unidade != Frequencia.Unica || avisado == (plano, hora)
                || (plano.Inicio.Date + hora).AddMinutes(1) > DateTime.Now) return true;
            avisado = (plano, hora);
            Avisar($"{plano.Inicio.Date + hora:dd/MM/yyyy HH:mm} já passou, e o aviso apareceria assim que você salvasse. Mude a data ou clique de novo para salvar assim mesmo.");
            return false;
        }
        ProtegerRascunho(() => titulo.Text != r.Titulo || texto.Text != r.Texto
            || inicial != (pasta.SelectedIndex, repeticao()));
        var linha = Linha(pagina);
        Registro SalvarLembrete()
        {
            var (plano, hora) = repeticao();
            var agenda = r.Agenda is { Concluido: false } a && plano == inicial.Item2.Item1 && hora == inicial.Item2.Item2
                ? a : banco.Agendar(plano, Categoria.Lembrete, hora, DateTime.Now);
            long id = ((PastaTrabalho)pasta.SelectedItem!).Id;
            return banco.Salvar(r with { Projeto = id, Titulo = (titulo.Text ?? "").Trim(), Texto = texto.Text ?? "", Agenda = agenda });
        }
        Botao(linha, r.Agenda?.Concluido == true ? "Reagendar" : "Salvar", () =>
        {
            if (!DataConfirmada()) return;
            long id = SalvarLembrete().Projeto;
            if (projeto >= 0) projeto = id;
            ListarAgenda();
        }, true);
        Botao(linha, "Cancelar", ListarAgenda);
        var criar = Botao(linha, "Criar bug", () =>
        {
            if (banco.Projetos().Count == 0) throw new ArgumentException("Cadastre primeiro um projeto.");
            if (DataConfirmada()) CriarBug(SalvarLembrete());
        });
        Dica(criar, "Salvar o lembrete e abrir um bug vinculado");
        foreach (var bug in banco.Relacionados(r.Id).Select(banco.Atual).OfType<Registro>().Where(i => i.Bug))
            pagina.Children.Add(Rotulo($"Bug vinculado · #{bug.Id} {bug.Titulo}"));
    }
}
