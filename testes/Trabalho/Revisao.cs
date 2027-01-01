using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Claudenete;

/// <summary>Regressões achadas na revisão de 01/01/2027. Cada caso diz o que a pessoa via.</summary>
static partial class Revisao
{
    static int falhas;
    static void Caso(string nome, bool ok)
    {
        Console.WriteLine((ok ? "ok    " : "FALHA ") + nome);
        if (!ok) falhas++;
    }

    static void Esperar(double segundos)
    {
        var quadro = new DispatcherFrame();
        var relogio = new DispatcherTimer { Interval = TimeSpan.FromSeconds(segundos) };
        relogio.Tick += (_, _) => { relogio.Stop(); quadro.Continue = false; };
        relogio.Start();
        Dispatcher.PushFrame(quadro);
    }

    static IEnumerable<T> Achar<T>(DependencyObject raiz) where T : DependencyObject
    {
        foreach (var filho in LogicalTreeHelper.GetChildren(raiz).OfType<DependencyObject>())
        {
            if (filho is T achado) yield return achado;
            foreach (var neto in Achar<T>(filho)) yield return neto;
        }
    }

    static void Clicar(ButtonBase b) => b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    public static void Rodar()
    {
        var raiz = Directory.CreateTempSubdirectory("claudenete-revisao-").FullName;
        try { Conferir(raiz); }
        finally { Directory.Delete(raiz, true); }
        if (falhas > 0) throw new Exception($"{falhas} regressões.");
    }

