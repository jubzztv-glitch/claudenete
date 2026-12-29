using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Claudenete;

/// <summary>Os projetos da pessoa: um clique abre no lugar escolhido em cima, e a escolha fica lembrada.</summary>
public partial class Lista : UserControl
{
    Destino? destino;
    string? vizinhanca; // a pasta onde está o projeto mais recente: um novo costuma ficar do lado

    /// <summary>Escolheu um projeto: onde abrir e qual pasta.</summary>
    public event Action<Destino, string>? Escolheu;

    /// <summary>Quer uma pasta que não está na lista: onde abrir e por onde começar a procurar.</summary>
    public event Action<Destino, string?>? PediuOutra;

    public Lista() => InitializeComponent();

    public void Encher(List<Destino> destinos, List<Projeto> projetos, Config config)
    {
        destino = destinos.Find(d => d.Nome == config.AbrirEm) ?? destinos.FirstOrDefault();
        Destinos.Children.Clear();
        foreach (var d in destinos)
        {
            var opcao = new RadioButton { Content = d.Nome, IsChecked = d == destino, Classes = { "opcao" } };
            ToolTip.SetTip(opcao, d.Dica);
            opcao.Click += (_, _) => { destino = d; config.AbrirEm = d.Nome; config.Salvar(); };
            Destinos.Children.Add(opcao);
        }

        var agora = DateTime.UtcNow;
        Projetos.Children.Clear();
        if (destino is not null)
            foreach (var p in projetos) Projetos.Children.Add(Linha(p, agora));
        Rolagem.ScrollToHome();

        vizinhanca = projetos.Count > 0 ? Path.GetDirectoryName(projetos[0].Pasta) : null;
        Onde.IsVisible = Outra.IsVisible = destino is not null;
        Recado.Text = destino is null ? "Não achei o VS Code, o Claude Code nem o app do Claude neste computador."
            : projetos.Count == 0 ? "Nenhum ainda. Escolha uma pasta para começar." : "";
        Recado.IsVisible = Recado.Text != "";
    }

    void PedirOutra(object? sender, RoutedEventArgs e)
    {
        if (destino is not null) PediuOutra?.Invoke(destino, vizinhanca);
    }

    Button Linha(Projeto projeto, DateTime agora)
    {
        var quando = new TextBlock
        {
            Text = Projeto.HaQuanto(agora - projeto.Quando), FontSize = 12, Opacity = 0.75,
            Margin = new(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(quando, Dock.Right);
        var linha = new Button
        {
            Classes = { "linha" },
            Content = new DockPanel { Children = { quando, new TextBlock { Text = projeto.Nome, TextTrimming = TextTrimming.CharacterEllipsis } } },
        };
        ToolTip.SetTip(linha, projeto.Pasta);
        AutomationProperties.SetName(linha, projeto.Nome);
        linha.Click += (_, _) => { if (destino is not null) Escolheu?.Invoke(destino, projeto.Pasta); };
        return linha;
    }
}
