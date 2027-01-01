using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Claudenete;

/// <summary>Ela, flutuando sem moldura.</summary>
public partial class Personagem : Window
{
    const int Margem = 24, FolgaDoClique = 6;
    const double Menor = 205, Maior = 700, Proporcao = 976.0 / 1024; // no menor cabem os botões; a proporção é a do busto
    const string ComSom = "M4,9.5 L8,9.5 L13,5 L13,19 L8,14.5 L4,14.5 Z M16,9 Q18,12 16,15 M18.6,6.5 Q22.4,12 18.6,17.5",
        SemSom = "M4,9.5 L8,9.5 L13,5 L13,19 L8,14.5 L4,14.5 Z M16.5,9.5 L21.5,14.5 M21.5,9.5 L16.5,14.5";

    readonly Palco palco;
    readonly DispatcherTimer some = new() { Interval = TimeSpan.FromMilliseconds(700) };
    readonly DispatcherTimer acalma = new() { Interval = TimeSpan.FromSeconds(3) };
    readonly DispatcherTimer pensa = new() { Interval = TimeSpan.FromMilliseconds(400) };
    readonly Chacoalho chacoalho = new();
    readonly Config config;
    public Opcoes Menu { get; } = new();
    Central? central;
    Personalidade jeito = Personalidade.Todas[0];
    Momento momento = Momento.Ociosa;
    bool esticando, arrastando, andou, soFecha, mouseNela, mostrandoAviso;
    internal bool AVista => IsVisible && WindowState != WindowState.Minimized;
    internal bool EmUso => mouseNela || arrastando || esticando || TemJanelinha || Fila.IsVisible || Sino.IsVisible;
    internal event Action<string>? Foi;
    PixelPoint pegou, estava;
    int ponto;

    /// <summary>Fechar só esconde na bandeja, a não ser que o app esteja mesmo saindo.</summary>
    public bool PodeFechar { get; set; }
    public event Action? PediuSilencio;

    /// <summary>Não deu para abrir o projeto; vai o que dizer.</summary>
    public event Action<string>? NaoAbriu;

    /// <summary>As conversas que ela acompanha agora.</summary>
    public Func<List<Aberta>> Abertas { get; set; } = () => [];

    /// <summary>A conversa que chamou por último.</summary>
    public Func<string> QuemChamou { get; set; } = () => "";

    /// <summary>A mão dela encostou na tela, no toc-toc.</summary>
    public event Action? Bateu;


    public Personagem() : this(new Config()) { } // o Avalonia pede um sem nada

    public Personagem(Config config, string? busto = null)
    {
        this.config = config;
        palco = new(busto);
        InitializeComponent();
        Width = Math.Clamp(config.Largura, Menor, Maior);
        Height = Width * Proporcao;
        palco.Configurar(config);
        Cara.Source = palco.Tela;
        palco.Desenhou += Cara.InvalidateVisual;
        palco.Bateu += () => Bateu?.Invoke();
        PointerPressed += Pegar;
        PointerMoved += Arrastar;
        PointerMoved += (_, e) => mouseNela |= !NasJanelinhas(e);
        PointerExited += (_, _) => mouseNela = false;
        PointerReleased += (_, _) => Soltar();
        PointerCaptureLost += (_, _) => Soltar();
        PointerWheelChanged += Rodar;
        CriarBordas();
        PointerEntered += (_, _) => { some.Stop(); MostrarBotoes(true); };
        PointerExited += (_, _) => some.Start(); // a espera deixa cruzar o vão transparente até os botões
        some.Tick += (_, _) => { some.Stop(); if (!esticando && !TemJanelinha) MostrarBotoes(false); };
        acalma.Tick += (_, _) => { acalma.Stop(); TrocarCara(); };
        PositionChanged += (_, _) => { if (arrastando || esticando) FecharOpcoes(); };
        SizeChanged += (_, _) => FecharOpcoes();
        Deactivated += (_, _) => FecharOpcoes();
        foreach (var janelinha in new[] { JanelinhaProjetos, JanelinhaPainel })
            janelinha.Closed += (_, _) => { if (!IsPointerOver) some.Start(); };
        Projetos.Escolheu += AbrirProjeto;
        Projetos.PediuOutra += AbrirOutra;
        Conversas.Escolheu += IrPara;
        LigarSino();
        pensa.Tick += (_, _) => Pensar();
        Opened += (_, _) => Posicionar();
        Closed += (_, _) => { central?.Close(); palco.Dispose(); };
        MostrarSilencio(false);
    }

