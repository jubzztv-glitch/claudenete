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
    CanalAprovacoes? aprovacoes;
    FilaSonora filaSonora = null!;
    readonly Aviso sino = new();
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
        filaSonora = new(() => { Calar(); return humor.Quieta; });
        personagem.Foi += Visto;
        personagem.Menu.TrocouPresenca += config.Salvar;
        personagem.PediuSilencio += () => Silenciar(!config.Silencioso);
        personagem.Abertas = humor.Abertas;
        personagem.QuemChamou = () => humor.UltimaQueChamou;
        personagem.NaoAbriu += texto => balao.Dizer(texto, personagem);
        personagem.PropertyChanged += (_, e) => { if (e.Property == Visual.IsVisibleProperty) itemMostrar.Header = personagem.IsVisible ? "Esconder" : "Mostrar"; };
        personagem.PositionChanged += (_, _) => balao.Acompanhar();
        personagem.SizeChanged += (_, _) => balao.Acompanhar();
        MontarBandeja();
        Silenciar(config.Silencioso);
        AplicarPersonalidade();
        personagem.Menu.Ligar(config);
        personagem.VisualAplicado += () =>
        {
            if (config.Personalidade != jeito.Nome) AplicarPersonalidade();
            else config.Salvar();
        };
        personagem.Menu.TrocouAviso += () => { config.Salvar(); var som = config.Perfil.AvisoPara(null); filaSonora.Enfileirar(() => Chamar(som), true); };
        personagem.Menu.TrocouJogo += config.Salvar;
        personagem.Menu.TrocouAbertura += () =>
        {
            config.Salvar();
            if (!Abertura.Aplicar(config)) balao.Dizer("O sistema não me deixou mudar isso.", personagem);
        };
        Abertura.Aplicar(config);
        foreach (var agente in Ligacao.Quais) Ligacao.De(agente).Atualizar();
        personagem.Fila.Mudou += (_, chegou) =>
        {
            if (!chegou) return;
            Calar();
            if (!humor.Quieta) filaSonora.Enfileirar(() => sino.TocarSino(config.Volume));
        };
        personagem.Bateu += filaSonora.Batida;
        IniciarAgenda();

        humor.Mudou += personagem.Mostrar;
        humor.Avisar += Avisar;
        var relogio = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        relogio.Tick += (_, _) =>
        {
            Calar();
            humor.Passar(DateTime.UtcNow);
            _ = Interrupcao.Conferir(humor);
            Ocupar();
            ConferirPresenca(DateTime.UtcNow);
            if (convite != null) Janelas.Firmar(convite);
            Janelas.Firmar(personagem);
            Janelas.Firmar(balao);
            Janelas.Firmar(personagem.Fila);
        };
        relogio.Start();

        vida.Exit += (_, _) =>
        {
            Personalidade.Recolher();
            Ligacao.EntregarDaily(null);
            filaSonora.Parar();
            PararAgenda();
            escuta?.Dispose();
            aprovacoes?.Dispose();
        };
        foreach (var sinal in new[] { PosixSignal.SIGTERM, PosixSignal.SIGINT, PosixSignal.SIGHUP })
            sinais.Add(PosixSignalRegistration.Create(sinal, s => { s.Cancel = true; Dispatcher.UIThread.Post(Encerrar); }));

        Mostrar();
        aprovacoes = new(Dispatcher.UIThread, (pedido, cancelamento) =>
        {
            Aparecer();
            return personagem.Fila.Pedir(pedido, cancelamento);
        });
        _ = aprovacoes.Escutar();
        try
        {
            escuta = new Escuta(evento => Dispatcher.UIThread.Post(() => Receber(evento)),
                () => Dispatcher.UIThread.Invoke(() => $"{humor.Atual} {personagem.NaTela}"));
        }
        catch (HttpListenerException)
        {
            balao.Dizer($"Não consigo ouvir os agentes: a porta {Escuta.Porta} está ocupada.", personagem);
        }
    }

    void Receber(Evento evento)
    {
        if (evento.Nome == Programa.Aparecer) { Mostrar(); return; }
        Calar();
        humor.Receber(evento, DateTime.UtcNow);
        if (evento.Nome == "SessionEnd") Visto(evento.Sessao);
        Ocupar();
    }

    void Ocupar()
    {
        var (quantas, espera) = humor.Andamento();
        personagem.Ocupar(quantas, espera);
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
        if (personagem.IsVisible && personagem.WindowState != WindowState.Minimized) personagem.Hide();
        else Mostrar();
    }

    void Mostrar()
    {
        voltar = null;
        // O GNOME recusa restaurar a janela minimizada se a pessoa não mexeu nela há pouco. Esconder antes resolve.
        if (personagem.WindowState == WindowState.Minimized) personagem.Hide();
        personagem.WindowState = WindowState.Normal;
        personagem.Show();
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
        jeito.Entregar(config.Agentes.Avaliar(Evento.Claude, Recurso.Daily) != Permissao.Bloquear);
        Ligacao.EntregarDaily(config.Agentes);
        personagem.Vestir(jeito);
    }

    SomDoAviso? carregado;

    void Avisar(Momento momento, string conversa)
    {
        Aparecer();
        var som = config.Perfil.AvisoPara(humor.PastaDoAviso);
        filaSonora.Enfileirar(() => Chamar(som), momento != Momento.Esperando);
        DarRecado(momento, conversa);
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
        Encerrar();
    }

    /// <summary>Sem perguntar nada: também é o caminho de quando o sistema manda fechar.</summary>
    void Encerrar()
    {
        personagem.PodeFechar = true;
        (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
    }
}
