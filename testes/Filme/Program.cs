// Grava o vídeo do README sem abrir janela: desenha as telas de verdade quadro a quadro, com projetos e registros inventados.
//   dotnet run --project testes/Filme -- <pasta dos quadros> <pasta com os .bicho>
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Claudenete;

static class Filme
{
    const int L = 1280, A = 800, PorSegundo = 12;
    static string saida = "";
    static int quadro;
    static Point mouse = new(1120, 660);
    static double clique = 9;
    static string legenda = "";
    static readonly Stopwatch relogio = Stopwatch.StartNew();

    sealed class Camada(FrameworkElement tela, double x, double y, double l, double a)
    {
        public FrameworkElement Tela = tela;
        public double X = x, Y = y, L = l, A = a, Alfa, Alvo;
    }
    static Camada terminal = null!, central = null!, avatar = null!, fila = null!, balao = null!;
    static Camada? convite;

    [STAThread]
    static void Main(string[] args)
    {
        saida = Directory.CreateDirectory(args[0]).FullName;
        Environment.SetEnvironmentVariable("CLAUDENETE_PERSONAGENS", Path.GetFullPath(args[1]));
        new App { SomenteRecursos = true, ShutdownMode = ShutdownMode.OnExplicitShutdown }.InitializeComponent();
        var raiz = Directory.CreateTempSubdirectory("claudenete-filme-").FullName;
        try { Gravar(raiz); }
        finally { try { Directory.Delete(raiz, true); } catch (IOException) { } }
        Console.WriteLine($"{quadro} quadros, {quadro / (double)PorSegundo:0.0} s");
    }

    static (Registro daily, long loja) Semear(string raiz)
    {
        using var b = new Caderno(raiz);
        long Projeto(string nome) => b.Adicionar(Directory.CreateDirectory(Path.Combine(raiz, "projetos", nome)).FullName);
        long loja = Projeto("loja-de-bolos"), jogo = Projeto("meu-jogo"), site = Projeto("site-da-banda");
        void Bug(long p, string titulo, string texto, string estado, string prioridade, string origem, string tags) =>
            b.Salvar(new(true, p, titulo, texto) { Estado = estado, Prioridade = prioridade, Origem = origem, Tags = tags });
        Bug(site, "Agenda de shows não abre no celular", "O menu cobre a lista em telas pequenas.", "Resolvido", "Média", "Codex", "celular");
        Bug(jogo, "Chefe final atravessa a parede", "Acontece quando ele pula no canto da arena.", "Em andamento", "Alta", "Claude", "física");
        Bug(loja, "Carrinho soma o frete duas vezes", "Ao voltar da tela de pagamento, o frete entra de novo no total.", "Aberto", "Alta", "Copilot", "carrinho, pagamento");
        void Nota(long p, string titulo, string texto, string origem, bool fixa = false) =>
            b.Salvar(new(false, p, titulo, texto) { Origem = origem, Fixada = fixa });
        Nota(site, "Fotos do próximo show", "Pedir à banda as fotos em alta antes de trocar a capa.", "Manual");
        Nota(jogo, "Ideia para a fase 3", "Plataformas que somem no ritmo da música.", "Manual");
        Nota(loja, "Como o frete é calculado", "A conta fica em frete.py e usa o CEP da loja como origem.", "Claude", true);
        var hoje = DateTime.Today;
        void Lembrete(long p, string titulo, string texto, DateTime quando, Frequencia f) =>
            b.Salvar(new(false, p, titulo, texto) { Agenda = new(quando, f, quando.Day) });
        Lembrete(loja, "Renovar o domínio", "Conferir o cartão antes.", hoje.AddDays(3).AddHours(10), Frequencia.Unica);
        Lembrete(jogo, "Backup das fases", "", hoje.AddDays(1).AddHours(18), Frequencia.Semanal);
        Lembrete(site, "Cobrar as fotos", "Falar com o baterista.", hoje.AddDays(5).AddHours(14), Frequencia.Unica);
        var ontem = hoje.AddDays(-1);
        void Feito(long p, string titulo, string texto, string origem) => b.Salvar(new(false, p, titulo, texto)
            { Origem = origem, Agenda = new(ontem, Frequencia.Unica, ontem.Day) { Categoria = Categoria.Atividade } });
        Feito(loja, "Corrigi o total do carrinho", "O frete entra uma vez só.", "Copilot");
        Feito(jogo, "Novo pulo do chefe final", "Não atravessa mais a parede.", "Claude");
        Feito(site, "Agenda de shows no celular", "O menu não cobre mais a lista.", "Codex");
        b.Opcao("ultimo/True", -1);
        b.Opcao("ultimo/False", -1);
        b.Programar(Categoria.Convite, TimeSpan.FromHours(9), hoje.AddHours(8));
        b.Salvar(new(false, loja, "Planejar a semana", "Escolher o que entra na loja.")
        {
            Agenda = b.Agendar(new Plano(hoje, Frequencia.Semanal, 1) { Modelo = Modelo.Reuniao }, Categoria.Personalizado, TimeSpan.FromHours(15), hoje)
        });
        return (b.Itens(true).Single(r => r.Agenda!.Categoria == Categoria.Convite), loja);
    }

