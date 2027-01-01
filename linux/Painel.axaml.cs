using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

namespace Claudenete;

/// <summary>O que cada agente está fazendo em cada conversa. Um clique leva à janela dela.</summary>
public partial class Painel : UserControl
{
    string mostrando = "";

    public event Action<Aberta>? Escolheu;

    public Painel() => InitializeComponent();

    /// <summary>Só refaz as linhas se algo mudou, para não atrapalhar um clique.</summary>
    public void Encher(List<Aberta> abertas, Dictionary<string, Sessao> sessoes, DateTime agora)
    {
        var linhas = abertas.Where(a => !Sessao.Acabou(a, sessoes)).Select(a => (Aberta: a, Titulo: sessoes.GetValueOrDefault(a.Sessao)?.Titulo is { Length: > 0 } t ? t : a.Assunto,
            Estado: Estado(a, agora))).ToList();
        var novo = string.Join('\n', linhas.Select(l => $"{l.Aberta.Agente} {l.Aberta.Sessao} {l.Aberta.Projeto} {l.Titulo} {l.Estado}"));
        if (novo == mostrando) return;
        mostrando = novo;
        Conversas.Children.Clear();
        foreach (var (aberta, titulo, estado) in linhas) Conversas.Children.Add(Linha(aberta, titulo, estado.Texto, estado.Cor));
    }

    static (string Texto, string Cor) Estado(Aberta a, DateTime agora) => a.Momento switch
    {
        Momento.Pedido or Momento.Trabalhando => ("trabalhando", "#4DB8FF"),
        Momento.Esperando => ("espera você", "#FF9A5C"),
        Momento.Terminou => ("terminou", "#7ED9A0"),
        Momento.Erro => ("deu erro", "#FF8A80"),
        _ => ($"parada {Projeto.HaQuanto(agora - a.Desde)}", "#8FB0B4"),
    };

    Button Linha(Aberta aberta, string titulo, string estado, string cor)
    {
        var tinta = Brush.Parse(cor);
        var bolinha = new Ellipse { Width = 9, Height = 9, Fill = tinta, Margin = new(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var direita = new TextBlock { Text = estado, FontSize = 12, Foreground = tinta, Margin = new(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(direita, Dock.Right);
        var nomes = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nomes.Children.Add(new TextBlock { Text = $"{aberta.Agente} · {aberta.Projeto}", TextTrimming = TextTrimming.CharacterEllipsis });
        if (titulo != "") nomes.Children.Add(new TextBlock { Text = titulo, FontSize = 12, Opacity = 0.75, TextTrimming = TextTrimming.CharacterEllipsis });
        var linha = new Button { Classes = { "linha" }, Content = new DockPanel { Children = { bolinha, direita, nomes } } };
        ToolTip.SetTip(linha, "Ir para a janela desta conversa");
        AutomationProperties.SetName(linha, $"{aberta.Agente}, {aberta.Projeto}, {titulo}, {estado}");
        linha.Click += (_, _) => Escolheu?.Invoke(aberta);
        return linha;
    }
}
