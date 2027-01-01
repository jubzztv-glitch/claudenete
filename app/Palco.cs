using System.Diagnostics;
using System.IO;
#if LINUX
using Avalonia.Threading;
using ImageSource = Avalonia.Media.IImage;
#else
using System.Windows.Media;
using System.Windows.Threading;
#endif

namespace Claudenete;

/// <summary>Toca o busto: a cada quadro, pergunta à atuação o que mostrar e desenha.</summary>
public sealed class Palco : IDisposable
{
    readonly Busto busto;
    readonly Atuacao atuacao = new();
    readonly Fala fala = new();
    readonly DispatcherTimer relogio = new(DispatcherPriority.Render);
    long comeco, feitos;

    /// <summary>Sem dizer qual, usa o busto.zip que fica ao lado do app.</summary>
    public Palco(string? caminho = null)
    {
        busto = new(caminho ?? Path.Combine(AppContext.BaseDirectory, "busto.zip"));
        relogio.Tick += (_, _) => { Proximo(); Acertar(); };
    }

    public ImageSource Tela => busto.Tela;
    public string Caminho => busto.Caminho;
    internal Personagens Pacotes { set => busto.Pacotes = value; }
    public void Configurar(Config config)
    {
        string antes = busto.Personagem;
        busto.Personagem = config.Atual.Id;
        if (busto.Personagem != config.Atual.Id)
        {
            if (antes != Catalogo.Original) return;
            config.UsarOriginal();
            config.Perfil.Conferir(config.Atual);
        }
        if (relogio.IsEnabled && busto.Personagem != antes) busto.IniciarTroca();
        atuacao.Personagem = config.Atual;
        busto.Aparencia = config.Aparencia;
    }

    public AparenciaAvatar Aparencia { set => busto.Aparencia = Figurino.Conferir(value, busto.Personagem); }

    /// <summary>O que está na tela: a sequência e a cara.</summary>
    string? sequencia, cara;
    public string Agora => sequencia == null ? "" : $"{sequencia} {cara}";

    /// <summary>De onde vem o volume da voz dela. Sem isto, ela não fala.</summary>
    public Func<float>? Voz { get; set; }

    /// <summary>A mão dela encostou na tela: é a hora do som.</summary>
    public event Action? Bateu;

    /// <summary>Há um quadro novo na Tela. O WPF percebe sozinho; o Avalonia, do Linux, precisa ser avisado.</summary>
    public event Action? Desenhou;

    /// <summary>Para medir o peso: quantos quadros já desenhou e quanto levou o mais demorado.</summary>
    public int Quadros { get; set; }
    public TimeSpan Demora { get; set; }

    public void Pedir(string cara, bool ociosa) => atuacao.Pedir(cara, ociosa);

    /// <summary>Falso se ela estiver parada, sem ninguém vendo: aí o som é por conta de quem chamou.</summary>
    public bool Bater()
    {
        if (relogio.IsEnabled) atuacao.Bater();
        return relogio.IsEnabled;
    }

    /// <summary>Parado, não gasta nada. Ao voltar, já desenha o primeiro quadro.</summary>
    public void Tocar(bool sim)
    {
        if (sim == relogio.IsEnabled) return;
        if (!sim) { relogio.Stop(); return; }
        (comeco, feitos) = (Stopwatch.GetTimestamp(), 0);
        Proximo();
        relogio.Interval = busto.Passo;
        relogio.Start();
    }

    void Proximo()
    {
        var inicio = Stopwatch.GetTimestamp();
        var boca = fala.Passar(Voz?.Invoke() ?? 0);
        var cena = atuacao.Passar(DateTime.UtcNow, boca is not null);
        (sequencia, cara) = (cena.Sequencia, busto.Desenhar(cena, boca));
        Desenhou?.Invoke();
        if (atuacao.Bateu) Bateu?.Invoke();
        Quadros++;
        if (Stopwatch.GetElapsedTime(inicio) is var levou && levou > Demora) Demora = levou;
    }

    /// <summary>O relógio do Windows anda aos saltos de uns 15 ms: cada espera desconta o atraso da anterior.</summary>
    void Acertar()
    {
        var agora = Stopwatch.GetElapsedTime(comeco);
        feitos = Math.Max(feitos + 1, (long)(agora / busto.Passo)); // se o PC engasgou, não corre atrás
        relogio.Interval = TimeSpan.FromMilliseconds(Math.Max(1, ((feitos + 1) * busto.Passo - agora).TotalMilliseconds));
    }

    public void Dispose()
    {
        relogio.Stop();
        busto.Dispose();
    }
}
