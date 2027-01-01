#if LINUX
using Avalonia.Controls;
using Avalonia.Media;
using FontWeights = Avalonia.Media.FontWeight;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
#endif

namespace Claudenete;

public partial class Central
{
    bool dailyAtiva;
    readonly Dictionary<long, DateTime> datasRitos = [];
    static readonly string[] modelos = ["Apenas aviso", "Daily", "Fechamento", "Reunião", "Personalizado"];

    DateTime DataAtual(Plano plano) => plano.Buscar(DateTime.Today, 1, banco.DiasTrabalho, true)
        ?? plano.Buscar(DateTime.Today, -1, banco.DiasTrabalho, true) ?? plano.Inicio.Date;

    static List<Registro> Ritos(List<Registro> itens)
    {
        List<Registro> ritos = [];
        void Padrao(Categoria tipo, string nome, Modelo modelo, int hora)
        {
            var existente = itens.FirstOrDefault(r => r.Agenda!.Categoria == tipo);
            ritos.Add(existente ?? new Registro(false, 0, nome, "")
            {
                Agenda = new(DateTime.Today.AddHours(hora), Frequencia.Diaria, 1)
                {
                    Categoria = tipo, Plano = new(DateTime.Today, Frequencia.Diaria, 1, -1)
                    { Modelo = modelo, Avisar = false }
                }
            });
        }
        Padrao(Categoria.Convite, "Daily", Modelo.Daily, 9);
        Padrao(Categoria.Almoco, "Almoço", Modelo.Aviso, 12);
        Padrao(Categoria.Fechamento, "Fechamento do expediente", Modelo.Fechamento, 18);
        ritos.AddRange(itens.Where(r => r.Agenda!.Categoria == Categoria.Personalizado));
        return ritos;
    }

    static string NomeRito(Registro r) => r.Agenda!.Categoria == Categoria.Personalizado ? r.Titulo : r.Agenda.Nome;

