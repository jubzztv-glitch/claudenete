using System.IO;
using System.Text.Json;
#if LINUX
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
#endif

namespace Claudenete;

public partial class Central
{
    internal string? RaizTeste { get; init; }
    Caderno banco = null!;
    bool bugs, sugeridos;
    long projeto;
    readonly StackPanel pagina = new();
    readonly TextBlock avisoDados = Rotulo("", 13, true);
    readonly DispatcherTimer atraso = new() { Interval = TimeSpan.FromMilliseconds(750) };
    Func<bool>? concluir;
    static readonly string[] estados = ["Aberto", "Em andamento", "Resolvido", "Descartado"];
    static readonly string[] niveis = ["Crítica", "Alta", "Média", "Baixa"];
    static readonly SolidColorBrush Claro = new(Color.FromRgb(242, 250, 250));
    static readonly SolidColorBrush Destaque = new(Color.FromRgb(255, 154, 100));
    static readonly SolidColorBrush Fundo = new(Color.FromRgb(10, 42, 47));

    partial void AtualizarLaterais(List<Registro>? dados);

    void IniciarTrabalho(bool tipo, long? destino = null, long? nota = null)
    {
        bugs = tipo;
        if (Trabalho.Content == null)
        {
            var painel = new StackPanel();
            avisoDados.Padding = new Thickness(0);
            avisoDados.Margin = new Thickness(0);
            painel.Children.Add(avisoDados);
            painel.Children.Add(pagina);
            Trabalho.Content = painel;
            atraso.Tick += (_, _) => { atraso.Stop(); Tentar(() => concluir?.Invoke()); };
            Closing += (_, e) => { if (!ConcluirEdicao()) e.Cancel = true; };
            var sincronizar = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            long versao = -1;
            sincronizar.Tick += (_, _) =>
            {
                if (banco == null || atualizarLista == null || concluir != null) return;
                Sincronizar(() =>
                {
                    long nova = banco.VersaoDados;
                    if (nova != versao || atualizarNoHorario?.Invoke() == true) atualizarLista();
                    versao = nova;
                    banco.Diario();
                });
            };
            sincronizar.Start();
            Closed += (_, _) =>
            {
                sincronizar.Stop();
                atraso.Stop();
#if LINUX
                banco?.Dispose();
#endif
            };
            Activated += (_, _) => { if (atualizarLista != null && concluir == null) Sincronizar(atualizarLista); };
        }
        Tentar(() =>
        {
#if !LINUX
            if (!LembrarTamanho && RaizTeste == null) throw new InvalidOperationException("Abra a Central normal para usar os dados do projeto.");
#endif
            if (banco == null)
            {
                banco = new(RaizTeste ?? Config.Pasta);
            }
            if (RaizTeste == null && !sugeridos)
            {
                sugeridos = true;
                var sugestoes = Projeto.Juntar(Projeto.Listar(), config.Pastas.ToArray()).Select(p => p.Pasta)
                    .Concat(config.Perfil.Projetos.Keys).Distinct();
                foreach (var pasta in sugestoes.Where(Directory.Exists)) banco.Adicionar(pasta);
            }
#if !LINUX
            if (agendaAtiva)
            {
                projeto = destino ?? -1;
                ListarAgenda();
                return;
            }
#endif
            if (destino.HasValue) Selecionar(destino.Value);
            else
            {
                projeto = banco.Opcao("ultimo/" + bugs);
                Lista();
            }
            if (nota.HasValue && banco.Itens().Find(i => i.Id == nota && !i.Excluido && !i.Bug) is { } item)
                Editar(item);
        });
    }

