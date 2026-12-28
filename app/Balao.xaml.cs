using System.Windows;
using System.Windows.Threading;

namespace Claudenete;

/// <summary>O balão de fala. É nosso porque o Windows pode esconder os dele durante o jogo.</summary>
public partial class Balao : Window
{
    const int Margem = 24;

    readonly DispatcherTimer some = new() { Interval = TimeSpan.FromSeconds(10) };

    public Balao()
    {
        InitializeComponent();
        Tela.NuncaAtivar(this);
        some.Tick += (_, _) => Sumir();
        MouseLeftButtonDown += (_, _) => Sumir();
    }

    /// <summary>A conversa que chamou aparece pequena, em cima da frase.</summary>
    public void Dizer(string texto, Window dona, string conversa = "")
    {
        some.Stop();
        Texto.Text = texto;
        Conversa.Text = conversa;
        Conversa.Visibility = conversa == "" ? Visibility.Collapsed : Visibility.Visible;
        Hide();
        Show();
        UpdateLayout();
        Posicionar(dona);
        some.Start();
    }

    /// <summary>Chamado quando ela anda ou muda de tamanho.</summary>
    public void Acompanhar(Window dona)
    {
        if (IsVisible) Posicionar(dona);
    }

    void Posicionar(Window dona)
    {
        var antes = Tela.Onde(this).Size;
        Encostar(dona);
        // Ao entrar num monitor de outra escala ele muda de tamanho, e a conta precisa ser refeita.
        if (Tela.Onde(this).Size != antes) Encostar(dona);
    }

    void Encostar(Window dona)
    {
        var comEla = dona.IsVisible && dona.WindowState != WindowState.Minimized;
        var ela = Tela.Onde(dona);
        var area = comEla ? Tela.AreaDe(ela) : Tela.AreaPreferida();
        var eu = Tela.Onde(this).Size;
        var x = comEla ? ela.X + (ela.Width - eu.Width) / 2 : area.Right - eu.Width - Margem;
        var y = comEla ? ela.Y - eu.Height + ela.Height / 30 : area.Bottom - eu.Height - Margem;
        Tela.Mover(this, Math.Clamp(x, area.X, area.Right - eu.Width), Math.Clamp(y, area.Y, area.Bottom - eu.Height));
    }

    void Sumir()
    {
        some.Stop();
        Hide();
    }
}
