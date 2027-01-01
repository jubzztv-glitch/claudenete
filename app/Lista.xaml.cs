#if LINUX
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
#endif

namespace Claudenete;

/// <summary>Os projetos da pessoa. Um clique mostra os programas que abrem a pasta, com o último usado marcado.</summary>
public partial class Lista : UserControl
{
    List<Destino> destinos = [];
    string pasta = "", ultimo = "", agente = ""; // a pasta escolhida e o programa e o agente usados da última vez
    string? vizinhanca; // a pasta onde está o projeto mais recente: um novo costuma ficar do lado

    /// <summary>Escolheu um projeto: onde abrir e qual pasta.</summary>
    public event Action<Destino, string>? Escolheu;

    /// <summary>Quer uma pasta que não está na lista: por onde começar a procurar.</summary>
    public event Action<string?>? PediuOutra;

#if !LINUX
    public Lista()
    {
        InitializeComponent();
        // Como no menu de opções: sem isto o clique e a roda passariam para ela.
        MouseLeftButtonDown += (_, e) => e.Handled = true;
        MouseWheel += (_, e) => e.Handled = true;
    }

    public void Encher(List<Destino> destinos, List<Projeto> projetos, Config config)
    {
        (this.destinos, ultimo, agente) = (destinos, config.AbrirEm, config.AbrirCom);
        Paginar(false);
        var agora = DateTime.UtcNow;
        Projetos.Children.Clear();
        if (destinos.Count > 0)
            foreach (var p in projetos) Projetos.Children.Add(Linha(p, agora));
        Rolagem.ScrollToTop();

        vizinhanca = projetos.Count > 0 ? System.IO.Path.GetDirectoryName(projetos[0].Pasta) : null;
        Outra.Visibility = destinos.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        Recado.Text = destinos.Count == 0 ? "Não achei o VS Code, o IntelliJ, o Claude, o Codex nem o Copilot neste computador."
            : projetos.Count == 0 ? "Nenhum ainda. Escolha uma pasta para começar." : "";
        Recado.Visibility = Recado.Text == "" ? Visibility.Collapsed : Visibility.Visible;
    }

    void PedirOutra(object sender, RoutedEventArgs e) => PediuOutra?.Invoke(vizinhanca);

    void Voltar(object sender, RoutedEventArgs e) => Paginar(false);

    void Paginar(bool programas) =>
        (PaginaDestinos.Visibility, PaginaProjetos.Visibility) = programas ? (Visibility.Visible, Visibility.Collapsed) : (Visibility.Collapsed, Visibility.Visible);

#endif

    /// <summary>Mostra os agentes e os programas para abrir a pasta. Com um só, já abre nele e devolve falso.</summary>
    public bool Perguntar(string pasta)
    {
        this.pasta = pasta;
        if (destinos.Count == 1) { Escolheu?.Invoke(destinos[0], pasta); return false; }
        Escolhido.Text = System.IO.Path.GetFileName(pasta.TrimEnd(System.IO.Path.DirectorySeparatorChar)) is { Length: > 0 } nome ? nome : pasta;
        var usado = agente;
        var nomes = destinos.Select(d => d.Agente).Distinct().ToList();
        // Com um agente só, não há o que escolher, e a tela fica como sempre foi.
#if LINUX
        ToolTip.SetTip(Escolhido, pasta);
        EscolhaDeAgente.IsVisible = nomes.Count > 1;
#else
        Escolhido.ToolTip = pasta;
        EscolhaDeAgente.Visibility = nomes.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
#endif
        QuaisAgentes.Children.Clear();
        foreach (var outro in nomes)
        {
#if LINUX
            var botao = new ToggleButton { Classes = { "opcao" }, Content = outro };
#else
            var botao = new ToggleButton { Style = (Style)FindResource("Opcao"), Content = outro };
#endif
            botao.Click += (_, _) => Trocar(outro, usado);
            QuaisAgentes.Children.Add(botao);
        }
        Trocar(nomes.Contains(usado) ? usado : nomes[0], usado);
        Paginar(true);
        return true;
    }

    /// <summary>Marca o agente e mostra só onde ele abre.</summary>
    void Trocar(string nome, string usado)
    {
        foreach (ToggleButton botao in QuaisAgentes.Children) botao.IsChecked = Equals(botao.Content, nome);
        Destinos.Children.Clear();
        foreach (var d in destinos.Where(d => d.Agente == nome))
        {
            var linha = Linha(d.Nome, d.Nome == ultimo && (usado == "" || usado == nome) ? "último usado" : "", d.Dica);
            linha.Click += (_, _) => Escolheu?.Invoke(d, pasta);
            Destinos.Children.Add(linha);
        }
    }

#if !LINUX
    Button Linha(Projeto projeto, DateTime agora)
    {
        var linha = Linha(projeto.Nome, Projeto.HaQuanto(agora - projeto.Quando));
        linha.ToolTip = projeto.Pasta;
        linha.Click += (_, _) => Perguntar(projeto.Pasta);
        return linha;
    }

    Button Linha(string nome, string lado, string embaixo = "")
    {
        var aoLado = new TextBlock { Text = lado, FontSize = 12, Opacity = 0.75, Margin = new(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(aoLado, Dock.Right);
        var conteudo = new StackPanel { Children = { new DockPanel { Children = { aoLado, new TextBlock { Text = nome, TextTrimming = TextTrimming.CharacterEllipsis } } } } };
        if (embaixo != "") conteudo.Children.Add(new TextBlock { Text = embaixo, FontSize = 12, Opacity = 0.75, TextWrapping = TextWrapping.Wrap });
        var linha = new Button { Style = (Style)FindResource("Linha"), Content = conteudo };
        System.Windows.Automation.AutomationProperties.SetName(linha, nome);
        return linha;
    }
#endif
}
