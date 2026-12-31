using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Claudenete;

static class Testes
{
    static void Exigir(bool ok) { if (!ok) throw new Exception("Resultado inesperado."); }
    static void Falha<T>(Action acao) where T : Exception
    {
        try { acao(); } catch (T) { return; }
        throw new Exception("Não detectou " + typeof(T));
    }

    [STAThread]
    static void Main()
    {
        var raiz = Directory.CreateTempSubdirectory("claudenete-").FullName;
        try
        {
            var dir = Directory.CreateDirectory(Path.Combine(raiz, "a", "Loja")).FullName;
            var outra = Directory.CreateDirectory(Path.Combine(raiz, "b", "Loja")).FullName;
            using var b = new Caderno(raiz);
            var id = b.Adicionar(dir);
            Exigir(id != b.Adicionar(outra) && b.Adicionar(dir + "\\") == id);
            var pedido = new Pedido("Claude", dir, true, "Pedido de teste", "Texto", "1");
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido, (_, _) => true));
            b.Acesso(id, true, "Claude", Permissao.Perguntar);
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido with { Bug = false }, (_, _) => true));
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido with { Agente = "Codex" }, (_, _) => true));
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido with { Pasta = outra }, (_, _) => true));
            Falha<OperationCanceledException>(() => b.Solicitar(pedido, (_, _) => false));
            Exigir(b.Itens().Count == 0);
            var bug = b.Solicitar(pedido, (_, _) => true);
            Exigir(b.Solicitar(pedido, (_, _) => throw new Exception()) == bug);
            Falha<InvalidOperationException>(() => b.Solicitar(pedido with { Texto = "Outro" }, (_, _) => true));
            b.Acesso(id, false, "Copilot", Permissao.Permitir);
            var nota = pedido with { Bug = false, Agente = "Copilot" };
            Parallel.For(0, 2, _ =>
            {
                using var outro = new Caderno(raiz);
                outro.Solicitar(nota, (_, _) => throw new Exception());
            });
            Exigir(b.Itens().Count == 2);
            var antigo = b.Itens().Single(r => r.Id == bug);
            var salvo = b.Salvar(antigo with { Estado = "Resolvido" });
            Falha<InvalidOperationException>(() => b.Salvar(antigo));
            b.Vincular(bug, b.Itens().Single(r => !r.Bug).Id);
            Exigir(b.Relacionados(bug).Length == 1);
            b.Backup("teste");
            b.Salvar(salvo with { Excluido = true });
            b.Restaurar(b.Copias().Single(a => Path.GetFileName(a) == "teste.db"));
            Exigir(b.Itens().All(r => !r.Excluido) && b.Historico(bug).Count == 2);
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido, (_, _) => true));
            b.Acesso(id, true, "Claude", Permissao.Perguntar);
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido with { Chave = "2" }, (_, _) =>
            {
                b.Acesso(id, true, "Claude", Permissao.Bloquear);
                return true;
            }));
            b.Acesso(id, true, "Claude", Permissao.Permitir);
            var movida = Path.Combine(raiz, "movida");
            Directory.Move(dir, movida);
            b.Alterar(b.Projetos().Single(p => p.Id == id) with { Caminho = movida });
            Exigir(b.Acesso(id, true, "Claude") == Permissao.Bloquear);
            var cwd = Environment.CurrentDirectory;
            try
            {
                Environment.CurrentDirectory = movida;
                string[] args = ["--registrar", "Codex", "nota", "manual-1", "Anotação do agente", "Exemplo"];
                Exigir(PedidoLocal.Executar(args, raiz) == 3);
                b.Acesso(id, false, "Codex", Permissao.Permitir);
                Exigir(PedidoLocal.Executar(args, raiz) == 0);
                Exigir(PedidoLocal.Executar(args, raiz) == 0);
                Exigir(b.Itens().Count(i => i.Origem == "Codex") == 1);
            }
            finally { Environment.CurrentDirectory = cwd; }
            b.Opcao("ultimo/True", id);
            Console.WriteLine("OK: projetos, permissões, concorrência, revisões, backup e restauração.");
            Janela(raiz, b);
        }
        finally { Directory.Delete(raiz, true); }
    }
    static void Janela(string raiz, Caderno b)
    {
        var dialogos = new Thread(() =>
        {
            var app = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            foreach (var aceitar in new[] { false, true })
            {
                app.BeginInvoke(new Action(() =>
                {
                    var janela = PresentationSource.CurrentSources.OfType<PresentationSource>().Select(s => s.RootVisual).OfType<Window>().Single(w => w.Title.Contains("Aprovar registro"));
                    var acoes = (StackPanel)((DockPanel)janela.Content).Children[1];
                    if (aceitar) ((Button)acoes.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    else janela.Close();
                }));
                Exigir(PedidoLocal.Confirmar(b.Projetos()[0], new("Claude", raiz, true, "Revisão", "Conteúdo", "teste")) == aceitar);
            }
            Console.WriteLine("OK: fechar recusa e Salvar uma vez aprova.");
        });
        dialogos.SetApartmentState(ApartmentState.STA);
        dialogos.Start();
        dialogos.Join();
        var appWpf = new App();
        appWpf.InitializeComponent();
        var config = new Config();
        var menu = new Opcoes();
        menu.Ligar(config);
        var central = new Central(config, menu, () => { }) { LembrarTamanho = false, RaizTeste = raiz };
        var tela = (FrameworkElement)central.Content;
        void Foto(string nome, int largura = 1040)
        {
            tela.Measure(new Size(largura, 660));
            tela.Arrange(new Rect(0, 0, largura, 660));
            tela.UpdateLayout();
            var bmp = new RenderTargetBitmap(largura, 660, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(tela);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var arquivo = File.Create(Path.Combine(AppContext.BaseDirectory, nome + ".png"));
            png.Save(arquivo);
        }
        var host = (ContentControl)central.FindName("Trabalho");
        StackPanel Pagina() => (StackPanel)((StackPanel)host.Content).Children[1];
        void Clicar(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Botao(string nome) => Clicar(Pagina().Children.OfType<WrapPanel>().SelectMany(x => x.Children.OfType<Button>()).First(b => Equals(b.Content, nome)));
        Clicar((Button)central.FindName("Bugs"));
        Foto("bugs");
        Botao("Projeto e agentes");
        Foto("permissoes", 790);
        var caixas = Pagina().Children.OfType<StackPanel>().Single().Children.OfType<WrapPanel>().SelectMany(p => p.Children.OfType<CheckBox>()).ToList();
        void Alternar(int indice)
        {
            var c = caixas[indice];
            c.IsChecked = c.IsChecked != true;
            c.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        }
        var id = b.Opcao("ultimo/True");
        Alternar(0);
        Exigir(b.Acesso(id, true, "Claude") == Permissao.Perguntar);
        Alternar(1);
        Exigir(b.Acesso(id, true, "Claude") == Permissao.Permitir);
        Exigir(b.Acesso(id, false, "Claude") == Permissao.Bloquear);
        Alternar(0);
        Exigir(b.Acesso(id, true, "Claude") == Permissao.Bloquear && caixas[1].IsChecked == true);
        Alternar(2);
        Exigir(b.Acesso(id, false, "Claude") == Permissao.Perguntar);
        Console.WriteLine("OK: chaves independentes e confirmação ligada ao reativar.");
        Botao("‹ Voltar");
        Botao("+ Novo bug");
        Pagina().Children.OfType<TextBox>().First().Text = "Bug manual";
        Botao("Salvar");
        Exigir(b.Itens().Any(i => i.Titulo == "Bug manual"));
        Clicar((Button)central.FindName("Notas"));
        Botao("+ Nova anotação");
        Pagina().Children.OfType<TextBox>().First().Text = "Nota manual";
        Clicar((Button)central.FindName("Bugs"));
        Exigir(b.Itens().Any(i => i.Titulo == "Nota manual"));
        central.Close();
        Console.WriteLine("OK: navegação, criação manual e salvamento de nota ao trocar de aba.");
    }
}
