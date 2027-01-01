#if LINUX
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using Controle = Avalonia.Controls.Control;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Controle = System.Windows.UIElement;
#endif

namespace Claudenete;

/// <summary>O provador desenha num busto independente. Só confirma a escolha em Aplicar.</summary>
public partial class Central : Window
{
    readonly Config config;
    readonly Action confirmar;
    readonly Busto previa;
    AparenciaAvatar escolha;
    readonly Dictionary<Button, (Cor cor, bool cabelo)> cores = [];

#if LINUX
    public Central() : this(new Config(), new Opcoes(), () => { }) { }
#else
    public bool LembrarTamanho { get; init; } = true;
    internal Aprovacoes? FilaAprovacoes { get; set; }
#endif
    public Central(Config config, Opcoes menu, Action confirmar, string? caminho = null)
    {
        InitializeComponent();
        previa = new Busto(caminho ?? System.IO.Path.Combine(AppContext.BaseDirectory, config.Atual.Pacote));
        this.config = config;
        this.confirmar = confirmar;
#if !LINUX
        PainelAgentes.DataContext = config.Agentes;
        Loaded += (_, _) => PainelAgentes.IsEnabled = LembrarTamanho || RaizTeste != null;
        PainelAgentes.Alterado += PersistirAgentes;
        menu.DadosRitos.Click += AbrirDados;
        menu.Lapis.Click += ApelidarAviso;
        Closed += (_, _) => { menu.DadosRitos.Click -= AbrirDados; menu.Lapis.Click -= ApelidarAviso; };
        minimoCentral = new System.Windows.Size(MinWidth, MinHeight);
        if (config.LarguraCentral is > 0 and < double.PositiveInfinity)
            Width = Math.Max(MinWidth, config.LarguraCentral.Value);
        if (config.AlturaCentral is > 0 and < double.PositiveInfinity)
            Height = Math.Max(MinHeight, config.AlturaCentral.Value);
        Loaded += (_, _) => LimitarAreaInicial();
        Closing += (_, _) => { if (LembrarTamanho) SalvarTamanho(); };
        AcompanharContorno();
        Conteudo.SizeChanged += (_, _) => AjustarLaterais();
        Closed += (_, _) => banco?.Dispose();
        NomeAvatar.Text = config.Atual.Nome;
        Closed += (_, _) => menu.Parar();
#endif
        Preferencias.Content = menu;
        escolha = Figurino.Conferir(config.Aparencia);
        Jeito.ItemsSource = Personalidade.Todas.Select(p => p.Nome).ToArray();
        Jeito.SelectedItem = Personalidade.De(config.Personalidade).Nome;
        Corte.ItemsSource = Figurino.Cabelos.Values.ToArray();
        Corte.SelectedItem = Figurino.Cabelos[escolha.Cabelo];
        Paleta(CoresCabelo, Figurino.Fios, true);
        Paleta(CoresRoupa, Figurino.Tecidos, false);
        Foto.Source = previa.Tela;
        Jeito.SelectionChanged += (_, _) => Atualizar();
        Corte.SelectionChanged += (_, _) => Atualizar();
        Closed += (_, _) => { Preferencias.Content = null; previa.Dispose(); };
        Abrir(true);
#if LINUX
        Atualizar();
#endif
    }