    Action? atualizarLista;
    Func<bool>? atualizarNoHorario { get; set; }
    void Avisar(string mensagem)
    {
        avisoDados.Text = mensagem;
#if !LINUX
        Rolagem.ScrollToTop();
#else
        RolagemTrabalho.ScrollToHome();
#endif
    }
    bool Tentar(Action acao)
    {
        try { avisoDados.Text = ""; acao(); return true; }
        catch (Exception ex) { Avisar("Não foi possível concluir. " + ex.Message); return false; }
    }
    string? falhaDaSincronia;
    /// <summary>A atualização que ninguém pediu: não apaga a mensagem da última ação nem rola a página a cada nova falha.</summary>
    void Sincronizar(Action acao)
    {
        try
        {
            acao();
            if (falhaDaSincronia != null && avisoDados.Text == falhaDaSincronia) avisoDados.Text = "";
            falhaDaSincronia = null;
        }
        catch (Exception ex)
        {
            var mensagem = "Não foi possível atualizar. " + ex.Message;
            if (falhaDaSincronia != mensagem) Avisar(mensagem);
            falhaDaSincronia = mensagem;
        }
    }
    bool ConcluirEdicao()
    {
        atraso.Stop();
        bool ok = true;
        if (concluir != null && (!Tentar(() => ok = concluir()) || !ok)) return false;
        concluir = null;
        atualizarLista = null;
        atualizarNoHorario = null;
        return true;
    }
    void Limpar()
    {
        atraso.Stop();
        concluir = null;
        atualizarLista = null;
        atualizarNoHorario = null;
        pagina.Children.Clear();
#if !LINUX
        Rolagem.ScrollToTop();
#endif
    }
    static TextBlock Rotulo(string texto, double tamanho = 14, bool destaque = false) => new()
    {
        Text = texto,
        FontSize = tamanho,
        Foreground = destaque ? Destaque : Claro,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 3, 0, 5)
    };
    static WrapPanel Linha(StackPanel pai)
    {
        var linha = new WrapPanel();
        pai.Children.Add(linha);
        return linha;
    }
    Button Botao(Panel pai, string nome, Action acao, bool forte = false)
    {
        var b = new Button
        {
            Content = nome,
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(0, 3, 6, 4),
            Foreground = forte ? Fundo : Claro,
            Background = forte ? Destaque : new SolidColorBrush(Color.FromRgb(31, 77, 83))
        };
        b.Click += (_, _) => Tentar(acao);
        pai.Children.Add(b);
        return b;
    }
    static ComboBox Caixa(Panel pai, object[] opcoes, int indice = 0, double largura = 0)
    {
        var c = new ComboBox
        {
            ItemsSource = opcoes,
            SelectedIndex = Math.Max(0, indice),
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 3, 6, 5),
            MaxDropDownHeight = 260
        };
        if (largura > 0) c.Width = largura;
        pai.Children.Add(c);
        return c;
    }
    ComboBox Seletor(Panel pai, List<PastaTrabalho> pastas, long id)
    {
        var caixa = Caixa(pai, pastas.ToArray(), pastas.FindIndex(p => p.Id == id));
#if LINUX
        caixa.ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<PastaTrabalho>((p, _) =>
        {
            var linha = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
            linha.Inlines!.Add(new Avalonia.Controls.Documents.Run(p.Destaque) { FontWeight = FontWeight.Bold });
            linha.Inlines.Add(new Avalonia.Controls.Documents.Run(p.Local));
            ToolTip.SetTip(linha, p.Caminho);
            return linha;
        });
#else
        caixa.ItemTemplate = (DataTemplate)FindResource("ProjetoComPasta");
        caixa.ToolTip = pastas[caixa.SelectedIndex].Caminho;
        caixa.SelectionChanged += (_, _) => caixa.ToolTip = (caixa.SelectedItem as PastaTrabalho)?.Caminho;
#endif
        return caixa;
    }

    static TextBox Campo(Panel pai, string nome, int limite, string valor = "", double altura = 36)
    {
        var rotulo = Rotulo(nome, 13);
        pai.Children.Add(rotulo);
        var t = new TextBox
        {
            Text = valor,
            Background = Fundo,
            Foreground = Claro,
            BorderBrush = new SolidColorBrush(Color.FromRgb(63, 109, 114)),
            Padding = new Thickness(9, 6, 9, 6),
            Margin = new Thickness(0, 0, 0, 6),
            Height = altura,
            AcceptsReturn = altura > 40,
            TextWrapping = altura > 40 ? TextWrapping.Wrap : TextWrapping.NoWrap
        };
#if !LINUX
        t.VerticalScrollBarVisibility = altura > 40 ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        t.CaretBrush = Claro;
#endif
        t.MaxLength = limite;
        if (limite > 0)
        {
            void Contar()
            {
                int n = t.Text?.Length ?? 0;
                rotulo.Text = $"{nome}    ·    {n}/{limite}";
                rotulo.Foreground = n >= limite ? Destaque : Claro;
            }
            t.TextChanged += (_, _) => Contar();
            Contar();
        }
        pai.Children.Add(t);
        return t;
    }
    static CheckBox ChaveUI(Panel pai, string texto, bool ligada)
    {
        var c = new CheckBox { Content = texto, IsChecked = ligada, Foreground = Claro, Margin = new Thickness(0, 7, 16, 8) };
        pai.Children.Add(c);
        return c;
    }
    List<PastaTrabalho> Escopos(bool todos, bool bug)
    {
        List<PastaTrabalho> lista = [];
        if (todos) lista.Add(new(-1, "Todos os projetos", "", false));
        if (!bug) lista.Add(new(0, PastaTrabalho.SemVinculo, "", false));
        lista.AddRange(banco.Projetos());
        return lista;
    }
    void Selecionar(long id)
    {
        projeto = id;
        banco.Opcao("ultimo/" + bugs, id);
        Lista();
    }
    Button Icone(Panel pai, bool excluir, Action acao, string? legenda = null)
    {
        var nome = legenda ?? (excluir ? "Excluir definitivamente" : "Editar aqui");
        var b = Botao(pai, "", acao);
        b.Background = Brushes.Transparent;
        b.Padding = new Thickness(10);
        b.Margin = new Thickness(0);
        b.VerticalAlignment = VerticalAlignment.Center;
        string desenho = excluir
            ? "M2,5 H18 M7,5 V2 H13 V5 M4,5 L5,18 H15 L16,5 M8,8 V15 M12,8 V15"
            : "M2,18 L3,13 L14,2 L18,6 L7,17 Z M11,5 L15,9";
#if LINUX
        Avalonia.Automation.AutomationProperties.SetName(b, nome);
        ToolTip.SetTip(b, nome);
        b.Content = new Avalonia.Controls.Shapes.Path
#else
        System.Windows.Automation.AutomationProperties.SetName(b, nome);
        b.ToolTip = nome;
        b.Content = new System.Windows.Shapes.Path
#endif
        {
            Data = Geometry.Parse(desenho), Width = 20, Height = 20,
            Stroke = excluir ? new SolidColorBrush(Color.FromRgb(255,148,137)) : Claro, StrokeThickness = 1.6
        };
        return b;
    }