    static void Conferir(string raiz)
    {
        var hoje = DateTime.Today;
        var pasta = Directory.CreateDirectory(Path.Combine(raiz, "Loja")).FullName;
        using var b = new Caderno(raiz);
        var projeto = b.Adicionar(pasta);

        // Um rito que acaba antes do próximo dia de trabalho não pode impedir a troca da semana.
        var amanha = hoje.AddDays(1);
        var curto = b.Salvar(new(false, 0, "Curto", "")
        {
            Agenda = b.Agendar(new Plano(hoje, Frequencia.Diaria, 1, -1) { Fim = amanha }, Categoria.Personalizado, TimeSpan.FromHours(9), hoje.AddHours(8))
        });
        int semHojeNemAmanha = 127 & ~(1 << (int)hoje.DayOfWeek) & ~(1 << (int)amanha.DayOfWeek);
        try { b.Semana(semHojeNemAmanha, hoje.AddHours(8)); } catch (ArgumentException) { }
        Caso("trocar os dias de trabalho com um rito perto do fim", b.DiasTrabalho == semHojeNemAmanha);
        Caso("o rito que ficou sem datas é encerrado", b.Atual(curto.Id)!.Agenda!.Concluido);
        b.Excluir(b.Atual(curto.Id)!);

        // Almoço oculto: a conta da lateral não pode mudar ao escolher um projeto.
        b.Semana(127, hoje);
        b.Salvar(new(false, 0, "Almoço", "")
        {
            Agenda = new(hoje.AddHours(12), Frequencia.Diaria, 1)
            { Categoria = Categoria.Almoco, Plano = new(hoje, Frequencia.Diaria, 1, -1) { Oculto = true, Avisar = false } }
        });
        var regras = new Config();
        regras.Agentes.Ativa = regras.Agentes.Claude = regras.Agentes.EditarDeOutros = true;
        regras.Agentes.Bugs.Editar = true;
        regras.Agentes.Bugs.Confirmar = false;
        regras.SalvarEm(raiz);
        var bug = b.Salvar(new(true, projeto, "Botão some", ""));
        b.Solicitar(new("Claude", pasta, true, "Botão some ao rolar", "", "edicao") { Alvo = bug.Id }, (_, _) => false);
        b.Salvar(new(false, 0, "Nota solta", ""));
        b.Opcao("ultimo/True", projeto);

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
        string Atalhos() => string.Join("|", Achar<TextBlock>(central.Atalhos).Select(t => t.Text));
        string Atividade() => string.Join("|", Achar<TextBlock>(central.Atividade).Select(t => t.Text));

        Clicar(central.Bugs);
        Caso("a edição do agente aparece no nome dele", Atividade().Contains("Claude ·"));
        Caso("rito oculto não conta com um projeto escolhido", Atalhos().Contains("Ritos · 2 hoje"));

        Clicar(Achar<Button>(Pagina()).First(x => Equals(x.ToolTip, "Editar apelido do projeto")));
        var apelido = Pagina().Children.OfType<StackPanel>().First();
        Achar<TextBox>(apelido).Single().Text = "Loja virtual";
        Clicar(Achado("Salvar apelido"));
        Caso("o apelido novo chega à lateral", Atalhos().StartsWith("Loja virtual"));
        Clicar(Achar<Button>(Pagina()).First(x => Equals(x.ToolTip, "Editar apelido do projeto")));
        Clicar(central.Notas);
        Caso("abrir o apelido sem mudar nada não prende a pessoa", central.TituloPagina.Text == "Anotações");
        if (central.TituloPagina.Text != "Anotações") { Clicar(Achado("Cancelar")); Clicar(central.Notas); }

        var filtro = Achar<ComboBox>(Pagina()).First();
        filtro.SelectedIndex = filtro.Items.Cast<PastaTrabalho>().ToList().FindIndex(p => p.Id == 0);
        Caso("uma anotação, no singular", Atividade().Contains("Você tem 1 anotação sem projeto."));

        // O aviso precisa sobreviver à atualização automática de 2 em 2 segundos.
        Clicar(Achado("Dados"));
        Achar<CheckBox>(Pagina()).Single(x => x.Content is string s && s.StartsWith("Quero")).IsChecked = true;
        Clicar(Achado("Restaurar backup"));
        bool apareceu = Mensagem() == "Backup restaurado.";
        Esperar(2.6);
        Caso("a mensagem de backup restaurado continua na tela", apareceu && Mensagem() == "Backup restaurado.");

        Clicar(central.Ajustes);
        Clicar(menu.DadosRitos);
        Clicar(Achado("Exportar histórico"));
        Clicar(Achado("‹ Ritos"));
        Caso("voltar de Dados e armazenamento devolve o título de Ritos", central.TituloPagina.Text == "Ritos");

        b.Semana(semHojeNemAmanha, hoje);
        Clicar(central.Daily);
        var popup = Achar<Popup>(Pagina()).First();
        popup.IsOpen = true;
        Esperar(.3);
        Caso("o calendário não deixa escolher Hoje se não há rito hoje",
            !Achar<Button>(popup.Child).Single(x => Equals(x.Content, "Hoje")).IsEnabled);
        popup.IsOpen = false;

        Clicar(central.Bugs);
        Clicar(Achado("+ Novo bug"));
        Achar<TextBox>(Pagina()).First().Text = "Rascunho";
        central.Close();
        Caso("fechar com um bug pela metade avisa e mantém a janela", central.IsVisible);
        // É por aqui que passa o Sair da bandeja.
        var avatar = new Personagem(regras) { PodeFechar = true };
        typeof(Personagem).GetField("central", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(avatar, central);
        Caso("sair da Claudenete não joga fora um bug pela metade", !avatar.FecharCentral() && central.IsVisible
            && Achar<TextBox>(Pagina()).First().Text == "Rascunho");
        Clicar(Achado("Descartar edição"));
        avatar.Close();

        var pdf = Path.Combine(raiz, "linhas.pdf");
        RelatorioRitos.Gravar(pdf, [new(-3, "Daily", hoje, ["Feito?"], ["a\n\n\nb 😀" + new string('x', 149) + "😀"], [], true)]);
        Caso("PDF com linhas vazias e emoji", new FileInfo(pdf).Length > 100);
    }
}
