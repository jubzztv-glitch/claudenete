using System.IO;
using System.Windows;
using System.Windows.Controls;
using Claudenete;

static partial class Revisao
{
    /// <summary>O que um agente anotava no sábado e no domingo não aparecia em nenhuma Daily.</summary>
    static void FimDeSemana(string raiz)
    {
        // Hoje faz o papel da segunda: só ela e a "sexta", três dias antes, são dias de trabalho.
        var hoje = DateTime.Today;
        using var b = new Caderno(raiz);
        b.Semana(1 << (int)hoje.DayOfWeek | 1 << (int)hoje.AddDays(-3).DayOfWeek, hoje);
        foreach (var (titulo, dias) in new[] { ("Véspera", -4), ("Entrega", -3), ("Folga um", -2), ("Folga dois", -1), ("De hoje", 0) })
            b.Salvar(new(false, 0, titulo, "")
            { Agenda = new(hoje.AddDays(dias), Frequencia.Unica, hoje.AddDays(dias).Day) { Categoria = Categoria.Atividade } });
        var daily = b.Salvar(new(false, 0, "Daily", "")
        {
            Agenda = new(hoje.AddHours(9), Frequencia.Diaria, 1)
            { Categoria = Categoria.Convite, Plano = new(hoje.AddDays(-30), Frequencia.Diaria, 1, -1) { Modelo = Modelo.Daily, Avisar = false } }
        });
        Caso("o Fechamento continua só com o próprio dia", b.Capturar(hoje, hoje, -1).Select(a => a.Titulo).SequenceEqual(["De hoje"]));

        var regras = new Config();
        var menu = new Opcoes();
        menu.Ligar(regras);
        using var ativo = new Busto(Path.Combine(AppContext.BaseDirectory, regras.Atual.Pacote));
        var central = new Central(regras, menu, () => { })
        {
            LembrarTamanho = false, RaizTeste = raiz, PersonagemAtivo = ativo.Tela,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -9000, Top = -9000, ShowActivated = false
        };
        central.Show();
        Esperar(.3);
        StackPanel Pagina() => (StackPanel)((StackPanel)central.Trabalho.Content).Children[1];
        string Textos() => string.Join("|", Achar<TextBlock>(Pagina()).Select(t => t.Text));
        void Clique(string nome) => Clicar(Achar<Button>(Pagina()).First(x => Equals(x.Content, nome)));

        Clicar(central.Daily);
        Caso("o cartão da Daily conta os dias de folga", Textos().Contains("Sem registro   ·   3 atividades"));
        central.VerAgenda(daily);
        var tela = Textos();
        Caso("a Daily traz o último dia de trabalho e a folga", tela.Contains("Entrega") && tela.Contains("Folga um") && tela.Contains("Folga dois"));
        Caso("a Daily não traz o dia dela nem os anteriores", !tela.Contains("De hoje") && !tela.Contains("Véspera"));
        Caso("a referência mostra o período", tela.Contains($"Referência · {hoje.AddDays(-3):dd/MM} a {hoje.AddDays(-1):dd/MM/yyyy}"));
        Clique("Concluir");
        Caso("concluir guarda as três", b.Encontro(Caderno.ChaveRito(daily), hoje)!.Ata!.Atividades.Length == 3);
        central.Close();
    }
}
