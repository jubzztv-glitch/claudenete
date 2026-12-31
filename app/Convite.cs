using System.Windows;
using System.Globalization;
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
        balao.IsVisibleChanged += (_, _) => SuspenderConvite();
        personagem.Fila.IsVisibleChanged += (_, _) => SuspenderConvite();
        personagem.JanelinhaProjetos.Opened += (_, _) => SuspenderConvite();
        personagem.JanelinhaPainel.Opened += (_, _) => SuspenderConvite();
        despertador.Tick += (_, _) => ConferirAgenda();
        despertador.Start();
        Dispatcher.InvokeAsync(ConferirAgenda, DispatcherPriority.ApplicationIdle);
    }

    bool Ocupada() => balao.IsVisible || personagem.Fila.IsVisible ||
        personagem.JanelinhaProjetos.IsOpen || personagem.JanelinhaPainel.IsOpen;

    void SuspenderConvite()
    {
        if (Ocupada()) convite?.Close();
    }

    void PararAgenda()
    {
        despertador.Stop();
        convite?.Close();
        agenda?.Dispose();
    }

    DateTime manutencao;
    void ConferirAgenda()
    {
        try
        {
            agenda ??= new(Config.Pasta);
            if (manutencao != DateTime.Today)
            {
                manutencao = DateTime.Today;
                try { agenda.Manutencao(manutencao); }
                catch (Exception ex) { System.Diagnostics.Trace.WriteLine(ex); }
            }
            Calar();
            if (humor.Quieta || humor.Andamento().Espera || Ocupada())
            {
                convite?.Close();
                return;
            }
            if (convite != null)
            {
                var atual = agenda.Atual(convite.Item.Id);
                if (atual?.Revisao != convite.Item.Revisao || atual.Criado != convite.Item.Criado) convite.Close();
                else return;
            }
            if (filaSonora.Ocupada) return;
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
            }, () => agenda.Dispensar(r, DateTime.Now)) { Owner = personagem };
            convite.Closed += (_, _) => { convite = null; personagem.ExibirAviso(false); };
            personagem.ExibirAviso(true);
            convite.Show();
            if (r.Agenda!.Convite) filaSonora.Enfileirar(() => somAgenda.TocarDaily(config.Volume));
            else
            {
                var pasta = agenda.Projetos().Find(p => p.Id == r.Projeto)?.Caminho;
                var volume = config.Perfil.AvisoPara(pasta).Volume;
                filaSonora.Enfileirar(() => somAgenda.TocarLembrete(volume));
            }
        }
        catch (Exception e)
        {
            System.Diagnostics.Trace.WriteLine(e);
            if (convite is { IsVisible: false }) convite.Close();
        }
    }
}

internal sealed partial class Convite : Window
{
    internal Registro Item { get; }
    internal Convite(Registro item, int total, Action<int, bool> responder, Action dispensar)
    {
        InitializeComponent();
        Item = item;
        var a = item.Agenda!;
        Icone.Text = a.Convite ? "\uE787" : "\uE823";
        Tipo.Text = total > 1 ? $"{a.Nome} · {total} avisos pendentes" : a.Nome;
        var data = a.Vencimento.Date == DateTime.Today ? "Hoje" :
            a.Vencimento.ToString("d 'de' MMMM", CultureInfo.GetCultureInfo("pt-BR"));
        Horario.Text = $"{data} às {a.Vencimento:HH:mm}";
        Titulo.Text = item.Titulo;
        Titulo.ToolTip = item.Titulo;
        Descricao.Text = item.Texto;
        if (item.Texto == "") Detalhes.Visibility = Visibility.Collapsed;
        Abrir.Content = a.Categoria == Categoria.Convite ? "Abrir Daily" : a.Convite ? "Abrir Ritos" : "Abrir lembretes";
        if (a.Convite) Concluir.Content = "Entendi";

        int minutos = 5;
        void Responder(Action acao)
        {
            try { acao(); Close(); }
            catch (Exception e) { Erro.Text = e.Message; Erro.Visibility = Visibility.Visible; }
        }
        Fechar.Click += (_, _) => Responder(dispensar);
        Menos.Click += (_, _) => Intervalo.Text = $"{minutos = Math.Max(5, minutos - 5)} min";
        Mais.Click += (_, _) => Intervalo.Text = $"{minutos = Math.Min(1440, minutos + 5)} min";
        Adiar.Click += (_, _) => Responder(() => responder(minutos, false));
        Concluir.Click += (_, _) => Responder(() => responder(0, false));
        Abrir.Click += (_, _) => Responder(() => responder(0, true));
        Loaded += (_, _) =>
        {
            if (Owner is not { } dona) return;
            void Acompanhar(object? sender, EventArgs e)
            {
                if (!IsVisible) return;
                var onde = Tela.Onde(dona);
                var r = Tela.Onde(this);
                var alvo = Tela.AoLado(onde, Tela.AreaDe(onde), r.Width, r.Height, 0);
                Tela.Mover(this, alvo.X, alvo.Y);
            }
            dona.LocationChanged += Acompanhar;
            dona.SizeChanged += Acompanhar;
            SizeChanged += Acompanhar;
            Closed += (_, _) =>
            {
                dona.LocationChanged -= Acompanhar;
                dona.SizeChanged -= Acompanhar;
            };
            Acompanhar(null, EventArgs.Empty);
        };
    }
}
