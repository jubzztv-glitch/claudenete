#if LINUX
using Avalonia.Threading;
#else
using System.Windows.Threading;
#endif

namespace Claudenete;

// O maior WAV de notificação dura 1,4 s. Reserve também tempo para a batida do avatar.
internal sealed class FilaSonora
{
    readonly DispatcherTimer intervalo = new() { Interval = TimeSpan.FromSeconds(1.6) };
    readonly Queue<(Action Tocar, bool Sempre)> sons = new();
    readonly Func<bool> silencio;
    (Action Tocar, bool Sempre)? pendente;
    bool sempreAtual;

    internal FilaSonora(Func<bool> silencio)
    {
        this.silencio = silencio;
        intervalo.Tick += (_, _) => Proximo();
    }

    public bool Ocupada => intervalo.IsEnabled;

    /// <param name="sempre">Toca mesmo em silêncio. É o caso do aviso de fim ou de erro.</param>
    public void Enfileirar(Action tocar, bool sempre = false)
    {
        sons.Enqueue((tocar, sempre));
        if (!Ocupada) Proximo();
    }

    public void AguardarBatida(Action som) => pendente = (som, sempreAtual);

    public void Batida()
    {
        if (pendente != null) Proximo();
    }

    internal void Proximo()
    {
        intervalo.Stop();
        bool quieto = silencio();
        // Se a animação for interrompida, o temporizador ainda entrega o toque.
        var proximo = pendente;
        pendente = null;
        if (quieto && proximo?.Sempre == false) proximo = null;
        while (proximo == null && sons.TryDequeue(out var som))
            if (!quieto || som.Sempre) proximo = som;
        if (proximo is not { } escolhido) return;
        sempreAtual = escolhido.Sempre;
        intervalo.Start();
        escolhido.Tocar();
    }

    public void Parar()
    {
        intervalo.Stop();
        pendente = null;
        sons.Clear();
    }
}
