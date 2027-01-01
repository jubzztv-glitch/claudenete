using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Claudenete;

/// <summary>A escolha de agente ao abrir um projeto, a lista de conversas e as conexões da aba Agentes.</summary>
static class Conexoes
{
    static void Exigir(bool certo, string nome)
    {
        if (!certo) throw new Exception("FALHA: " + nome);
        Console.WriteLine("ok    " + nome);
    }

    static void Foto(FrameworkElement tela, string nome, double largura)
    {
        tela.Measure(new Size(largura, double.PositiveInfinity));
        tela.Arrange(new Rect(new Size(largura, tela.DesiredSize.Height)));
        tela.UpdateLayout();
        var bmp = new RenderTargetBitmap((int)largura, (int)Math.Ceiling(tela.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bmp.Render(tela);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using var arquivo = File.Create(Path.Combine(AppContext.BaseDirectory, nome + ".png"));
        png.Save(arquivo);
    }

    static IEnumerable<T> Dentro<T>(DependencyObject raiz) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(raiz); i++)
        {
            var filho = VisualTreeHelper.GetChild(raiz, i);
            if (filho is T achado) yield return achado;
            foreach (var neto in Dentro<T>(filho)) yield return neto;
        }
    }

    public static void Rodar()
    {
        Destino Em(string nome, string agente) => new(nome, "Abre a pasta", _ => new("nada"), agente);
        Destino[] doClaude = [Em("VS Code", "Claude"), Em("Terminal", "Claude"), Em("App", "Claude")];
        Destino[] todos = [.. doClaude, Em("VS Code", "Codex"), Em("Terminal", "Codex"), Em("App", "Codex"), Em("VS Code", "Copilot")];
        var lista = new Lista();
        Destino? escolhido = null;
        lista.Escolheu += (destino, _) => escolhido = destino;
        string Linhas() => string.Join(",", lista.Destinos.Children.OfType<Button>().Select(b => System.Windows.Automation.AutomationProperties.GetName(b)));
        ToggleButton Agente(string nome) => lista.QuaisAgentes.Children.OfType<ToggleButton>().Single(b => (string)b.Content == nome);

        lista.Encher([.. todos], [], new Config { AbrirEm = "Terminal", AbrirCom = "Codex" });
        lista.Perguntar(@"C:\Projetos\loja");
        Exigir(Agente("Codex").IsChecked == true && Agente("Claude").IsChecked == false && Linhas() == "VS Code,Terminal,App", "abre no último agente usado");
        Foto(lista, "abrir-com-codex", 300);
        Agente("Copilot").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Exigir(Agente("Copilot").IsChecked == true && Agente("Codex").IsChecked == false && Linhas() == "VS Code", "trocar de agente troca os programas");
        Foto(lista, "abrir-com-copilot", 300);
        lista.Destinos.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Exigir(escolhido == todos[^1], "abre com o agente escolhido");
        lista.Encher([.. doClaude], [], new Config { AbrirEm = "Terminal" });
        lista.Perguntar(@"C:\Projetos\loja");
        Exigir(lista.EscolhaDeAgente.Visibility == Visibility.Collapsed && Linhas() == "VS Code,Terminal,App", "só com o Claude, não pergunta o agente");

        var painel = new Painel();
        var agora = DateTime.UtcNow;
        painel.Encher([new("a", "loja", "arruma o carrinho", "", Momento.Esperando, agora, "Codex"), new("b", "loja", "revisa os testes", "", Momento.Trabalhando, agora),
            new("c", "site", "", "", Momento.Terminou, agora, "Copilot"), new("d", "velha", "", "", Momento.Ociosa, agora, "Codex")], [], agora);
        Exigir(painel.Conversas.Children.Count == 3, "a lista de conversas não guarda as paradas do Codex");
        Foto(painel, "conversas", 320);

        var temp = Directory.CreateTempSubdirectory("claudenete-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(temp, "Codex"));
            var agentes = new OpcoesAgentes { DataContext = new PreferenciasAgentes(), Ligar = nome => new(nome, Path.Combine(temp, nome), @"C:\Claudenete.exe") };
            var fundo = new Border { Background = Brushes.DarkSlateGray, Padding = new Thickness(16), Child = agentes };
            agentes.MostrarLigacoes();
            Foto(fundo, "conexoes-antes", 800);
            Button Botao(string nome) => Dentro<Button>(agentes.Ligacoes).Single(b => System.Windows.Automation.AutomationProperties.GetName(b) == nome);
            Exigir(Botao("Conectar Codex").IsEnabled && !Botao("Conectar Copilot").IsEnabled, "só conecta o que existe neste computador");
            Botao("Conectar Codex").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Foto(fundo, "conexoes-depois", 800);
            Exigir(File.Exists(Path.Combine(temp, "Codex", "hooks.json")) && agentes.AvisoDaLigacao.Text.Contains("Hooks"), "conectar o Codex avisa do passo que falta");
            Botao("Desconectar Codex").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Exigir(!File.Exists(Path.Combine(temp, "Codex", "hooks.json")), "desconectar não deixa nada");
            Directory.CreateDirectory(Path.Combine(temp, "Copilot"));
            agentes.MostrarLigacoes();
            Botao("Conectar Copilot").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Foto(fundo, "conexoes-copilot", 800);
            Exigir(agentes.CaixaDoAviso.Visibility == Visibility.Visible && agentes.TituloDaLigacao.Text.Contains("conversa nova"), "conectar o Copilot avisa que as conversas abertas não valem");
        }
        finally { Directory.Delete(temp, true); }
    }
}
