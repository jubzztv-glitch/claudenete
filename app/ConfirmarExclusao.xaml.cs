#if LINUX
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
#else
using System.Windows;
using System.Windows.Input;
#endif

namespace Claudenete;

#if LINUX
internal partial class ConfirmarExclusao : Window
#else
public partial class ConfirmarExclusao : Window
#endif
{
    internal ConfirmarExclusao(Registro item)
    {
        InitializeComponent();
        Title = item.Agenda?.Categoria == Categoria.Personalizado ? "Excluir rito" : item.Agenda?.Categoria is Categoria.Atividade or Categoria.Resumo ? "Excluir registro de Ritos" : item.Agenda != null ? "Excluir lembrete" : item.Bug ? "Excluir bug" : "Excluir anotação";
        if (item.Agenda?.Categoria == Categoria.Personalizado)
            Consequencia.Text = "O agendamento será excluído. Os encontros anteriores continuarão no histórico de Ritos.";
        Pergunta.Text = Title + "?";
        Numero.Text = $"#{item.Id}";
        Nome.Text = item.Titulo;
#if LINUX
        Opened += (_, _) => Cancelar.Focus();
        Cancelar.Click += (_, _) => Close(false);
        Fechar.Click += (_, _) => Close(false);
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(false); };
        Excluir.Click += (_, _) => Close(true);
#endif
    }

#if LINUX
    void Arrastar(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }
#else
    void Arrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    void Confirmar(object sender, RoutedEventArgs e) => DialogResult = true;
#endif
}
