using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Claudenete;

/// <summary>O menu dos 3 pontinhos. Escreve na configuração e avisa o que mudou.</summary>
public partial class Opcoes : UserControl
{
    readonly DispatcherTimer assentar = new() { Interval = TimeSpan.FromMilliseconds(250) };

    public event Action? TrocouPersonalidade, TrocouAviso, TrocouAbertura, TrocouJogo, TrocouAparecer, TrocouSozinha, TrocouDaily, PediuDaily;
    Config config = null!;

    public Opcoes()
    {
        InitializeComponent();
        assentar.Tick += (_, _) => { assentar.Stop(); TrocouAviso?.Invoke(); };
    }

    public void Ligar(Config config)
    {
        this.config = config;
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
        const string aparecer = "Aparecer", soBalao = "Só o balão";
        Listar(Avisos, "avisar", [aparecer, soBalao], config.AparecerNoAviso ? aparecer : soBalao,
            nome => { config.AparecerNoAviso = nome == aparecer; TrocouAparecer?.Invoke(); });
        ToolTip.SetTip(Avisos.Children[0], "Ela vem com o balão e depois volta para onde estava");
        ToolTip.SetTip(Avisos.Children[1], "Ela continua fora da tela");
        Marcar(Sozinha, config.MinimizarSozinha, sim => { config.MinimizarSozinha = sim; TrocouSozinha?.Invoke(); });
        Listar(Dailies, "daily", Daily.Modos, config.Daily, nome => { config.Daily = nome; MostrarHora(); TrocouDaily?.Invoke(); });
        string[] dicas = ["Não chama para a daily", "Lista suas conversas e commits, sem sair do computador", "O Claude escreve um texto curto. Gasta um pouco do seu limite"];
        foreach (var (opcao, dica) in Dailies.Children.Zip(dicas)) ToolTip.SetTip(opcao, dica);
        MostrarHora();
    }

    void MaisCedo(object? sender, RoutedEventArgs e) => MudarHora(-15);
    void MaisTarde(object? sender, RoutedEventArgs e) => MudarHora(15);
    void VerDaily(object? sender, RoutedEventArgs e) => PediuDaily?.Invoke();

    void MudarHora(int minutos)
    {
        config.DailyHora = Math.Clamp(config.DailyHora + minutos, 0, 24 * 60 - 15);
        config.DailyDia = ""; // com outro horário, ela pode chamar de novo hoje
        MostrarHora();
        TrocouDaily?.Invoke();
    }

    void MostrarHora()
    {
        Hora.Text = $"{config.DailyHora / 60:00}:{config.DailyHora % 60:00}";
        Horario.IsVisible = config.Daily != Daily.Desligada;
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