#if LINUX
    Window Confirmacao(Registro r)
    {
        var tipo = r.Bug ? "bug" : "anotação";
        var painel = new StackPanel { Margin = new Thickness(22) };
        var janela = new Window {
            Title = "Excluir " + tipo, Width = 460, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Fundo, Content = painel
        };
        painel.Children.Add(Rotulo($"Excluir {tipo} definitivamente?", 20, true));
        painel.Children.Add(Rotulo($"#{r.Id}   {r.Titulo}", 16));
        painel.Children.Add(Rotulo("O registro e seu histórico serão apagados sem passar pela lixeira. Backups anteriores podem conter cópias."));
        var linha = Linha(painel);
        linha.HorizontalAlignment = HorizontalAlignment.Right;
        var cancelar = Botao(linha, "Cancelar", () => janela.Close());
        cancelar.IsCancel = true;
        var sim = Botao(linha, "Excluir", () => {
            janela.Close(true);
        });
        sim.Background = new SolidColorBrush(Color.FromRgb(164,45,56));
        return janela;
    }

#else
    static Window Confirmacao(Registro r) => new ConfirmarExclusao(r);
#endif

#if LINUX
    async
#endif
    void Excluir(Registro item, Action voltar)
    {
        var janela = Confirmacao(item);
        bool rearmar = atraso.IsEnabled;
        atraso.Stop();
#if LINUX
        bool aceitou = await janela.ShowDialog<bool>(this);
#else
        janela.Owner = this;
        bool aceitou = janela.ShowDialog() == true;
#endif
        if (aceitou) Tentar(() => { banco.Excluir(item); voltar(); });
        else if (rearmar) atraso.Start();
    }

    void Lista()
    {
        Limpar();
        banco.Diario();
        var pastas = Escopos(true, bugs);
        var cabecalho = new DockPanel();
        pagina.Children.Add(cabecalho);
        var alvo = pastas.Find(p => p.Id == projeto) ?? pastas[0];
        projeto = alvo.Id;
        var painelApelido = new StackPanel();
        Visivel(painelApelido, false);
        pagina.Children.Add(painelApelido);
        var acoesProjeto = new StackPanel();
        DockPanel.SetDock(acoesProjeto, Dock.Right);
        cabecalho.Children.Add(acoesProjeto);
        var escolha = Seletor(cabecalho, pastas, projeto);
        bool renomeando = false;
        escolha.SelectionChanged += (_, _) =>
        {
            if (!renomeando && escolha.SelectedItem is PastaTrabalho selecionada) Tentar(() => Selecionar(selecionada.Id));
        };
        var linha = Linha(pagina);
        Botao(linha, bugs ? "+ Novo bug" : "+ Nova anotação", () =>
        {
            if (bugs && pastas.Count == 1) { Configurar(null); return; }
            Editar(new(bugs, Math.Max(projeto, 0), "", ""));
        }, true);
        Botao(linha, "+ Projeto", () => Configurar(null));
        if (projeto > 0) Botao(linha, "Projeto e agentes", () => Configurar(alvo));
        Botao(linha, "Dados", Dados);
        Botao(linha, "Atualizar", Lista);
#if LINUX
        if (projeto <= 0) pagina.Children.Add(Rotulo("Selecione uma pasta para configurar as permissões dos agentes.", 13, true));
        else
        {
            var ativos = Caderno.Agentes.Where(a => banco.Acesso(projeto, bugs, a) != Permissao.Bloquear)
                .Select(a => a + (banco.Acesso(projeto, bugs, a) == Permissao.Perguntar ? " (pergunta)" : " (automático)"));
            pagina.Children.Add(Rotulo("Agentes   ·   " + (ativos.Any() ? string.Join("   ·   ", ativos) : "Gravação bloqueada"), 13, true));
        }
#endif
        var busca = Campo(pagina, "Pesquisar por título, conteúdo, número ou tag", Limites.Busca);
        var itens = banco.Itens();
        var filtros = Linha(pagina);
        string[] antigos = itens.Any(i => i.Bug == bugs && i.Excluido) ? ["Lixeira antiga"] : [];
        var estado = Caixa(filtros, bugs ? ["Todos os status", .. estados, .. antigos] : ["Todas as notas", "Fixadas", .. antigos], 0, 154);
        var prioridade = bugs ? Caixa(filtros, ["Prioridades", .. niveis], 0, 132) : null;
        var origem = Caixa(filtros, ["Todas as origens", "Manual", .. Caderno.Agentes], 0, 164);
        var barra = new DockPanel { Margin = new Thickness(0,6,0,4) };
        pagina.Children.Add(barra);
        var ordenar = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(ordenar, Dock.Right);
        barra.Children.Add(ordenar);
        var legenda = Rotulo("Ordenar por   ",13);
        legenda.VerticalAlignment = VerticalAlignment.Center;
        ordenar.Children.Add(legenda);
        var ordem = Caixa(ordenar, bugs ? ["Modificados recentemente", "Criados recentemente", "Maior prioridade"] :
            ["Modificados recentemente", "Criados recentemente"], 0, 238);
        var quantidade = Rotulo("",13,true);
        quantidade.VerticalAlignment = VerticalAlignment.Center;
        barra.Children.Add(quantidade);
        var lista = new StackPanel();
        pagina.Children.Add(lista);

        void Mostrar()
        {
            lista.Children.Clear();
            var lixo = (string?)estado.SelectedItem == "Lixeira antiga";
            var q = (busca.Text ?? "").Trim().TrimStart('#');
            var encontrados = itens.Where(r => (projeto < 0 || r.Projeto == projeto) && r.Bug == bugs && r.Excluido == lixo
                && (lixo || estado.SelectedIndex == 0 || (bugs ? r.Estado == (string?)estado.SelectedItem : r.Fixada))
                && (prioridade == null || prioridade.SelectedIndex == 0 || r.Prioridade == (string?)prioridade.SelectedItem)
                && (origem.SelectedIndex == 0 || r.Origem == (string?)origem.SelectedItem)
                && (q == "" || r.Id.ToString() == q || r.Markdown.Contains(q, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(r => r.Fixada).ThenBy(r => ordem.SelectedIndex == 2 ? Array.IndexOf(niveis, r.Prioridade) : 0)
                .ThenByDescending(r => ordem.SelectedIndex == 1 ? r.Criado : r.Alterado).ToList();
            string unidade = bugs ? (encontrados.Count == 1 ? "bug" : "bugs") : (encontrados.Count == 1 ? "anotação" : "anotações");
            quantidade.Text = $"{encontrados.Count} {unidade}";
            if (encontrados.Count == 0) lista.Children.Add(Rotulo(lixo ? "Lixeira vazia" : "Nenhum resultado. Crie um registro ou ajuste os filtros."));
            foreach (var r in encontrados)
            {
                var bloco = new StackPanel();
                lista.Children.Add(bloco);
                var faixa = new DockPanel();
                bloco.Children.Add(new Border { Child = faixa, Background = Fundo, CornerRadius = new CornerRadius(10), Margin = new Thickness(0,3,6,4) });
                var botoes = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,0,8,0) };
                DockPanel.SetDock(botoes,Dock.Right);
                faixa.Children.Add(botoes);
                void Rapida()
                {
                    foreach (var controle in pagina.Children.OfType<Panel>()) controle.IsEnabled = controle == lista;
                    busca.IsEnabled = escolha.IsEnabled = false;
                    foreach (var outro in lista.Children.OfType<StackPanel>()) outro.IsEnabled = outro == bloco;
                    faixa.IsEnabled = false;
                    var campos = new StackPanel { Margin = new Thickness(12,4,12,12) };
                    bloco.Children.Add(campos);
                    var titulo = Campo(campos,"Título", Limites.Titulo,r.Titulo);
                    var descricao = Campo(campos,bugs ? "Descrição" : "Conteúdo",Limites.Texto(bugs),r.Texto,100);
                    var tags = Campo(campos,"Tags separadas por vírgulas", Limites.Tags,r.Tags);
                    bool Mudou() => titulo.Text != r.Titulo || descricao.Text != r.Texto || tags.Text != r.Tags;
                    concluir = () => {
                        if (!Mudou()) return true;
                        Avisar("Salve ou cancele a edição rápida antes de sair.");
                        return false;
                    };
                    void Terminar()
                    {
                        concluir = null;
                        foreach (var controle in pagina.Children.OfType<Panel>()) controle.IsEnabled = true;
                        busca.IsEnabled = escolha.IsEnabled = true;
                        atualizarLista!();
                    }
                    var comandos = Linha(campos);
                    Botao(comandos,"Salvar",() => {
                        if (Mudou()) banco.Salvar(r with { Titulo = titulo.Text ?? "", Texto = descricao.Text ?? "", Tags = tags.Text ?? "" }, "Edição rápida");
                        Terminar();
                    },true);
                    Botao(comandos,"Cancelar",Terminar);
                    if (!bugs) Botao(comandos, "Criar bug", () =>
                    {
                        var origemNota = Mudou() ? banco.Salvar(r with { Titulo = titulo.Text ?? "", Texto = descricao.Text ?? "", Tags = tags.Text ?? "" }, "Edição rápida") : r;
                        CriarBug(origemNota);
                    });
                    descricao.Focus();
                }
                if (!lixo) Icone(botoes,false,Rapida);
                Icone(botoes,true,()=>Excluir(r,atualizarLista!));
                var card = new StackPanel();
                card.Children.Add(Rotulo($"{(r.Fixada ? "★  " : "")}#{r.Id}   {r.Titulo}", 16));
                var nome = pastas.Find(p => p.Id == r.Projeto)?.Nome;
                card.Children.Add(Rotulo((bugs ? $"{r.Estado}   ·   {r.Prioridade}   ·   " : "") + $"{nome}   ·   {r.Origem}   ·   {r.Alterado.ToLocalTime():dd/MM HH:mm}   {r.Tags}", 12, true));

                var abrir = Botao(faixa, "", () => Editar(r));
                abrir.Margin = new Thickness(0);
                abrir.HorizontalAlignment = HorizontalAlignment.Stretch;
                abrir.HorizontalContentAlignment = HorizontalAlignment.Left;
                abrir.Content = card;
                abrir.Background = Fundo;
            }
        }
        atualizarLista = () => { itens = banco.Itens(); Mostrar(); AtualizarLaterais(itens); };
        AtualizarLaterais(itens);
        Mostrar();
        ordem.SelectionChanged += (_, _) => Mostrar();
        busca.TextChanged += (_, _) => Mostrar();
        foreach (var c in filtros.Children.OfType<ComboBox>()) c.SelectionChanged += (_, _) => Mostrar();
        if (projeto > 0) Icone(acoesProjeto, false, Apelidar, "Editar apelido do projeto");
        void Apelidar()
        {
            renomeando = true;
            foreach (var controle in pagina.Children.OfType<Panel>()) controle.IsEnabled = controle == painelApelido;
            busca.IsEnabled = false;
            Visivel(painelApelido, true);
            var apelido = Campo(painelApelido, "Apelido do projeto", Limites.Apelido, alvo.Nome);
            painelApelido.Children.Add(Rotulo("Deixe em branco para usar o nome da pasta. A pasta não será renomeada.",13));
            var comandos = Linha(painelApelido);
            void Terminar()
            {
                concluir = null;
                renomeando = false;
                painelApelido.Children.Clear();
                Visivel(painelApelido, false);
                foreach (var controle in pagina.Children.OfType<Panel>()) controle.IsEnabled = true;
                busca.IsEnabled = true;
            }
            concluir = () =>
            {
                if (apelido.Text == alvo.Nome) return true;
                Avisar("Salve ou cancele o apelido antes de sair.");
                return false;
            };
            Botao(comandos,"Salvar apelido",() =>
            {
                string nome = string.IsNullOrWhiteSpace(apelido.Text) ? alvo.Original : apelido.Text.Trim();
                var atualizado = alvo with { Nome = nome };
                banco.Alterar(atualizado);
                alvo = atualizado;
                pastas = Escopos(true, bugs);
                escolha.ItemsSource = pastas.ToArray();
                escolha.SelectedIndex = pastas.FindIndex(p => p.Id == projeto);
                Terminar();
                Mostrar();
                AtualizarLaterais(itens);
            },true);
            Botao(comandos,"Cancelar",Terminar);
            apelido.Focus();
            apelido.SelectAll();
        }
    }

    void Configurar(PastaTrabalho? p)
    {
        Limpar();
        Botao(Linha(pagina), "‹ Voltar", Lista);
        var nome = p == null ? null : Campo(pagina, "Apelido do projeto", Limites.Apelido, p.Nome);
        var pasta = Campo(pagina, "Pasta do projeto", 0, p?.Caminho ?? "");
        pasta.MaxLength = OperatingSystem.IsWindows() ? 32767 : 4095;
        var linha = Linha(pagina);
        Botao(linha, "Escolher pasta", async () =>
        {
            try
            {
#if LINUX
                var pastas = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple=false });
                var caminho = pastas.FirstOrDefault()?.TryGetLocalPath();
#else
                await System.Threading.Tasks.Task.Yield();
                var dialogo = new Microsoft.Win32.OpenFolderDialog();
                var caminho = dialogo.ShowDialog(this) == true ? dialogo.FolderName : null;
#endif
                if (caminho == null) return;
                pasta.Text = caminho;
            }
            catch (Exception e) { avisoDados.Text = e.Message; }
        });
        var fav = ChaveUI(linha, "Favorito", p?.Favorita ?? false);
        Botao(linha, "Salvar projeto", () =>
        {
            var caminho = (pasta.Text ?? "").Trim();
            if (!Path.IsPathFullyQualified(caminho)) throw new ArgumentException("Escolha uma pasta local.");
            long id = p?.Id ?? banco.Adicionar(caminho);
            if (p != null)
                banco.Alterar(new(id, string.IsNullOrWhiteSpace(nome?.Text) ? new DirectoryInfo(caminho).Name : nome.Text, caminho, fav.IsChecked == true));
            else if (fav.IsChecked == true)
                banco.Alterar(banco.Projetos().Single(x => x.Id == id) with { Favorita = true });
            Configurar(banco.Projetos().Single(x => x.Id == id));
            projeto = id;
            banco.Opcao("ultimo/" + bugs, id);
            avisoDados.Text = "Projeto salvo.";
        }, true);
