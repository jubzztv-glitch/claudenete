using System.Net;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Claudenete;

/// <summary>Liga as partes: escuta os hooks, decide o momento, troca a cara e avisa.</summary>
public partial class App : Application
{
    readonly Humor humor = new();
    readonly Aviso aviso = new();
    readonly List<IDisposable> sinais = [];
    Config config = null!;
    Balao balao = null!;
    Personagem personagem = null!;
    Personalidade jeito = null!;
    Escuta? escuta;
    Roteiro? roteiro;
    static readonly TimeSpan Descanso = TimeSpan.FromSeconds(15);
    DateTime mexeram = DateTime.UtcNow; // a última vez em que ela teve motivo para ficar na tela
    record Recado(string Sessao, Momento Momento, string Texto, string Conversa);
    readonly List<Recado> recados = []; // os que a pessoa ainda não viu; na tela fica o último
    Action? recolher; // ela só veio avisar; isto a leva de volta para onde estava
    bool vendoDaily;
    NativeMenuItem itemMostrar = null!, itemSilenciar = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime vida) Comecar(vida);
    }

    void Comecar(IClassicDesktopStyleApplicationLifetime vida)
    {
        config = Config.Ler();
        balao = new();
        personagem = new(config);
        personagem.PediuSilencio += () => Silenciar(!config.Silencioso);
        personagem.Abertas = humor.Abertas;
        personagem.QuemChamou = () => humor.UltimaQueChamou;
        personagem.Foi += Visto;
        personagem.NaoAbriu += texto => balao.Dizer(texto, personagem);
        personagem.PropertyChanged += (_, e) => { if (e.Property == Visual.IsVisibleProperty) itemMostrar.Header = personagem.IsVisible ? "Esconder" : "Mostrar"; };
        personagem.PositionChanged += (_, _) => balao.Acompanhar();
        personagem.SizeChanged += (_, _) => balao.Acompanhar();
        MontarBandeja();
        Silenciar(config.Silencioso);
        AplicarPersonalidade();
        AplicarAviso();
        personagem.Menu.Ligar(config);
        personagem.Menu.TrocouPersonalidade += AplicarPersonalidade;
        personagem.Menu.TrocouAviso += () => { AplicarAviso(); Chamar(); };
        personagem.Menu.TrocouJogo += config.Salvar;
        personagem.Menu.TrocouSozinha += config.Salvar;
        personagem.Menu.TrocouAparecer += config.Salvar;
        personagem.Menu.TrocouDaily += config.Salvar;
        personagem.Menu.PediuDaily += AbrirDaily;
        personagem.Menu.TrocouAbertura += () =>
        {
            config.Salvar();
            if (!Abertura.Aplicar(config)) balao.Dizer("O sistema não me deixou mudar isso.", personagem);
        };
        Abertura.Aplicar(config);
        personagem.Bateu += aviso.Tocar;

        humor.Mudou += personagem.Mostrar;
        humor.Avisar += Avisar;
        var relogio = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        relogio.Tick += (_, _) => { Calar(); humor.Passar(DateTime.UtcNow); _ = Interrupcao.Conferir(humor); Ocupar(); ChamarParaDaily(); ConferirRecados(); Recolher(); Descansar(); Janelas.Firmar(personagem); Janelas.Firmar(balao); };
        relogio.Start();

        vida.Exit += (_, _) => { Personalidade.Recolher(); escuta?.Dispose(); };
        foreach (var sinal in new[] { PosixSignal.SIGTERM, PosixSignal.SIGINT, PosixSignal.SIGHUP })
            sinais.Add(PosixSignalRegistration.Create(sinal, s => { s.Cancel = true; Dispatcher.UIThread.Post(Sair); }));

        Mostrar();
        try
        {
            escuta = new Escuta(evento => Dispatcher.UIThread.Post(() => Receber(evento)),
                () => Dispatcher.UIThread.Invoke(() => $"{humor.Atual} {personagem.NaTela}"));
        }
        catch (HttpListenerException)
        {
            balao.Dizer($"Não consigo ouvir o Claude: a porta {Escuta.Porta} está ocupada.", personagem);
        }
    }

    void Receber(Evento evento)
    {
        if (evento.Nome == Programa.Aparecer) { Mostrar(); return; }
        humor.Receber(evento, DateTime.UtcNow);
        if (evento.Nome == "SessionEnd") Visto(evento.Sessao);
        Ocupar();
    }

    void Ocupar()
    {
        var (quantas, espera) = humor.Andamento();
        personagem.Ocupar(quantas, espera);
    }

    /// <summary>Silenciada ou em jogo, ela espera. Se a pessoa não fez nada nos últimos dias, nem chama.</summary>
    async void ChamarParaDaily()
    {
        if (vendoDaily || humor.Quieta || !Daily.NaHora(config, DateTime.Now)) return;
        vendoDaily = true;
        var pastas = config.Pastas.Keys.ToArray();
        var daily = await Task.Run(() => Daily.Juntar(DateTime.Now, pastas));
        if (humor.Quieta || !Daily.NaHora(config, DateTime.Now)) { vendoDaily = false; return; } // mudou enquanto ela lia
        if (daily.Vazia || roteiro is not null) { Marcar(); return; }
        Chamar();
        balao.Convidar("Bora pra daily? Separei o que você fez. Clique para ver.", personagem, AbrirDaily, Marcar);

        // Só depois da resposta: se ela for fechada com o balão na tela, chama de novo quando abrir.
        void Marcar()
        {
            config.DailyDia = Daily.Dia(DateTime.Now);
            config.Salvar();
            vendoDaily = false;
        }
    }

    void AbrirDaily()
    {
        balao.Desconvidar();
        if (roteiro is not null) { roteiro.Activate(); return; }
        roteiro = new(config);
        roteiro.Closed += (_, _) => roteiro = null;
        roteiro.Show();
    }

    void MontarBandeja()
    {
        itemMostrar = new NativeMenuItem("Mostrar");
        itemMostrar.Click += (_, _) => Alternar();
        itemSilenciar = new NativeMenuItem("Silenciar") { ToggleType = NativeMenuItemToggleType.CheckBox };
        itemSilenciar.Click += (_, _) => Silenciar(!config.Silencioso);
        var sair = new NativeMenuItem("Sair");
        sair.Click += (_, _) => Sair();
        var bandeja = new TrayIcon
        {
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Claudenete/claudenete.png"))),
            ToolTipText = "Claudenete",
            Menu = [itemMostrar, itemSilenciar, new NativeMenuItemSeparator(), sair],
        };
        bandeja.Clicked += (_, _) => Alternar();
        TrayIcon.SetIcons(this, [bandeja]);
    }

    void Alternar()
    {
        if (personagem.AVista) personagem.Hide();
        else Mostrar();
    }

    /// <summary>Minimizada ou na bandeja, ela vem avisar. Por cima de um jogo, não: ali só vai o balão.</summary>
    void Aparecer()
    {
        if (!config.AparecerNoAviso || personagem.AVista || config.SilenciarEmJogo && Janelas.JogoNaFrente()) return;
        recolher = personagem.IsVisible ? () => personagem.WindowState = WindowState.Minimized : personagem.Hide;
        personagem.Surgir();
    }

    /// <summary>O balão sumiu e a pessoa não está mexendo nela: volta para onde estava.</summary>
    void Recolher()
    {
        if (recolher is null || personagem.AVista && (balao.IsVisible || personagem.EmUso)) return;
        if (personagem.AVista) recolher();
        recolher = null; // se a pessoa já a escondeu, fica como ela deixou
    }

    /// <summary>Se a pessoa quis assim, ela sai da tela depois de um tempo sem balão e sem ninguém mexer nela.</summary>
    void Descansar()
    {
        if (!config.MinimizarSozinha || !personagem.AVista || balao.IsVisible || personagem.EmUso) mexeram = DateTime.UtcNow;
        else if (DateTime.UtcNow - mexeram >= Descanso) personagem.WindowState = WindowState.Minimized;
    }

    void Mostrar()
    {
        recolher = null; // agora foi a pessoa que chamou: ela fica
        personagem.Show();
        personagem.WindowState = WindowState.Normal;
    }

    void Silenciar(bool sim)
    {
        config.Silencioso = itemSilenciar.IsChecked = sim;
        config.Salvar();
        Calar();
        personagem.MostrarSilencio(sim);
    }

    /// <summary>O botão mostra só o silêncio que a pessoa escolheu; o do jogo vai embora sozinho.</summary>
    void Calar() => humor.Quieta = config.Silencioso || config.SilenciarEmJogo && Janelas.JogoNaFrente();

    void AplicarPersonalidade()
    {
        jeito = Personalidade.De(config.Personalidade);
        config.Personalidade = jeito.Nome;
        config.Salvar();
        jeito.Entregar();
        personagem.Vestir(jeito);
    }

    void AplicarAviso()
    {
        config.Volume = Math.Clamp(config.Volume, 0, 100);
        config.Som = aviso.Escolher(config.Som, config.Volume);
        config.Salvar();
    }

    void Avisar(Momento momento, string conversa)
    {
        Chamar();
        var sessao = humor.UltimaQueChamou;
        recados.RemoveAll(r => r.Sessao == sessao);
        var texto = jeito.Frase(momento);
        // Se ela vai sair da tela sozinha, o recado espera a pessoa ver. Sempre à vista, a cara dela já conta, e o balão pode sumir.
        if (!personagem.AVista || recolher is null && !config.MinimizarSozinha) { balao.Dizer(texto, personagem, conversa); return; }
        recados.Add(new(sessao, momento, texto, conversa));
        MostrarRecado();
    }

    void MostrarRecado()
    {
        if (recados.Count == 0) { balao.Desfixar(); return; }
        var ultimo = recados[^1];
        var conversa = recados.Count == 1 ? ultimo.Conversa : $"{ultimo.Conversa} (mais {recados.Count - 1})";
        balao.Fixar(ultimo.Texto, personagem, conversa, () => personagem.IrParaConversa(ultimo.Sessao), () => Visto(ultimo.Sessao));
    }

    void Visto(string sessao)
    {
        if (recados.RemoveAll(r => r.Sessao == sessao) > 0) MostrarRecado();
    }

    /// <summary>Tira os que a pessoa já respondeu no Claude. Quem a esconde também já viu.</summary>
    void ConferirRecados()
    {
        if (recados.Count == 0) return;
        var agora = humor.Abertas().ToDictionary(a => a.Sessao, a => a.Momento);
        var tirados = recados.RemoveAll(r => !personagem.AVista || agora.TryGetValue(r.Sessao, out var m)
            && (m is Momento.Pedido or Momento.Trabalhando || r.Momento == Momento.Esperando && m == Momento.Ociosa));
        if (tirados > 0 || !balao.IsVisible) MostrarRecado(); // outro aviso pode ter passado na frente
    }

    /// <summary>No toc-toc o som espera a mão dela encostar na tela. Sem ela à vista, toca na hora.</summary>
    void Chamar()
    {
        Aparecer();
        if (config.Som != Aviso.TocToc || !personagem.Bater()) aviso.Tocar();
    }

    void Sair()
    {
        personagem.PodeFechar = true;
        (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
    }
}
