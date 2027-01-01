using System.Globalization;
#if LINUX
using Avalonia.Controls;
#else
using System.Windows;
using System.Windows.Controls;
#endif

namespace Claudenete;

public partial class Central
{
#if LINUX
    static readonly CultureInfo Numeros = Brasil;
#else
    static CultureInfo Numeros => CultureInfo.CurrentCulture;
#endif
    static string Tamanho(long bytes) => bytes < 1024 * 1024
        ? (bytes / 1024d).ToString("N1", Numeros) + " KB" : (bytes / 1048576d).ToString("N1", Numeros) + " MB";

    void Armazenamento()
    {
        Limpar();
        TituloPagina.Text = "Dados e armazenamento";
        Botao(Linha(pagina), "‹ Preferências", () => Abrir(false));
        var semana = CartaoAgenda(pagina);
        semana.Children.Add(Rotulo("Dias de trabalho", 17, true));
        var dias = Dias(Linha(semana), banco.DiasTrabalho);
        semana.Children.Add(Rotulo("Vale para os ritos e lembretes com repetição em dias de trabalho. Feriados não são descontados.", 13));
        var painel = CartaoAgenda(pagina);
        painel.Children.Add(Rotulo("Espaço utilizado", 17, true));
        long dados = banco.Tamanho, copias = banco.TamanhoBackups;
        painel.Children.Add(Rotulo($"Banco  {Tamanho(dados)}     ·     Backups  {Tamanho(copias)}     ·     Total  {Tamanho(dados + copias)}"));
        painel.Children.Add(Rotulo("Manter registros e atividades dos ritos por"));
        var prazo = Caixa(painel, ["Para sempre", "30 dias", "60 dias", "90 dias", "6 meses", "1 ano"], (int)banco.Opcao("retencao"));
        var arquivar = ChaveUI(painel, "Exportar JSON antes de limpar", banco.Opcao("arquivar") == 1);
        painel.Children.Add(Rotulo("A limpeza semanal preserva itens protegidos, configurações, bugs e anotações. Cópias antigas e exportações permanecem em disco.", 13));
        painel.Children.Add(Rotulo("Exportações em " + System.IO.Path.Combine(RaizTeste ?? Config.Pasta, "exportacoes"), 12));
#if !LINUX
        arquivar.Style = (Style)PainelAgentes.FindResource("Interruptor");
#endif
        var opcoes = Linha(pagina);
        Botao(opcoes, "Salvar preferências", () =>
        {
            banco.Semana(dias(), DateTime.Now);
            banco.Opcao("arquivar", arquivar.IsChecked == true ? 1 : 0);
            if (banco.Opcao("retencao") != prazo.SelectedIndex) banco.Opcao("limpeza", 0);
            banco.Opcao("retencao", prazo.SelectedIndex);
            Avisar("Preferências salvas.");
        }, true);
        Botao(opcoes, "Exportar histórico", () => ExportarRitos());
        Botao(opcoes, "Limpar histórico", () =>
        {
            if (banco.Opcao("arquivar") != (arquivar.IsChecked == true ? 1 : 0))
                throw new InvalidOperationException("Salve a preferência de exportação antes de limpar.");
            Limpeza(Caderno.Corte(prazo.SelectedIndex, DateTime.Today) ?? DateTime.Today.AddDays(-90));
        });
    }

    void Limpeza(DateTime antes)
    {
        Limpar();
        var itens = banco.Expirados(antes);
        Botao(Linha(pagina), "‹ Voltar", Armazenamento);
        pagina.Children.Add(Rotulo("Excluir registros e atividades anteriores a", 17));
        Calendario(Linha(pagina), antes, Limpeza);
        pagina.Children.Add(Rotulo($"{itens.Count} registros · {Tamanho(banco.Estimar(itens))} de conteúdo estimado", 16, true));
        pagina.Children.Add(Rotulo("O espaço recuperado varia com a compactação do banco. " +
            (banco.Opcao("arquivar") == 1 ? "Uma cópia JSON será salva antes da exclusão." : "A exportação antes da limpeza está desligada.")));
        var confirmar = ChaveUI(pagina, "Confirmo a exclusão definitiva destes registros do banco ativo", false);
        Botao(Linha(pagina), "Excluir registros", () =>
        {
            if (confirmar.IsChecked != true) throw new ArgumentException("Confirme a exclusão.");
            banco.LimparHistorico(itens, DateTime.Today);
            Armazenamento();
            Avisar("Limpeza concluída.");
        }).IsEnabled = itens.Count > 0;
        foreach (var r in itens) pagina.Children.Add(Rotulo($"{r.Agenda!.Quando:dd/MM/yyyy} · {r.Titulo}"));
    }
}
