#if LINUX
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
#else
using System.Windows;
using System.Windows.Threading;
#endif

namespace Claudenete;

public partial class App
{
    readonly DispatcherTimer despertador = new() { Interval = TimeSpan.FromSeconds(10) };
    Caderno? agenda;
    Convite? convite;
    readonly Aviso somAgenda = new();

    void IniciarAgenda()
    {
#if LINUX
        void Mudou(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.IsVisibleProperty) SuspenderConvite();
        }
        balao.PropertyChanged += Mudou;
        personagem.Fila.PropertyChanged += Mudou;
#else
        balao.IsVisibleChanged += (_, _) => SuspenderConvite();
        personagem.Fila.IsVisibleChanged += (_, _) => SuspenderConvite();
#endif
        personagem.JanelinhaProjetos.Opened += (_, _) => SuspenderConvite();
        personagem.JanelinhaPainel.Opened += (_, _) => SuspenderConvite();
        despertador.Tick += (_, _) => ConferirAgenda();
        despertador.Start();
#if LINUX
        Dispatcher.UIThread.Post(ConferirAgenda, DispatcherPriority.ApplicationIdle);
#else
        Dispatcher.InvokeAsync(ConferirAgenda, DispatcherPriority.ApplicationIdle);
#endif
    }

#if LINUX
    bool BalaoNaFrente() => balao.IsVisible && !balao.Fixado;
#else
    bool BalaoNaFrente() => balao.IsVisible;
#endif
    bool Ocupada() => BalaoNaFrente() || personagem.Fila.IsVisible ||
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
#if LINUX
            Aparecer();
#else
            if (!personagem.IsVisible || personagem.WindowState == WindowState.Minimized) Mostrar();
#endif
            convite = new Convite(r, total, (minutos, abrir) =>
            {
                if (abrir)
                {
                    personagem.AbrirAgenda(r);
                    if (r.Agenda!.Convite) agenda.Resolver(r, DateTime.Now);
                }
                else agenda.Resolver(r, DateTime.Now, minutos);
            }, () => agenda.Dispensar(r, DateTime.Now));
#if LINUX
            convite.Acompanhar(personagem);
#else
            convite.Owner = personagem;
#endif
            convite.Closed += (_, _) => { convite = null; personagem.ExibirAviso(false); };
            personagem.ExibirAviso(true);
#if LINUX
            Janelas.SemTomarFoco(convite, convite.Show);
#else
            convite.Show();
#endif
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
#if LINUX
        Icone.Data = Avalonia.Media.Geometry.Parse(a.Convite
            ? "M2,5 H20 V20 H2 Z M2,9 H20 M6,2 V7 M16,2 V7"
            : "M11,2 A9,9 0 1 0 11,20 A9,9 0 1 0 11,2 M11,5 V11 L16,14");
#else
        Icone.Text = a.Convite ? "\uE787" : "\uE823";
#endif
        Tipo.Text = total > 1 ? $"{a.Nome} · {total} avisos pendentes" : a.Nome;
        var data = a.Vencimento.Date == DateTime.Today ? "Hoje" :
            a.Vencimento.ToString("d 'de' MMMM", Central.Brasil);
        Horario.Text = $"{data} às {a.Vencimento:HH:mm}";
        Titulo.Text = item.Titulo;
        Descricao.Text = item.Texto;
#if LINUX
        ToolTip.SetTip(Titulo, item.Titulo);
        Detalhes.IsVisible = item.Texto != "";
#else
        Titulo.ToolTip = item.Titulo;
        if (item.Texto == "") Detalhes.Visibility = Visibility.Collapsed;
#endif
        Abrir.Content = a.Categoria == Categoria.Convite ? "Abrir Daily" : a.Convite ? "Abrir Ritos" : "Abrir lembretes";
        if (a.Convite) Concluir.Content = "Entendi";

        int minutos = 5;
        void Responder(Action acao)
        {
            try { acao(); Close(); }
            catch (Exception e)
            {
                Erro.Text = e.Message;
#if LINUX
                Erro.IsVisible = true;
#else
                Erro.Visibility = Visibility.Visible;
#endif
            }
        }
        Fechar.Click += (_, _) => Responder(dispensar);
        Menos.Click += (_, _) => Intervalo.Text = $"{minutos = Math.Max(5, minutos - 5)} min";
        Mais.Click += (_, _) => Intervalo.Text = $"{minutos = Math.Min(1440, minutos + 5)} min";
        Adiar.Click += (_, _) => Responder(() => responder(minutos, false));
        Concluir.Click += (_, _) => Responder(() => responder(0, false));
        Abrir.Click += (_, _) => Responder(() => responder(0, true));
#if LINUX
    }

    internal void Acompanhar(Personagem dona)
    {
        void Posicionar(object? sender, EventArgs e)
        {
            if (!IsVisible) return;
            var avatar = Tela.Onde(dona);
            var area = dona.AVista ? Tela.AreaDe(this, avatar) : Tela.AreaPreferida(this);
            var tamanho = Tela.Onde(this);
            int x = dona.AVista ? avatar.Right : area.Right - tamanho.Width;
            if (x + tamanho.Width > area.Right) x = avatar.X - tamanho.Width;
            Position = new(Math.Clamp(x, area.X, Math.Max(area.X, area.Right - tamanho.Width)),
                Math.Clamp(dona.AVista ? avatar.Y : area.Bottom - tamanho.Height, area.Y, Math.Max(area.Y, area.Bottom - tamanho.Height)));
        }
        dona.PositionChanged += Posicionar;
        dona.SizeChanged += Posicionar;
        Opened += Posicionar;
        SizeChanged += Posicionar;
        Closed += (_, _) =>
        {
            dona.PositionChanged -= Posicionar;
            dona.SizeChanged -= Posicionar;
        };
#else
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
#endif
    }
}