    static void Gravar(string raiz)
    {
        var (daily, _) = Semear(raiz);
        var config = new Config { PaineisRecolhidos = true };
        config.Agentes.Ativa = config.Agentes.Claude = config.Agentes.Codex = config.Agentes.Copilot = true;
        var ela = new Personagem(config);
        var palco = (Palco)typeof(Personagem).GetField("palco", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(ela)!;
        palco.Tocar(true);
        var menu = new Opcoes();
        menu.Ligar(config);
        var janela = new Central(config, menu, () => palco.Configurar(config)) { LembrarTamanho = false, RaizTeste = raiz, PersonagemAtivo = palco.Tela };
        Console.WriteLine($"mínimo da Central: {janela.MinWidth}x{janela.MinHeight}");
        var fala = new Balao();
        central = new((FrameworkElement)janela.Content, 36, 30, 860, 672) { Alfa = 1, Alvo = 1 };
        avatar = new((FrameworkElement)ela.Content, 905, 352, 360, 343) { Alfa = 1, Alvo = 1 };
        fila = new((FrameworkElement)ela.Fila.Content, 462, 322, 430, 374);
        balao = new((FrameworkElement)fala.Content, 0, 0, 0, 0);
        var linhas = new TextBlock { FontFamily = new("Consolas"), FontSize = 17, Foreground = new SolidColorBrush(Color.FromRgb(0xD8, 0xE4, 0xE6)),
            Margin = new Thickness(22, 16, 22, 16), TextWrapping = TextWrapping.Wrap, LineHeight = 27 };
        var barra = new Border { Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x33, 0x38)), CornerRadius = new CornerRadius(12, 12, 0, 0), Height = 38,
            Child = new TextBlock { Text = "Terminal · loja-de-bolos", Foreground = Brushes.White, FontSize = 14, Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center } };
        var pilha = new DockPanel();
        DockPanel.SetDock(barra, Dock.Top);
        pilha.Children.Add(barra);
        pilha.Children.Add(linhas);
        terminal = new(new Border { Background = new SolidColorBrush(Color.FromRgb(0x14, 0x1A, 0x1D)), CornerRadius = new CornerRadius(12), Child = pilha }, 60, 70, 700, 300);
        Soltar();

        void Dizer(string conversa, string texto)
        {
            (fala.Conversa.Text, fala.Texto.Text) = (conversa, texto);
            balao.Tela.Measure(new Size(320, 300));
            var t = balao.Tela.DesiredSize;
            (balao.L, balao.A, balao.X, balao.Y, balao.Alvo) = (t.Width, t.Height, avatar.X + (avatar.L - t.Width) / 2, avatar.Y - t.Height + 10, 1);
        }