    void Paleta(StackPanel painel, Cor[] opcoes, bool cabelo)
    {
        foreach (var cor in opcoes)
        {
            var circulo = new Ellipse
            {
                Width = 25, Height = 25, Fill = new SolidColorBrush(Color.FromRgb(cor.R, cor.G, cor.B)),
                StrokeThickness = 2
            };
            var botao = new Button
            {
                Content = circulo, Background = Brushes.Transparent, Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 8, 0)
            };
#if LINUX
            ToolTip.SetTip(botao, cor.Nome);
#else
            botao.ToolTip = cor.Nome;
#endif
            botao.Click += (_, _) =>
            {
                escolha = cabelo ? escolha with { CorCabelo = cor.Id } : escolha with { CorRoupa = cor.Id };
                Atualizar();
            };
            cores.Add(botao, (cor, cabelo));
            painel.Children.Add(botao);
        }
    }

    void Atualizar()
    {
        if (Corte.SelectedIndex < 0 || Jeito.SelectedIndex < 0) return;
        escolha = escolha with { Cabelo = Figurino.Cabelos.Keys.ElementAt(Corte.SelectedIndex) };
        foreach (var (botao, opcao) in cores)
        {
            bool ativo = opcao.cor.Id == (opcao.cabelo ? escolha.CorCabelo : escolha.CorRoupa);
            ((Ellipse)botao.Content!).Stroke = ativo ? Brushes.White : Brushes.Transparent;
            AutomationProperties.SetName(botao, opcao.cor.Nome + (ativo ? ", selecionado" : ""));
        }
        previa.Aparencia = escolha;
        var estilo = Personalidade.Todas[Jeito.SelectedIndex];
        previa.Desenhar(new Cena("parada", 0, estilo.Jeito == null ? "neutral" : estilo.CaraDoPedido));
        Foto.InvalidateVisual();
        Corte.IsEnabled = previa.TemFigurino;
        Status.Text = previa.TemFigurino ? "" : "Figurino indisponível. Usando o corte original.";
    }

    static void Visivel(Controle controle, bool mostrar)
    {
#if LINUX
        controle.IsVisible = mostrar;
#else
        controle.Visibility = mostrar ? Visibility.Visible : Visibility.Collapsed;
#endif
    }

    void Abrir(bool editar, Button? outra = null, long? destino = null, long? nota = null)
    {
        if (!ConcluirEdicao()) return;
        bool trabalho = outra == Bugs || outra == Notas;
        bool preferencias = !editar && outra == null;
#if !LINUX
        dailyAtiva = outra == Daily;
        agendaAtiva = outra == Lembretes || dailyAtiva;
        trabalho |= agendaAtiva;
#endif
        Visivel(Trabalho, trabalho);
#if !LINUX
        Visivel(PainelAgentes, outra == Agentes);
        Rolagem.VerticalAlignment = outra != null ? System.Windows.VerticalAlignment.Top : System.Windows.VerticalAlignment.Center;
        Rolagem.ScrollToTop();
#else
        Visivel(RolagemTrabalho, trabalho);
#endif
        var ativa = outra ?? (editar ? Avatar : Ajustes);
        TituloPagina.Text = ativa.Content?.ToString() ?? "";
        Visivel(Editor, editar && !trabalho);
        Visivel(Preferencias, preferencias);
#if !LINUX
        var menu = (Opcoes)Preferencias.Content;
        if (!preferencias)
        {
            menu.Parar();
            if (editar) Atualizar();
        }
        else { menu.Mostrar(previa); NomearAvisos(); }
#endif
        if (trabalho) IniciarTrabalho(outra == Bugs, destino, nota);
#if LINUX
        Button[] paginas = [Avatar, Ajustes, Bugs, Notas];
#else
        Button[] paginas = [Avatar, Ajustes, Bugs, Notas, Lembretes, Daily, Agentes];
#endif
        foreach (var b in paginas)
        {
            b.Background = b == ativa ? new SolidColorBrush(Color.FromRgb(35, 71, 76)) : Brushes.Transparent;
            b.Foreground = b == ativa ? new SolidColorBrush(Color.FromRgb(255, 136, 75)) : Brushes.White;
        }
    }

