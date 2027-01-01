using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Claudenete;

public partial class Central
{
    // A mesma superfície animada do personagem flutuante, independente do provador.
    internal ImageSource? PersonagemAtivo { init => AoVivo.Source = value; }

    void AjustarLaterais()
    {
        // Duas laterais de 250, conteúdo de 790 e espaço para margens e rolagem.
        if (AoVivo.Source == null) return;
        bool abaixo = Conteudo.ActualWidth < 1360;
        bool primeira = Resumo.Visibility != Visibility.Visible;
        if (!primeira && abaixo == (Grid.GetRow(Resumo) == 1)) return;

        Rodape.Height = abaixo ? new GridLength(0.55, GridUnitType.Star) : new GridLength(0);
        Conteudo.ColumnDefinitions[0].Width = abaixo ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        Grid.SetColumn(Centro, abaixo ? 0 : 1);
        Grid.SetColumnSpan(Centro, abaixo ? 2 : 1);
        Grid.SetRow(Resumo, abaixo ? 1 : 0);
        Grid.SetRow(Companhia, abaixo ? 1 : 0);
        Grid.SetColumn(Companhia, abaixo ? 1 : 2);
        Resumo.Width = Companhia.Width = abaixo ? double.NaN : 230;
        Resumo.Margin = abaixo ? new Thickness(26, 0, 8, 18) : new Thickness(20, 16, 0, 26);
        Companhia.Margin = abaixo ? new Thickness(8, 0, 26, 18) : new Thickness(0, 16, 20, 26);
        DockPanel.SetDock(Retrato, abaixo ? Dock.Left : Dock.Top);
        Retrato.Margin = abaixo ? new Thickness(0, 0, 12, 0) : default;
        AoVivo.Width = abaixo ? 108 : double.NaN;
        AoVivo.Height = abaixo ? 108 : 168;
        if (primeira)
        {
            Visivel(Resumo, true);
            Visivel(Companhia, true);
            AtualizarLaterais(null);
        }
    }

    partial void AtualizarLaterais(List<Registro>? dados)
    {
        if (Resumo.Visibility != Visibility.Visible) return;
        Atalhos.Children.Clear();
        Atividade.Children.Clear();
        NomeAtivo.Text = config.Atual.Nome;
        try
        {
            if (banco == null)
            {
                banco = new Caderno(RaizTeste ?? Config.Pasta);
                projeto = banco.Opcao("ultimo/True");
                if (projeto == 0) projeto = -1;
            }
            var pastas = banco.Projetos();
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
                b.ToolTip = texto;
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
                .OfType<PastaTrabalho>().Where(p => !p.Favorita).Take(4);
            void Projetos(string titulo, IEnumerable<PastaTrabalho> grupo)
            {
                if (!grupo.Any()) return;
                Secao(Atalhos, titulo);
                foreach (var p in grupo)
                    Atalho(p.Nome, () => Abrir(false, Trabalho.IsVisible && !bugs ? Notas : Bugs, p.Id));
            }
            Projetos("Favoritos", pastas.Where(p => p.Favorita));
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
