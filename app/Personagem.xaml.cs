using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Claudenete;

/// <summary>Ela, flutuando sem moldura.</summary>
public partial class Personagem : Window
{
    const int Margem = 24, FolgaDoClique = 6;
    const double Menor = 205, Maior = 700, Proporcao = 976.0 / 1024; // no menor cabem os botões; a proporção é a do busto

    readonly Palco palco;
    readonly DispatcherTimer some = new() { Interval = TimeSpan.FromMilliseconds(700) };
    readonly DispatcherTimer acalma = new() { Interval = TimeSpan.FromSeconds(3) };
    readonly DispatcherTimer pensa = new() { Interval = TimeSpan.FromMilliseconds(400) };
    readonly Chacoalho chacoalho = new();
    readonly Config config;
    public Opcoes Menu { get; } = new();
    Central? central;
    internal Aprovacoes Fila { get; } = new();
    internal event Action? TocouSino;
    Personalidade jeito = Personalidade.Todas[0];
    Momento momento = Momento.Ociosa;
    bool esticando, arrastando, andou;
    System.Drawing.Point pegou;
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

    public Personagem(Config config)
    {
        this.config = config;
        palco = new();
        InitializeComponent();
        Loaded += (_, _) => Fila.Owner = this;
        LocationChanged += (_, _) => Fila.Posicionar();
        SizeChanged += (_, _) => Fila.Posicionar();
        IsVisibleChanged += (_, _) => { if (!IsVisible) Fila.Hide(); };
        Fila.Mudou += AtualizarSino;
        Width = Math.Clamp(config.Largura, Menor, Maior);
        Height = Width * Proporcao;
        palco.Configurar(config);
        Cara.Source = palco.Tela;
        JanelinhaProjetos.CustomPopupPlacementCallback = (tamanho, _, _) =>
        {
            var avatar = Tela.Onde(this);
            var r = Tela.AoLado(avatar, Tela.AreaDe(avatar), (int)Math.Ceiling(tamanho.Width),
                (int)Math.Ceiling(tamanho.Height), (int)Math.Round(10 * avatar.Width / ActualWidth));
            var origem = Cara.PointToScreen(new Point());
            return [new CustomPopupPlacement(new Point(r.X - origem.X, r.Y - origem.Y), PopupPrimaryAxis.None)];
        };
        palco.Bateu += () => Bateu?.Invoke();
        MouseLeftButtonDown += Arrastar;
        MouseWheel += Rodar;
        CriarBordas();
        MouseEnter += (_, _) => { some.Stop(); MostrarBotoes(true); };
        MouseLeave += (_, _) => some.Start(); // a espera deixa cruzar o vão transparente até os botões
        some.Tick += (_, _) => { some.Stop(); if (!esticando && !JanelinhaProjetos.IsOpen && !JanelinhaPainel.IsOpen) MostrarBotoes(false); };
        acalma.Tick += (_, _) => { acalma.Stop(); TrocarCara(); };
        LocationChanged += (_, _) => { FecharOpcoes(); Sentir(); };
        SizeChanged += (_, _) => FecharOpcoes();
        Deactivated += (_, _) => FecharOpcoes();
        foreach (var janelinha in new[] { JanelinhaProjetos, JanelinhaPainel })
            janelinha.Closed += (_, _) => { if (!IsMouseOver) some.Start(); };
        Projetos.Escolheu += AbrirProjeto;
        Projetos.PediuOutra += AbrirOutra;
        Conversas.Escolheu += IrPara;
        pensa.Tick += (_, _) => Pensar();
        IsVisibleChanged += (_, _) => { FecharOpcoes(); if (IsVisible) Posicionar(); Atuar(); };
        StateChanged += (_, _) => Atuar();
        Closed += (_, _) => { central?.Close(); palco.Dispose(); };
    }

    /// <summary>A sequência e a cara que estão na tela, para conferir de fora.</summary>
    public string NaTela => palco.Agora;

    void VerAprovacoes(object sender, RoutedEventArgs e)
    {
        FecharOpcoes();
        Fila.Alternar();
    }

