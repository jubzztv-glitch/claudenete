using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace Claudenete;

/// <summary>Preferências da central. Escreve na configuração e avisa o que mudou.</summary>
public partial class Opcoes : UserControl
{
    readonly DispatcherTimer assentar = new() { Interval = TimeSpan.FromMilliseconds(250) };

    readonly DispatcherTimer animar = new(DispatcherPriority.Render);
    readonly Aviso amostra = new();
    readonly ObservableCollection<string> pastas = [];
    Config config = null!;
    Busto? previa;
    Atuacao atuacao = new();
    bool carregando;
    int consulta;
    internal string? Pasta => Escopo.SelectedIndex > 0 ? (string)Escopo.SelectedItem : null;

    public event Action? TrocouAviso, TrocouAbertura, TrocouJogo;

    public Opcoes()
    {
        InitializeComponent();
        assentar.Tick += (_, _) => { GravarVolume(); Ouvir(); };
        animar.Tick += (_, _) => Desenhar();
        Escopo.SelectionChanged += (_, _) =>
        {
            if (carregando) return;
            GravarVolume();
            Carregar();
        };
    }

    public void Ligar(Config config)
    {
        this.config = config;
        Nome.Text = config.Atual.Nome;
        pastas.Add("Todos os projetos");
        foreach (var pasta in config.Perfil.Projetos.Keys) pastas.Add(pasta);
        Escopo.ItemsSource = pastas;
        Escopo.SelectedIndex = 0;
        Volume.ValueChanged += (_, _) =>
        {
            if (carregando) return;
            var valor = (int)Math.Round(Volume.Value);
            Quanto.Text = $"{valor}%";
            config.Perfil.Definir(Pasta, config.Perfil.AvisoPara(Pasta) with { Volume = valor });
            IndicarOrigem();
            assentar.Stop();
            assentar.Start();
        };
        Marcar(ComWindows, config.AbrirComWindows, sim => { config.AbrirComWindows = sim; TrocouAbertura?.Invoke(); });
        Marcar(ComClaude, config.AbrirComClaude, sim => { config.AbrirComClaude = sim; TrocouAbertura?.Invoke(); });
        Marcar(EmJogo, config.SilenciarEmJogo, sim => { config.SilenciarEmJogo = sim; TrocouJogo?.Invoke(); });
    }

    static void Marcar(CheckBox opcao, bool atual, Action<bool> trocar)
    {
        opcao.IsChecked = atual;
        opcao.Click += (_, _) => trocar(opcao.IsChecked == true);
    }

    internal async void Mostrar(Busto busto)
    {
        if (Nome.Text != config.Atual.Nome)
        {
            carregando = true;
            Nome.Text = config.Atual.Nome;
            pastas.Clear();
            pastas.Add("Todos os projetos");
            foreach (var pasta in config.Perfil.Projetos.Keys) pastas.Add(pasta);
            Escopo.SelectedIndex = 0;
            carregando = false;
        }
        previa = busto;
        previa.Personagem = config.Atual.Id;
        previa.Aparencia = config.Aparencia;
        Retrato.Source = previa.Tela;
        animar.Interval = previa.Passo;
        Carregar();
        animar.Start();

        int vez = ++consulta;
        var lembradas = config.Pastas.ToArray();
        var encontradas = await Task.Run(() => Projeto.Juntar(Projeto.Listar(), lembradas));
        await Dispatcher.InvokeAsync(() =>
        {
            if (vez != consulta) return;
            foreach (var p in encontradas)
                if (!pastas.Contains(p.Pasta, StringComparer.OrdinalIgnoreCase)) pastas.Add(p.Pasta);
        });
    }

    internal void Parar()
    {
        consulta++;
        GravarVolume();
        animar.Stop();
        Retrato.Source = null;
        previa = null;
    }

    void GravarVolume()
    {
        if (!assentar.IsEnabled) return;
        assentar.Stop();
        TrocouAviso?.Invoke();
    }

