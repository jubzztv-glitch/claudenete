using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Claudenete;

/// <summary>A janela da daily: um bloco por projeto, que a pessoa muda clicando dentro ou tira no X.</summary>
public partial class Roteiro : Window
{
    /// <summary>Uma pausa na escrita separa um desfazer do outro.</summary>
    static readonly TimeSpan Pausa = TimeSpan.FromSeconds(1);

    readonly Config config;
    readonly CancellationTokenSource fechou = new();
    readonly Stack<Bloco[]> antes = [];
    Daily? daily;
    Bloco[] agora = [], lista = []; // o que está na tela, e a última lista por projeto: é dela que o Claude escreve
    int mexendo = -1; // o bloco em que a pessoa está escrevendo
    DateTime mexeu;

    public Roteiro() : this(new Config()) { } // o Avalonia pede um sem nada

    public Roteiro(Config config)
    {
        this.config = config;
        InitializeComponent();
        Opened += (_, _) => Comecar();
        Closed += (_, _) => fechou.Cancel();
    }

    async void Comecar()
    {
        Recado.Text = "Juntando o que você fez...";
        var pastas = config.Pastas.Keys.ToArray();
        daily = await Task.Run(() => Daily.Juntar(DateTime.Now, pastas));
        if (fechou.IsCancellationRequested) return;
        Mostrar([.. daily.Listar()]);
        Ocupar(false);
        Recado.Text = daily.Vazia ? "Não achei conversas nem commits seus nos últimos dias." : "Clique num bloco para mudar o texto, ou no X para tirar.";
        if (config.Daily == Daily.PeloClaude && !daily.Vazia) PedirAoClaude(null, new());
    }

    void Mostrar(Bloco[] blocos)
    {
        agora = blocos;
        mexendo = -1;
        // O texto do Claude já traz o título nos próprios blocos.
        Titulo.Text = blocos.Any(b => b.Pasta is not null) ? daily!.Titulo() : "";
        Titulo.IsVisible = Titulo.Text != "";
        Blocos.Children.Clear();
        for (var i = 0; i < blocos.Length; i++) Blocos.Children.Add(Desenhar(blocos[i], i));
        BotaoDesfazer.IsEnabled = antes.Count > 0;
    }

    void Trocar(Bloco[] blocos)
    {
        antes.Push(agora);
        Mostrar(blocos);
    }

    Border Desenhar(Bloco bloco, int qual)
    {
        var tirar = new Button
        {
            Classes = { "redondo" }, Width = 24, Height = 24, VerticalAlignment = VerticalAlignment.Top,
            Content = new Viewbox { Width = 13, Height = 13, Child = new Avalonia.Controls.Shapes.Path { Classes = { "icone" }, Data = Geometry.Parse("M6,6 L18,18 M18,6 L6,18") } },
        };
        ToolTip.SetTip(tirar, "Tirar este bloco");
        AutomationProperties.SetName(tirar, $"Tirar {bloco.Titulo}");
        tirar.Click += (_, _) => { Trocar([.. agora.Where((_, i) => i != qual)]); Recado.Text = "Tirei. Para voltar, clique em Desfazer."; };
        DockPanel.SetDock(tirar, Dock.Right);

        var texto = new TextBox { Classes = { "bloco" }, Text = bloco.Texto };
        AutomationProperties.SetName(texto, bloco.Titulo);
        texto.TextChanged += (_, _) => Mudou(qual, texto.Text ?? "");
        var nome = new TextBlock { Classes = { "titulo" }, Text = bloco.Titulo, Margin = new(0, 3, 0, 5), TextTrimming = TextTrimming.CharacterEllipsis };
        if (bloco.Pasta is not null) ToolTip.SetTip(nome, bloco.Pasta);
        return new Border { Classes = { "bloco" }, Child = new DockPanel { Children = { tirar, new StackPanel { Children = { nome, texto } } } } };
    }

    void Mudou(int qual, string texto)
    {
        if (qual >= agora.Length || agora[qual].Texto == texto) return; // fui eu que pus, e não a pessoa
        if (mexendo != qual || DateTime.UtcNow - mexeu > Pausa) antes.Push(agora);
        (mexendo, mexeu) = (qual, DateTime.UtcNow);
        agora = [.. agora.Select((b, i) => i == qual ? b with { Texto = texto } : b)];
        BotaoDesfazer.IsEnabled = true;
    }

    void Desfazer(object? sender, RoutedEventArgs e)
    {
        if (!antes.TryPop(out var volta)) return;
        Mostrar(volta);
        Recado.Text = "Desfeito.";
    }

    void Ocupar(bool sim)
    {
        Blocos.IsEnabled = BotaoClaude.IsEnabled = BotaoCopiar.IsEnabled = !sim;
        BotaoDesfazer.IsEnabled = !sim && antes.Count > 0;
    }

    async void PedirAoClaude(object? sender, RoutedEventArgs e)
    {
        if (agora.Any(b => b.Pasta is not null)) lista = agora;
        if (!lista.Any(b => b is { Pasta: not null, Vazio: false })) { Recado.Text = "Não há nenhum projeto para o Claude escrever."; return; }
        Ocupar(true);
        Recado.Text = "O Claude está escrevendo...";
        try
        {
            var escrito = await Task.Run(() => daily!.Escrever(lista, fechou.Token));
            if (fechou.IsCancellationRequested) return;
            if (escrito is not null) Trocar([.. daily!.Separar(escrito)]);
            Recado.Text = escrito is not null ? "Escrito pelo Claude. Confira antes de falar. Desfazer traz a lista de volta."
                : "O Claude não conseguiu escrever agora. Deixei o texto como estava.";
            Ocupar(false);
        }
        catch (OperationCanceledException) { } // fechou a janela antes
    }

    async void Copiar(object? sender, RoutedEventArgs e)
    {
        if (Clipboard is null) return;
        try { await Clipboard.SetTextAsync(daily!.Compor(agora)); Recado.Text = "Copiado."; }
        catch (Exception erro) when (erro is InvalidOperationException or TimeoutException) { Recado.Text = "Não consegui copiar."; }
    }
}
