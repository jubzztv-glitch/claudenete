using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Claudenete;

public partial class App
{
    readonly DispatcherTimer despertador = new() { Interval = TimeSpan.FromSeconds(10) };
    Caderno? agenda;
    Convite? convite;
    readonly Aviso somAgenda = new();

    void IniciarAgenda()
    {
        despertador.Tick += (_, _) => ConferirAgenda();
        despertador.Start();
        Dispatcher.InvokeAsync(ConferirAgenda, DispatcherPriority.ApplicationIdle);
    }

    void PararAgenda()
    {
        despertador.Stop();
        convite?.Close();
        agenda?.Dispose();
    }

    void ConferirAgenda()
    {
        try
        {
            Calar();
            if (humor.Quieta || humor.Andamento().Espera || personagem.Fila.IsVisible)
            {
                convite?.Close();
                return;
            }
            agenda ??= new(Config.Pasta);
            if (convite != null)
            {
                var atual = agenda.Atual(convite.Item.Id);
                if (atual?.Revisao != convite.Item.Revisao || atual.Criado != convite.Item.Criado) convite.Close();
                else return;
            }
            var r = agenda.Reservar(DateTime.Now, out int total);
            if (r == null) return;
            if (!personagem.IsVisible || personagem.WindowState == WindowState.Minimized) Mostrar();
            convite = new Convite(r, total, (minutos, abrir) =>
            {
                if (abrir)
                {
                    personagem.AbrirAgenda(r);
                    if (r.Agenda!.Convite) agenda.Resolver(r, DateTime.Now);
                }
                else agenda.Resolver(r, DateTime.Now, minutos);
            }) { Owner = personagem };
            convite.Closed += (_, _) => convite = null;
            convite.Show();
            if (r.Agenda!.Convite) somAgenda.TocarDaily(config.Volume);
            else
            {
                var pasta = agenda.Projetos().Find(p => p.Id == r.Projeto)?.Caminho;
                var som = config.Perfil.AvisoPara(pasta);
                somAgenda.Escolher(som.Som, som.Volume);
                somAgenda.Tocar();
            }
        }
        catch (Exception e)
        {
            System.Diagnostics.Trace.WriteLine(e);
            if (convite is { IsVisible: false }) convite = null;
        }
    }
}

internal sealed class Convite : Window
{
    internal Registro Item { get; }
    internal Convite(Registro item, int total, Action<int, bool> responder)
    {
        Item = item;
        Width = 368;
        SizeToContent = SizeToContent.Height;
        ShowInTaskbar = ShowActivated = false;
        Topmost = true;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(11, 41, 46));
        Foreground = Brushes.White;
        var painel = new StackPanel { Margin = new Thickness(18) };
        Content = painel;
        var laranja = new SolidColorBrush(Color.FromRgb(255, 154, 100));
        var tipo = item.Agenda!.Convite ? "Daily" : "Lembrete";
        painel.Children.Add(new TextBlock { Text = total > 1 ? $"{tipo} · {total} avisos pendentes" : tipo, Foreground = laranja });
        painel.Children.Add(new TextBlock { Text = item.Titulo, FontSize = 18, MaxHeight = 74,
            Margin = new Thickness(0, 8, 0, 4), TextWrapping = TextWrapping.Wrap, ToolTip = item.Titulo });
        painel.Children.Add(new TextBlock { Text = item.Agenda!.Resumo });
        if (item.Texto != "") painel.Children.Add(new ScrollViewer { MaxHeight = 95, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock { Text = item.Texto, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) } });
        var erro = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = laranja };
        var linha = new WrapPanel();
        painel.Children.Add(linha);
        void Botao(string nome, Action acao)
        {
            var b = new Button { Content = nome, Padding = new Thickness(9, 6, 9, 6), Margin = new Thickness(0, 10, 6, 0),
                Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromRgb(31, 77, 83)) };
            b.Click += (_, _) =>
            {
                try { acao(); }
                catch (Exception e) { erro.Text = e.Message; }
            };
            linha.Children.Add(b);
        }
        int minutos = 5;
        var intervalo = new TextBlock { Text = "5 min", Margin = new Thickness(6, 17, 12, 0) };
        Botao("−", () => intervalo.Text = $"{minutos = Math.Max(5, minutos - 5)} min");
        linha.Children.Add(intervalo);
        Botao("+", () => intervalo.Text = $"{minutos = Math.Min(1440, minutos + 5)} min");
        Botao("Adiar", () => { responder(minutos, false); Close(); });
        linha = new WrapPanel();
        painel.Children.Add(linha);
        Botao("Concluir", () => { responder(0, false); Close(); });
        Botao(item.Agenda.Convite ? "Abrir Daily" : "Abrir lembretes", () => { responder(0, true); Close(); });
        painel.Children.Add(erro);
        Loaded += (_, _) =>
        {
            if (Owner == null) return;
            var onde = Tela.Onde(Owner);
            var r = Tela.Onde(this);
            var alvo = Tela.AoLado(onde, Tela.AreaDe(onde), r.Width, r.Height, 8);
            Tela.Mover(this, alvo.X, alvo.Y);
        };
    }
}
