using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Claudenete;

/// <summary>Liga as partes: escuta os hooks, decide o momento, troca a cara e avisa.</summary>
public partial class App : Application
{
    const string Nome = "Claudenete.RostoDoClaude";

    readonly Humor humor = new();
    Config config = null!;
    readonly Aviso aviso = new();
    readonly Balao balao = new();
    Mutex? unica;
    EventWaitHandle? chamado;
    Escuta? escuta;
    CanalAprovacoes? aprovacoes;
    readonly Aviso sino = new();
    FilaSonora filaSonora = null!;
    Voz? voz;
    Personagem personagem = null!;
    Personalidade jeito = null!;
    Forms.NotifyIcon? bandeja;
    Forms.ToolStripMenuItem itemMostrar = null!, itemSilenciar = null!;

    internal bool SomenteRecursos { get; init; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (SomenteRecursos) return;
        if (e.Args.FirstOrDefault() is "--registrar" or "--editar")
        {
            Shutdown(PedidoLocal.Executar(e.Args));
            return;
        }
        config = Config.Ler();
        if (e.Args.Contains("--provador"))
        {
            var menu = new Opcoes();
            menu.Ligar(config);
            var central = new Central(config, menu, () => { })
            {
                Title = "Provador da Claudenete · teste sem salvar",
                LembrarTamanho = false
            };
            central.Closed += (_, _) => Shutdown();
            central.Show();
            return;
        }
        chamado = new EventWaitHandle(false, EventResetMode.AutoReset, Nome + ".Mostrar");
        unica = new Mutex(true, Nome, out var primeira);
        if (!primeira)
        {
            if (!e.Args.Contains(Abertura.Discreta)) chamado.Set(); // já está aberta: só pede para ela aparecer
            Shutdown();
            return;
        }
        ThreadPool.RegisterWaitForSingleObject(chamado, (_, _) => Dispatcher.BeginInvoke(Mostrar), null, Timeout.Infinite, false);

        Destino.EsquecerConversa();
        // O que ela abre herda a pasta atual, e travaria a dela na próxima atualização.
        Environment.CurrentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        personagem = new Personagem(config);
        personagem.PediuSilencio += () => Silenciar(!config.Silencioso);
        personagem.Abertas = humor.Abertas;
        personagem.QuemChamou = () => humor.UltimaQueChamou;
        personagem.NaoAbriu += texto => balao.Dizer(texto, personagem);
        personagem.IsVisibleChanged += (_, _) => itemMostrar.Text = personagem.IsVisible ? "Esconder" : "Mostrar";
        personagem.LocationChanged += (_, _) => balao.Acompanhar(personagem);
        personagem.SizeChanged += (_, _) => balao.Acompanhar(personagem);
        SessionEnding += (_, _) => personagem.PodeFechar = true;
        MontarBandeja();
        Silenciar(config.Silencioso);
        AplicarPersonalidade();
        personagem.Menu.Ligar(config);
        personagem.VisualAplicado += () =>
        {
            if (config.Personalidade != jeito.Nome) AplicarPersonalidade();
            else config.Salvar();
        };
        personagem.Menu.TrocouAviso += config.Salvar;
        personagem.Menu.TrocouJogo += config.Salvar;
        personagem.Menu.TrocouAbertura += () =>
        {
            config.Salvar();
            if (!Abertura.Aplicar(config)) balao.Dizer("O Windows não me deixou mudar isso.", personagem);
        };
        Abertura.Aplicar(config);
        foreach (var agente in Ligacao.Quais) Ligacao.De(agente).Atualizar();
        personagem.Bateu += () =>
        {
            filaSonora.Batida();
        };

        voz = new Voz();
        personagem.Falar(voz);
        humor.Mudou += personagem.Mostrar;
        humor.Avisar += Avisar;
        var relogio = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        relogio.Tick += (_, _) => { Calar(); humor.Chamada(voz.Aberta, DateTime.UtcNow); humor.Passar(DateTime.UtcNow); _ = Interrupcao.Conferir(humor); Ocupar(); };
        relogio.Start();
        filaSonora = new(() => { Calar(); return humor.Quieta; });
        IniciarAgenda();

        Mostrar();
        personagem.TocouSino += () =>
        {
            Calar();
            if (!humor.Quieta) filaSonora.Enfileirar(() => sino.TocarSino(config.Volume));
        };
        aprovacoes = new(Dispatcher, (pedido, cancelamento) =>
        {
            if (!personagem.IsVisible || personagem.WindowState == WindowState.Minimized) Mostrar();
            return personagem.Fila.Pedir(pedido, cancelamento);
        });
        _ = aprovacoes.Escutar();
        try
        {
            escuta = new Escuta(
                evento => Dispatcher.BeginInvoke(() => { humor.Receber(evento, DateTime.UtcNow); Ocupar(); }),
                () => Dispatcher.Invoke(() => $"{humor.Atual} {personagem.NaTela}"));
        }
        catch (Exception erro) when (erro is System.Net.HttpListenerException)
        {
            balao.Dizer($"Não consigo ouvir os agentes: a porta {Escuta.Porta} está ocupada.", personagem);
        }
    }

