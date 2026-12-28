using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace Claudenete;

/// <summary>O menu dos 3 pontinhos. Escreve na configuração e avisa o que mudou.</summary>
public partial class Opcoes : UserControl
{
    readonly DispatcherTimer assentar = new() { Interval = TimeSpan.FromMilliseconds(250) };

    public event Action? TrocouPersonalidade, TrocouAviso, TrocouAbertura, TrocouJogo;

    public Opcoes()
    {
        InitializeComponent();
        assentar.Tick += (_, _) => { assentar.Stop(); TrocouAviso?.Invoke(); };
        // Sem isto o clique e a roda passariam para ela, que arrastaria ou mudaria de tamanho.
        MouseLeftButtonDown += (_, e) => e.Handled = true;
        MouseWheel += (_, e) => e.Handled = true;
    }

    public void Ligar(Config config)
    {
        Listar(Personalidades, Personalidade.Todas.Select(p => p.Nome), config.Personalidade,
            nome => { config.Personalidade = nome; TrocouPersonalidade?.Invoke(); });
        Listar(Sons, Aviso.Nomes, config.Som, nome => { config.Som = nome; TrocouAviso?.Invoke(); });
        Volume.Value = config.Volume;
        Quanto.Text = $"{config.Volume}%";
        Volume.ValueChanged += (_, e) =>
        {
            config.Volume = (int)Math.Round(e.NewValue);
            Quanto.Text = $"{config.Volume}%";
            assentar.Stop(); // o som só toca quando a barrinha para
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

    void Listar(UniformGrid onde, IEnumerable<string> nomes, string atual, Action<string> escolher)
    {
        foreach (var nome in nomes)
        {
            var opcao = new RadioButton { Content = nome, IsChecked = nome == atual, Style = (Style)FindResource("Opcao") };
            opcao.Checked += (_, _) => escolher(nome);
            onde.Children.Add(opcao);
        }
    }
}
