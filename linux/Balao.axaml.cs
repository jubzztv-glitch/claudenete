using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Claudenete;

/// <summary>O balão de fala. É nosso porque cada área de trabalho mostra os avisos do seu jeito, ou nem mostra.</summary>
public partial class Balao : Window
{
    const int Margem = 24;
    static readonly TimeSpan Pouco = TimeSpan.FromSeconds(10), Muito = TimeSpan.FromMinutes(10);

    readonly DispatcherTimer some = new() { Interval = Pouco };
    Window? dona;
    Action? aoClicar, aoFechar; // aoFechar: só do recado, que fica até a pessoa ver
    (string Texto, Action Acao, Action Respondido, DateTime Ate)? convite; // o que espera pela pessoa; um aviso pode passar na frente

    public Balao()
    {
        InitializeComponent();
        some.Tick += (_, _) => Sumir();
        // Ao soltar: sumindo já no aperto, o clique ficaria preso nele, e o próximo, em outra janela, se perderia.
        PointerReleased += (_, _) => { var acao = aoClicar; Sumir(); acao?.Invoke(); };
        Fechar.Click += (_, _) => Sumir();
        SizeChanged += (_, _) => Encostar(); // o tamanho só fica certo depois que a janela aparece
    }

    /// <summary>A conversa que chamou aparece pequena, em cima da frase.</summary>
    public void Dizer(string texto, Window dona, string conversa = "")
    {
        this.dona = dona;
        Por(texto, conversa, null, Pouco);
    }

    /// <summary>Fica até a pessoa abrir ou fechar, por alguns minutos. Se um aviso passar na frente, volta depois dele.
    /// Respondido: a pessoa abriu, fechou ou deixou o tempo passar.</summary>
    public void Convidar(string texto, Window dona, Action acao, Action respondido)
    {
        this.dona = dona;
        convite = (texto, acao, respondido, DateTime.UtcNow + Muito);
        Por(texto, "", acao, Muito);
    }

    /// <summary>Fica até a pessoa clicar ou fechar, sem hora para sumir. Fechou vem antes da ação, e pode pôr o próximo recado no lugar.</summary>
    public void Fixar(string texto, Window dona, string conversa, Action acao, Action fechou)
    {
        this.dona = dona;
        Por(texto, conversa, acao, null, fechou);
    }

    public bool Fixo => IsVisible && aoFechar is not null;

    /// <summary>O recado já não vale: a pessoa respondeu.</summary>
    public void Desfixar()
    {
        if (!Fixo) return;
        aoFechar = aoClicar = null;
        Sumir();
    }

    /// <summary>A pessoa já foi ver por outro caminho.</summary>
    public void Desconvidar()
    {
        if (aoClicar is not null && !Fixo) Sumir();
        else Responder();
    }

    void Responder()
    {
        var respondido = convite?.Respondido;
        convite = null;
        respondido?.Invoke();
    }

    void Por(string texto, string conversa, Action? acao, TimeSpan? quanto, Action? fechou = null)
    {
        (aoClicar, aoFechar) = (acao, fechou);
        some.Stop();
        if (quanto is { } tempo) some.Interval = tempo;
        Fechar.IsVisible = acao is not null;
        Texto.Text = texto;
        Conversa.Text = conversa;
        Conversa.IsVisible = conversa != "";
        Hide();
        Encostar();
        Show();
        Encostar();
        if (quanto is not null) some.Start();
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
        Hide();
        var fechou = aoFechar;
        var eraConvite = aoClicar is not null && fechou is null;
        aoClicar = aoFechar = null;
        fechou?.Invoke();
        if (IsVisible) return; // entrou outro recado no lugar
        if (!eraConvite && convite is { } c && c.Ate - DateTime.UtcNow is { Ticks: > 0 } resta) Por(c.Texto, "", c.Acao, resta);
        else Responder();
    }
}
