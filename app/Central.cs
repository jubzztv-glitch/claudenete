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
#endif
    public Central(Config config, Opcoes menu, Action confirmar, string? caminho = null)
    {
        InitializeComponent();
        previa = new Busto(caminho ?? System.IO.Path.Combine(AppContext.BaseDirectory, "busto.zip"));
        this.config = config;
        this.confirmar = confirmar;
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
        Atualizar();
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

    void Abrir(bool editar)
    {
        TituloPagina.Text = editar ? "Personagem" : "Preferências";
        Visivel(Editor, editar);
        Visivel(Preferencias, !editar);
        foreach (var b in new[] { Avatar, Ajustes })
        {
            bool ativa = (b == Avatar) == editar;
            b.Background = ativa ? new SolidColorBrush(Color.FromRgb(35, 71, 76)) : Brushes.Transparent;
            b.Foreground = ativa ? new SolidColorBrush(Color.FromRgb(255, 136, 75)) : Brushes.White;
        }
    }

    void Pagina(object? sender, RoutedEventArgs e) => Abrir(sender == Avatar);
    void Cancelar(object? sender, RoutedEventArgs e) => Close();
    void Aplicar(object? sender, RoutedEventArgs e)
    {
        config.Aparencia = escolha;
        config.Personalidade = Personalidade.Todas[Jeito.SelectedIndex].Nome;
        confirmar();
        Status.Text = "Visual aplicado";
    }
}
