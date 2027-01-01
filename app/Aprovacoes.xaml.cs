#if LINUX
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
#else
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
#endif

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

#if LINUX
    internal Personagem? Avatar { get; set; }

    public Aprovacoes()
#else
    internal Aprovacoes()
#endif
    {
        InitializeComponent();
        Closing += (_, e) =>
        {
#if LINUX
            if (e.CloseReason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown) return;
            if (Avatar is { PodeFechar: false }) { e.Cancel = true; Hide(); }
#else
            if (Owner is Personagem { PodeFechar: false }) { e.Cancel = true; Hide(); }
#endif
        };
        espera.Tick += (_, _) => { espera.Stop(); Sim.IsEnabled = true; };
#if LINUX
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Hide(); };
        SizeChanged += (_, _) => Posicionar();
#else
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Hide(); };
#endif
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
#if LINUX
        using var registro = cancelamento.Register(() => Dispatcher.UIThread.Post(() => Resolver(entrada, false)));
#else
        using var registro = cancelamento.Register(() => Dispatcher.BeginInvoke(() => Resolver(entrada, false)));
#endif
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
#if LINUX
        Rolagem.ScrollToHome();
#else
        Rolagem.ScrollToTop();
#endif
        // Evita aprovar o próximo pedido com o segundo clique do mesmo gesto.
        Sim.IsEnabled = false;
        espera.Stop();
        espera.Start();
    }

    internal void Posicionar()
    {
#if LINUX
        if (!IsVisible || Avatar == null) return;
        var avatar = Tela.Onde(Avatar);
        var area = Tela.AreaDe(this, avatar);
        var tamanho = Tela.Onde(this);
        int x = avatar.Right + 10;
        if (x + tamanho.Width > area.Right) x = avatar.X - tamanho.Width - 10;
        Position = new(Math.Clamp(x, area.X, Math.Max(area.X, area.Right - tamanho.Width)),
            Math.Clamp(avatar.Y, area.Y, Math.Max(area.Y, area.Bottom - tamanho.Height)));
        Janelas.Firmar(this);
#else
        if (!IsVisible || Owner == null) return;
        var avatar = Tela.Onde(Owner);
        var area = Tela.AreaDe(avatar);
        if (Tela.AreaDe(Tela.Onde(this)) != area) Tela.Mover(this, area.Left, area.Top);
        var tamanho = Tela.Onde(this);
        Tela.Ajustar(this, Tela.AoLado(avatar, area, tamanho.Width, tamanho.Height, 10));
#endif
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