    void EscolherPasta(object sender, RoutedEventArgs e)
    {
        var dialogo = new Microsoft.Win32.OpenFolderDialog { Title = "Escolher pasta do projeto" };
        if (dialogo.ShowDialog(Window.GetWindow(this)) != true) return;
        if (Projeto.Arrumar(dialogo.FolderName) is not { } pasta)
        {
            MessageBox.Show(Window.GetWindow(this), "Escolha uma pasta local de projeto dentro de uma unidade.");
            return;
        }
        GravarVolume();
        var conhecida = pastas.FirstOrDefault(p => p.Equals(pasta, StringComparison.OrdinalIgnoreCase));
        if (conhecida == null) pastas.Add(pasta);
        Escopo.SelectedItem = conhecida ?? pasta;
    }

    void Restaurar(object sender, RoutedEventArgs e)
    {
        assentar.Stop();
        if (Pasta == null || !config.Perfil.Projetos.Remove(Pasta)) return;
        TrocouAviso?.Invoke();
        Carregar();
    }

    /// <summary>A lista guarda caminhos, que são a chave do aviso. O apelido só aparece na frente.</summary>
    internal void Nomear(Dictionary<string, string> apelidos)
    {
        var texto = new FrameworkElementFactory(typeof(TextBlock));
        texto.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        texto.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding { Converter = new ComApelido(apelidos) });
        Escopo.ItemTemplate = new DataTemplate { VisualTree = texto };
        // O texto do seletor fechado só é refeito quando a seleção muda.
        bool antes = carregando;
        int escolhida = Escopo.SelectedIndex;
        carregando = true;
        Escopo.SelectedIndex = -1;
        Escopo.SelectedIndex = escolhida;
        carregando = antes;
    }

    sealed class ComApelido(Dictionary<string, string> apelidos) : System.Windows.Data.IValueConverter
    {
        public object Convert(object valor, Type tipo, object parametro, System.Globalization.CultureInfo cultura) =>
            valor is string pasta && apelidos.TryGetValue(pasta, out var nome) ? $"{nome}  ·  {pasta}" : valor;
        public object ConvertBack(object valor, Type tipo, object parametro, System.Globalization.CultureInfo cultura) => throw new NotSupportedException();
    }

    void IndicarOrigem()
    {
        Lapis.Visibility = Pasta != null ? Visibility.Visible : Visibility.Collapsed;
        bool local = Pasta != null && config.Perfil.Projetos.ContainsKey(Pasta);
        Padrao.Visibility = local ? Visibility.Visible : Visibility.Collapsed;
        Origem.Text = Pasta == null ? "Padrão para projetos sem ajustes próprios."
            : local ? "Som e volume personalizados para este projeto." : "Este projeto usa o padrão do personagem.";
    }

    void Carregar()
    {
        carregando = true;
        var ajuste = config.Perfil.AvisoPara(Pasta);
        Volume.Value = ajuste.Volume;
        Quanto.Text = $"{ajuste.Volume}%";
        IndicarOrigem();
        Sons.Children.Clear();
        foreach (var nome in config.Atual.Sons)
        {
            var opcao = new RadioButton
            {
                Content = nome, IsChecked = nome == ajuste.Som, Style = (Style)FindResource("Opcao"),
                Focusable = true, ToolTip = $"Ouvir {nome}"
            };
            opcao.Click += (_, _) =>
            {
                if (config.Perfil.AvisoPara(Pasta).Som != nome)
                {
                    assentar.Stop();
                    config.Perfil.Definir(Pasta, new(nome, (int)Volume.Value));
                    IndicarOrigem();
                    TrocouAviso?.Invoke();
                }
                Ouvir();
            };
            Sons.Children.Add(opcao);
        }
        carregando = false;
        atuacao = new();
        Desenhar();
    }

    void Ouvir()
    {
        var ajuste = config.Perfil.AvisoPara(Pasta);
        amostra.Escolher(ajuste.Som, ajuste.Volume);
        atuacao = new();
        if (ajuste.Som == config.Atual.SomDaBatida) atuacao.Bater();
        else amostra.Tocar();
    }

    void Desenhar()
    {
        if (previa == null || Window.GetWindow(this)?.WindowState == WindowState.Minimized) return;
        previa.Desenhar(atuacao.Passar(DateTime.UtcNow));
        if (atuacao.Bateu) amostra.Tocar();
    }
}