    void AtualizarSino(int total, bool chegou)
    {
        Sino.Visibility = total == 0 ? Visibility.Collapsed : Visibility.Visible;
        Pendencias.Text = total > 99 ? "99+" : total.ToString();
        var quem = Fila.Quem;
        QuemPede.Text = quem.Length > 1 ? $"{quem[0]} +{quem.Length - 1}" : quem.FirstOrDefault();
        Sino.ToolTip = (total == 1 ? "1 aprovação pendente: " : $"{total} aprovações pendentes: ") + string.Join(", ", quem);
        AutomationProperties.SetName(Sino, Sino.ToolTip.ToString());
        if (!chegou) return;
        static void Balancar(System.Windows.Media.RotateTransform parte, double amplitude, int atraso)
        {
            var movimento = new DoubleAnimationUsingKeyFrames();
            for (int i = 0; i < 9; i++)
                movimento.KeyFrames.Add(new SplineDoubleKeyFrame(i == 8 ? 0 : amplitude * Math.Pow(-0.71, i),
                    TimeSpan.FromMilliseconds(atraso + 110 + i * 188), new KeySpline(.42, 0, .58, 1)));
            parte.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, movimento);
        }
        Balancar(Pendulo, 24, 0);
        Balancar(Badalo, -21, 65);
        TocouSino?.Invoke();
    }

    /// <summary>A boca passa a seguir esta voz.</summary>
    public void Falar(Voz voz) => palco.Voz = voz.Colher;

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

    bool mostrandoAviso;
    internal void ExibirAviso(bool exibir)
    {
        mostrandoAviso = exibir;
        TrocarCara();
    }

    void TrocarCara()
    {
        var sacudida = acalma.IsEnabled;
        var estado = mostrandoAviso && momento is Momento.Cochilando or Momento.Ociosa ? Momento.Pedido : momento;
        palco.Pedir(sacudida ? jeito.CaraDoChacoalho : jeito.Cara(estado), estado == Momento.Ociosa && !sacudida);
    }

    /// <summary>Escondida ou minimizada, ela para e não gasta nada.</summary>
    void Atuar() => palco.Tocar(IsVisible && WindowState != WindowState.Minimized);

    public void MostrarSilencio(bool sim)
    {
        BotaoSilenciar.Content = sim ? "\uE74F" : "\uE767";
        var texto = sim ? "Voltar a avisar tudo" : "Silenciar (só avisa quando terminar)";
        BotaoSilenciar.ToolTip = texto;
        AutomationProperties.SetName(BotaoSilenciar, texto);
    }

    void Posicionar()
    {
        if (config is { X: { } x, Y: { } y }) Tela.Mover(this, x, y);
        if (config.X is not null && Tela.Visivel(Tela.Onde(this))) return;
        var area = Tela.AreaPreferida();
        Tela.Mover(this, area.X, area.Y); // entra no monitor antes de medir: a escala dele muda o tamanho
        var tamanho = Tela.Onde(this).Size;
        Tela.Mover(this, area.Right - tamanho.Width - Margem, area.Bottom - tamanho.Height);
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
            var borda = new Thumb
            {
                Style = (Style)FindResource("Borda"),
                Cursor = eCanto ? (x == y ? Cursors.SizeNWSE : Cursors.SizeNESW) : x != 0 ? Cursors.SizeWE : Cursors.SizeNS,
                HorizontalAlignment = x < 0 ? HorizontalAlignment.Left : x > 0 ? HorizontalAlignment.Right : HorizontalAlignment.Stretch,
                VerticalAlignment = y < 0 ? VerticalAlignment.Top : y > 0 ? VerticalAlignment.Bottom : VerticalAlignment.Stretch,
                Width = eCanto ? canto : x != 0 ? grossura : double.NaN,
                Height = eCanto ? canto : y != 0 ? grossura : double.NaN,
                Margin = eCanto ? default : x != 0 ? new Thickness(0, canto, 0, canto) : new Thickness(canto, 0, canto, 0),
            };
            // Conta a partir de onde ele pegou, porque a borda anda junto com o mouse.
            var (mouse, inicio) = (default(System.Drawing.Point), default(System.Drawing.Rectangle));
            borda.DragStarted += (_, _) => (esticando, mouse, inicio) = (true, System.Windows.Forms.Cursor.Position, Tela.Onde(this));
            borda.DragDelta += (_, _) =>
            {
                var agora = System.Windows.Forms.Cursor.Position;
                var andou = (x * (agora.X - mouse.X) + y * (agora.Y - mouse.Y) / Proporcao) / (eCanto ? 2 : 1);
                Redimensionar(inicio, inicio.Width + andou, x, y);
            };
            borda.DragCompleted += (_, _) => { esticando = false; Lembrar(); if (!IsMouseOver) some.Start(); };
            Moldura.Children.Add(borda);
        }
    }

    /// <summary>O lado oposto ao puxado fica parado e a proporção é sempre a mesma, então nunca distorce.</summary>
    void Redimensionar(System.Drawing.Rectangle de, double desejada, int ladoX, int ladoY)
    {
        var escala = Tela.Onde(this).Width / ActualWidth;
        var teto = Math.Min(Maior * escala, Tela.AreaDe(de).Height / Proporcao);
        var largura = (int)Math.Round(Math.Clamp(desejada, Menor * escala, teto));
        var altura = (int)Math.Round(largura * Proporcao);
        var x = ladoX > 0 ? de.X : ladoX < 0 ? de.Right - largura : de.X + (de.Width - largura) / 2;
        var y = ladoY > 0 ? de.Y : de.Bottom - altura;
        Tela.Ajustar(this, new(x, y, largura, altura));
        config.Largura = largura / escala;
    }

    void Rodar(object sender, MouseWheelEventArgs e)
    {
        var onde = Tela.Onde(this);
        Redimensionar(onde, onde.Width * Math.Pow(1.08, e.Delta / 120.0), 0, 0);
        Lembrar();
    }

    void Arrastar(object sender, MouseButtonEventArgs e)
    {
        var soFecha = JanelinhaProjetos.IsOpen || JanelinhaPainel.IsOpen;
        FecharOpcoes();
        pegou = System.Windows.Forms.Cursor.Position;
        chacoalho.Pegar(pegou.X, pegou.Y);
        (arrastando, andou) = (true, false);
        DragMove(); // só volta quando ele solta
        arrastando = false;
        Lembrar();
        if (!andou && !soFecha) IrParaQuemChamou();
    }

    /// <summary>Um clique nela, sem arrastar. Se a que chamou já fechou, vale a mais urgente.</summary>
    void IrParaQuemChamou()
    {
        var sessoes = Sessao.Ler();
        var abertas = Abertas().Where(a => !Sessao.Acabou(a, sessoes)).ToList();
        if ((abertas.Find(a => a.Sessao == QuemChamou()) ?? abertas.FirstOrDefault()) is { } aberta) IrPara(aberta);
        else NaoAbriu?.Invoke("Nenhuma conversa aberta por enquanto.");
    }

    /// <summary>A cara de chacoalhada dura até 3 segundos depois da última sacudida.</summary>
    void Sentir()
    {
        var mouse = System.Windows.Forms.Cursor.Position;
        // A mão treme um pouco no clique: só conta como arrastar depois de alguns pixels.
        andou |= arrastando && Math.Max(Math.Abs(mouse.X - pegou.X), Math.Abs(mouse.Y - pegou.Y)) > FolgaDoClique;
        if (!arrastando || !chacoalho.Mover(mouse.X, mouse.Y, DateTime.UtcNow)) return;
        acalma.Stop();
        acalma.Start();
        TrocarCara();
    }

    void Lembrar()
    {
        var onde = Tela.Onde(this);
        (config.X, config.Y) = (onde.X, onde.Y);
        config.Salvar();
    }

    void MostrarBotoes(bool sim)
    {
        foreach (var parte in new UIElement[] { Botoes, Moldura })
        {
            parte.IsHitTestVisible = sim;
            parte.BeginAnimation(OpacityProperty, new DoubleAnimation(sim ? 1 : 0, TimeSpan.FromMilliseconds(150)));
        }
    }

    public event Action? VisualAplicado;

    /// <summary>Falso se há uma edição por salvar: a Central vem para a frente com o aviso.</summary>
    internal bool FecharCentral()
    {
        central?.Close();
        if (central == null) return true;
        if (central.WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(central);
        central.Activate();
        return false;
    }

    internal void AbrirAgenda(Registro item)
    {
        AlternarOpcoes(this, new RoutedEventArgs());
        central?.VerAgenda(item);
    }

    void AlternarOpcoes(object sender, RoutedEventArgs e)
    {
        FecharOpcoes();
        if (central != null)
        {
            if (central.WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(central);
            central.PosicionarAoLado(this);
            central.Activate();
            return;
        }
        central = new Central(config, Menu, () =>
        {
            palco.Configurar(config);
            VisualAplicado?.Invoke();
        }, palco.Caminho) { PersonagemAtivo = palco.Tela };
        central.FilaAprovacoes = Fila;
        central.PainelAgentes.Testar.Visibility = Visibility.Visible;
        central.PainelAgentes.Testar.Click += (_, _) =>
        {
            Show();
            WindowState = WindowState.Normal;
            _ = Fila.Pedir(new("Demonstração", "Exemplo local", true, "Teste do sininho",
                "Você pode aprovar ou recusar este exemplo. Nenhum registro será criado.", ""), CancellationToken.None, true);
        };
        central.Loaded += (janela, _) => ((Central)janela).PosicionarAoLado(this);
        central.Closed += (_, _) => central = null;
        central.Show();
    }

    async void AlternarProjetos(object sender, RoutedEventArgs e)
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
        catch (Exception erro) when (erro is Win32Exception or InvalidOperationException or System.IO.IOException)
        {
            NaoAbriu?.Invoke($"Não consegui abrir no {destino.Nome}: {erro.Message}");
        }
    }

    /// <summary>Uma pasta que ainda não está na lista.</summary>
    void AbrirOutra(string? vizinhanca)
    {
        FecharOpcoes();
        var antes = Environment.CurrentDirectory;
        // O Windows lembra a última pasta escolhida aqui; a vizinhança só vale na primeira vez.
        var janela = new Microsoft.Win32.OpenFolderDialog { Title = "Escolha a pasta para abrir", DefaultDirectory = vizinhanca ?? antes };
        var escolheu = janela.ShowDialog(this) == true;
        Environment.CurrentDirectory = antes; // a janela muda a pasta atual, e ela ficaria presa na escolhida
        if (escolheu && Projetos.Perguntar(janela.FolderName)) JanelinhaProjetos.IsOpen = true;
    }

    /// <summary>O balãozinho ao lado da cabeça: aparece enquanto há trabalho, com a conta quando é mais de um.</summary>
    public void Ocupar(int quantas, bool espera)
    {
        if (JanelinhaPainel.IsOpen) EncherPainel();
        var sim = quantas > 0 || JanelinhaPainel.IsOpen; // a lista aberta não pode perder o apoio
        Pensamento.Visibility = sim ? Visibility.Visible : Visibility.Collapsed;
        Conta.Visibility = quantas > 1 ? Visibility.Visible : Visibility.Collapsed;
        Quantas.Text = $"{quantas}";
        Pergunta.Visibility = espera ? Visibility.Visible : Visibility.Collapsed;
        Pontos.Visibility = espera ? Visibility.Collapsed : Visibility.Visible;
        AutomationProperties.SetName(Pensamento, $"Ver as conversas: {quantas} em andamento");
        pensa.IsEnabled = quantas > 0 && !espera && IsVisible && WindowState != WindowState.Minimized;
    }

    /// <summary>Os três pontos se revezam. Em passos, porque uma animação contínua redesenharia a janela inteira sem parar.</summary>
    void Pensar()
    {
        ponto = (ponto + 1) % Pontos.Children.Count;
        for (var i = 0; i < Pontos.Children.Count; i++) Pontos.Children[i].Opacity = i == ponto ? 1 : 0.35;
    }

    void AlternarPainel(object sender, RoutedEventArgs e)
    {
        var abrir = !JanelinhaPainel.IsOpen;
        FecharOpcoes();
        if (!abrir) return;
        EncherPainel();
        JanelinhaPainel.IsOpen = true;
    }

    void EncherPainel() => Conversas.Encher(Abertas(), Sessao.Ler(), DateTime.UtcNow);

    void IrPara(Aberta aberta)
    {
        FecharOpcoes();
        try
        {
            if (!(aberta.Agente == Evento.Claude ? Sessao.Mostrar(Sessao.Ler().GetValueOrDefault(aberta.Sessao), aberta.Pasta) : Agentes.Mostrar(aberta))) NaoAbriu?.Invoke($"Não achei a janela de {aberta.Projeto}.");
        }
        catch (Exception erro) when (erro is Win32Exception or InvalidOperationException or System.IO.IOException)
        {
            NaoAbriu?.Invoke($"Não consegui abrir {aberta.Projeto}: {erro.Message}");
        }
    }

    void FecharOpcoes() => JanelinhaProjetos.IsOpen = JanelinhaPainel.IsOpen = false;

    void Silenciar(object sender, RoutedEventArgs e) => PediuSilencio?.Invoke();
    void Minimizar(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Esconder(object sender, RoutedEventArgs e) => Hide();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (PodeFechar) return;
        e.Cancel = true;
        Dispatcher.BeginInvoke(Hide); // o WPF não deixa esconder no meio do fechamento
    }
}
