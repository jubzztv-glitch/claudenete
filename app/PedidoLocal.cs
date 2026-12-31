using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Claudenete;

internal static class PedidoLocal
{
    // Chamado antes de mudar o diretório ou sinalizar a instância do avatar.
    public static int Executar(string[] args, string? raizTeste = null)
    {
        try
        {
            long alvo = 0;
            bool editar = args.FirstOrDefault() == "--editar";
            if (args.Length != (editar ? 7 : 6) || (!editar && args[0] != "--registrar")
                || (editar && (!long.TryParse(args[6], out alvo) || alvo <= 0)) || args[2] is not ("bug" or "nota")) return 2;
            using var banco = new Caderno(raizTeste ?? Config.Pasta);
            banco.Solicitar(new(args[1], Environment.CurrentDirectory, args[2] == "bug", args[4], args[5], args[3]) { Alvo = alvo },
                (projeto, pedido) => CanalAprovacoes.Consultar(pedido.ComProjeto(projeto)) ?? Confirmar(projeto, pedido));
            return 0;
        }
        catch (UnauthorizedAccessException) { return 3; }
        catch (OperationCanceledException) { return 4; }
        catch (ArgumentException) { return 2; }
        catch (Exception) { return 5; }
    }

    public static bool Confirmar(PastaTrabalho projeto, Pedido pedido)
    {
        var janela = new Window
        {
            Title = "Claudenete · Aprovar registro",
            Width = 540,
            Height = 414,
            MinWidth = 400,
            MinHeight = 320,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = new SolidColorBrush(Color.FromRgb(16, 50, 56)),
            Foreground = Brushes.White
        };
        var painel = new DockPanel { Margin = new Thickness(22) };
        janela.Content = painel;
        var rotulo = new TextBlock
        {
            Text = $"{pedido.Pergunta()}\n{pedido.ComProjeto(projeto).Identificacao()}",
            FontSize = 16,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 14)
        };
        DockPanel.SetDock(rotulo, Dock.Top);
        painel.Children.Add(rotulo);
        var acoes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        DockPanel.SetDock(acoes, Dock.Bottom);
        painel.Children.Add(acoes);
        var nao = new Button { Content = "Recusar", IsCancel = true, Padding = new Thickness(16, 8, 16, 8) };
        var sim = new Button { Content = "Salvar uma vez", Padding = new Thickness(16, 8, 16, 8), Margin = new Thickness(10, 0, 0, 0) };
        sim.Click += (_, _) => janela.DialogResult = true;
        acoes.Children.Add(nao);
        acoes.Children.Add(sim);
        painel.Children.Add(new TextBox
        {
            Text = pedido.Titulo + "\n\n" + pedido.Texto,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontSize = 15,
            Padding = new Thickness(12)
        });
        janela.Loaded += (_, _) => nao.Focus();
        return janela.ShowDialog() == true;
    }
}