    void ListarDaily()
    {
        // Rito sem projeto vale para todos e aparece em qualquer escolha: o número é só dos que são daquele projeto.
        var (_, contar) = CabecalhoProjeto(PastasAgenda(true), false, id => { projeto = id; ListarAgenda(); }, ("rito próprio", "ritos próprios"),
            r => r.Projeto > 0 && r.Agenda!.Categoria == Categoria.Personalizado && !PlanoAtual(r).Oculto);
        var topo = Linha(pagina);
        Botao(topo, "+ Novo rito", () => ConfigurarRito(null), true);
        Botao(topo, "Histórico", () => HistoricoRitos());
        Botao(topo, "Exportar", () => ExportarRitos());
        var ocultos = ChaveUI(topo, "Mostrar ocultos", false);
#if !LINUX
        ocultos.Style = (Style)PainelAgentes.FindResource("Interruptor");
#endif
        var lista = new StackPanel();
        pagina.Children.Add(lista);

        void Atualizar()
        {
            lista.Children.Clear();
            var itens = banco.Itens(true);
            var agora = DateTime.Today;
            atualizarNoHorario = () => DateTime.Today != agora;
            foreach (var rito in Ritos(itens))
            {
                var a = rito.Agenda!;
                var plano = PlanoAtual(rito);
                if (plano.Oculto && ocultos.IsChecked != true || projeto >= 0 && rito.Projeto > 0 && rito.Projeto != projeto) continue;
                long chave = Caderno.ChaveRito(rito);
                var card = CartaoAgenda(lista);
                var nome = NomeRito(rito);
                var cabecalho = new DockPanel();
                card.Children.Add(cabecalho);
                // Os três ritos padrão voltariam sozinhos depois de excluídos: para eles existe o Ocultar.
                if (a.Categoria == Categoria.Personalizado)
                    DockPanel.SetDock(Botao(cabecalho, "Excluir", () => ExcluirRito(rito)), Dock.Right);
                var editar = Botao(cabecalho, plano.Oculto ? "Mostrar" : "Editar", () =>
                {
                    if (!plano.Oculto) { ConfigurarRito(rito); return; }
                    banco.Salvar(rito with { Agenda = a with { Plano = plano with { Oculto = false, Avisar = false } } });
                    Atualizar();
                });
                DockPanel.SetDock(editar, Dock.Right);
                var titulo = Rotulo(nome, 19);
                titulo.FontWeight = FontWeights.SemiBold;
                cabecalho.Children.Add(titulo);
                card.Children.Add(Rotulo($"{plano.Descrever()}   ·   {a.Quando:HH:mm}   ·   " +
                    (plano.Oculto ? "Oculto" : a.Concluido ? "Encerrado" : plano.Avisar ? "Aviso ligado" : "Aviso desligado"), 13, true));
                if (rito.Texto != "") card.Children.Add(Rotulo(rito.Texto));
                if (plano.Modelo == Modelo.Aviso || plano.Oculto) continue;
                var atual = DataAtual(plano);
                // Ritos fixos podem consultar dias anteriores à ativação dos avisos.
                var navegacao = a.Categoria != Categoria.Personalizado && plano.Unidade == Frequencia.Diaria
                    && plano.Intervalo == 1 ? plano with { Inicio = DateTime.MinValue } : plano;
                var dia = datasRitos.GetValueOrDefault(chave, atual);
                var salvos = itens.Where(i => i.Agenda!.Categoria == Categoria.Resumo && Caderno.LerAta(i).Rito == chave).ToList();
                var marcados = salvos.Select(i => i.Agenda!.Quando.Date).ToHashSet();
                void SelecionarDia(DateTime data) { datasRitos[chave] = data; Atualizar(); }
                var nav = Linha(card);
                void Seta(int sentido)
                {
                    var destino = navegacao.Buscar(dia, sentido, banco.DiasTrabalho);
                    var b = Botao(nav, sentido < 0 ? "‹" : "›", () => SelecionarDia(destino!.Value));
                    b.IsEnabled = destino != null;
                    Dica(b, sentido < 0 ? "Ocorrência anterior" : "Próxima ocorrência");
                }
                Seta(-1);
                int semana = banco.DiasTrabalho;
                Calendario(nav, dia, SelecionarDia, d => navegacao.Ocorre(d, semana), marcados);
                Seta(1);
                Botao(nav, "Atual", () => SelecionarDia(atual));
                var encontro = salvos.Where(r => r.Agenda!.Quando.Date == dia)
                    .OrderByDescending(r => r.Ata != null).ThenByDescending(r => r.Alterado).FirstOrDefault();
                var situacao = encontro == null ? "Sem registro" : Caderno.LerAta(encontro).Finalizada ? "Concluído" : "Rascunho";
                if (plano.Modelo is Modelo.Daily or Modelo.Fechamento)
                {
                    var anterior = plano.Modelo == Modelo.Daily ? DiaAnterior(dia, plano) : dia;
                    var ata = encontro == null ? null : Caderno.LerAta(encontro);
                    var referencia = ata?.Referencia ?? anterior;
                    int n = ata?.Filtrar(projeto).Atividades.Length ?? 0;
                    if (ata?.Finalizada != true)
                        n += itens.Count(i => Caderno.NoPeriodo(i, referencia, dia)
                            && (projeto < 0 || i.Projeto == projeto) && (rito.Projeto == 0 || i.Projeto == rito.Projeto) && ata?.Conhece(i.Id) != true);
                    situacao += n == 1 ? "   ·   1 atividade" : $"   ·   {n} atividades";
                }
                card.Children.Add(Rotulo((dia < agora ? "Data passada   ·   " : dia > agora ? "Data futura   ·   " : "") + situacao, 13));
                var acoes = Linha(card);
                Botao(acoes, "Abrir " + nome, () => AbrirEncontro(rito, dia), true);
                Botao(acoes, "Histórico", () => HistoricoRitos(chave));
            }
            contar(itens);
            AtualizarLaterais(null);
        }
        ocultos.Click += (_, _) => Tentar(Atualizar);
        atualizarLista = Atualizar;
        Atualizar();
    }

