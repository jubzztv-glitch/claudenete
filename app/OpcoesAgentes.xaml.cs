using System.Windows;
using System.Windows.Controls;

namespace Claudenete;

public partial class OpcoesAgentes : UserControl
{
    internal event Func<bool>? Alterado;

    public OpcoesAgentes() => InitializeComponent();

    void Salvar(object sender, RoutedEventArgs e)
    {
        Erro.Visibility = Alterado?.Invoke() == false ? Visibility.Visible : Visibility.Collapsed;
    }
}
