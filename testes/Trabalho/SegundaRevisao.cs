using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Claudenete;

/// <summary>Regressões achadas na segunda rodada, também de 01/01/2027.</summary>
static partial class Revisao
{
    public static void RodarSegunda()
    {
        falhas = 0;
        Sons();
        var raiz = Directory.CreateTempSubdirectory("claudenete-revisao2-").FullName;
        try { Revisoes(raiz); Telas(raiz); FimDeSemana(Directory.CreateDirectory(Path.Combine(raiz, "folga")).FullName); }
        finally { Directory.Delete(raiz, true); }
        if (falhas > 0) throw new Exception($"{falhas} regressões.");
    }

    static void Sons()
    {
        bool silencio = true;
        string tocou = "";
        var fila = new FilaSonora(() => silencio);
        fila.Enfileirar(() => tocou += "lembrete");
        Caso("em silêncio, o lembrete não toca", tocou == "" && !fila.Ocupada);
        fila.Enfileirar(() => tocou += "fim", true);
        Caso("em silêncio, o aviso de fim toca", tocou == "fim");
        fila.Parar();
        tocou = "";
        fila.Enfileirar(() => fila.AguardarBatida(() => tocou += "toc"), true);
        fila.Batida();
        Caso("em silêncio, o fim que espera a batida também toca", tocou == "toc");
        fila.Parar();
        silencio = false;
        fila.Enfileirar(() => fila.AguardarBatida(() => tocou += "pergunta"));
        silencio = true;
        fila.Batida();
        Caso("silenciar no meio da batida cala a pergunta", tocou == "toc");
        fila.Parar();
    }

    static void Revisoes(string raiz)
    {
        using var b = new Caderno(Directory.CreateDirectory(Path.Combine(raiz, "revisoes")).FullName);
        // Não deixa o teste atravessar a virada de uma janela de 10 minutos.
        long janela = TimeSpan.FromMinutes(10).Ticks;
        if (janela - DateTime.UtcNow.Ticks % janela < TimeSpan.FromSeconds(5).Ticks) Esperar(6);
        var nota = b.Salvar(new(false, 0, "Ideia", "a"), "Criação manual");
        for (int i = 0; i < 30; i++) nota = b.Salvar(nota with { Texto = nota.Texto + "b" }, Caderno.Automatica);
        var historico = b.Historico(nota.Id);
        Caso("30 pausas na digitação viram uma revisão só", historico.Count == 2 && historico[0].Item.Texto.Length == 31 && b.Atual(nota.Id)!.Texto.Length == 31);
        nota = b.Salvar(nota with { Texto = "do agente" }, "Edição por Claude");
        nota = b.Salvar(nota with { Texto = "minha de novo" }, Caderno.Automatica);
        Caso("a versão anterior à do agente continua no histórico", b.Historico(nota.Id).Count == 4);
        Caso("a revisão não guarda o texto duas vezes", !System.Text.Json.JsonSerializer.Serialize(nota).Contains("Markdown"));
    }

