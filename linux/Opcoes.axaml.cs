using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;

namespace Claudenete;

/// <summary>Preferências da central. Escreve na configuração e avisa o que mudou.</summary>
public partial class Opcoes : UserControl
{
    readonly DispatcherTimer assentar = new() { Interval = TimeSpan.FromMilliseconds(250) };

    public event Action? TrocouAviso, TrocouAbertura, TrocouJogo, TrocouPresenca;

    public Opcoes()
    {
        InitializeComponent();
        assentar.Tick += (_, _) => { assentar.Stop(); TrocouAviso?.Invoke(); };
    }

    bool carregando;
    public void Atualizar(Config config)
    {
        assentar.Stop();
        carregando = true;
        Sons.Children.Clear();
        Listar(Sons, "som", config.Atual.Sons, config.Som, nome => { config.Som = nome; TrocouAviso?.Invoke(); });
        Volume.Value = config.Volume;
        Quanto.Text = $"{config.Volume}%";
        carregando = false;
    }

    public void Ligar(Config config)
    {
        Atualizar(config);
        Volume.ValueChanged += (_, e) =>
        {
            if (carregando) return;
            config.Volume = (int)Math.Round(e.NewValue);
            Quanto.Text = $"{config.Volume}%";
            assentar.Stop(); // o som só toca quando a barrinha para
            assentar.Start();
        };
        Listar(Avisos, "presenca", ["Aparecer", "Só o balão"], config.AparecerNoAviso ? "Aparecer" : "Só o balão",
            nome => { config.AparecerNoAviso = nome == "Aparecer"; TrocouPresenca?.Invoke(); });
        Marcar(Sozinha, config.MinimizarSozinha, sim => { config.MinimizarSozinha = sim; TrocouPresenca?.Invoke(); });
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
