using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Claudenete;

/// <summary>As sugestões da Central aprovadas em 01/01/2027.</summary>
static partial class Revisao
{
    public static void RodarSugestoes()
    {
        falhas = 0;
        var raiz = Directory.CreateTempSubdirectory("claudenete-sugestoes-").FullName;
        try { Sugestoes(raiz); }
        finally { Directory.Delete(raiz, true); }
        if (falhas > 0) throw new Exception($"{falhas} regressões.");
    }

    static void Sugestoes(string raiz)
    {
        var hoje = DateTime.Today;
        var pasta = Directory.CreateDirectory(Path.Combine(raiz, "Loja")).FullName;
        using var b = new Caderno(raiz);
        long loja = b.Adicionar(pasta), blog = b.Adicionar(Directory.CreateDirectory(Path.Combine(raiz, "Blog")).FullName);
        b.Alterar(b.Projetos().Single(p => p.Id == blog) with { Favorita = true });
        var bug = b.Salvar(new(true, blog, "Link quebrado", ""));
        var antigo = b.Salvar(new(false, blog, "Renovar domínio", "")
        { Agenda = b.Agendar(new Plano(hoje.AddDays(-2), Frequencia.Unica), Categoria.Lembrete, TimeSpan.FromHours(9), DateTime.Now) });
        b.Opcao("ultimo/True", loja);

        var regras = new Config();
        regras.Perfil.Projetos[pasta] = regras.Perfil.AvisoPara(null);
        var menu = new Opcoes();
        menu.Ligar(regras);
        using var ativo = new Busto(Path.Combine(AppContext.BaseDirectory, regras.Atual.Pacote));
        ativo.Desenhar(new Cena("parada", 0, "neutral"));
        Central Nova() => new(regras, menu, () => { })
        {
            LembrarTamanho = false, RaizTeste = raiz, PersonagemAtivo = ativo.Tela,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -9000, Top = -9000, ShowActivated = false
        };
        var central = Nova();
        central.Show();
        Esperar(.3);
        StackPanel Pagina() => (StackPanel)((StackPanel)central.Trabalho.Content).Children[1];
        string Mensagem() => ((TextBlock)((StackPanel)central.Trabalho.Content).Children[0]).Text;
        Button Achado(string nome) => Achar<Button>(Pagina()).First(x => Equals(x.Content, nome));
        Button? Lapis() => Achar<Button>(Pagina().Children.OfType<DockPanel>().First()).FirstOrDefault(x => Equals(x.ToolTip, "Editar apelido do projeto"));
        ComboBox Filtro() => Achar<ComboBox>(Pagina()).First();
        List<PastaTrabalho> Opcoes() => Filtro().Items.Cast<PastaTrabalho>().ToList();
        void Escolher(long id) => Filtro().SelectedIndex = Opcoes().FindIndex(p => p.Id == id);
        string Textos(DependencyObject onde) => string.Join("|", Achar<TextBlock>(onde).Select(t => t.Text));
        void Foto(string nome)
        {
            Esperar(.1);
            var tela = (FrameworkElement)central.Content;
            var bmp = new RenderTargetBitmap((int)tela.ActualWidth, (int)tela.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(tela);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var arquivo = File.Create(Path.Combine(AppContext.BaseDirectory, "sugestao-" + nome + ".png"));
            png.Save(arquivo);
        }

        // 1. Painéis de baixo.
        Clicar(central.Bugs);
        Esperar(.1);
        double antes = central.Centro.ActualHeight;
        Foto("paineis-abertos");
        Clicar(central.Alca);
        Foto("paineis-recolhidos");
        Caso("recolher devolve a altura para a página", central.Resumo.Visibility == Visibility.Collapsed
            && central.Companhia.Visibility == Visibility.Collapsed && central.Centro.ActualHeight > antes + 200);
        central.Width = 1700;
        Esperar(.2);
        Caso("com a janela larga, os painéis voltam para as laterais", central.Resumo.Visibility == Visibility.Visible
            && Grid.GetRow(central.Resumo) == 0 && central.Alca.Visibility == Visibility.Collapsed);
        central.Width = 1040;
        Esperar(.2);
        Caso("de volta à estreita, continuam recolhidos", central.Resumo.Visibility == Visibility.Collapsed);
        Caso("a escolha vai para o arquivo", regras.SalvarEm(raiz)
            && Config.Converter(File.ReadAllText(Path.Combine(raiz, "config.json"))).PaineisRecolhidos);
        central.Close();
        central = Nova();
        central.Show();
        Esperar(.3);
        Caso("a Central reabre recolhida", central.Resumo.Visibility == Visibility.Collapsed && central.Alca.IsVisible);
        Clicar(central.Ajustes);
        Clicar(central.Alca);
        Caso("mostrar de novo preenche os painéis", central.Resumo.IsVisible && Textos(central.Atalhos).StartsWith("Loja|"));

        // 4. Data passada.
        Clicar(central.Lembretes);
        Clicar(Achado("+ Novo lembrete"));
        Achar<TextBox>(Pagina()).First().Text = "Atrasado";
        var calendario = Achar<System.Windows.Controls.Primitives.Popup>(Pagina()).First();
        Clicar((Button)calendario.PlacementTarget);
        Esperar(.2);
        Clicar(Achar<Button>(calendario.Child).First(x => Equals(x.Content, "‹")));
        Clicar(Achar<Button>(calendario.Child).First(x => Equals(x.Content, "15")));
        int total = b.Itens(true).Count;
        Clicar(Achado("Salvar"));
        Caso("data passada avisa e não salva", Mensagem().Contains("já passou") && b.Itens(true).Count == total);
        Foto("data-passada");
        Clicar(Achado("Salvar"));
        Caso("o segundo clique salva assim mesmo", b.Itens(true).Any(r => r.Titulo == "Atrasado"));
        var cartao = Achar<Border>(Pagina()).Last(c => Achar<TextBlock>(c).Any(t => t.Text == "Renovar domínio") && Achar<Button>(c).Any());
        Clicar(Achar<Button>(cartao).First(x => Equals(x.Content, "Editar")));
        Achar<TextBox>(Pagina()).Last().Text = "No registro.br";
        Clicar(Achado("Salvar"));
        Caso("mudar só o texto de um atrasado não pergunta", b.Atual(antigo.Id)!.Texto == "No registro.br");

        // 6. Lápis nas abas.
        foreach (var (aba, nome) in new[] { (central.Lembretes, "Lembretes"), (central.Daily, "Ritos"), (central.Notas, "Anotações"), (central.Bugs, "Bugs") })
        {
            Clicar(aba);
            Escolher(-1);
            bool sem = Lapis() == null;
            Escolher(loja);
            Clicar(Lapis()!);
            Achar<TextBox>(Pagina()).First().Text = "Loja " + nome;
            if (nome == "Lembretes")
            {
                Foto("lapis-lembretes");
                Clicar(central.Ajustes);
                Caso("sair com o apelido pela metade avisa", central.TituloPagina.Text == nome && Mensagem().Contains("apelido"));
            }
            Clicar(Achado("Salvar apelido"));
            Caso("lápis em " + nome, sem && ((PastaTrabalho)Filtro().SelectedItem).Nome == "Loja " + nome && Filtro().IsEnabled
                && b.Projetos().Single(p => p.Id == loja) is { Caminho: var c } && c == pasta);
        }
        Clicar(central.Ajustes);
        menu.Escopo.SelectedIndex = 0;
        bool semLapis = !menu.Lapis.IsVisible;
        menu.Escopo.SelectedItem = pasta;
        Esperar(.1);
        string Escolhido() => Visuais(menu.Escopo).OfType<TextBlock>().First().Text;
        Caso("Preferências mostra o apelido dado em Bugs", semLapis && menu.Lapis.IsVisible && Escolhido().StartsWith("Loja Bugs  ·  "));
        Clicar(menu.Lapis);
        var campo = Achar<TextBox>(menu.PainelApelido).Single();
        campo.Text = "Loja nova";
        Clicar(central.Bugs);
        Caso("Preferências também segura o apelido pela metade", central.TituloPagina.Text == "Preferências" && menu.AvisoApelido.IsVisible);
        Foto("lapis-preferencias");
        Clicar(Achar<Button>(menu.PainelApelido).First());
        Esperar(.1);
        Caso("o apelido salvo em Preferências vale em tudo", Escolhido().StartsWith("Loja nova  ·  ") && menu.Pasta == pasta
            && Textos(central.Atalhos).StartsWith("Loja nova|") && menu.Escopo.IsEnabled && !menu.AvisoApelido.IsVisible);

        // 5. Ocultar.
        Clicar(central.Bugs);
        Escolher(blog);
        Clicar(Achado("Projeto e agentes"));
        Foto("ocultar");
        Clicar(Achado("Ocultar da lista"));
        Caso("o oculto sai do seletor e da lateral", Opcoes().All(p => p.Id != blog) && !Textos(central.Atalhos).Contains("Blog") && Mensagem().Contains("Blog saiu da lista"));
        Caso("o registro dele continua em Todos, com o nome", Textos(Pagina()).Contains("Link quebrado") && Textos(Pagina()).Contains("Blog   ·"));
        b.Adicionar(Path.Combine(raiz, "Blog"));
        Clicar(central.Notas);
        Caso("achar a pasta de novo não traz o oculto de volta", Opcoes().All(p => p.Id != blog));
        Clicar(central.Bugs);
        Clicar(Achar<Button>(Pagina()).First(x => x.Content is StackPanel s && Textos(s).Contains("Link quebrado")));
        Achar<TextBox>(Pagina()).ElementAt(1).Text = "Na página inicial";
        Clicar(Achado("Salvar"));
        Caso("editar um registro do oculto não muda o projeto dele", b.Atual(bug.Id) is { Texto: "Na página inicial" } salvo && salvo.Projeto == blog);
        Escolher(-1);
        Clicar(Achado("+ Projeto"));
        Foto("ocultos");
        Clicar(Achado("Mostrar na lista"));
        Caso("Mostrar na lista devolve o projeto", ((PastaTrabalho)Filtro().SelectedItem).Id == blog && b.Ocultos().Count == 0);

        // 7. Interruptores.
        Clicar(central.Ajustes);
        Clicar(menu.DadosRitos);
        Foto("dias");
        var chaves = Achar<CheckBox>(Pagina()).ToList();
        Caso("nenhuma caixinha branca", chaves.Count >= 8 && chaves.Append(central.Barba).Append(central.Bigode)
            .All(c => { c.ApplyTemplate(); return c.Template.FindName("Trilho", c) != null; }));
        Clicar(central.Avatar);
        central.Detalhes.Visibility = Visibility.Visible;
        Foto("barba");
        // 8. Registro em outro projeto: a lista vazia diz onde ele está.
        Clicar(central.Bugs);
        Escolher(loja);
        Caso("a lista vazia avisa que há bug em outro projeto", Textos(Pagina()).Contains("Nenhum resultado em Loja nova, mas há 1 em Blog."));
        Foto("outro-projeto");
        Achar<TextBox>(Pagina()).First().Text = "quebrado";
        Clicar(Achado("Ver todos os projetos"));
        Caso("Ver todos mostra o bug e mantém a busca", Textos(Pagina()).Contains("Link quebrado") && Achar<TextBox>(Pagina()).First().Text == "quebrado");
        Escolher(loja);
        Achar<TextBox>(Pagina()).First().Text = "não existe";
        Caso("sem nada em projeto nenhum, a mensagem é a de sempre", Textos(Pagina()).Contains("Crie um registro ou ajuste os filtros.")
            && !Achar<Button>(Pagina()).Any(x => Equals(x.Content, "Ver todos os projetos")));

        // O número de cada projeto no seletor, nas quatro abas, e um agente registrando com a tela aberta.
        string Conta(long id) => Opcoes().Single(p => p.Id == id).Contagem;
        Achar<TextBox>(Pagina()).First().Text = "";
        Caso("o seletor diz quantos bugs cada projeto tem", Conta(blog) == "  ·  1 bug" && Conta(loja) == "" && Conta(-1) == "  ·  1 bug");
        var chegou = b.Salvar(new(true, blog, "Chegou agora", ""));
        Esperar(2.5);
        Caso("registro novo muda o número sem trocar de projeto", Conta(blog) == "  ·  2 bugs" && ((PastaTrabalho)Filtro().SelectedItem).Id == loja
            && Textos(Pagina()).Contains("mas há 2 em Blog."));
        Filtro().IsDropDownOpen = true;
        Esperar(.3);
        var aberta = (FrameworkElement)((System.Windows.Controls.Primitives.Popup)Filtro().Template.FindName("PART_Popup", Filtro())).Child;
        var foto = new RenderTargetBitmap((int)aberta.ActualWidth, (int)aberta.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        foto.Render(aberta);
        var imagem = new PngBitmapEncoder();
        imagem.Frames.Add(BitmapFrame.Create(foto));
        using (var saida = File.Create(Path.Combine(AppContext.BaseDirectory, "sugestao-seletor.png"))) imagem.Save(saida);
        Filtro().IsDropDownOpen = false;
        b.Excluir(chegou);
        b.Salvar(new(false, blog, "Nota do blog", ""));
        Clicar(central.Notas);
        Caso("as anotações contam só anotações", Conta(blog) == "  ·  1 anotação");
        var pendentes = b.Itens(true).Where(r => r.Agenda!.Categoria == Categoria.Lembrete && !r.Agenda.Concluido).ToList();
        Clicar(central.Lembretes);
        Caso("os lembretes contam os pendentes", pendentes.Count(r => r.Projeto == blog) == 1 && Conta(blog) == "  ·  1 lembrete"
            && Conta(-1) == $"  ·  {pendentes.Count} lembretes");
        Escolher(loja);
        bool indica = pendentes.Any(r => r.Projeto == loja) || Textos(Pagina()).Contains("Nenhum resultado em Loja nova, mas há");
        if (!pendentes.Any(r => r.Projeto == loja)) Clicar(Achado("Ver todos os projetos"));
        Caso("lembretes vazios também indicam onde há", indica && Textos(Pagina()).Contains("Renovar domínio"));
        var doBlog = b.Salvar(new(false, blog, "Pauta", "")
        { Agenda = b.Agendar(new Plano(hoje, Frequencia.Diaria), Categoria.Personalizado, TimeSpan.FromHours(9), DateTime.Now) });
        Clicar(central.Daily);
        Caso("os ritos contam os próprios do projeto", Conta(blog) == "  ·  1 rito próprio" && Conta(loja) == "");
        b.Excluir(doBlog);

        // 9. Excluir o rito direto no cartão.
        var rito = b.Salvar(new(false, 0, "Retrospectiva", "")
        { Agenda = b.Agendar(new Plano(hoje, Frequencia.Diaria), Categoria.Personalizado, TimeSpan.FromHours(9), DateTime.Now) });
        Clicar(central.Lembretes);
        Clicar(central.Daily);
        central.Rolagem.ScrollToEnd();
        Foto("excluir-rito");
        var excluir = Achar<Button>(Pagina()).Where(x => Equals(x.Content, "Excluir")).ToList();
        Caso("só o rito da pessoa tem Excluir, e todos têm Editar", excluir.Count == 1
            && Achar<Button>(Pagina()).Count(x => Equals(x.Content, "Editar")) == 4);
        void Responder(bool sim) => central.Dispatcher.BeginInvoke(() =>
        {
            var janela = Application.Current.Windows.OfType<ConfirmarExclusao>().Single();
            if (sim) Clicar(janela.Excluir); else janela.Close();
        }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Responder(false);
        Clicar(excluir[0]);
        Caso("desistir mantém o rito", b.Itens(true).Any(r => r.Id == rito.Id));
        Responder(true);
        Clicar(Achado("Excluir"));
        Caso("confirmar exclui o rito e atualiza a lista", !b.Itens(true).Any(r => r.Id == rito.Id) && !Textos(Pagina()).Contains("Retrospectiva"));

        central.Close();
    }

    static IEnumerable<DependencyObject> Visuais(DependencyObject raiz)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(raiz); i++)
        {
            var filho = VisualTreeHelper.GetChild(raiz, i);
            yield return filho;
            foreach (var neto in Visuais(filho)) yield return neto;
        }
    }
}