#if !LINUX
        if (p == null) return;
        Botao(Linha(pagina), "Permissões globais", () => Abrir(false, Agentes));
        pagina.Children.Add(Rotulo("Teste de registro real neste projeto", 16, true));
        var agente = Caixa(pagina, Caderno.Agentes);
        var painel = new StackPanel();
        pagina.Children.Add(painel);
        void Permissoes()
        {
            painel.Children.Clear();
            var origem = (string)agente.SelectedItem!;
            foreach (var bug in new[] { true, false })
            {
                Botao(Linha(painel), bug ? "Testar criação de bug" : "Testar criação de anotação", async () =>
                {
                    var pedido = new Pedido(origem, p.Caminho, bug, "Teste de " + origem, "Exemplo criado pelo teste da Central. Pode ser excluído após o teste.", Guid.NewGuid().ToString());
                    using var vida = new CancellationTokenSource();
                    void CancelarTeste(object? remetente, EventArgs e) => vida.Cancel();
                    Closed += CancelarTeste;
                    try
                    {
                        var fila = FilaAprovacoes;
                        bool aprovado = false;
                        if (fila != null && banco.Acesso(pedido) == Permissao.Perguntar)
                        {
                            aprovado = await fila.Pedir(pedido.ComProjeto(p), vida.Token);
                            if (vida.IsCancellationRequested) return;
                            if (!aprovado) throw new OperationCanceledException();
                        }
                        long id = banco.Solicitar(pedido, (projetoAtual, dados) => fila == null
                            ? PedidoLocal.Confirmar(projetoAtual, dados)
                            : aprovado && projetoAtual.Id == p.Id);
                        Avisar($"Teste salvo como #{id}.");
                    }
                    catch (OperationCanceledException) { Avisar("Você recusou. Nada foi salvo."); }
                    catch (UnauthorizedAccessException) { Avisar("Gravação bloqueada. Nada foi salvo."); }
                    catch (Exception erro) { Avisar("Não foi possível concluir. " + erro.Message); }
                    finally { Closed -= CancelarTeste; }
                });
            }
        }
        Permissoes();
        agente.SelectionChanged += (_, _) => Tentar(Permissoes);
