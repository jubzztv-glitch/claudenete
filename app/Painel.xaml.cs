using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Claudenete;

/// <summary>O que o Claude está fazendo em cada conversa. Um clique leva à janela dela.</summary>
public partial class Painel : UserControl
{
    string mostrando = "";

    public event Action<Aberta>? Escolheu;

    public Painel()
    {
        InitializeComponent();
        // Como no menu de opções: sem isto o clique e a roda passariam para ela.
        MouseLeftButtonDown += (_, e) => e.Handled = true;
        MouseWheel += (_, e) => e.Handled = true;
    }

    /// <summary>Só refaz as linhas se algo mudou, para não atrapalhar um clique.</summary>
    public void Encher(List<Aberta> abertas, Dictionary<string, Sessao> sessoes, DateTime agora)
    {
        // Janela fechada sem despedida: a conversa parada que não está mais no registro já acabou.
        var linhas = abertas.Where(a => a.Momento != Momento.Ociosa || sessoes.Count == 0 || sessoes.ContainsKey(a.Sessao)).Select(a => (Aberta: a, Titulo: sessoes.GetValueOrDefault(a.Sessao)?.Titulo is { Length: > 0 } t ? t : a.Assunto,
            Estado: Estado(a, agora))).ToList();
        var novo = string.Join('\n', linhas.Select(l => $"{l.Aberta.Sessao} {l.Aberta.Projeto} {l.Titulo} {l.Estado}"));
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
        var tinta = (Brush)new BrushConverter().ConvertFromInvariantString(cor)!;
        var bolinha = new Ellipse { Width = 9, Height = 9, Fill = tinta, Margin = new(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var direita = new TextBlock { Text = estado, FontSize = 12, Foreground = tinta, Margin = new(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(direita, Dock.Right);
        var nomes = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nomes.Children.Add(new TextBlock { Text = aberta.Projeto, TextTrimming = TextTrimming.CharacterEllipsis });
        if (titulo != "") nomes.Children.Add(new TextBlock { Text = titulo, FontSize = 12, Opacity = 0.75, TextTrimming = TextTrimming.CharacterEllipsis });
        var linha = new Button
        {
            Style = (Style)FindResource("Linha"), ToolTip = "Ir para a janela desta conversa",
            Content = new DockPanel { Children = { bolinha, direita, nomes } },
        };
        AutomationProperties.SetName(linha, $"{aberta.Projeto}, {titulo}, {estado}");
        linha.Click += (_, _) => Escolheu?.Invoke(aberta);
        return linha;
    }
}
