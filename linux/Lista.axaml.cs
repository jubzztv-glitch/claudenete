using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Claudenete;

/// <summary>Os projetos da pessoa. Um clique mostra os programas que abrem a pasta, com o último usado marcado.</summary>
public partial class Lista : UserControl
{
    List<Destino> destinos = [];
    string pasta = "", ultimo = ""; // a pasta escolhida e o programa usado da última vez
    string? vizinhanca; // a pasta onde está o projeto mais recente: um novo costuma ficar do lado

    /// <summary>Escolheu um projeto: onde abrir e qual pasta.</summary>
    public event Action<Destino, string>? Escolheu;

    /// <summary>Quer uma pasta que não está na lista: por onde começar a procurar.</summary>
    public event Action<string?>? PediuOutra;

    public Lista() => InitializeComponent();

    public void Encher(List<Destino> destinos, List<Projeto> projetos, Config config)
    {
        (this.destinos, ultimo) = (destinos, config.AbrirEm);
        Paginar(false);
        var agora = DateTime.UtcNow;
        Projetos.Children.Clear();
        if (destinos.Count > 0)
            foreach (var p in projetos) Projetos.Children.Add(Linha(p, agora));
        Rolagem.ScrollToHome();

        vizinhanca = projetos.Count > 0 ? Path.GetDirectoryName(projetos[0].Pasta) : null;
        Outra.IsVisible = destinos.Count > 0;
        Recado.Text = destinos.Count == 0 ? "Não achei o VS Code, o IntelliJ, o Claude Code nem o app do Claude neste computador."
            : projetos.Count == 0 ? "Nenhum ainda. Escolha uma pasta para começar." : "";
        Recado.IsVisible = Recado.Text != "";
    }

    void PedirOutra(object? sender, RoutedEventArgs e) => PediuOutra?.Invoke(vizinhanca);

    void Voltar(object? sender, RoutedEventArgs e) => Paginar(false);

    void Paginar(bool programas) => (PaginaDestinos.IsVisible, PaginaProjetos.IsVisible) = (programas, !programas);

    /// <summary>Mostra os programas para abrir a pasta. Com um só, já abre nele e devolve falso.</summary>
    public bool Perguntar(string pasta)
    {
        this.pasta = pasta;
        if (destinos.Count == 1) { Escolheu?.Invoke(destinos[0], pasta); return false; }
        Escolhido.Text = Path.GetFileName(pasta.TrimEnd('/'));
        ToolTip.SetTip(Escolhido, pasta);
        Destinos.Children.Clear();
        foreach (var d in destinos)
        {
            var linha = Linha(d.Nome, d.Nome == ultimo ? "último usado" : "", d.Dica);
            linha.Click += (_, _) => Escolheu?.Invoke(d, this.pasta);
            Destinos.Children.Add(linha);
        }
        Paginar(true);
        return true;
    }

    Button Linha(Projeto projeto, DateTime agora)
    {
        var linha = Linha(projeto.Nome, Projeto.HaQuanto(agora - projeto.Quando));
        ToolTip.SetTip(linha, projeto.Pasta);
        linha.Click += (_, _) => Perguntar(projeto.Pasta);
        return linha;
    }

    static Button Linha(string nome, string lado, string embaixo = "")
    {
        var aoLado = new TextBlock { Text = lado, FontSize = 12, Opacity = 0.75, Margin = new(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(aoLado, Dock.Right);
        var conteudo = new StackPanel { Children = { new DockPanel { Children = { aoLado, new TextBlock { Text = nome, TextTrimming = TextTrimming.CharacterEllipsis } } } } };
        if (embaixo != "") conteudo.Children.Add(new TextBlock { Text = embaixo, FontSize = 12, Opacity = 0.75, TextWrapping = TextWrapping.Wrap });
        var linha = new Button { Classes = { "linha" }, Content = conteudo };
        AutomationProperties.SetName(linha, nome);
        return linha;
    }
}