#else
        if (p == null) { pagina.Children.Add(Rotulo("Salve a pasta para liberar a configuração dos agentes.")); return; }
        pagina.Children.Add(Rotulo("Permissões dos agentes", 19, true));
        pagina.Children.Add(Rotulo("Valem para a pasta salva. Mudar a pasta desativa as permissões. As chaves são salvas imediatamente.", 13));
        var agente = Caixa(pagina, Caderno.Agentes);
        var painel = new StackPanel();
        pagina.Children.Add(painel);
        void Permissoes()
        {
            painel.Children.Clear();
            var origem = (string)agente.SelectedItem!;
            foreach (var bug in new[] { true, false })
            {
                var modo = banco.Acesso(p.Id, bug, origem);
                var botoes = Linha(painel);
                var permitir = ChaveUI(botoes, bug ? "Permitir criar bugs" : "Permitir criar anotações", modo != Permissao.Bloquear);
                var perguntar = ChaveUI(botoes, "Sempre perguntar antes de salvar", modo != Permissao.Permitir);
                perguntar.IsEnabled = permitir.IsChecked == true;
                var resumo = Rotulo("", 13, true);
                painel.Children.Add(resumo);
                void Explicar(Permissao valor) => resumo.Text = valor switch
                {
                    Permissao.Bloquear => "Bloqueado. Nenhum pedido será salvo.",
                    Permissao.Perguntar => "A Claudenete vai pedir sua confirmação a cada novo registro.",
                    _ => "Automático. O agente pode salvar sem perguntar."
                };
                Explicar(modo);
                void Salvar()
                {
                    if (permitir.IsChecked != true) perguntar.IsChecked = true;
                    perguntar.IsEnabled = permitir.IsChecked == true;
                    var valor = permitir.IsChecked != true ? Permissao.Bloquear : perguntar.IsChecked == true ? Permissao.Perguntar : Permissao.Permitir;
                    if (!Tentar(() => banco.Acesso(p.Id, bug, origem, valor))) { Permissoes(); return; }
                    Explicar(valor);
                }
                permitir.Click += (_, _) => Salvar();
                perguntar.Click += (_, _) => Salvar();
            }
        }
        Permissoes();
        agente.SelectionChanged += (_, _) => Tentar(Permissoes);
