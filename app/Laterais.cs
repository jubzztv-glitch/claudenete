#if LINUX
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using ImageSource = Avalonia.Media.IImage;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
#endif

namespace Claudenete;

public partial class Central
{
    // A mesma superfície animada do personagem flutuante, independente do provador.
    internal ImageSource? PersonagemAtivo { init => AoVivo.Source = value; }

    bool lateraisProntas, paineisEmbaixo;

    void AjustarLaterais()
    {
        // Duas laterais de 250, conteúdo de 790 e espaço para margens e rolagem.
        if (AoVivo.Source == null) return;
#if LINUX
        bool abaixo = Conteudo.Bounds.Width < 1360;
#else
        bool abaixo = Conteudo.ActualWidth < 1360;
#endif
        if (lateraisProntas && abaixo == paineisEmbaixo) return;
        lateraisProntas = true;
        paineisEmbaixo = abaixo;

        Conteudo.ColumnDefinitions[0].Width = abaixo ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        Grid.SetColumn(Centro, abaixo ? 0 : 1);
        Grid.SetColumnSpan(Centro, abaixo ? 2 : 1);
        Grid.SetRow(Resumo, abaixo ? 2 : 0);
        Grid.SetRow(Companhia, abaixo ? 2 : 0);
        Grid.SetColumn(Companhia, abaixo ? 1 : 2);
        Resumo.Width = Companhia.Width = abaixo ? double.NaN : 230;
        Resumo.Margin = abaixo ? new Thickness(26, 0, 8, 18) : new Thickness(20, 16, 0, 26);
        Companhia.Margin = abaixo ? new Thickness(8, 0, 26, 18) : new Thickness(0, 16, 20, 26);
        DockPanel.SetDock(Retrato, abaixo ? Dock.Left : Dock.Top);
        Retrato.Margin = abaixo ? new Thickness(0, 0, 12, 0) : default;
        AoVivo.Width = abaixo ? 108 : double.NaN;
        AoVivo.Height = abaixo ? 108 : 168;
        Rolagem.Margin = new Thickness(26, 16, 26, abaixo ? 4 : 26); // a alça ocupa o espaço que era da margem
        MostrarPaineis();
    }

    void MostrarPaineis()
    {
        bool recolhidos = paineisEmbaixo && config.PaineisRecolhidos;
#if LINUX
        bool estavam = Resumo.IsVisible;
#else
        bool estavam = Resumo.Visibility == Visibility.Visible;
#endif
        Conteudo.RowDefinitions[2].Height = paineisEmbaixo && !recolhidos ? new GridLength(0.55, GridUnitType.Star) : new GridLength(0);
        Visivel(Alca, paineisEmbaixo);
        Visivel(Resumo, !recolhidos);
        Visivel(Companhia, !recolhidos);
        Alca.Margin = new Thickness(0, 0, 26, recolhidos ? 12 : 2);
        RotuloAlca.Text = recolhidos ? "Mostrar painéis" : "Recolher painéis";
#if LINUX
        Avalonia.Automation.AutomationProperties.SetName(Alca, RotuloAlca.Text);
        SetaAlca.RenderTransform = new RotateTransform(recolhidos ? 180 : 0);
#else
        System.Windows.Automation.AutomationProperties.SetName(Alca, RotuloAlca.Text);
        SetaAlca.LayoutTransform = new RotateTransform(recolhidos ? 180 : 0);
#endif
        if (!estavam && !recolhidos) AtualizarLaterais(null);
    }

    void AlternarPaineis(object? sender, RoutedEventArgs e)
    {
        config.PaineisRecolhidos = !config.PaineisRecolhidos;
        MostrarPaineis();
        if (LembrarTamanho) config.SalvarEm(RaizTeste ?? Config.Pasta);
    }

    void AbrirBanco()
    {
        if (banco != null) return;
        banco = new Caderno(RaizTeste ?? Config.Pasta);
        projeto = banco.Opcao("ultimo/True");
        if (projeto == 0) projeto = -1;
    }