    void ConfigurarRito(Registro? original)
    {
        Limpar();
        var r = original ?? new Registro(false, Math.Max(0, projeto), "", "");
        bool fixo = r.Agenda != null && r.Agenda.Categoria != Categoria.Personalizado;
        var plano = original == null ? null : PlanoAtual(r);
        var topo = Linha(pagina);
        var avisar = ChaveUI(topo, "Ativar aviso", plano?.Avisar ?? false);
        var ocultar = ChaveUI(topo, "Ocultar rito", plano?.Oculto ?? false);
#if !LINUX
        avisar.Style = ocultar.Style = (Style)PainelAgentes.FindResource("Interruptor");
#endif
        var tipo = Caixa(topo, modelos, (int)(plano?.Modelo ?? Modelo.Reuniao), 170);
        tipo.IsEnabled = !fixo;
        ocultar.Click += (_, _) => avisar.IsEnabled = ocultar.IsChecked != true;
        var pasta = fixo ? null : Seletor(pagina, PastasAgenda(false), r.Projeto);
        var titulo = Campo(pagina, "Nome", Limites.TituloLembrete, fixo ? NomeRito(r) : r.Titulo);
        titulo.IsReadOnly = fixo;
        var descricao = Campo(pagina, "Descrição", Limites.TextoLembrete, r.Texto, 58);
        var repeticao = EditorPlano(r.Agenda, true);
        var painel = new StackPanel();
        pagina.Children.Add(painel);
        var perguntas = Campo(painel, "Perguntas do rito · uma por linha", 3000, string.Join("\n", plano?.Perguntas ?? []), 100);
        void ModeloAtual() => Visivel(painel, tipo.SelectedIndex == (int)Modelo.Personalizado);
        tipo.SelectionChanged += (_, _) => ModeloAtual();
        ModeloAtual();
        var inicial = (titulo.Text, descricao.Text, perguntas.Text, tipo.SelectedIndex, pasta?.SelectedIndex, avisar.IsChecked, ocultar.IsChecked, repeticao());
        ProtegerRascunho(() => inicial != (titulo.Text, descricao.Text, perguntas.Text, tipo.SelectedIndex, pasta?.SelectedIndex, avisar.IsChecked, ocultar.IsChecked, repeticao()));
        var linha = Linha(pagina);
        Botao(linha, "Salvar", () =>
        {
            var (regra, hora) = repeticao();
            var modelo = (Modelo)tipo.SelectedIndex;
            string[] campos = modelo == Modelo.Personalizado
                ? (perguntas.Text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) : [];
            if (modelo == Modelo.Personalizado && campos.Length == 0) throw new ArgumentException("Inclua pelo menos uma pergunta.");
            regra = regra with { Modelo = modelo, Perguntas = campos, Avisar = avisar.IsChecked == true && ocultar.IsChecked != true, Oculto = ocultar.IsChecked == true };
            // Mudar só o nome ou as perguntas não mexe no aviso: ele pode estar adiado ou já encerrado.
            bool mesmoAviso = r.Agenda != null && (avisar.IsChecked, ocultar.IsChecked, repeticao()) == (inicial.Item6, inicial.Item7, inicial.Item8);
            var agenda = mesmoAviso ? r.Agenda! with { Plano = regra }
                : banco.Agendar(regra, r.Agenda?.Categoria ?? Categoria.Personalizado, hora, DateTime.Now);
            long id = (pasta?.SelectedItem as PastaTrabalho)?.Id ?? 0;
            var salvo = banco.Salvar(r with { Titulo = (titulo.Text ?? "").Trim(), Projeto = id, Texto = descricao.Text ?? "", Agenda = agenda });
            if (projeto >= 0 && id > 0) projeto = id;
            datasRitos.Remove(Caderno.ChaveRito(salvo));
            ListarAgenda();
        }, true);
        Botao(linha, "Cancelar", ListarAgenda);
        if (!fixo && r.Id != 0) Botao(linha, "Excluir rito", () => ExcluirRito(r));
    }

    void ExcluirRito(Registro r)
    {
#if LINUX
        Excluir(r, ListarAgenda);
#else
        if (new ConfirmarExclusao(r) { Owner = this }.ShowDialog() != true) return;
        banco.Excluir(r);
        ListarAgenda();
#endif
    }