#if !LINUX
    void AbrirDados(object sender, RoutedEventArgs e)
    {
        if (!LembrarTamanho && RaizTeste == null) return;
        Abrir(false, Daily);
        if (banco != null) Tentar(Armazenamento);
    }

    void NomearAvisos()
    {
        if (!LembrarTamanho && RaizTeste == null) return;
        Sincronizar(() =>
        {
            AbrirBanco();
            ((Opcoes)Preferencias.Content).Nomear(banco.Projetos().Where(p => p.Nome != p.Original)
                .ToDictionary(p => p.Caminho, p => p.Nome, StringComparer.OrdinalIgnoreCase));
        });
    }

    void ApelidarAviso(object sender, RoutedEventArgs e)
    {
        var menu = (Opcoes)Preferencias.Content;
        if (menu.Pasta is not { } pasta || banco == null) return;
        void Dizer(string mensagem)
        {
            menu.AvisoApelido.Text = mensagem;
            Visivel(menu.AvisoApelido, mensagem != "");
        }
        Dizer("");
        try
        {
            long id = banco.Adicionar(pasta);
            menu.Escopo.IsEnabled = menu.Lapis.IsEnabled = menu.OutraPasta.IsEnabled = false;
            EditorApelido(menu.PainelApelido, banco.Projetos().Single(p => p.Id == id), Dizer, salvou =>
            {
                Dizer("");
                menu.Escopo.IsEnabled = menu.Lapis.IsEnabled = menu.OutraPasta.IsEnabled = true;
                if (!salvou) return;
                NomearAvisos();
                AtualizarLaterais(null);
            });
        }
        catch (Exception erro) { Dizer("Não foi possível concluir. " + erro.Message); }
    }

    bool PersistirAgentes()
    {
        if (!config.SalvarEm(RaizTeste ?? Config.Pasta)) return false;
        if (RaizTeste == null && LembrarTamanho)
            Personalidade.De(config.Personalidade).Entregar(config.Agentes.Avaliar("Claude", Recurso.Daily) != Permissao.Bloquear);
        return true;
    }

    void SalvarRegras()
    {
        PainelAgentes.DataContext = null;
        PainelAgentes.DataContext = config.Agentes;
        if (!PersistirAgentes())
            throw new InvalidOperationException("Não foi possível salvar as permissões.");
    }

    void AcompanharContorno()
    {
        // O recorte deixa visível só a metade interna do traço, sem folga nos cantos.
        void DesenharMoldura()
        {
            var raio = WindowState == WindowState.Normal ? 14 : 0;
            var forma = new RectangleGeometry(new Rect(Moldura.RenderSize), raio, raio);
            forma.Freeze();
            Moldura.Clip = Contorno.Data = forma;
        }
        Moldura.SizeChanged += (_, _) => DesenharMoldura();
        StateChanged += (_, _) => { AjustarMargem(); DesenharMoldura(); };
        SizeChanged += (_, _) => AjustarMargem();
        LocationChanged += (_, _) => AjustarMargem();

        // A legenda e as bordas de redimensionamento recebem o mouse pelo Windows, fora do WPF.
        var relogio = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(80) };
        void AtualizarContorno() => Contorno.Opacity = relogio.IsEnabled && Tela.CursorSobre(this) ? 1 : 0;
        void AtualizarRelogio()
        {
            relogio.IsEnabled = IsVisible && WindowState == WindowState.Normal;
            AtualizarContorno();
        }
        relogio.Tick += (_, _) => AtualizarContorno();
        IsVisibleChanged += (_, _) => AtualizarRelogio();
        StateChanged += (_, _) => AtualizarRelogio();
        Closed += (_, _) => relogio.Stop();
    }

    // Ao maximizar, o Windows pode deixar a faixa de redimensionamento fora da área útil.
    void AjustarMargem()
    {
        if (WindowState != WindowState.Maximized)
        {
            Moldura.Margin = default;
            return;
        }
        var janela = Tela.Onde(this);
        var area = Tela.AreaDe(janela);
        var dpi = VisualTreeHelper.GetDpi(this);
        Moldura.Margin = new Thickness(
            Math.Max(0, area.Left - janela.Left) / dpi.DpiScaleX,
            Math.Max(0, area.Top - janela.Top) / dpi.DpiScaleY,
            Math.Max(0, janela.Right - area.Right) / dpi.DpiScaleX,
            Math.Max(0, janela.Bottom - area.Bottom) / dpi.DpiScaleY);
    }

    readonly System.Windows.Size minimoCentral;

    internal void PosicionarAoLado(Window personagem)
    {
        if (WindowState != WindowState.Normal) return;
        var avatar = Tela.Onde(personagem);
        var area = Tela.AreaDe(avatar);
        // A troca de monitor pode mudar o tamanho físico da Central.
        if (Tela.AreaDe(Tela.Onde(this)) != area) Tela.Mover(this, area.X, area.Y);
        var janela = Tela.Onde(this);
        var dpi = VisualTreeHelper.GetDpi(this);
        MinWidth = Math.Min(minimoCentral.Width, area.Width / dpi.DpiScaleX);
        MinHeight = Math.Min(minimoCentral.Height, area.Height / dpi.DpiScaleY);
        Tela.Ajustar(this, Tela.AoLado(avatar, area, janela.Width, janela.Height,
            (int)Math.Round(10 * dpi.DpiScaleX)));
    }

    void LimitarAreaInicial()
    {
        var janela = Tela.Onde(this);
        var area = Tela.AreaDe(janela);
        var dpi = VisualTreeHelper.GetDpi(this);
        MinWidth = Math.Min(MinWidth, area.Width / dpi.DpiScaleX);
        MinHeight = Math.Min(MinHeight, area.Height / dpi.DpiScaleY);
        int largura = Math.Min(janela.Width, area.Width);
        int altura = Math.Min(janela.Height, area.Height);
        int x = Math.Clamp(janela.X, area.Left, area.Right - largura);
        int y = Math.Clamp(janela.Y, area.Top, area.Bottom - altura);
        if (janela != new System.Drawing.Rectangle(x, y, largura, altura))
            Tela.Ajustar(this, new(x, y, largura, altura));
    }

    void SalvarTamanho()
    {
        var tamanho = RestoreBounds;
        if (tamanho.IsEmpty || tamanho.Width <= 0 || tamanho.Height <= 0 ||
            (config.LarguraCentral == tamanho.Width && config.AlturaCentral == tamanho.Height)) return;
        config.LarguraCentral = tamanho.Width;
        config.AlturaCentral = tamanho.Height;
        config.Salvar();
    }

    void Minimizar(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    void AlternarMaximizacao(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }
#endif

    void Pagina(object? sender, RoutedEventArgs e) => Abrir(sender == Avatar, sender == Avatar || sender == Ajustes ? null : (Button?)sender);
    void Cancelar(object? sender, RoutedEventArgs e) => Close();
    void Aplicar(object? sender, RoutedEventArgs e)
    {
        config.Aparencia = escolha;
        config.Personalidade = Personalidade.Todas[Jeito.SelectedIndex].Nome;
        confirmar();
        Status.Text = "Visual aplicado";
    }
}