        // 1. Os personagens
        legenda = "Escolha quem fica na sua tela";
        Esperar(1.2);
        foreach (var nome in new[] { "Kyra", "Estrela", "Claudenei", "Lua", "Claudenete" })
        {
            Clicar(central, janela.Trocar, .5);
            Esperar(.25);
            var item = janela.Miniaturas.Children.OfType<Button>().First(x => System.Windows.Automation.AutomationProperties.GetName(x).StartsWith(nome));
            item.BringIntoView();
            Esperar(.1);
            Clicar(central, item, .4);
            Esperar(.35);
            Clicar(central, janela.Confirmar, .45);
            Esperar(1.0);
        }

        // 2. As páginas, com registros
        legenda = "Bugs, anotações, lembretes e ritos de cada projeto";
        foreach (var pagina in new[] { janela.Bugs, janela.Notas, janela.Lembretes, janela.Daily })
        {
            Clicar(central, pagina, .55);
            Esperar(1.2);
            if (janela.Rolagem.ScrollableHeight > 20) Rolar(janela.Rolagem, Math.Min(330, janela.Rolagem.ScrollableHeight), .9);
            Esperar(.8);
        }

        // 3. O pedido de permissão
        central.Alvo = 0;
        legenda = "O agente pede, você decide";
        terminal.Alvo = 1;
        linhas.Text = "PS C:\\projetos\\loja-de-bolos> copilot\n\n> ";
        Ir(new(820, 560), .5);
        const string fala1 = "o cupom vencido ainda dá desconto. anota na Claudenete";
        for (int i = 2; i < fala1.Length + 2; i += 2)
        {
            linhas.Text = "PS C:\\projetos\\loja-de-bolos> copilot\n\n> " + fala1[..Math.Min(i, fala1.Length)];
            Quadro();
        }
        ela.Mostrar(Momento.Trabalhando);
        Esperar(1.5);
        var pedido = new Pedido("Copilot", @"C:\projetos\loja-de-bolos", true, "Cupom vencido ainda dá desconto",
            "O carrinho aceita o cupom BOLO10 depois da data final.\nFalta conferir a validade antes de aplicar.", "filme");
        var resposta = ela.Fila.Pedir(pedido, CancellationToken.None);
        ela.Mostrar(Momento.Esperando);
        Esperar(1.8);
        Clicar(avatar, ela.Sino, .7);
        fila.Alvo = 1;
        Esperar(2.4);
        Clicar(fila, ela.Fila.Sim, .7);
        if (!resposta.IsCompleted) Esperar(.2);
        if (!resposta.Result) throw new Exception("O pedido não foi aprovado.");
        fila.Alvo = 0;
        linhas.Text += "\n\nAnotado como bug em loja-de-bolos.";
        ela.Mostrar(Momento.Terminou);
        Dizer("Copilot · loja-de-bolos", "Terminei.");
        Esperar(2.4);
        balao.Alvo = terminal.Alvo = 0;

