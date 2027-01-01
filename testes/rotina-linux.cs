#:project ../linux/Claudenete.csproj
#:package Avalonia.Headless@11.3.24
#:property PublishAot=false
#:property InvariantGlobalization=true
#:property AssemblyName=TesteRotinaLinux

// dotnet run testes/rotina-linux.cs
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Claudenete;
using Microsoft.Data.Sqlite;

static void Caso(string nome, bool certo)
{
    if (!certo) throw new Exception("FALHA " + nome);
    Console.WriteLine("ok    " + nome);
}

var pasta = Directory.CreateTempSubdirectory("rotina-linux-").FullName;
var fotos = Directory.CreateTempSubdirectory("telas-rotina-").FullName;
Console.WriteLine(fotos);
void Esperar() => Dispatcher.UIThread.RunJobs();
void Foto(Window janela, string nome)
{
    Esperar();
    // Uma janela recém-aberta pode levar mais de um quadro para ser desenhada.
    AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
    var quadro = janela.CaptureRenderedFrame();
    for (int i = 0; quadro == null && i < 20; i++)
    {
        Thread.Sleep(20);
        Esperar();
        quadro = janela.CaptureRenderedFrame();
    }
    using var foto = quadro ?? throw new Exception("Sem imagem: " + nome + ", visível " + janela.IsVisible + ", tamanho " + janela.Bounds);
    foto.Save(Path.Combine(fotos, nome + ".png"));
}
void Clicar(Button b)
{
    if (!b.IsEffectivelyEnabled || !b.IsEffectivelyVisible) throw new Exception("Inacessível " + b.Content);
    b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Esperar();
}

