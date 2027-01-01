using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;

namespace Claudenete;

public partial class Personagem
{
    internal Aprovacoes Fila { get; } = new();
    CancellationTokenSource? balanco;

    void LigarSino()
    {
        Fila.Avatar = this;
        Fila.Mudou += AtualizarSino;
        PositionChanged += (_, _) => Fila.Posicionar();
        SizeChanged += (_, _) => Fila.Posicionar();
        Closed += (_, _) => balanco?.Cancel();
    }

    void VerAprovacoes(object? sender, RoutedEventArgs e)
    {
        FecharOpcoes();
        Fila.Alternar();
    }

    void AtualizarSino(int total, bool chegou)
    {
        Sino.IsVisible = total > 0;
        Pendencias.Text = total > 99 ? "99+" : total.ToString();
        var quem = Fila.Quem;
        QuemPede.Text = quem.Length > 1 ? $"{quem[0]} +{quem.Length - 1}" : quem.FirstOrDefault();
        var dica = (total == 1 ? "1 aprovação pendente: " : $"{total} aprovações pendentes: ") + string.Join(", ", quem);
        ToolTip.SetTip(Sino, dica);
        AutomationProperties.SetName(Sino, dica);
        if (!chegou) return;
        balanco?.Cancel();
        balanco = new();
        Balancar(Pendulo, 24, 0);
        Balancar(Badalo, -21, 65);
    }

    void Balancar(Control parte, double amplitude, int atraso)
    {
        var movimento = new Animation { Duration = TimeSpan.FromMilliseconds(1700), Delay = TimeSpan.FromMilliseconds(atraso), Easing = new SineEaseInOut() };
        for (int i = 0; i < 9; i++)
            movimento.Children.Add(new KeyFrame
            {
                KeyTime = TimeSpan.FromMilliseconds(110 + i * 188),
                Setters = { new Setter(RotateTransform.AngleProperty, i == 8 ? 0d : amplitude * Math.Pow(-0.71, i)) }
            });
        _ = movimento.RunAsync(parte, balanco!.Token);
    }

    void LigarTeste(Central central)
    {
        central.FilaAprovacoes = Fila;
        central.PainelAgentes.Testar.IsVisible = true;
        central.PainelAgentes.Testar.Click += (_, _) =>
        {
            Show();
            WindowState = WindowState.Normal;
            _ = Fila.Pedir(new("Demonstração", "Exemplo local", true, "Teste do sininho",
                "Você pode aprovar ou recusar este exemplo. Nenhum registro será criado.", ""), CancellationToken.None, true);
        };
    }
}
