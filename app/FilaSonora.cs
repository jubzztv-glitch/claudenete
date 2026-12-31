using System.Windows.Threading;

namespace Claudenete;

// O maior WAV de notificação dura 1,4 s. Reserve também tempo para a batida do avatar.
internal sealed class FilaSonora
{
    readonly DispatcherTimer intervalo = new() { Interval = TimeSpan.FromSeconds(1.6) };
    readonly Queue<Action> sons = new();
    readonly Func<bool> silencio;
    Action? pendente;

    internal FilaSonora(Func<bool> silencio)
    {
        this.silencio = silencio;
        intervalo.Tick += (_, _) => Proximo();
    }

    public bool Ocupada => intervalo.IsEnabled;

    public void Enfileirar(Action tocar)
    {
        sons.Enqueue(tocar);
        if (!Ocupada) Proximo();
    }

    public void AguardarBatida(Action som) => pendente = som;

    public void Batida()
    {
        if (pendente != null) Proximo();
    }

    internal void Proximo()
    {
        intervalo.Stop();
        if (silencio()) { Parar(); return; }
        // Se a animação for interrompida, o temporizador ainda entrega o toque.
        var tocar = pendente;
        pendente = null;
        if (tocar == null && !sons.TryDequeue(out tocar)) return;
        intervalo.Start();
        tocar();
    }

    public void Parar()
    {
        intervalo.Stop();
        pendente = null;
        sons.Clear();
    }
}