    void AbrirEncontro(Registro rito, DateTime dia, Registro? existente = null)
    {
        Limpar();
        var plano = PlanoAtual(rito);
        var chave = Caderno.ChaveRito(rito);
        var salvo = existente ?? banco.Encontro(chave, dia);
        var referencia = salvo?.Ata?.Referencia ?? (plano.Modelo == Modelo.Daily ? DiaAnterior(dia, plano) : dia);
        bool atividades = plano.Modelo is Modelo.Daily or Modelo.Fechamento;
        string[] perguntas = plano.Modelo switch
        {
            Modelo.Daily => ["O que fiz no último dia de trabalho?", "O que pretendo fazer hoje?", "Impedimentos"],
            Modelo.Fechamento => ["O que concluí?", "Próximos passos", "Impedimentos"],
            Modelo.Personalizado => plano.Perguntas,
            _ => ["Anotações", "Decisões", "Próximos passos"]
        };
        var ata = salvo == null ? new Ata(chave, NomeRito(rito), dia, perguntas, new string[perguntas.Length],
            atividades ? banco.Capturar(referencia, dia, rito.Projeto > 0 ? rito.Projeto : -1) : [], false)
            { Referencia = referencia, Projeto = banco.Projetos().Find(p => p.Id == rito.Projeto)?.Nome }
            : Caderno.LerAta(salvo);
        Captura[] Novas() => atividades && !ata.Finalizada
            ? banco.Capturar(referencia, dia, rito.Projeto > 0 ? rito.Projeto : -1).Where(x => !ata.Conhece(x.Id)).ToArray() : [];
        ata = ata with { Atividades = [.. ata.Atividades, .. Novas()] };
        var topo = Linha(pagina);
        var status = Rotulo("", 13, true);
        var campos = new List<TextBox>();
        Button? descartar = null;
        bool mudou = false;
        void Salvar(bool finalizar = false)
        {
            if (!mudou && !finalizar) return;
            var nova = ata with { Respostas = campos.Select(t => t.Text ?? "").ToArray(), Finalizada = finalizar };
            try { salvo = banco.SalvarAta(salvo, nova, rito.Projeto, automatico && !finalizar); }
            catch { Visivel(descartar!, true); throw; } // sem esta saída, a página prenderia a pessoa
            ata = nova;
            mudou = false;
            status.Text = finalizar ? "Concluído" : "Rascunho salvo";
        }
        void Mudou()
        {
            mudou = true;
            status.Text = "Salvando…";
            atraso.Stop();
            atraso.Start();
        }
        concluir = () => { Salvar(); return true; };
        Botao(topo, "‹ Voltar", () => { Salvar(); ListarAgenda(); });
        Botao(topo, "Copiar", () => { Salvar(); Copiar(ata.Filtrar(projeto).Conteudo()); });
        if (!ata.Finalizada) Botao(topo, "Concluir", () => { Salvar(true); ListarAgenda(); }, true);
        descartar = Botao(topo, "Descartar alterações", ListarAgenda);
        Visivel(descartar, false);
        topo.Children.Add(status);
        pagina.Children.Add(Rotulo(ata.Nome + "   ·   " + DataAmigavel(dia), 19, true));
        if (dia < DateTime.Today) pagina.Children.Add(Rotulo("Você está consultando uma data passada.", 13, true));
        var filtros = Seletor(pagina, PastasAgenda(true), projeto);
        Visivel(filtros, atividades);
        if (atividades) pagina.Children.Add(Rotulo("O filtro seleciona as atividades para ver e copiar. As respostas são gerais.", 13));
        var lista = new StackPanel();
        pagina.Children.Add(lista);
        void Mostrar()
        {
            lista.Children.Clear();
            foreach (var item in ata.Filtrar(projeto).Atividades)
            {
                var card = CartaoAgenda(lista);
                card.Children.Add(Rotulo(item.Pasta + "   ·   " + item.Titulo, 15, true));
                if (item.Texto != "") card.Children.Add(Rotulo(item.Texto));
                if (!ata.Finalizada)
                {
                    var acoes = Linha(card);
                    Botao(acoes, "Editar cópia", () => EditarAtividade(item));
                    Botao(acoes, "Remover da lista", () =>
                    {
                        ata = ata with { Atividades = ata.Atividades.Where(a => a != item).ToArray(), Removidas = [.. ata.Removidas ?? [], item.Id] };
                        Mudou(); Mostrar();
                    });
                }
            }
        }
        filtros.SelectionChanged += (_, _) => { projeto = ((PastaTrabalho)filtros.SelectedItem!).Id; Mostrar(); };
        Mostrar();
        // Enquanto a pessoa estava em outra janela, um agente pode ter registrado mais.
        var destaPagina = concluir;
        void AoVoltar(object? sender, EventArgs e)
        {
            if (concluir != destaPagina) { Activated -= AoVoltar; return; }
            Sincronizar(() =>
            {
                var novas = Novas();
                if (novas.Length == 0) return;
                ata = ata with { Atividades = [.. ata.Atividades, .. novas] };
                Mostrar();
            });
        }
        if (atividades && !ata.Finalizada) Activated += AoVoltar;
        var comandos = Linha(pagina);
        if (atividades)
        {
            Botao(comandos, "+ Atividade", () => EditarAtividade(null));
            // As novas entram sozinhas ao abrir. O botão também traz de volta as removidas.
            Botao(comandos, "Incluir novas atividades", () =>
            {
                ata = ata with { Removidas = null };
                var novas = Novas();
                if (novas.Length == 0) return;
                ata = ata with { Atividades = [.. ata.Atividades, .. novas] };
                Mudou(); Mostrar();
            });
            var fim = Caderno.FimDoPeriodo(referencia, dia);
            comandos.Children.Add(Rotulo(fim == referencia ? $"Referência · {referencia:dd/MM/yyyy}" : $"Referência · {referencia:dd/MM} a {fim:dd/MM/yyyy}", 13));
        }
        for (int i = 0; i < ata.Perguntas.Length; i++)
        {
            var t = Campo(pagina, ata.Perguntas[i], Limites.Nota, ata.Respostas[i] ?? "", 84);
            // O Avalonia avisa também do texto inicial, e isso reabriria uma Daily concluída.
            var antes = t.Text;
            t.TextChanged += (_, _) =>
            {
                if (t.Text == antes) return;
                antes = t.Text;
                Mudou();
            };
            campos.Add(t);
        }
        void EditarAtividade(Captura? item)
        {
            Salvar();
            Limpar();
            var destino = Seletor(pagina, PastasAgenda(false), item?.Projeto ?? (rito.Projeto > 0 ? rito.Projeto : Math.Max(0, projeto)));
            destino.IsEnabled = rito.Projeto == 0;
            var nome = Campo(pagina, "Atividade", Limites.Titulo, item?.Titulo ?? "");
            var texto = Campo(pagina, "Detalhes", Limites.Nota, item?.Texto ?? "", 110);
            ProtegerRascunho(() => nome.Text != (item?.Titulo ?? "") || texto.Text != (item?.Texto ?? ""));
            var linha = Linha(pagina);
            Botao(linha, "Salvar", () =>
            {
                var pasta = (PastaTrabalho)destino.SelectedItem!;
                if (string.IsNullOrWhiteSpace(nome.Text)) throw new ArgumentException("Informe a atividade.");
                var id = item?.Id ?? banco.Salvar(new(false, pasta.Id, nome.Text, texto.Text ?? "")
                { Agenda = new(referencia, Frequencia.Unica, referencia.Day) { Categoria = Categoria.Atividade } }).Id;
                var captura = new Captura(id, pasta.Id, pasta.Nome, nome.Text, texto.Text ?? "");
                ata = ata with { Atividades = item == null ? [.. ata.Atividades, captura] :
                    ata.Atividades.Select(x => x == item ? captura : x).ToArray(), Finalizada = false };
                salvo = banco.SalvarAta(salvo, ata, rito.Projeto);
                AbrirEncontro(rito, dia, salvo);
            }, true);
            Botao(linha, "Cancelar", () => AbrirEncontro(rito, dia, salvo));
        }
        if (ata.Finalizada)
        {
            foreach (var t in campos) t.IsReadOnly = true;
            Visivel(comandos, false);
            status.Text = "Concluído";
            Botao(topo, "Reabrir", () =>
            {
                salvo = banco.SalvarAta(salvo, ata with { Finalizada = false });
                AbrirEncontro(rito, dia, salvo);
            });
        }
    }

    DateTime DiaAnterior(DateTime dia, Plano plano)
    {
        var mascara = plano.Dias > 0 ? plano.Dias : plano.Dias == 0 ? 127 : banco.DiasTrabalho;
        do { if (dia == DateTime.MinValue) return dia; dia = dia.AddDays(-1); } while ((mascara & 1 << (int)dia.DayOfWeek) == 0);
        return dia;
    }
}
