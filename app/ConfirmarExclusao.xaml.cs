using System.Windows;
using System.Windows.Input;

namespace Claudenete;

public partial class ConfirmarExclusao : Window
{
    internal ConfirmarExclusao(Registro item)
    {
        InitializeComponent();
        Title = item.Agenda != null ? "Excluir lembrete" : item.Bug ? "Excluir bug" : "Excluir anotação";
        Pergunta.Text = Title + "?";
        Numero.Text = $"#{item.Id}";
        Nome.Text = item.Titulo;
    }

    void Arrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    void Confirmar(object sender, RoutedEventArgs e) => DialogResult = true;
}
