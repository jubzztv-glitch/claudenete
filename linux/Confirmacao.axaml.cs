using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

namespace Claudenete;

public partial class Confirmacao : Window
{
    public Confirmacao() => InitializeComponent();
}

internal static partial class PedidoLocal
{
    public static bool Confirmar(PastaTrabalho projeto, Pedido pedido)
    {
        // Só o pedido sem avatar e com confirmação precisa de uma tela.
        if (Application.Current == null) Programa.Montar().SetupWithoutStarting();
        var janela = new Confirmacao();
        janela.Rotulo.Text = $"{pedido.Pergunta()}\n{pedido.ComProjeto(projeto).Identificacao()}";
        janela.Conteudo.Text = pedido.Titulo + "\n\n" + pedido.Detalhes;
        var espera = new DispatcherFrame();
        bool aceitou = false;
        janela.Nao.Click += (_, _) => janela.Close();
        janela.Sim.Click += (_, _) => { aceitou = true; janela.Close(); };
        janela.KeyDown += (_, e) => { if (e.Key == Key.Escape) janela.Close(); };
        janela.Opened += (_, _) => janela.Nao.Focus();
        janela.Closed += (_, _) => espera.Continue = false;
        janela.Show();
        Dispatcher.UIThread.PushFrame(espera);
        return aceitou;
    }
}
