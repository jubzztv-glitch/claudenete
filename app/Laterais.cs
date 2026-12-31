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
        bool mostrar = Conteudo.ActualWidth >= 1360 && AoVivo.Source != null;
        if (mostrar == (Resumo.Visibility == Visibility.Visible)) return;
        Visivel(Resumo, mostrar);
        Visivel(Companhia, mostrar);
        if (mostrar) AtualizarLaterais(null);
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
            Atalhos.Children.Add(Rotulo(alvo?.Nome ?? (projeto == 0 ? "Anotações globais" : "Todos os projetos"), 18));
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

            Atividade.Children.Add(Rotulo(projeto == 0 ? $"Você tem {itens.Count} anotações globais." :
                abertos switch { 0 => "Nenhum bug em aberto por aqui.", 1 => "Temos um bug em aberto.",
                    _ => $"Temos {abertos} bugs em aberto." }));
            Secao(Atividade, "Atividade recente");
            if (itens.Count == 0) Atividade.Children.Add(Rotulo("Ainda não há registros."));
            foreach (var item in itens.Take(5))
            {
                var quem = item.Origem == "Manual" || item.Revisao > 1 ? "Você" : item.Origem;
                Atividade.Children.Add(Rotulo($"{quem} · {item.Alterado.ToLocalTime():dd/MM HH:mm}", 12, true));
                Atividade.Children.Add(Rotulo($"#{item.Id}  {item.Titulo}"));
            }
        }
        catch (Exception ex)
        {
            Atalhos.Children.Add(Rotulo("Resumo indisponível. " + ex.Message));
        }
    }
}
