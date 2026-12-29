using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;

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
    }

    public void Ligar(Config config)
    {
        Listar(Personalidades, "personalidade", Personalidade.Todas.Select(p => p.Nome), config.Personalidade,
            nome => { config.Personalidade = nome; TrocouPersonalidade?.Invoke(); });
        Listar(Sons, "som", Aviso.Nomes, config.Som, nome => { config.Som = nome; TrocouAviso?.Invoke(); });
        Volume.Value = config.Volume;
        Quanto.Text = $"{config.Volume}%";
        Volume.ValueChanged += (_, e) =>
        {
            config.Volume = (int)Math.Round(e.NewValue);
            Quanto.Text = $"{config.Volume}%";
            assentar.Stop(); // o som só toca quando a barrinha para
            assentar.Start();
        };
        ComSistema.Content = Abertura.Sistema;
        Marcar(ComSistema, config.AbrirComWindows, sim => { config.AbrirComWindows = sim; TrocouAbertura?.Invoke(); });
        Marcar(ComClaude, config.AbrirComClaude, sim => { config.AbrirComClaude = sim; TrocouAbertura?.Invoke(); });
        Marcar(EmJogo, config.SilenciarEmJogo, sim => { config.SilenciarEmJogo = sim; TrocouJogo?.Invoke(); });
    }

    static void Marcar(CheckBox opcao, bool atual, Action<bool> trocar)
    {
        opcao.IsChecked = atual;
        opcao.Click += (_, _) => trocar(opcao.IsChecked == true);
    }

    static void Listar(UniformGrid onde, string grupo, IEnumerable<string> nomes, string atual, Action<string> escolher)
    {
        foreach (var nome in nomes)
        {
            var opcao = new RadioButton { Content = nome, GroupName = grupo, IsChecked = nome == atual, Classes = { "opcao" } };
            opcao.Click += (_, _) => escolher(nome);
            onde.Children.Add(opcao);
        }
    }
}