try
{
    var arquivo = Path.Combine(Directory.CreateDirectory(Path.Combine(pasta, "dados")).FullName, "claudenete.db");
    using (var antiga = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = arquivo, Pooling = false }.ToString()))
    {
        antiga.Open();
        using var cmd = antiga.CreateCommand();
        cmd.CommandText = """
            create table projetos(id integer primary key, nome text, caminho text, chave text unique, favorita integer default 0);
            create table opcoes(nome text primary key, valor integer);
            create table itens(id integer primary key autoincrement, revisao integer);
            create table historico(id integer, revisao integer, dados text, acao text, primary key(id,revisao));
            create table vinculos(a integer,b integer,primary key(a,b));
            create table pedidos(agente text, projeto integer, chave text, dados text, item integer, primary key(agente,projeto,chave));
            insert into itens values(1,1);
            insert into historico values(1,1,'{"Id":1,"Revisao":1,"Bug":false,"Projeto":0,"Titulo":"Preservar","Texto":"Da 1.4.3"}','Criação manual');
            pragma user_version=1;
            """;
        cmd.ExecuteNonQuery();
    }
    using var banco = new Caderno(pasta);
    Caso("migrou de v1 com cópia", banco.Itens().Single().Texto == "Da 1.4.3" && banco.Itens(true).Count == 0 &&
        banco.Copias().Any(c => Path.GetFileName(c).StartsWith("antes-da-agenda-")));
    var projeto = banco.Adicionar(Directory.CreateDirectory(Path.Combine(pasta, "Site")).FullName);
    var cfg = Config.Converter("{}");
    Caso("padrões", cfg.AparecerNoAviso && !cfg.MinimizarSozinha);
    AppBuilder.Configure<App>().UseSkia().UseHeadless(new() { UseHeadlessDrawing = false }).WithInterFont().SetupWithoutStarting();
    var menu = new Opcoes();
    menu.Ligar(cfg);
    using var palco = new Palco();
    palco.Configurar(cfg);
    var c = new Central(cfg, menu, () => { }) { RaizTeste = pasta, PersonagemAtivo = palco.Tela };
    c.Show();
    Esperar();
    IEnumerable<T> Controles<T>() where T : Control => c.Trabalho.GetVisualDescendants().OfType<T>().Where(t => t.IsEffectivelyVisible);
    void Botao(string texto) => Clicar(Controles<Button>().First(b => b.Content as string == texto));
    void Tela(string nome)
    {
        Foto(c, nome);
        Caso(nome + " em 804x620", c.ClientSize == new Size(804, 620) &&
            c.Rolagem.Extent.Width <= c.Rolagem.Viewport.Width + 1 &&
            Controles<Button>().All(b => b.TranslatePoint(new Point(b.Bounds.Width, 0), c)!.Value.X <= 804));
    }
    Tela("paineis");
    Clicar(c.Alca);
    Tela("personagem");
    Clicar(c.Lembretes);
    Tela("lembretes");
    Botao("+ Novo lembrete");
    Controles<ComboBox>().First().SelectedIndex = 1;
    Controles<TextBox>().First().Text = "Conferir o site";
    Controles<TextBox>().Last().Text = "Revisar o menu.";
    Tela("novo");
    var calendario = c.Trabalho.GetLogicalDescendants().OfType<Popup>().First(p => p.PlacementTarget is Button);
    Clicar((Button)calendario.PlacementTarget!);
    var corpo = (Control)calendario.Child!;
    using (var imagem = new RenderTargetBitmap(new PixelSize((int)corpo.Bounds.Width, (int)corpo.Bounds.Height)))
    {
        imagem.Render(corpo);
        imagem.Save(Path.Combine(fotos, "calendario.png"));
    }
    Clicar(corpo.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Hoje"));
    var caixas = Controles<ComboBox>().ToArray();
    caixas[1].SelectedIndex = DateTime.Now.Hour;
    caixas[2].SelectedIndex = DateTime.Now.Minute;
    Botao("Salvar");
    var r = banco.Itens(true).Single();
    Caso("cria no projeto", r.Projeto == projeto && r.Titulo == "Conferir o site");
    Botao("Editar");
    Controles<TextBox>().First().Text = "Rever o site";
    Botao("Salvar");
    r = banco.Reservar(DateTime.Now, out int total)!;
    Caso("edita e vence", r.Titulo == "Rever o site" && total == 1);
    Tela("pendente");
    var agora = DateTime.Now;
    var convite = new Convite(r, total, (min, _) => banco.Resolver(r, agora, min), () => banco.Dispensar(r, agora));
    convite.Show();
    Clicar(convite.Mais);
    Foto(convite, "convite");
    Clicar(convite.Adiar);
    Caso("adiou 10 min", banco.Reservar(agora.AddMinutes(9), out _) == null);
    var atrasado = banco.Reservar(agora.AddHours(4), out _)!;
    Caso("avisa depois da suspensão", atrasado.Agenda!.Adiado == agora.AddMinutes(10));
    Clicar(c.Lembretes);
    Botao("Concluir");
    Caso("concluiu", banco.Atual(r.Id)!.Agenda!.Concluido);
    var mostrar = Controles<CheckBox>().Single();
    mostrar.IsChecked = true;
    Clicar(mostrar);
    void Excluir(bool aceitar)
    {
        ConfirmarExclusao? janela = null;
        using var abrir = Window.WindowOpenedEvent.AddClassHandler<ConfirmarExclusao>((j, _) => janela = j);
        Botao("Excluir");
        if (aceitar) Foto(janela!, "excluir");
        Clicar(aceitar ? janela!.Excluir : janela!.Cancelar);
    }
    Excluir(false);
    Caso("cancelar preserva", banco.Atual(r.Id) != null);
    Excluir(true);
    Caso("confirma e exclui", banco.Atual(r.Id) == null);
    // Ao excluir, a página troca e a tela pode desenhar a caixa de projetos sem escolha: isto fechava o app.
    Botao("+ Novo lembrete");
    Caso("caixa de projetos sem escolha", Controles<ComboBox>().First(x => x.ItemTemplate != null).ItemTemplate!.Build(null) is TextBlock);
    Botao("Cancelar");
    Clicar(c.Daily);
    Tela("ritos");
    Botao("+ Novo rito");
    Controles<TextBox>().First().Text = "Planejamento";
    Controles<ComboBox>().Last().SelectedIndex = 6;
    Esperar();
    Controles<ComboBox>().Last().SelectedIndex = 1;
    Esperar();
    Tela("periodicidade");
    Botao("Salvar");
    Caso("cria rito semanal", banco.Itens(true).Single().Agenda!.Plano!.Unidade == Frequencia.Semanal);
    Controles<ComboBox>().First().SelectedIndex = 2;
    Esperar();
    Caso("rito global no filtro", Controles<TextBlock>().Any(t => t.Text == "Planejamento"));
    Botao("Abrir Daily");
    Tela("daily");
    Botao("+ Atividade");
    Controles<TextBox>().First().Text = "Corrigi os links";
    Botao("Salvar");
    Controles<TextBox>().First().Text = "Revisei o menu.";
    Esperar();
    Botao("Concluir");
    var ata = banco.Itens(true).Single(i => i.Ata != null).Ata!;
    Caso("Daily concluída", ata.Finalizada && ata.Respostas[0] == "Revisei o menu." && ata.Atividades.Single().Projeto == projeto);
    Botao("Histórico");
    Tela("historico");
    Botao("Exportar");
    Tela("relatorio");
    foreach (var ext in new[] { "md", "csv", "json", "pdf" })
    {
        var destino = Path.Combine(pasta, "ritos." + ext);
        RelatorioRitos.Gravar(destino, [ata]);
        Caso("exporta " + ext, ext == "pdf" ? File.ReadAllBytes(destino).AsSpan().StartsWith("%PDF"u8) : File.ReadAllText(destino).Contains("menu"));
    }
    Clicar(c.Ajustes);
    Tela("preferencias");
    Clicar(menu.DadosRitos);
    Tela("armazenamento");
    Botao("Salvar preferências");
    Botao("Limpar histórico");
    Tela("limpeza");
    Clicar(c.Notas);
    Botao("Dados");
    Botao("Criar backup");
    Tela("backup");
    var extra = banco.Salvar(new(false, 0, "Extra", ""));
    Controles<CheckBox>().Single().IsChecked = true;
    Botao("Restaurar backup");
    Caso("restaura backup", banco.Atual(extra.Id) == null && banco.Itens(true).Any(i => i.Ata != null));
    var marco = new DateTime(2025, 3, 4, 9, 0, 0);
    Caso("datas em português", marco.ToString("dddd, d 'de' MMMM 'de' yyyy", Central.Brasil) == "terça-feira, 4 de março de 2025");
    var daily = banco.Salvar(new(false, 0, "Daily", "") { Agenda = new(marco, Frequencia.Diaria, 4) { Categoria = Categoria.Convite } });
    var antigo = banco.Reservar(DateTime.Now, out total)!;
    var chamada = new Convite(antigo, total, (_, abrir) => { if (abrir) c.VerAgenda(antigo); }, () => { });
    chamada.Show();
    Foto(chamada, "convite-daily");
    Caso("convite em português", chamada.Horario.Text == "4 de março às 09:00");
    Clicar(chamada.Abrir);
    Caso("abre Daily", c.TituloPagina.Text == "Ritos" && Controles<Button>().Any(b => b.Content as string == "Reabrir"));
    // O salvamento automático espera menos que isto.
    for (int i = 0; i < 60; i++) { Thread.Sleep(50); Esperar(); }
    Caso("abrir não reabre a concluída", banco.Itens(true).Where(i => i.Ata != null).All(i => i.Ata!.Finalizada) &&
        !Controles<TextBlock>().Any(t => t.Text == "Salvando…"));
    var fila = new FilaSonora(() => false);
    string ordem = "";
    fila.Enfileirar(() => fila.AguardarBatida(() => ordem += "1"));
    fila.Enfileirar(() => ordem += "2");
    fila.Batida();
    Caso("fila aguarda a batida", ordem == "1" && fila.Ocupada);
    fila.Proximo();
    Caso("sons em ordem", ordem == "12");
    fila.Parar();
    c.Width = 1610;
    c.Height = 820;
    Esperar();
    Caso("painéis ao lado", Grid.GetColumn(c.Companhia) == 2 && c.Resumo.IsVisible && c.Companhia.IsVisible);
    Foto(c, "laterais");
    c.Close();
    Caso("lembra tamanho e painéis", cfg.LarguraCentral == 1610 && cfg.AlturaCentral == 820 && cfg.PaineisRecolhidos);
}
finally
{
    Directory.Delete(pasta, true);
}