    void Ocupar()
    {
        var (quantas, espera) = humor.Andamento();
        personagem.Ocupar(quantas, espera);
    }

    void MontarBandeja()
    {
        itemMostrar = new Forms.ToolStripMenuItem("Mostrar", null, (_, _) => Alternar());
        itemSilenciar = new Forms.ToolStripMenuItem("Silenciar", null, (_, _) => Silenciar(!config.Silencioso));
        var menu = new Forms.ContextMenuStrip();
        menu.Items.AddRange([itemMostrar, itemSilenciar, new Forms.ToolStripSeparator(),
            new Forms.ToolStripMenuItem("Sair", null, (_, _) => Sair())]);

        using var icone = GetResourceStream(new Uri("pack://application:,,,/Claudenete;component/claudenete.ico")).Stream;
        bandeja = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(icone, Forms.SystemInformation.SmallIconSize),
            Text = "Claudenete",
            ContextMenuStrip = menu,
            Visible = true,
        };
        bandeja.MouseClick += (_, clique) => { if (clique.Button == Forms.MouseButtons.Left) Alternar(); };
    }

    void Alternar()
    {
        if (personagem.IsVisible && personagem.WindowState != WindowState.Minimized) personagem.Hide();
        else Mostrar();
    }

    void Mostrar()
    {
        personagem.Show();
        personagem.WindowState = WindowState.Normal;
    }

    void Silenciar(bool sim)
    {
        config.Silencioso = sim;
        config.Salvar();
        Calar();
        itemSilenciar.Checked = sim;
        personagem.MostrarSilencio(sim);
    }

    /// <summary>O botão mostra só o silêncio que a pessoa escolheu; o do jogo vai embora sozinho.</summary>
    void Calar() => humor.Quieta = config.Silencioso || config.SilenciarEmJogo && Jogo.NaFrente();

    void AplicarPersonalidade()
    {
        jeito = Personalidade.De(config.Personalidade);
        config.Personalidade = jeito.Nome;
        config.Salvar();
        jeito.Entregar(config.Agentes.Avaliar("Claude", Recurso.Daily) != Permissao.Bloquear);
        Ligacao.EntregarDaily(config.Agentes);
        personagem.Vestir(jeito);
    }

    SomDoAviso? carregado;

    void Avisar(Momento momento, string conversa)
    {
        var som = config.Perfil.AvisoPara(humor.PastaDoAviso);
        filaSonora.Enfileirar(() => Chamar(som), momento != Momento.Esperando); // o Humor só avisa em silêncio o fim e o erro
        balao.Dizer(jeito.Frase(momento), personagem, conversa);
    }

    void Chamar(SomDoAviso som)
    {
        if (som.Som == config.Atual.SomDaBatida && personagem.Bater()) filaSonora.AguardarBatida(() => Tocar(som));
        else Tocar(som);
    }

    void Tocar(SomDoAviso som)
    {
        if (som != carregado)
        {
            aviso.Escolher(som.Som, som.Volume);
            carregado = som;
        }
        aviso.Tocar();
    }

    DateTime recusouSair;
    void Sair()
    {
        // O rascunho de um bug só existe na tela. Insistir em Sair, logo depois do aviso, descarta.
        if (DateTime.UtcNow - recusouSair > TimeSpan.FromSeconds(30) && !personagem.FecharCentral())
        {
            recusouSair = DateTime.UtcNow;
            return;
        }
        personagem.PodeFechar = true;
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (bandeja is not null) // a segunda cópia, que só chama a primeira, não mexe nisso
        {
            Personalidade.Recolher();
            Ligacao.EntregarDaily(null);
        }
        escuta?.Dispose();
        filaSonora?.Parar();
        PararAgenda();
        aprovacoes?.Dispose();
        voz?.Dispose();
        bandeja?.Dispose();
        base.OnExit(e);
    }
}