        // 4. O aviso da Daily
        legenda = "E a sua Daily chega pronta";
        ela.Mostrar(Momento.Ociosa);
        Esperar(.8);
        var aviso = new Convite(daily, 1, (_, _) => { }, () => { });
        var corpo = (FrameworkElement)aviso.Content;
        corpo.Measure(new Size(368, 600));
        convite = new(corpo, avatar.X - 372, 690 - corpo.DesiredSize.Height, 368, corpo.DesiredSize.Height) { Alvo = 1 };
        Esperar(2.4);
        Clicar(convite, aviso.Abrir, .8);
        convite.Alvo = 0;
        janela.VerAgenda(daily);
        central.Alvo = 1;
        Esperar(1.8);
        Rolar(janela.Rolagem, Math.Min(420, janela.Rolagem.ScrollableHeight), 1.6);
        Esperar(2.6);
        palco.Tocar(false);
    }

    static void Rolar(ScrollViewer rolagem, double ate, double segundos)
    {
        int n = (int)(segundos * PorSegundo);
        for (int i = 1; i <= n; i++) { rolagem.ScrollToVerticalOffset(ate * Suave(i / (double)n)); Quadro(); }
    }

    static double Suave(double t) => t * t * (3 - 2 * t);
    static void Esperar(double segundos) { for (int i = 0; i < Math.Round(segundos * PorSegundo); i++) Quadro(); }

    static void Ir(Point alvo, double segundos)
    {
        var de = mouse;
        int n = Math.Max(1, (int)(segundos * PorSegundo));
        for (int i = 1; i <= n; i++) { mouse = de + (alvo - de) * Suave(i / (double)n); Quadro(); }
    }

    static void Clicar(Camada onde, ButtonBase botao, double segundos)
    {
        Arrumar(onde);
        var p = botao.TranslatePoint(new(botao.ActualWidth / 2, botao.ActualHeight / 2), onde.Tela);
        Ir(new(onde.X + p.X, onde.Y + p.Y), segundos);
        clique = 0;
        Quadro();
        botao.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Quadro();
    }

    static void Arrumar(Camada c)
    {
        c.Tela.Measure(new Size(c.L, c.A));
        c.Tela.Arrange(new Rect(0, 0, c.L, c.A));
        c.Tela.UpdateLayout();
    }

    /// <summary>Deixa o WPF trabalhar até a hora do próximo quadro: a atuação e o balanço do sino correm no tempo deles.</summary>
    static void Soltar()
    {
        var espera = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.InvokeAsync(() => espera.Continue = false, DispatcherPriority.ApplicationIdle);
        Dispatcher.PushFrame(espera);
    }

    static TimeSpan proximo;
    static void Quadro()
    {
        do { Soltar(); if (relogio.Elapsed < proximo) Thread.Sleep(3); } while (relogio.Elapsed < proximo);
        proximo = relogio.Elapsed + TimeSpan.FromSeconds(1d / PorSegundo);
        var tudo = new DrawingVisual();
        using (var d = tudo.RenderOpen())
        {
            d.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x5D, 0x7C, 0x8C), Color.FromRgb(0x2B, 0x45, 0x55), 60), null, new(0, 0, L, A));
            foreach (var c in new[] { terminal, central, avatar, fila, convite, balao })
            {
                if (c == null) continue;
                c.Alfa += Math.Clamp(c.Alvo - c.Alfa, -.34, .34);
                if (c.Alfa <= 0.01 || c.L < 1) continue;
                Arrumar(c);
                var foto = new RenderTargetBitmap((int)Math.Ceiling(c.L), (int)Math.Ceiling(c.A), 96, 96, PixelFormats.Pbgra32);
                foto.Render(c.Tela);
                d.PushOpacity(c.Alfa);
                d.DrawImage(foto, new(c.X, c.Y + (1 - c.Alfa) * 12, foto.Width, foto.Height));
                d.Pop();
            }
            var texto = new FormattedText(legenda, new("pt-BR"), FlowDirection.LeftToRight,
                new Typeface(new("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 25, Brushes.White, 1);
            var faixa = new Rect((L - texto.Width) / 2 - 24, 728, texto.Width + 48, 50);
            d.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(0xD8, 0x0B, 0x2A, 0x30)), null, faixa, 25, 25);
            d.DrawText(texto, new(faixa.X + 24, faixa.Y + (50 - texto.Height) / 2));
            if (clique < 5)
            {
                double raio = 8 + clique * 5;
                d.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb((byte)(230 - clique * 45), 255, 136, 75)), 4), mouse, raio, raio);
                clique++;
            }
            d.PushTransform(new TranslateTransform(mouse.X, mouse.Y));
            d.DrawGeometry(Brushes.White, new Pen(new SolidColorBrush(Color.FromRgb(20, 30, 35)), 1.6),
                Geometry.Parse("M0,0 L0,24 L6,18.5 L10,27.5 L14,25.8 L10.2,17 L18,17 Z"));
            d.Pop();
        }
        var final = new RenderTargetBitmap(L, A, 96, 96, PixelFormats.Pbgra32);
        final.Render(tudo);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(final));
        using var arquivo = File.Create(Path.Combine(saida, $"{quadro++:0000}.png"));
        png.Save(arquivo);
    }
}
