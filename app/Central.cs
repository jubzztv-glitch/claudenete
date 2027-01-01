#if LINUX
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Controle = Avalonia.Controls.Control;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
    AparenciaAvatar escolha = new();
    Avatar candidato = Catalogo.Todos[0];
    bool carregando, listaAberta;
    bool Nei => candidato.Id == Catalogo.Nei;
    Dictionary<string, string> Cortes => Nei ? Figurino.CortesNei : Figurino.Cabelos;
    readonly Dictionary<string, (AparenciaAvatar visual, string jeito)> rascunhos = [];
    readonly Dictionary<Button, (Cor cor, bool cabelo)> cores = [];

#if LINUX
    public Central() : this(new Config(), new Opcoes(), () => { }) { }
#endif
    public bool LembrarTamanho { get; init; } = true;
    internal Aprovacoes? FilaAprovacoes { get; set; }
    public Central(Config config, Opcoes menu, Action confirmar, string? caminho = null)
    {
        InitializeComponent();
        previa = new Busto(caminho ?? System.IO.Path.Combine(AppContext.BaseDirectory, "busto.zip"));
        this.config = config;
        this.confirmar = confirmar;
        PainelAgentes.DataContext = config.Agentes;
        PainelAgentes.Alterado += PersistirAgentes;
#if !LINUX
        Loaded += (_, _) => PainelAgentes.IsEnabled = LembrarTamanho || RaizTeste != null;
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
        Closed += (_, _) => menu.Parar();
#endif
        Preferencias.Content = menu;
        Roupa.ItemsSource = Figurino.RoupasNei.Values.ToArray();
        Roupa.SelectionChanged += (_, _) => Atualizar();
        Barba.Click += (_, _) => Atualizar();
        Bigode.Click += (_, _) => Atualizar();
        Paleta(CoresRoupa, Figurino.Tecidos, false);
        Visivel(Andamento, false);
        Interromper.Click += (_, _) => baixando?.Cancel();
        Foto.Source = previa.Tela;
        if (!Selecionar(config.Atual)) Selecionar(Catalogo.Todos[0]);
        Jeito.SelectionChanged += (_, _) => Atualizar();
        Corte.SelectionChanged += (_, _) => Atualizar();
        Closed += (_, _) => { baixando?.Cancel(); Preferencias.Content = null; previa.Dispose(); };
        Abrir(true);
    }

    (AparenciaAvatar visual, string jeito) Ler(Avatar avatar)
    {
        if (rascunhos.TryGetValue(avatar.Id, out var r)) return r;
        config.Perfis.TryGetValue(avatar.Id, out var perfil);
        return (Figurino.Conferir(perfil?.Aparencia, avatar.Id), perfil?.Personalidade ?? "Padrão");
    }

    static SolidColorBrush Tinta(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));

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
        Visivel(PainelAgentes, outra == Agentes);
#if !LINUX
        Rolagem.VerticalAlignment = outra != null ? System.Windows.VerticalAlignment.Top : System.Windows.VerticalAlignment.Center;
        Rolagem.ScrollToTop();
#else
        Visivel(RolagemTrabalho, trabalho || outra == Agentes);
        RolagemTrabalho.ScrollToHome();
        if (outra == Agentes) PainelAgentes.MostrarLigacoes();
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
        Button[] paginas = [Avatar, Ajustes, Bugs, Notas, Agentes];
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

#endif

    bool PersistirAgentes()
    {
        if (!config.SalvarEm(RaizTeste ?? Config.Pasta)) return false;
        if (RaizTeste == null && LembrarTamanho)
        {
            Personalidade.De(config.Personalidade).Entregar(config.Agentes.Avaliar("Claude", Recurso.Daily) != Permissao.Bloquear);
            Ligacao.EntregarDaily(config.Agentes);
        }
        return true;
    }

    void SalvarRegras()
    {
        PainelAgentes.DataContext = null;
        PainelAgentes.DataContext = config.Agentes;
        if (!PersistirAgentes())
            throw new InvalidOperationException("Não foi possível salvar as permissões.");
    }

#if !LINUX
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
        config.Escolher(candidato.Id);
        config.Perfil.Conferir(candidato);
        config.Aparencia = escolha;
        config.Personalidade = (string)Jeito.SelectedItem!;
        Visivel(SeletorAvatar, listaAberta = false);
#if LINUX
        ((Opcoes)Preferencias.Content!).Atualizar(config);
#endif
        confirmar();
#if !LINUX
        NomeAtivo.Text = config.Atual.Nome;
#endif
        Status.Text = "Visual aplicado";
    }
}
