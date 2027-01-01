using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Claudenete;

/// <summary>O balão de fala. É nosso porque cada área de trabalho mostra os avisos do seu jeito, ou nem mostra.</summary>
public partial class Balao : Window
{
    const int Margem = 24;

    readonly DispatcherTimer some = new() { Interval = TimeSpan.FromSeconds(10) };
    Window? dona;
    Action? abrir, dispensar;

    /// <summary>Fica até a pessoa ver, e por isso não segura os lembretes.</summary>
    internal bool Fixado => dispensar != null;

    public Balao()
    {
        InitializeComponent();
        some.Tick += (_, _) => Sumir();
        PointerReleased += (_, _) =>
        {
            var ir = abrir;
            Sumir();
            ir?.Invoke();
        };
        Fechar.Click += (_, _) => Sumir();
        SizeChanged += (_, _) => Encostar(); // o tamanho só fica certo depois que a janela aparece
    }

    /// <summary>A conversa que chamou aparece pequena, em cima da frase.</summary>
    public void Dizer(string texto, Window dona, string conversa = "", Action? clicar = null, Action? fechar = null)
    {
        (abrir, dispensar) = (clicar, fechar);
        Fechar.IsVisible = clicar != null;
        this.dona = dona;
        some.Stop();
        Texto.Text = texto;
        Conversa.Text = conversa;
        Conversa.IsVisible = conversa != "";
        Hide();
        Encostar();
        Show();
        Encostar();
        if (clicar == null) some.Start();
    }

    internal void Desfixar()
    {
        if (dispensar == null) return;
        dispensar = null;
        Sumir();
    }

    /// <summary>Chamado quando ela anda ou muda de tamanho.</summary>
    public void Acompanhar()
    {
        if (IsVisible) Encostar();
    }

    void Encostar()
    {
        if (dona is null) return;
        var comEla = dona.IsVisible && dona.WindowState != WindowState.Minimized;
        var ela = Tela.Onde(dona);
        var area = comEla ? Tela.AreaDe(this, ela) : Tela.AreaPreferida(this);
        var eu = Tela.Onde(this);
        var x = comEla ? ela.X + (ela.Width - eu.Width) / 2 : area.Right - eu.Width - Margem;
        var y = comEla ? ela.Y - eu.Height + ela.Height / 30 : area.Bottom - eu.Height - Margem;
        Position = new PixelPoint(Math.Clamp(x, area.X, Math.Max(area.X, area.Right - eu.Width)), Math.Clamp(y, area.Y, Math.Max(area.Y, area.Bottom - eu.Height)));
    }

    void Sumir()
    {
        some.Stop();
        var fechar = dispensar;
        abrir = dispensar = null;
        Hide();
        fechar?.Invoke();
    }
}