    static void Telas(string raiz)
    {
        var hoje = DateTime.Today;
        using var b = new Caderno(raiz);
        b.Semana(127, hoje);
        var nota = b.Salvar(new(false, 0, "Solta", "antes"));
        Registro Atividade(string titulo) => b.Salvar(new(false, 0, titulo, "")
        { Agenda = new(hoje, Frequencia.Unica, hoje.Day) { Categoria = Categoria.Atividade } });
        Atividade("Primeira");
        var removida = Atividade("Segunda");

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
        string Mensagem() => ((TextBlock)((StackPanel)central.Trabalho.Content).Children[0]).Text;
        Button Achado(string nome) => Achar<Button>(Pagina()).First(x => Equals(x.Content, nome));
        string Textos() => string.Join("|", Achar<TextBlock>(Pagina()).Select(t => t.Text));

        // Criar bug sem projeto cadastrado não pode salvar a nota e deixar a edição em falso conflito.
        Clicar(central.Notas);
        Clicar(Achar<Button>(Pagina()).First(x => Equals(x.ToolTip, "Edição rápida") || x.ToolTip is string s && s.StartsWith("Editar")));
        Achar<TextBox>(Pagina()).First(t => t.Text == "antes").Text = "depois";
        Clicar(Achado("Criar bug"));
        bool avisou = Mensagem().Contains("Cadastre primeiro um projeto");
        Clicar(Achado("Salvar"));
        Caso("depois do aviso de Criar bug, Salvar funciona", avisou && b.Atual(nota.Id)!.Texto == "depois");

        // Fechamento: abrir só para olhar não grava, e as novas entram sozinhas.
        var fechamento = b.Salvar(new(false, 0, "Fechamento", "")
        {
            Agenda = new(hoje.AddHours(18), Frequencia.Diaria, 1)
            { Categoria = Categoria.Fechamento, Plano = new(hoje.AddDays(-30), Frequencia.Diaria, 1, -1) { Modelo = Modelo.Fechamento, Avisar = false } }
        });
        long chave = Caderno.ChaveRito(fechamento);
        central.VerAgenda(fechamento);
        Esperar(1);
        bool mostrou = Textos().Contains("Primeira") && Textos().Contains("Segunda");
        Clicar(Achado("‹ Voltar"));
        Caso("abrir o Fechamento só para olhar não cria rascunho", mostrou && b.Encontro(chave, hoje) == null);

        central.VerAgenda(fechamento);
        Clicar(Achar<Button>(Pagina()).Where(x => Equals(x.Content, "Remover da lista")).Last());
        Clicar(Achado("‹ Voltar"));
        Caso("o rascunho lembra a atividade removida", b.Encontro(chave, hoje)!.Ata!.Removidas!.Single() is var id && id == removida.Id);
        Atividade("Terceira");
        Clicar(central.Lembretes);
        Clicar(central.Daily);
        Caso("o cartão do rascunho conta as novas", Textos().Contains("Rascunho   ·   2 atividades"));
        central.VerAgenda(fechamento);
        Caso("a nova entra sozinha e a removida não volta", Textos().Contains("Terceira") && !Textos().Contains("Segunda"));
        Clicar(Achado("Concluir"));
        Caso("concluir guarda a nova", b.Encontro(chave, hoje)!.Ata!.Atividades.Select(a => a.Titulo).SequenceEqual(["Primeira", "Terceira"]));

        // Aviso atrasado abre a data dele.
        var terca = hoje.AddDays(-1);
        var reuniao = b.Salvar(new(false, 0, "Semanal", "")
        {
            Agenda = new(terca.AddHours(17), Frequencia.Semanal, terca.Day)
            { Categoria = Categoria.Personalizado, Plano = new(terca, Frequencia.Semanal) { Modelo = Modelo.Reuniao } }
        });
        central.VerAgenda(reuniao);
        Achar<TextBox>(Pagina()).First().Text = "Decidido ontem";
        Clicar(Achado("‹ Voltar"));
        Caso("o aviso atrasado abre a reunião da data dele", b.Encontro(reuniao.Id, terca)?.Ata?.Respostas[0] == "Decidido ontem");

        // Registro apagado por baixo: dá para sair da página.
        central.VerAgenda(reuniao);
        b.Excluir(b.Encontro(reuniao.Id, terca)!);
        Caso("sem erro, a página não mostra Descartar", Achado("Descartar alterações").Visibility == Visibility.Collapsed);
        Achar<TextBox>(Pagina()).First().Text = "Perdido";
        Clicar(Achado("‹ Voltar"));
        bool preso = Achado("Descartar alterações").Visibility == Visibility.Visible;
        Clicar(Achado("Descartar alterações"));
        Clicar(central.Bugs);
        Caso("se a gravação falha, Descartar alterações solta a página", preso && central.TituloPagina.Text == "Bugs");

        // Mudar a descrição não pode reagendar o aviso adiado.
        var adiado = b.Resolver(b.Atual(reuniao.Id)!, DateTime.Now, 30);
        Clicar(central.Daily);
        var cartao = Achar<Border>(Pagina()).Last(c => Achar<TextBlock>(c).Any(t => t.Text == "Semanal") && Achar<Button>(c).Any());
        Clicar(Achar<Button>(cartao).First(x => Equals(x.Content, "Editar")));
        Achar<TextBox>(Pagina()).ElementAt(1).Text = "Sala 2";
        Clicar(Achado("Salvar"));
        var depois = b.Atual(reuniao.Id)!;
        Caso("mudar a descrição do rito mantém o aviso adiado", depois.Texto == "Sala 2" && depois.Agenda!.Adiado == adiado.Agenda!.Adiado && depois.Agenda.Quando == adiado.Agenda.Quando);

        // O relógio grava como automático.
        Clicar(central.Notas);
        Clicar(Achado("+ Nova anotação"));
        var campos = Achar<TextBox>(Pagina()).ToList();
        campos[0].Text = "Digitada";
        Esperar(1);
        campos[1].Text = "um"; Esperar(1);
        campos[1].Text = "um dois"; Esperar(1);
        var digitada = b.Itens().Single(i => i.Titulo == "Digitada");
        Caso("digitar com pausas não empilha revisões", digitada.Texto == "um dois" && digitada.Revisao == 3 && b.Historico(digitada.Id).Count <= 3
            && b.Historico(digitada.Id)[0].Acao == Caderno.Automatica);

        // Aplicar outro personagem troca o nome do painel na hora, sem esperar mudar de aba.
        regras.Escolher("estrela");
        Clicar(central.Bugs);
        string antes = central.NomeAtivo.Text;
        Clicar(central.Avatar);
        Clicar(central.Confirmar);
        Caso("aplicar o personagem atualiza o nome do painel", antes == "Estrela" && central.NomeAtivo.Text == "Claudenete");
        central.Close();
    }
}