#endif
    }

    void CriarBug(Registro origem)
    {
        if (banco.Projetos().Count == 0) throw new ArgumentException("Cadastre primeiro um projeto.");
        concluir = null;
        Abrir(false, Bugs, origem.Projeto > 0 ? origem.Projeto : -1);
        Editar(new(true, origem.Projeto, origem.Titulo, origem.Texto) { Tags = origem.Tags }, origem.Id);
    }

    void Editar(Registro original, long vinculo = 0)
    {
        Limpar();
        var r = original;
        if (bugs != r.Bug) pagina.Children.Add(Rotulo(r.Bug ? "Bug relacionado" : "Anotação relacionada", 18, true));
        var topo = Linha(pagina);
        var salvo = Rotulo("", 13, true);
        if (r.Excluido)
        {
            Botao(topo, "‹ Voltar", Lista);
            Botao(topo, "Restaurar", () => { banco.Salvar(r with { Excluido = false }, "Restauração"); Lista(); }, true);
            pagina.Children.Add(Rotulo(r.Markdown));
            return;
        }
        var pastas = Escopos(false, r.Bug);
        if (r.Bug && r.Projeto <= 0) pastas.Insert(0, new(0, "Escolha o projeto do bug…", "", false));
        var destino = Seletor(pagina, pastas, r.Projeto);
        var titulo = Campo(pagina, "Título", Limites.Titulo, r.Titulo);
        var linha = Linha(pagina);
        var estado = r.Bug ? Caixa(linha, estados, Array.IndexOf(estados, r.Estado), 172) : null;
        var prioridade = r.Bug ? Caixa(linha, niveis, Array.IndexOf(niveis, r.Prioridade), 145) : null;
        var fixada = r.Bug ? null : ChaveUI(linha, "★ Fixar anotação", r.Fixada);
        var texto = Campo(pagina, r.Bug ? "Descrição" : "Conteúdo em Markdown", Limites.Texto(r.Bug), r.Texto, r.Bug ? 98 : 180);
        var tags = Campo(pagina, "Tags separadas por vírgulas", Limites.Tags, r.Tags);
        var passos = r.Bug ? Campo(pagina, "Passos para reproduzir", Limites.Passos, r.Passos, 76) : null;
        var esperado = r.Bug ? Campo(pagina, "Comportamento esperado", Limites.Esperado, r.Esperado, 70) : null;
        var solucao = r.Bug ? Campo(pagina, "Solução aplicada", Limites.Solucao, r.Solucao, 80) : null;
        var comentario = r.Bug ? Campo(pagina, "Novo comentário", Limites.Comentario, "", 64) : null;
        Registro Ler() => r with
        {
            Projeto = pastas[destino.SelectedIndex].Id,
            Titulo = titulo.Text ?? "",
            Texto = texto.Text ?? "",
            Tags = tags.Text ?? "",
            Fixada = fixada?.IsChecked == true,
            Estado = (string?)estado?.SelectedItem ?? r.Estado,
            Prioridade = (string?)prioridade?.SelectedItem ?? r.Prioridade,
            Passos = passos?.Text ?? "",
            Esperado = esperado?.Text ?? "",
            Solucao = solucao?.Text ?? ""
        };
        bool Modificado() => Ler() != r || !string.IsNullOrWhiteSpace(comentario?.Text);
        void Salvar()
        {
            atraso.Stop();
            if (r.Id != 0 && !Modificado()) return;
            var novo = Ler();
            Limites.Validar("Comentário", comentario?.Text ?? "", Limites.Comentario);
            if (!string.IsNullOrWhiteSpace(comentario?.Text))
                novo = novo with { Comentarios = [.. r.Comentarios, $"{DateTime.Now:g} · Manual\n{comentario.Text}"] };
            var acao = r.Id == 0 ? "Criação manual" : r.Estado != novo.Estado ? $"{r.Estado} → {novo.Estado}" :
                novo.Comentarios.Length != r.Comentarios.Length ? "Comentário" : "Edição manual";
            r = banco.Salvar(novo, acao, vinculo);
            AtualizarLaterais(null);
            vinculo = 0;
            if (comentario != null) comentario.Text = "";
            salvo.Text = $"Salvo · #{r.Id} · revisão {r.Revisao}";
        }
        concluir = () =>
        {
            if (!Modificado()) return true;
            if (r.Bug) { salvo.Text = "Salve ou descarte as alterações antes de sair."; Avisar(salvo.Text); return false; }
            Salvar();
            return true;
        };
        void Mudou()
        {
            if (!Modificado()) return;
            salvo.Text = "Alterações pendentes";
            if (r.Bug || string.IsNullOrWhiteSpace(titulo.Text)) return;
            atraso.Stop();
            atraso.Start();
        }
        foreach (var t in pagina.Children.OfType<TextBox>()) t.TextChanged += (_, _) => Mudou();
        destino.SelectionChanged += (_, _) => Mudou();
        if (fixada != null) fixada.Click += (_, _) => Mudou();
        if (estado != null) estado.SelectionChanged += (_, _) => Mudou();
        if (prioridade != null) prioridade.SelectionChanged += (_, _) => Mudou();
        void Voltar()
        {
            if (!ConcluirEdicao()) return;
            if (bugs != r.Bug && r.Id != 0)
            {
                banco.Opcao("ultimo/" + r.Bug, r.Projeto);
                Abrir(false, r.Bug ? Bugs : Notas);
            }
            else Selecionar(projeto >= 0 && projeto != r.Projeto && r.Id != 0 ? r.Projeto : projeto);
        }
        Botao(topo, "‹ Voltar", Voltar);
        Botao(topo, "Salvar", () => { Salvar(); Voltar(); }, true);
        Botao(topo, "Descartar edição", Lista);
        Botao(topo, "Copiar", () => Copiar(Ler().Markdown));
        topo.Children.Add(salvo);
        var acoes = Linha(pagina);
        Botao(acoes, "Salvar e voltar", () => { Salvar(); Voltar(); }, true);
        if (!r.Bug)
        {
            Botao(acoes, "Duplicar", () => { Salvar(); Editar(banco.Salvar(new(false, r.Projeto, ("Cópia de " + r.Titulo)[..Math.Min(Limites.Titulo, 9 + r.Titulo.Length)], r.Texto) { Tags = r.Tags }, "Duplicação")); });
            Botao(acoes, "Prévia", () => { Salvar(); PreviaNota(r); });
        }
        Botao(acoes, r.Bug ? "Criar anotação" : "Criar bug", () =>
        {
            Salvar();
            if (!r.Bug) { CriarBug(r); return; }
            Editar(new(!r.Bug, r.Projeto, r.Titulo, r.Texto) { Tags = r.Tags }, r.Id);
        });
        Botao(acoes, "Histórico e vínculos", () => { Salvar(); Historico(r); });
        Botao(acoes, "Exportar .md", () => Exportar($"registro-{r.Id}.md", Ler().Markdown));
        Botao(acoes, "Exportar .txt", () => Exportar($"registro-{r.Id}.txt", Ler().Titulo + "\n\n" + Ler().Texto));
        if (r.Id != 0) Botao(acoes, "Excluir", () => Excluir(r, Lista));
        foreach (var c in r.Comentarios.Reverse()) pagina.Children.Add(Rotulo(c));
        if (r.Id != 0) pagina.Children.Add(Rotulo($"#{r.Id}   ·   {r.Origem}   ·   Criado em {r.Criado.ToLocalTime():g}   ·   Revisão {r.Revisao}", 13, true));
    }

    void PreviaNota(Registro r)
    {
        Limpar();
        Botao(Linha(pagina), "‹ Editar", () => Editar(r));
        pagina.Children.Add(Rotulo(r.Titulo, 23, true));
        bool bloco = false;
        foreach (var texto in r.Texto.Replace("\r", "").Split('\n'))
        {
            if (texto.StartsWith("```")) { bloco = !bloco; continue; }
            var nivel = bloco ? 0 : texto.TakeWhile(c => c == '#').Count();
            var linha = Rotulo(bloco ? texto : nivel > 0 ? texto[nivel..].TrimStart() :
                texto.StartsWith("- ") ? "•  " + texto[2..] : texto, nivel > 0 ? Math.Max(15, 23 - nivel * 2) : 14, nivel > 0);
            if (bloco) { linha.FontFamily = new FontFamily("Consolas"); linha.Background = Fundo; }
            pagina.Children.Add(linha);
        }
    }
    void Historico(Registro r)
    {
        Limpar();
        Botao(Linha(pagina), "‹ Voltar", () => Editar(r));
        pagina.Children.Add(Rotulo("Registros relacionados", 18, true));
        var ids = banco.Relacionados(r.Id);
        var opcoes = banco.Itens().Where(i => !i.Excluido && i.Bug != r.Bug).ToArray();
        foreach (var item in opcoes.Where(i => ids.Contains(i.Id)))
            Botao(Linha(pagina), $"#{item.Id}  {item.Titulo}", () => Editar(item));
#if !LINUX
        foreach (var lembrete in ids.Select(banco.Atual).OfType<Registro>().Where(i => i.Agenda?.Categoria == Categoria.Lembrete))
            Botao(Linha(pagina), "Lembrete · " + lembrete.Titulo, () =>
            {
                Abrir(false, Lembretes, lembrete.Projeto);
                EditarLembrete(lembrete);
            });
#endif
        var outros = opcoes.Where(i => !ids.Contains(i.Id)).ToArray();
        if (outros.Length > 0)
        {
            var c = Caixa(pagina, outros.Select(i => $"#{i.Id}   {i.Titulo}").ToArray());
            Botao(Linha(pagina), "Vincular", () => { banco.Vincular(r.Id, outros[c.SelectedIndex].Id); Historico(r); });
        }
        pagina.Children.Add(Rotulo("Histórico de alterações", 18, true));
        foreach (var v in banco.Historico(r.Id))
        {
            var item = v.Item;
            pagina.Children.Add(Rotulo($"{item.Alterado.ToLocalTime():g}  ·  {v.Acao}  ·  Revisão {item.Revisao}", 14, true));
            pagina.Children.Add(Rotulo(item.Markdown.Trim()));
            if (item.Revisao != r.Revisao) Botao(Linha(pagina), "Recuperar esta revisão", () =>
                Editar(banco.Salvar(item with { Revisao = r.Revisao, Excluido = false }, "Recuperação da revisão " + item.Revisao)));
        }
    }
    void Dados()
    {
        Limpar();
        var linha = Linha(pagina);
        Botao(linha, "‹ Voltar", Lista);
        Botao(linha, "Criar backup", () => { banco.Backup($"manual-{DateTime.Now:yyyyMMdd-HHmmssfff}"); Dados(); }, true);
        Botao(linha, "Exportar JSON", () => Exportar("claudenete.json", JsonSerializer.Serialize(new
        {
            Projetos = banco.Projetos(),
            Registros = banco.Itens().Concat(banco.Itens(true)).Select(i => new { Item = i, Vinculos = banco.Relacionados(i.Id), Historico = banco.Historico(i.Id) })
        }, new JsonSerializerOptions { WriteIndented = true })));
        Botao(linha, "Exportar Markdown", () => Exportar("claudenete.md", string.Join("\n\n---\n\n", banco.Itens().Concat(banco.Itens(true)).Where(i => !i.Excluido).Select(i => i.Markdown + i.Agenda?.Resumo))));
        pagina.Children.Add(Rotulo("Backups locais", 19, true));
        pagina.Children.Add(Rotulo("A restauração substitui os dados de todos os projetos e desliga as permissões dos agentes. Antes disso, uma cópia do estado atual será guardada."));
        var arquivos = banco.Copias();
        if (arquivos.Length == 0) return;
        var seletor = Caixa(pagina, arquivos.Select(a => Path.GetFileName(a)!).ToArray());
        var confirmar = ChaveUI(pagina, "Quero substituir os dados pela cópia selecionada", false);
        Botao(Linha(pagina), "Restaurar backup", () =>
        {
            if (confirmar.IsChecked != true) throw new ArgumentException("Confirme a restauração.");
#if !LINUX
            config.Agentes.Ativa = false;
            SalvarRegras();
#endif
            banco.Restaurar(arquivos[seletor.SelectedIndex]);
#if !LINUX
            datasRitos.Clear();
#endif
            Selecionar(-1);
            avisoDados.Text = "Backup restaurado.";
        });
    }
    async void Exportar(string nome, string texto)
    {
        try
        {
#if LINUX
            var destino=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName=nome });
            if (destino==null) return;
            await using var stream=await destino.OpenWriteAsync();
            stream.SetLength(0);
            await using var escritor=new StreamWriter(stream);
            await escritor.WriteAsync(texto);
#else
            var dlg = new Microsoft.Win32.SaveFileDialog { FileName = nome, DefaultExt = Path.GetExtension(nome) };
            if (dlg.ShowDialog(this) != true) return;
            await File.WriteAllTextAsync(dlg.FileName, texto);
#endif
            avisoDados.Text = "Exportação concluída.";
        }
        catch (Exception ex) { avisoDados.Text = ex.Message; }
    }
    void Copiar(string texto)
    {
#if LINUX
        Clipboard?.SetTextAsync(texto);
#else
        Clipboard.SetText(texto);
#endif
        avisoDados.Text = "Copiado.";
    }
}
