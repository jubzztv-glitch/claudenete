using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Claudenete;

public partial class Aprovacoes : Window
{
    sealed record Entrada(Pedido Pedido, bool Simulado, TaskCompletionSource<bool> Resposta);
    readonly List<Entrada> fila = [];
    readonly DispatcherTimer espera = new() { Interval = TimeSpan.FromMilliseconds(500) };
    int atual;
    internal event Action<int, bool>? Mudou;
    /// <summary>Os agentes com pedido na fila, na ordem de chegada.</summary>
    internal string[] Quem => [.. fila.Select(e => e.Pedido.Agente).Distinct()];

    internal Aprovacoes()
    {
        InitializeComponent();
        Closing += (_, e) =>
        {
            if (Owner is Personagem { PodeFechar: false }) { e.Cancel = true; Hide(); }
        };
        espera.Tick += (_, _) => { espera.Stop(); Sim.IsEnabled = true; };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Hide(); };
        Closed += (_, _) =>
        {
            espera.Stop();
            foreach (var item in fila) item.Resposta.TrySetResult(false);
            fila.Clear();
        };
    }

    internal async Task<bool> Pedir(Pedido pedido, CancellationToken cancelamento, bool simulado = false)
    {
        if (cancelamento.IsCancellationRequested) return false;
        var entrada = new Entrada(pedido, simulado, new(TaskCreationOptions.RunContinuationsAsynchronously));
        fila.Add(entrada);
        using var registro = cancelamento.Register(() => Dispatcher.BeginInvoke(() => Resolver(entrada, false)));
        Atualizar(fila.Count == 1);
        Mudou?.Invoke(fila.Count, true);
        return await entrada.Resposta.Task;
    }

    void Resolver(Entrada entrada, bool aceitar)
    {
        int i = fila.IndexOf(entrada);
        if (i < 0) return;
        fila.RemoveAt(i);
        entrada.Resposta.TrySetResult(aceitar);
        bool trocou = i == atual;
        if (i < atual) atual--;
        if (atual >= fila.Count) atual = 0;
        Atualizar(trocou);
        Mudou?.Invoke(fila.Count, false);
    }

    void Atualizar(bool trocou)
    {
        if (fila.Count == 0) { Hide(); return; }
        Indice.Text = $"{atual + 1}/{fila.Count}";
        Anterior.IsEnabled = Proximo.IsEnabled = fila.Count > 1;
        if (!trocou) return;
        var entrada = fila[atual];
        var p = entrada.Pedido;
        Acao.Text = entrada.Simulado ? "Simulação · nada será salvo" :
            p.Pergunta();
        Pasta.Text = p.Identificacao();
        Titulo.Text = p.Titulo;
        Texto.Text = p.Detalhes;
        Rolagem.ScrollToTop();
        // Evita aprovar o próximo pedido com o segundo clique do mesmo gesto.
        Sim.IsEnabled = false;
        espera.Stop();
        espera.Start();
    }

    internal void Posicionar()
    {
        if (!IsVisible || Owner == null) return;
        var avatar = Tela.Onde(Owner);
        var area = Tela.AreaDe(avatar);
        if (Tela.AreaDe(Tela.Onde(this)) != area) Tela.Mover(this, area.Left, area.Top);
        var tamanho = Tela.Onde(this);
        Tela.Ajustar(this, Tela.AoLado(avatar, area, tamanho.Width, tamanho.Height, 10));
    }

    internal void Alternar()
    {
        if (IsVisible) { Hide(); return; }
        if (fila.Count == 0) return;
        Show();
        Posicionar();
    }

    void Voltar(object sender, RoutedEventArgs e) { atual = (atual + fila.Count - 1) % fila.Count; Atualizar(true); }
    void Avancar(object sender, RoutedEventArgs e) { atual = (atual + 1) % fila.Count; Atualizar(true); }
    void Aprovar(object sender, RoutedEventArgs e) => Resolver(fila[atual], true);
    void Recusar(object sender, RoutedEventArgs e) => Resolver(fila[atual], false);
    void Recolher(object sender, RoutedEventArgs e) => Hide();
}