    bool TemJanelinha => JanelinhaProjetos.IsOpen || JanelinhaPainel.IsOpen;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs mudou)
    {
        base.OnPropertyChanged(mudou);
        if (mudou.Property != IsVisibleProperty && mudou.Property != WindowStateProperty) return;
        if (JanelinhaPainel is null) return; // ainda montando
        FecharOpcoes();
        mouseNela = false;
        if (!AVista) Fila.Hide();
        palco.Tocar(AVista); // escondida ou minimizada, ela para e não gasta nada
    }

    /// <summary>A sequência e a cara que estão na tela, para conferir de fora.</summary>
    public string NaTela => palco.Agora;

    public void Mostrar(Momento novo)
    {
        momento = novo;
        TrocarCara();
    }

    public void Vestir(Personalidade nova)
    {
        jeito = nova;
        TrocarCara();
    }

    /// <summary>Bate na tela por dentro. Falso se ela estiver escondida ou minimizada.</summary>
    public bool Bater() => palco.Bater();

    internal void ExibirAviso(bool sim)
    {
        mostrandoAviso = sim;
        TrocarCara();
    }

    void TrocarCara()
    {
        var sacudida = acalma.IsEnabled;
        var estado = mostrandoAviso && momento is Momento.Cochilando or Momento.Ociosa ? Momento.Pedido : momento;
        palco.Pedir(sacudida ? jeito.CaraDoChacoalho : jeito.Cara(estado), estado == Momento.Ociosa && !sacudida);
    }

    public void MostrarSilencio(bool sim)
    {
        Falante.Data = Geometry.Parse(sim ? SemSom : ComSom);
        var texto = sim ? "Voltar a avisar tudo" : "Silenciar (só avisa quando terminar)";
        ToolTip.SetTip(BotaoSilenciar, texto);
        AutomationProperties.SetName(BotaoSilenciar, texto);
    }

    void Posicionar()
    {
        if (config is { X: { } x, Y: { } y })
        {
            Position = new(x, y);
            if (Tela.Visivel(this, new(Position, Tela.Onde(this).Size))) return;
        }
        var area = Tela.AreaPreferida(this);
        var tamanho = Tela.Onde(this).Size;
        Position = new(area.Right - tamanho.Width - Margem, area.Bottom - tamanho.Height);
    }

    /// <summary>As oito partes da moldura que esticam. Lado: -1, 0 ou 1 na horizontal e na vertical.</summary>
    void CriarBordas()
    {
        const int grossura = 12, canto = 26;
        for (var ladoX = -1; ladoX <= 1; ladoX++)
        for (var ladoY = -1; ladoY <= 1; ladoY++)
        {
            if (ladoX == 0 && ladoY == 0) continue;
            var (x, y) = (ladoX, ladoY);
            var eCanto = x != 0 && y != 0;
            var borda = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
                Cursor = new((x, y) switch
                {
                    (-1, -1) => StandardCursorType.TopLeftCorner, (1, 1) => StandardCursorType.BottomRightCorner,
                    (1, -1) => StandardCursorType.TopRightCorner, (-1, 1) => StandardCursorType.BottomLeftCorner,
                    (0, _) => StandardCursorType.SizeNorthSouth, _ => StandardCursorType.SizeWestEast,
                }),
                HorizontalAlignment = x < 0 ? HorizontalAlignment.Left : x > 0 ? HorizontalAlignment.Right : HorizontalAlignment.Stretch,
                VerticalAlignment = y < 0 ? VerticalAlignment.Top : y > 0 ? VerticalAlignment.Bottom : VerticalAlignment.Stretch,
                Width = eCanto ? canto : x != 0 ? grossura : double.NaN,
                Height = eCanto ? canto : y != 0 ? grossura : double.NaN,
                Margin = eCanto ? default : x != 0 ? new Thickness(0, canto, 0, canto) : new Thickness(canto, 0, canto, 0),
            };
            // Conta a partir de onde ele pegou, porque a borda anda junto com o mouse.
            var (puxando, mouse, inicio) = (false, default(PixelPoint), default(PixelRect));
            borda.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(borda).Properties.IsLeftButtonPressed) return;
                (puxando, esticando, mouse, inicio) = (true, true, this.PointToScreen(e.GetPosition(this)), Tela.Onde(this));
                e.Pointer.Capture(borda);
                e.Handled = true;
            };
            borda.PointerMoved += (_, e) =>
            {
                if (!puxando) return;
                var agora = Tela.Mouse();
                var puxou = (x * (agora.X - mouse.X) + y * (agora.Y - mouse.Y) / Proporcao) / (eCanto ? 2 : 1);
                Redimensionar(inicio, inicio.Width + puxou, x, y);
                e.Handled = true;
            };
            void Largar()
            {
                if (!puxando) return;
                (puxando, esticando) = (false, false);
                Lembrar();
                if (!IsPointerOver) some.Start();
            }
            borda.PointerReleased += (_, e) => { Largar(); e.Handled = true; };
            borda.PointerCaptureLost += (_, _) => Largar();
            Moldura.Children.Add(borda);
        }
    }

    /// <summary>O lado oposto ao puxado fica parado e a proporção é sempre a mesma, então nunca distorce.</summary>
    void Redimensionar(PixelRect de, double desejada, int ladoX, int ladoY)
    {
        var escala = RenderScaling;
        var teto = Math.Max(Menor * escala, Math.Min(Maior * escala, Tela.AreaDe(this, de).Height / Proporcao));
        var largura = (int)Math.Round(Math.Clamp(desejada, Menor * escala, teto));
        var altura = (int)Math.Round(largura * Proporcao);
        var x = ladoX > 0 ? de.X : ladoX < 0 ? de.Right - largura : de.X + (de.Width - largura) / 2;
        var y = ladoY > 0 ? de.Y : de.Bottom - altura;
        (Width, Height) = (largura / escala, altura / escala);
        Position = new(x, y);
        config.Largura = largura / escala;
    }

    /// <summary>O que acontece nas janelinhas também passa por aqui, mas não é com ela.</summary>
    bool NasJanelinhas(RoutedEventArgs e) => e.Source is Visual onde && GetTopLevel(onde) != this;

    void Rodar(object? sender, PointerWheelEventArgs e)
    {
        if (NasJanelinhas(e)) return;
        var onde = Tela.Onde(this);
        Redimensionar(onde, onde.Width * Math.Pow(1.08, e.Delta.Y), 0, 0);
        Lembrar();
    }

    void Pegar(object? sender, PointerPressedEventArgs e)
    {
        if (NasJanelinhas(e) || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        soFecha = TemJanelinha;
        FecharOpcoes();
        // O ponto do clique, e não o de agora: num puxão rápido, o mouse já andou quando o clique chega aqui.
        (pegou, estava) = (this.PointToScreen(e.GetPosition(this)), Position);
        chacoalho.Pegar(pegou.X, pegou.Y);
        (arrastando, andou) = (true, false);
        e.Pointer.Capture(this);
    }

    void Arrastar(object? sender, PointerEventArgs e)
    {
        if (!arrastando) return;
        var mouse = Tela.Mouse();
        // A mão treme um pouco no clique: só conta como arrastar depois de alguns pixels.
        andou |= Math.Max(Math.Abs(mouse.X - pegou.X), Math.Abs(mouse.Y - pegou.Y)) > FolgaDoClique;
        if (andou) Position = estava + (mouse - pegou);
        if (!chacoalho.Mover(mouse.X, mouse.Y, DateTime.UtcNow)) return;
        // A cara de chacoalhada dura até 3 segundos depois da última sacudida.
        acalma.Stop();
        acalma.Start();
        TrocarCara();
    }

    void Soltar()
    {
        if (!arrastando) return;
        arrastando = false;
        if (andou) Lembrar();
        else if (!soFecha) IrParaQuemChamou();
    }

    /// <summary>Um clique nela, sem arrastar. Se a que chamou já fechou, vale a mais urgente.</summary>
    void IrParaQuemChamou()
    {
        var sessoes = Sessao.Ler();
        var abertas = Abertas().Where(a => !Sessao.Acabou(a, sessoes)).ToList();
        if ((abertas.Find(a => a.Sessao == QuemChamou()) ?? abertas.FirstOrDefault()) is { } aberta) IrPara(aberta);
        else NaoAbriu?.Invoke("Nenhuma conversa aberta por enquanto.");
    }

    void Lembrar()
    {
        (config.X, config.Y) = (Position.X, Position.Y);
        config.Salvar();
    }

    void MostrarBotoes(bool sim)
    {
        foreach (var parte in new Control[] { Botoes, Moldura }) (parte.IsHitTestVisible, parte.Opacity) = (sim, sim ? 1 : 0);
    }

    public event Action? VisualAplicado;

    /// <summary>Falso se há uma edição por salvar: a Central vem para a frente com o aviso.</summary>
    internal bool FecharCentral()
    {
        central?.Close();
        if (central == null) return true;
        if (central.WindowState == WindowState.Minimized) central.WindowState = WindowState.Normal;
        central.Activate();
        return false;
    }

    internal void AbrirAgenda(Registro item)
    {
        AbrirCentral();
        central?.VerAgenda(item);
    }

    void AlternarOpcoes(object? sender, RoutedEventArgs e) => AbrirCentral();

    void AbrirCentral()
    {
        FecharOpcoes();
        if (central != null)
        {
            central.WindowState = WindowState.Normal;
            central.Activate();
            return;
        }
        central = new Central(config, Menu, () =>
        {
            palco.Configurar(config);
            VisualAplicado?.Invoke();
        }, palco.Caminho) { PersonagemAtivo = palco.Tela };
        palco.Desenhou += central.AoVivo.InvalidateVisual;
        central.Closed += (_, _) => palco.Desenhou -= central!.AoVivo.InvalidateVisual;
        LigarTeste(central);
        central.Closed += (_, _) => central = null;
        central.Show();
    }

    async void AlternarProjetos(object? sender, RoutedEventArgs e)
    {
        var abrir = !JanelinhaProjetos.IsOpen;
        FecharOpcoes();
        if (!abrir) return;
        var lembradas = config.Pastas.ToArray();
        var (destinos, projetos) = await Task.Run(() => (Destino.Achar(), Projeto.Juntar(Projeto.Listar().Concat(Agentes.Projetos()), lembradas)));
        foreach (var p in projetos) config.Pastas[p.Pasta] = p.Quando;
        config.Salvar();
        if (!IsVisible || JanelinhaPainel.IsOpen) return; // ele já foi fazer outra coisa
        Projetos.Encher(destinos, projetos, config);
        JanelinhaProjetos.IsOpen = true;
    }

    void AbrirProjeto(Destino destino, string pasta)
    {
        FecharOpcoes();
        try
        {
            destino.Abrir(pasta);
            (config.AbrirEm, config.AbrirCom) = (destino.Nome, destino.Agente);
            if (Projeto.Arrumar(pasta) is { } arrumada) config.Pastas[arrumada] = DateTime.UtcNow;
            config.Salvar();
        }
        catch (Exception erro) when (erro is Win32Exception or InvalidOperationException or IOException)
        {
            NaoAbriu?.Invoke($"Não consegui abrir no {destino.Nome}: {erro.Message}");
        }
    }

    /// <summary>Uma pasta que ainda não está na lista.</summary>
    async void AbrirOutra(string? vizinhanca)
    {
        FecharOpcoes();
        try
        {
            var escolhidas = await StorageProvider.OpenFolderPickerAsync(new()
            {
                Title = "Escolha a pasta para abrir",
                SuggestedStartLocation = vizinhanca is null ? null : await StorageProvider.TryGetFolderFromPathAsync(vizinhanca),
            });
            if (escolhidas.FirstOrDefault()?.TryGetLocalPath() is { } pasta && Projetos.Perguntar(pasta)) JanelinhaProjetos.IsOpen = true;
        }
        catch (Exception erro) // cada área de trabalho tem a sua janela de pasta, e o erro muda com ela
        {
            NaoAbriu?.Invoke($"Não consegui abrir a janela de escolher pasta: {erro.Message}");
        }
    }

    /// <summary>O balãozinho ao lado da cabeça: aparece enquanto há trabalho, com a conta quando é mais de um.</summary>
    public void Ocupar(int quantas, bool espera)
    {
        if (JanelinhaPainel.IsOpen) EncherPainel();
        Pensamento.IsVisible = quantas > 0 || JanelinhaPainel.IsOpen; // a lista aberta não pode perder o apoio
        Conta.IsVisible = quantas > 1;
        Quantas.Text = $"{quantas}";
        Pergunta.IsVisible = espera;
        Pontos.IsVisible = !espera;
        AutomationProperties.SetName(Pensamento, $"Ver as conversas: {quantas} em andamento");
        pensa.IsEnabled = quantas > 0 && !espera && IsVisible && WindowState != WindowState.Minimized;
    }

    /// <summary>Os três pontos se revezam.</summary>
    void Pensar()
    {
        ponto = (ponto + 1) % Pontos.Children.Count;
        for (var i = 0; i < Pontos.Children.Count; i++) Pontos.Children[i].Opacity = i == ponto ? 1 : 0.35;
    }

    void AlternarPainel(object? sender, RoutedEventArgs e)
    {
        var abrir = !JanelinhaPainel.IsOpen;
        FecharOpcoes();
        if (!abrir) return;
        EncherPainel();
        JanelinhaPainel.IsOpen = true;
    }

    void EncherPainel() => Conversas.Encher(Abertas(), Sessao.Ler(), DateTime.UtcNow);

    internal void IrParaConversa(string sessao)
    {
        if (Abertas().Find(a => a.Sessao == sessao) is { } aberta && !Sessao.Acabou(aberta, Sessao.Ler())) IrPara(aberta);
        else NaoAbriu?.Invoke("Essa conversa já fechou.");
    }

    void IrPara(Aberta aberta)
    {
        FecharOpcoes();
        Foi?.Invoke(aberta.Sessao);
        try
        {
            if (!Sessao.Mostrar(aberta)) NaoAbriu?.Invoke($"Não achei a janela de {aberta.Projeto}.");
        }
        catch (Exception erro) when (erro is Win32Exception or InvalidOperationException or IOException)
        {
            NaoAbriu?.Invoke($"Não consegui abrir {aberta.Projeto}: {erro.Message}");
        }
    }

    void FecharOpcoes() => JanelinhaProjetos.IsOpen = JanelinhaPainel.IsOpen = false;

    void Silenciar(object? sender, RoutedEventArgs e) => PediuSilencio?.Invoke();
    void Minimizar(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Esconder(object? sender, RoutedEventArgs e) => Hide();

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        // No Linux, o desligamento chega como ApplicationShutdown; cancelar aqui impediria o computador de desligar.
        if (PodeFechar || e.CloseReason is WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown) return;
        e.Cancel = true;
        Dispatcher.UIThread.Post(Hide);
    }
}