    partial void AtualizarLaterais(List<Registro>? dados)
    {
#if LINUX
        if (!Resumo.IsVisible) return;
#else
        if (Resumo.Visibility != Visibility.Visible) return;
#endif
        Atalhos.Children.Clear();
        Atividade.Children.Clear();
        NomeAtivo.Text = config.Atual.Nome;
        try
        {
            AbrirBanco();
            var pastas = banco.Projetos();
            var ocultos = banco.Ocultos();
            var ativos = (dados ?? banco.Itens()).Where(i => !i.Excluido).OrderByDescending(i => i.Alterado).ToList();
            var itens = ativos.Where(i => projeto < 0 || i.Projeto == projeto).ToList();
            var alvo = pastas.Find(p => p.Id == projeto);
            void Secao(StackPanel painel, string texto)
            {
                var titulo = Rotulo(texto, 13, true);
                titulo.Margin = new Thickness(0, 18, 0, 6);
                painel.Children.Add(titulo);
            }
            void Atalho(string texto, Action abrir)
            {
                var b = Botao(Atalhos, texto, abrir);
                b.HorizontalContentAlignment = HorizontalAlignment.Left;
                Dica(b, texto);
                b.Content = new TextBlock { Text = texto, TextTrimming = TextTrimming.CharacterEllipsis };
            }
            Atalhos.Children.Add(Rotulo(alvo?.Nome ?? (projeto == 0 ? PastaTrabalho.SemVinculo : "Todos os projetos"), 18));
            var abertos = itens.Count(i => i.Bug && i.Estado == estados[0]);
            if (projeto != 0)
            {
                Secao(Atalhos, "Bugs por status");
                foreach (var estado in estados)
                {
                    var linha = new DockPanel();
                    var total = Rotulo(itens.Count(i => i.Bug && i.Estado == estado).ToString());
                    DockPanel.SetDock(total, Dock.Right);
                    linha.Children.Add(total);
                    linha.Children.Add(Rotulo(estado));
                    Atalhos.Children.Add(linha);
                }
            }
            var compromissos = banco.Itens(true);
            var agenda = compromissos.Where(r => projeto < 0 || r.Projeto == projeto);
            var proximos = agenda.Where(r => r.Agenda is { Categoria: Categoria.Lembrete, Concluido: false }).OrderBy(r => r.Agenda!.Vencimento).Take(3);
            // Os ritos sem projeto valem para todos, como na página de Ritos.
            int hoje = Ritos(compromissos.Where(r => projeto < 0 || r.Projeto == 0 || r.Projeto == projeto).ToList()).Count(r =>
            {
                var plano = PlanoAtual(r);
                return !plano.Oculto && plano.Ocorre(DateTime.Today, banco.DiasTrabalho);
            });
            Atalho($"Ritos · {hoje} hoje", () => AbrirDailyHoje(projeto));
            Secao(Atalhos, "Lembretes");
            Atalho("Ver lembretes", () => Abrir(false, Lembretes, projeto));
            foreach (var r in proximos)
                Atalho($"{r.Agenda!.Vencimento:dd/MM HH:mm} · {r.Titulo}", () => Abrir(false, Lembretes, r.Projeto));
            var recentes = ativos.Select(i => i.Projeto).Distinct().Select(id => pastas.Find(p => p.Id == id))
                .OfType<PastaTrabalho>().Where(p => !p.Favorita && !ocultos.Contains(p.Id)).Take(4);
            void Projetos(string titulo, IEnumerable<PastaTrabalho> grupo)
            {
                if (!grupo.Any()) return;
                Secao(Atalhos, titulo);
                foreach (var p in grupo)
                    Atalho(p.Nome, () => Abrir(false, Trabalho.IsVisible && !bugs ? Notas : Bugs, p.Id));
            }
            Projetos("Favoritos", pastas.Where(p => p.Favorita && !ocultos.Contains(p.Id)));
            Projetos("Projetos recentes", recentes);
            var fixadas = itens.Where(i => !i.Bug && i.Fixada).ToList();
            if (fixadas.Count > 0) Secao(Atalhos, "Anotações fixadas");
            foreach (var n in fixadas) Atalho(n.Titulo, () => Abrir(false, Notas, n.Projeto, n.Id));

            Atividade.Children.Add(Rotulo(projeto == 0 ? $"Você tem {itens.Count} {(itens.Count == 1 ? "anotação" : "anotações")} sem projeto." :
                abertos switch { 0 => "Nenhum bug em aberto por aqui.", 1 => "Temos um bug em aberto.",
                    _ => $"Temos {abertos} bugs em aberto." }));
            Secao(Atividade, "Atividade recente");
            if (itens.Count == 0) Atividade.Children.Add(Rotulo("Ainda não há registros."));
            foreach (var item in itens.Take(5))
            {
                Atividade.Children.Add(Rotulo($"{banco.UltimoAutor(item)} · {item.Alterado.ToLocalTime():dd/MM HH:mm}", 12, true));
                Atividade.Children.Add(Rotulo($"#{item.Id}  {item.Titulo}"));
            }
        }
        catch (Exception ex)
        {
            Atalhos.Children.Add(Rotulo("Resumo indisponível. " + ex.Message));
        }
    }
}
