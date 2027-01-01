using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Claudenete;

static class Testes
{
    static void Exigir(bool ok) { if (!ok) throw new Exception("Resultado inesperado."); }
    static void Falha<T>(Action acao) where T : Exception
    {
        try { acao(); } catch (T) { return; }
        throw new Exception("Não detectou " + typeof(T));
    }

    [STAThread]
    static void Main(string[] partes)
    {
        // Sem argumento roda tudo. "base", "revisao", "sugestoes" e "conexoes" não dependem uma da outra e podem rodar ao mesmo tempo.
        if (partes is ["revisao" or "sugestoes" or "conexoes"])
        {
            new App { SomenteRecursos = true, ShutdownMode = ShutdownMode.OnExplicitShutdown }.InitializeComponent();
            if (partes[0] == "conexoes") Conexoes.Rodar();
            else if (partes[0] == "sugestoes") Revisao.RodarSugestoes();
            else { Revisao.Rodar(); Revisao.RodarSegunda(); }
            return;
        }
        var regras = Config.Converter("""{"Agentes":{"Ativa":true,"Claude":true,"Bugs":{"Criar":true}}}""").Agentes;
        Exigir(regras.Avaliar("Claude", Recurso.Bug) == Permissao.Bloquear);
        regras.Ativa = true;
        Exigir(regras.Avaliar("Claude", Recurso.Bug) == Permissao.Perguntar);
        Exigir(regras.Avaliar("Claude", Recurso.Bug, "Claude") == Permissao.Bloquear);
        regras.Bugs.Editar = true;
        Exigir(regras.Avaliar("Claude", Recurso.Bug, "Manual") == Permissao.Bloquear);
        Exigir(regras.Avaliar("Claude", Recurso.Bug, "Claude") == Permissao.Perguntar);
        regras.EditarDeOutros = true;
        Exigir(regras.Avaliar("Claude", Recurso.Bug, "Manual") == Permissao.Perguntar);
        Exigir(regras.Avaliar("Desconhecido", Recurso.Bug) == Permissao.Bloquear);
        Exigir(!Personalidade.Todas[0].ParaOClaude().Contains("claudenete:registrar"));
        Exigir(Personalidade.Todas[0].ParaOClaude(true).Contains("claudenete:registrar"));
        var area = new System.Drawing.Rectangle(-1920, 40, 1920, 1040);
        Exigir(Tela.AoLado(new(-1850, 42, 280, 270), area, 300, 360, 10) == new System.Drawing.Rectangle(-1560, 40, 300, 360));
        Exigir(Tela.AoLado(new(-300, 800, 280, 270), area, 1040, 660, 10).X == -1350);
        Exigir(Tela.AoLado(new(-580, 800, 280, 270), area, 300, 360, 10).X == -300);
        Exigir(Tela.AoLado(new(-1000, 800, 280, 270), area, 1040, 660, 10).X == area.Left);
        Exigir(Tela.AoLado(new(-1000, 800, 280, 270), area, 2000, 1200, 10) == area);
        var raiz = Directory.CreateTempSubdirectory("claudenete-").FullName;
        try
        {
            var dir = Directory.CreateDirectory(Path.Combine(raiz, "a", "Loja")).FullName;
            var outra = Directory.CreateDirectory(Path.Combine(raiz, "b", "Loja")).FullName;
            using var b = new Caderno(raiz);
            var id = b.Adicionar(dir);
            Exigir(id != b.Adicionar(outra) && b.Adicionar(dir + "\\") == id);
            var pedido = new Pedido("Claude", dir, true, "Pedido de teste", "Texto", "1");
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido, (_, _) => true));
            var cfg = new Config();
            cfg.Agentes.Ativa = cfg.Agentes.Claude = cfg.Agentes.Bugs.Criar = true;
            Exigir(cfg.SalvarEm(raiz));
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido with { Bug = false }, (_, _) => true));
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido with { Agente = "Codex" }, (_, _) => true));
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido with { Pasta = raiz }, (_, _) => true));
            Falha<OperationCanceledException>(() => b.Solicitar(pedido, (_, _) => false));
            Exigir(b.Itens().Count == 0);
            var bug = b.Solicitar(pedido, (_, _) => true);
            Exigir(b.Solicitar(pedido, (_, _) => throw new Exception()) == bug);
            Falha<InvalidOperationException>(() => b.Solicitar(pedido with { Texto = "Outro" }, (_, _) => true));
            cfg.Agentes.Copilot = cfg.Agentes.Anotacoes.Criar = true;
            cfg.Agentes.Anotacoes.Confirmar = false;
            Exigir(cfg.SalvarEm(raiz));
            var nota = pedido with { Bug = false, Agente = "Copilot" };
            Parallel.For(0, 2, _ =>
            {
                using var outro = new Caderno(raiz);
                outro.Solicitar(nota, (_, _) => throw new Exception());
            });
            Exigir(b.Itens().Count == 2);
            var antigo = b.Itens().Single(r => r.Id == bug);
            var salvo = b.Salvar(antigo with { Estado = "Resolvido" });
            Falha<InvalidOperationException>(() => b.Salvar(antigo));
            b.Vincular(bug, b.Itens().Single(r => !r.Bug).Id);
            Exigir(b.Relacionados(bug).Length == 1);
            b.Backup("teste");
            b.Salvar(salvo with { Excluido = true });
            b.Restaurar(b.Copias().Single(a => Path.GetFileName(a) == "teste.db"));
            Exigir(b.Itens().All(r => !r.Excluido) && b.Historico(bug).Count == 2);
            Exigir(b.Solicitar(pedido, (_, _) => false) == bug);
            Falha<UnauthorizedAccessException>(() => b.Solicitar(pedido with { Chave = "2" }, (_, _) =>
            {
                cfg.Agentes.Ativa = false;
                Exigir(cfg.SalvarEm(raiz));
                return true;
            }));
            cfg.Agentes.Ativa = true;
            Exigir(cfg.SalvarEm(raiz));
            var movida = Path.Combine(raiz, "movida");
            Directory.Move(dir, movida);
            b.Alterar(b.Projetos().Single(p => p.Id == id) with { Caminho = movida });
            Falha<ArgumentException>(() => b.Solicitar(pedido, (_, _) => true));
            var cwd = Environment.CurrentDirectory;
            try
            {
                Environment.CurrentDirectory = movida;
                string[] args = ["--registrar", "Codex", "nota", "manual-1", "Anotação do agente", "Exemplo"];
                Exigir(PedidoLocal.Executar(args, raiz) == 3);
                cfg.Agentes.Codex = true;
                Exigir(cfg.SalvarEm(raiz));
                Exigir(PedidoLocal.Executar(args, raiz) == 0);
                Exigir(PedidoLocal.Executar(args, raiz) == 0);
                var temporaria = b.Itens().Single(i => i.Origem == "Codex");
                string[] editar = ["--editar", "Codex", "nota", "edit-1", "Novo", "Texto", temporaria.Id.ToString()];
                Exigir(PedidoLocal.Executar(editar, raiz) == 3);
                cfg.Agentes.Anotacoes.Editar = true;
                Exigir(cfg.SalvarEm(raiz));
                Exigir(PedidoLocal.Executar(editar, raiz) == 0 && PedidoLocal.Executar(editar, raiz) == 0);
                var edicao = nota with { Alvo = temporaria.Id, Chave = "edit-2", Pasta = movida };
                Falha<UnauthorizedAccessException>(() => b.Solicitar(edicao, (_, _) => true));
                Falha<UnauthorizedAccessException>(() => b.Solicitar(edicao with { Agente = "Codex", Pasta = outra }, (_, _) => true));
                temporaria = b.Itens().Single(i => i.Origem == "Codex");
                Exigir(temporaria.Titulo == "Novo" && temporaria.Revisao == 2);
                b.Vincular(temporaria.Id, bug);
                var editada = b.Salvar(temporaria with { Tags = "teste" });
                Falha<InvalidOperationException>(() => b.Excluir(temporaria));
                Exigir(b.Historico(editada.Id).Count == 3);
                b.Excluir(editada);
                Exigir(b.Historico(editada.Id).Count == 0 && b.Relacionados(editada.Id).Length == 0);
                Exigir(b.Itens().Any(i => i.Id == bug) && b.Itens().All(i => i.Id != editada.Id));
                Exigir(PedidoLocal.Executar(args, raiz) != 0);
                string[] daily = ["--registrar", "Codex", "daily", "atividade-1", "Revisei a entrega", ""];
                string[] lembrete = ["--registrar", "Codex", "lembrete", "lem-1", "Revisar", "", "2028-01-31 16:00", "mensal"];
                Exigir(PedidoLocal.Executar(daily, raiz) == 3 && PedidoLocal.Executar(lembrete, raiz) == 3);
                cfg.Agentes.Daily.Criar = cfg.Agentes.Daily.Editar = cfg.Agentes.Lembretes.Criar = true;
                cfg.Agentes.Daily.Confirmar = cfg.Agentes.Lembretes.Confirmar = false;
                Exigir(cfg.SalvarEm(raiz));
                Exigir(PedidoLocal.Executar(daily, raiz) == 0 && PedidoLocal.Executar(daily, raiz) == 0);
                Exigir(PedidoLocal.Executar(lembrete, raiz) == 0);
                string[] rito = ["--registrar", "Codex", "rito", "rito-1", "Planejamento", "", "2028-01-31 16:00", "semanal"];
                cfg.Agentes.Daily.Criar = false;
                Exigir(cfg.SalvarEm(raiz) && PedidoLocal.Executar(rito, raiz) == 3);
                cfg.Agentes.Daily.Criar = true;
                cfg.Agentes.Lembretes.Criar = false;
                Exigir(cfg.SalvarEm(raiz) && PedidoLocal.Executar(rito, raiz) == 3);
                cfg.Agentes.Lembretes.Criar = true;
                Exigir(cfg.SalvarEm(raiz) && PedidoLocal.Executar(rito, raiz) == 0);
                var personalizado = b.Itens(true).Single(r => r.Agenda!.Categoria == Categoria.Personalizado);
                b.Excluir(personalizado);
                lembrete[4] = new string('x', 26);
                Exigir(PedidoLocal.Executar(lembrete, raiz) == 2);
                var agendados = b.Itens(true);
                Exigir(agendados.Count == 2);
                var atividade = agendados.Single(r => r.Agenda!.Categoria == Categoria.Atividade);
                Exigir(PedidoLocal.Executar(["--editar", "Codex", "daily", "daily-edit", "Revisado", "", atividade.Id.ToString()], raiz) == 0);
                Exigir(b.Atual(atividade.Id)!.Agenda == atividade.Agenda);
                var lembreteId = agendados.Single(r => r.Agenda!.Categoria == Categoria.Lembrete).Id;
                Exigir(PedidoLocal.Executar(["--editar", "Codex", "daily", "troca", "Troca", "", lembreteId.ToString()], raiz) == 3);
                foreach (var r in b.Itens(true)) b.Excluir(r);
                Console.WriteLine("OK: exclusão definitiva, proteção de revisão e vínculos.");
            }
            finally { Environment.CurrentDirectory = cwd; }
            b.Opcao("ultimo/True", id);
            Console.WriteLine("OK: projetos, permissões, concorrência, revisões, backup e restauração.");
            Agenda(raiz, b, id);
            Janela(raiz, b);
            if (partes is ["base"]) return;
            Revisao.Rodar();
            Revisao.RodarSegunda();
            Revisao.RodarSugestoes();
            Conexoes.Rodar();
        }
        finally { Directory.Delete(raiz, true); }
    }
    static void Agenda(string raiz, Caderno b, long projeto)
    {
        var antiga = Path.Combine(raiz, "antiga");
        using (var v1 = new Caderno(antiga)) v1.Salvar(new(false, 0, "Preservar", ""));
        using (var db = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(antiga, "dados", "claudenete.db"), Pooling = false
        }.ToString()))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "drop table agenda; pragma user_version=1";
            cmd.ExecuteNonQuery();
        }
        using (var migrado = new Caderno(antiga))
        {
            var copia = migrado.Copias().Single(p => Path.GetFileName(p).StartsWith("antes-da-agenda-"));
            migrado.Restaurar(copia);
            Exigir(migrado.Itens().Single().Titulo == "Preservar" && migrado.Itens(true).Count == 0);
        }
        var anterior = Path.Combine(raiz, "v2");
        using (var antigo = new Caderno(anterior))
            antigo.Salvar(new(false, 0, "Daily · antiga", "Original") {
                Agenda = new(DateTime.Today, Frequencia.Unica, DateTime.Today.Day) { Categoria = Categoria.Resumo }
            });
        using (var db = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder {
            DataSource = Path.Combine(anterior, "dados", "claudenete.db"), Pooling = false
        }.ToString()))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "drop table encontros; pragma user_version=2";
            cmd.ExecuteNonQuery();
        }
        using (var migrado = new Caderno(anterior))
        {
            var copia = migrado.Copias().Single(p => Path.GetFileName(p).StartsWith("antes-dos-ritos-"));
            var antigo = migrado.Encontro(-(long)Categoria.Convite, DateTime.Today)!;
            Exigir(antigo.Texto == "Original");
            migrado.SalvarAta(antigo, Caderno.LerAta(antigo));
            Exigir(migrado.Itens(true).Single().Ata!.Respostas[0] == "Original");
            migrado.Restaurar(copia);
            Exigir(migrado.Encontro(-(long)Categoria.Convite, DateTime.Today)!.Texto == "Original");
        }
        var agora = new DateTime(2028, 1, 31, 9, 0, 0);
        var a = new Compromisso(agora, Frequencia.Mensal, 31);
        var fev = a.Concluir(agora);
        Exigir(fev.Quando.Day == 29 && fev.Concluir(fev.Quando).Quando.Day == 31);
        Exigir((a with { Frequencia = Frequencia.Semanal }).Concluir(agora.AddDays(13)).Quando == agora.AddDays(14));
        Exigir((a with { Frequencia = Frequencia.Unica }).Concluir(agora).Concluido);
        var r = b.Salvar(new(false, projeto, "Enviar relatório", "Detalhe") { Agenda = a });
        using var outro = new Caderno(raiz);
        Exigir(b.Reservar(agora.AddSeconds(-1), out _) == null);
        Exigir(b.Reservar(agora, out int n)?.Id == r.Id && n == 1);
        Exigir(outro.Reservar(agora, out _) == null);
        r = b.Resolver(r, agora, 15);
        Exigir(outro.Reservar(agora.AddMinutes(14), out _) == null);
        Exigir(outro.Reservar(agora.AddMinutes(15), out _)?.Id == r.Id);
        r = b.Resolver(r, agora.AddMinutes(15));
        Exigir(r.Agenda == fev && b.Itens().All(x => x.Id != r.Id));
        b.Excluir(r);
        Exigir(outro.Reservar(fev.Quando, out _) == null);
        var unico = b.Salvar(new(false, projeto, new string('t', 25), new string('d', 100))
            { Agenda = a with { Frequencia = Frequencia.Unica } });
        Falha<ArgumentException>(() => b.Salvar(unico with { Titulo = unico.Titulo + "!" }));
        Falha<ArgumentException>(() => b.Salvar(unico with { Texto = unico.Texto + "!" }));
        b.Dispensar(unico, agora);
        Exigir(b.Reservar(agora.AddDays(1), out _) == null && b.Atual(unico.Id)!.Agenda!.Dispensado);
        b.Excluir(b.Atual(unico.Id)!);
        var paralelo = b.Salvar(new(false, projeto, "Pausa", "") { Agenda = a with { Frequencia = Frequencia.Unica, Quando = agora.AddHours(3) } });
        b.Programar(Categoria.Almoco, TimeSpan.FromHours(12), agora);
        Exigir(b.Reservar(agora.AddHours(3), out var total)?.Id == paralelo.Id && total == 2);
        b.Excluir(paralelo);
        var almoco = b.Reservar(agora.AddHours(3), out _)!;
        Exigir(almoco.Agenda!.Categoria == Categoria.Almoco);
        b.Dispensar(almoco, agora.AddHours(3));
        Exigir(b.Atual(almoco.Id)!.Agenda!.Quando == agora.AddDays(1).AddHours(3));
        b.Programar(Categoria.Almoco, null, agora);
        b.Programar(Categoria.Convite, TimeSpan.FromHours(10), agora);
        b.Programar(Categoria.Fechamento, TimeSpan.FromHours(18), agora);
        var convite = b.Reservar(agora.AddHours(1), out _)!;
        Exigir(convite.Agenda!.Categoria == Categoria.Convite);
        var adiado = b.Resolver(convite, agora.AddHours(1), 10);
        Exigir(b.Reservar(agora.AddMinutes(69), out _) == null);
        var seguinte = b.Resolver(adiado, agora.AddMinutes(70));
        Exigir(seguinte.Agenda!.Quando == agora.AddDays(1).AddHours(1));
        b.Programar(Categoria.Convite, null, agora);
        Exigir(b.Reservar(agora.AddHours(9), out _)!.Agenda!.Categoria == Categoria.Fechamento);
        b.Programar(Categoria.Fechamento, null, agora);
        Console.WriteLine("OK: convites independentes da Daily e do fechamento.");
        Console.WriteLine("OK: reserva, adiamento, recorrências e exclusão de lembrete.");
    }

    static void ValidarRitos(string raiz)
    {
        var pasta = Path.Combine(raiz, "ritos");
        using var b = new Caderno(pasta);
        var segunda = new DateTime(2027, 1, 4);
        var diaria = new Plano(segunda.AddMonths(-1), Frequencia.Diaria, 1, -1);
        Exigir(diaria.Buscar(segunda, -1, 62) == segunda.AddDays(-3));
        var planning = new Plano(segunda, Frequencia.Semanal, 2);
        Exigir(planning.Buscar(segunda, 1, 62) == segunda.AddDays(14));
        Exigir(planning.Buscar(segunda.AddDays(14), -1, 62) == segunda);
        Exigir(new Plano(segunda, Frequencia.Diaria, 15).Buscar(segunda, 1, 62) == segunda.AddDays(15));
        Exigir(new Plano(segunda, Frequencia.Semanal, 2, 10).Buscar(segunda, 1, 62) == segunda.AddDays(2));
        Exigir((planning with { Fim = segunda.AddDays(8) }).Buscar(segunda, 1, 62) == null);
        var projeto = b.Adicionar(pasta);
        var atividade = b.Salvar(new(false, projeto, "Revisão", "Texto original") {
            Agenda = new(segunda, Frequencia.Unica, 4) { Categoria = Categoria.Atividade }
        });
        var ata = new Ata(-3, "Daily", segunda, ["Entrega?"], ["Feita"], b.Capturar(segunda, segunda, -1), true);
        var salvo = b.SalvarAta(null, ata);
        Falha<InvalidOperationException>(() => b.SalvarAta(null, ata));
        b.Excluir(atividade);
        Exigir(b.Encontro(-3, segunda)!.Ata!.Atividades.Single().Texto == "Texto original");
        Exigir(ata.Filtrar(999).Atividades.Length == 0);
        foreach (string ext in new[] { "pdf", "json", "md", "csv" })
        {
            var arquivo = Path.Combine(raiz, "relatorio." + ext);
            RelatorioRitos.Gravar(arquivo, [ata, ata with { Nome = "Reunião", Respostas = [new string('a', 7000)] }]);
            Exigir(new FileInfo(arquivo).Length > 100);
            if (ext == "pdf")
            {
                using var pdf = PdfSharp.Pdf.IO.PdfReader.Open(arquivo, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
                Exigir(pdf.PageCount >= 2);
            }
            else Exigir(File.ReadAllText(arquivo).Contains("Texto original"));
        }
        var nota = b.Salvar(new(false, 0, "Preservar", ""));
        var protegido = b.Salvar(salvo with { Fixada = true });
        var remover = b.SalvarAta(null, ata with { Data = segunda.AddDays(1) });
        var hoje = segunda.AddDays(80);
        b.Manutencao(hoje);
        Exigir(b.Atual(remover.Id) != null);
        b.Opcao("retencao", 1);
        b.Opcao("arquivar", 1);
        b.Manutencao(hoje);
        Exigir(b.Atual(remover.Id) == null && b.Atual(protegido.Id) != null && b.Atual(nota.Id) != null);
        Exigir(Directory.GetFiles(Path.Combine(pasta, "exportacoes")).Length == 1);
        Exigir(b.Encontro(-3, segunda.AddDays(1)) == null);
        var preservado = b.SalvarAta(null, ata with { Data = segunda.AddDays(2) });
        b.Manutencao(hoje.AddDays(6));
        Exigir(b.Atual(preservado.Id) != null);
        b.Manutencao(hoje.AddDays(7));
        Exigir(b.Atual(preservado.Id) == null && b.Atual(protegido.Id)!.Fixada);
        var plano = new Plano(segunda, Frequencia.Diaria, 1, -1);
        var alerta = b.Salvar(new(false, 0, "Rito", "") {
            Agenda = b.Agendar(plano, Categoria.Personalizado, TimeSpan.FromHours(9), segunda)
        });
        b.Semana(4, segunda);
        Exigir(b.Atual(alerta.Id)!.Agenda!.Quando == segunda.AddDays(1).AddHours(9));
        Exigir(b.Agendar(planning, Categoria.Personalizado, TimeSpan.FromHours(8), segunda).Concluir(segunda.AddHours(8)).Quando == segunda.AddDays(14).AddHours(8));
        Console.WriteLine("OK: recorrências, cópias, unicidade, quatro exportações e limpeza semanal com proteção.");
    }
    static void Janela(string raiz, Caderno b)
    {
        var dialogos = new Thread(() =>
        {
            var app = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            foreach (var aceitar in new[] { false, true })
            {
                app.BeginInvoke(new Action(() =>
                {
                    var janela = PresentationSource.CurrentSources.OfType<PresentationSource>().Select(s => s.RootVisual).OfType<Window>().Single(w => w.Title.Contains("Aprovar registro"));
                    var acoes = (StackPanel)((DockPanel)janela.Content).Children[1];
                    if (aceitar) ((Button)acoes.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    else janela.Close();
                }));
                Exigir(PedidoLocal.Confirmar(b.Projetos()[0], new("Claude", raiz, true, "Revisão", "Conteúdo", "teste")) == aceitar);
            }
            Console.WriteLine("OK: fechar recusa e Salvar uma vez aprova.");
            foreach (var aceitar in new[] { false, true })
            {
                var titulo = aceitar ? new string('W', 200) : "Cópia de Lembrar de coisa bla";
                var modal = new ConfirmarExclusao(new Registro(aceitar, 1, titulo, "") { Id = 4 });
                modal.ContentRendered += (_, _) =>
                {
                    var painel = modal;
                    var bmp = new RenderTargetBitmap((int)Math.Ceiling(painel.ActualWidth), (int)Math.Ceiling(painel.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                    bmp.Render(painel);
                    var png = new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(bmp));
                    using var arquivo = File.Create(Path.Combine(AppContext.BaseDirectory, aceitar ? "excluir-bug.png" : "excluir-nota.png"));
                    png.Save(arquivo);
                    if (aceitar) modal.Excluir.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    else modal.Close();
                };
                Exigir(modal.ShowDialog() == aceitar);
            }
            Console.WriteLine("OK: fechar preserva o registro e Excluir confirma.");
        });
        dialogos.SetApartmentState(ApartmentState.STA);
        dialogos.Start();
        dialogos.Join();
        bool silencio = false;
        var sons = new FilaSonora(() => silencio);
        string tocados = "";
        sons.Enfileirar(() => tocados += "L");
        sons.Enfileirar(() => sons.AguardarBatida(() => tocados += "T"));
        sons.Enfileirar(() => tocados += "S");
        Exigir(sons.Ocupada && tocados == "L");
        sons.Proximo();
        Exigir(tocados == "L");
        sons.Batida();
        Exigir(tocados == "LT");
        sons.Proximo();
        Exigir(tocados == "LTS");
        sons.Enfileirar(() => tocados += "R");
        silencio = true;
        sons.Proximo();
        Exigir(tocados == "LTS" && !sons.Ocupada);
        Console.WriteLine("OK: fila sonora, batida sincronizada e silêncio.");
        var appWpf = new App { SomenteRecursos = true, ShutdownMode = ShutdownMode.OnExplicitShutdown };
        appWpf.InitializeComponent();
        ValidarRitos(raiz);
        var config = new Config();
        var menu = new Opcoes();
        menu.Ligar(config);
        using var ativo = new Busto(Path.Combine(AppContext.BaseDirectory, config.Atual.Pacote));
        ativo.Desenhar(new Cena("parada", 0, "neutral"));
        var central = new Central(config, menu, () => { }) { LembrarTamanho = false, RaizTeste = raiz, PersonagemAtivo = ativo.Tela };
        var tela = (FrameworkElement)central.Content;
        void Foto(string nome, int largura = 1040, int altura = 780)
        {
            tela.Measure(new Size(largura, altura));
            tela.Arrange(new Rect(0, 0, largura, altura));
            tela.UpdateLayout();
            var bmp = new RenderTargetBitmap(largura, altura, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(tela);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var arquivo = File.Create(Path.Combine(AppContext.BaseDirectory, nome + ".png"));
            png.Save(arquivo);
        }
        var host = (ContentControl)central.FindName("Trabalho");
        StackPanel Pagina() => (StackPanel)((StackPanel)host.Content).Children[1];
        void Clicar(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Botao(string nome) => Clicar(Pagina().Children.OfType<WrapPanel>().SelectMany(x => x.Children.OfType<Button>()).First(b => Equals(b.Content, nome)));
        Foto("personagem-minimo", (int)central.MinWidth, (int)central.MinHeight);
        Exigir(central.Editor.Visibility == Visibility.Visible && central.Rolagem.ScrollableWidth == 0
            && central.Rolagem.ScrollableHeight == 0);
        Clicar(central.Ajustes);
        Foto("preferencias-minimo", (int)central.MinWidth, (int)central.MinHeight);
        Exigir(central.Rolagem.ScrollableHeight > 0 && central.Rolagem.ScrollableWidth == 0
            && central.Preferencias.ActualWidth <= central.Rolagem.ViewportWidth - 16);
        Clicar(central.Agentes);
        var painelAgentes = central.PainelAgentes;
        Foto("agentes-minimo", (int)central.MinWidth, (int)central.MinHeight);
        Exigir(central.Rolagem.ScrollableWidth == 0 && !painelAgentes.Codex.IsEnabled);
        var antigas = Config.Converter("{\"Volume\":23}").Agentes;
        Exigir(!antigas.Ativa && !antigas.Claude && !antigas.Codex && !antigas.Copilot && !antigas.EditarDeOutros);
        foreach (var recurso in new[] { antigas.Bugs, antigas.Anotacoes, antigas.Lembretes, antigas.Daily })
            Exigir(!recurso.Criar && !recurso.Editar && recurso.Confirmar);
        void AlternarChave(CheckBox chave)
        {
            chave.SetCurrentValue(CheckBox.IsCheckedProperty, chave.IsChecked != true);
            chave.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        }
        Config Reabrir() => Config.Converter(File.ReadAllText(Path.Combine(raiz, "config.json")));
        AlternarChave(painelAgentes.Geral);
        Exigir(painelAgentes.Codex.IsEnabled);
        AlternarChave(painelAgentes.Codex);
        AlternarChave(painelAgentes.CriarBugs);
        AlternarChave(painelAgentes.ConfirmarDaily);
        AlternarChave(painelAgentes.Geral);
        var pausada = Reabrir().Agentes;
        Exigir(!pausada.Ativa && pausada.Codex && pausada.Bugs.Criar && !pausada.Daily.Confirmar);
        AlternarChave(painelAgentes.Geral);
        Clicar(central.Ajustes);
        Clicar(central.Agentes);
        Foto("agentes-amplo", 1600, 920);
        Exigir(Reabrir().Agentes.Ativa && painelAgentes.Codex.IsChecked == true
            && central.Rolagem.ScrollableWidth == 0 && central.Rolagem.ScrollableHeight == 0);
        painelAgentes.Ligar = nome => new(nome, raiz, @"C:\Claudenete.exe");
        painelAgentes.MostrarLigacoes();
        Foto("agentes-compacto");
        Clicar(central.Lembretes);
        Botao("+ Novo lembrete");
        var campos = Pagina().Children.OfType<TextBox>().ToList();
        Exigir(campos.Count == 2 && campos[0].MaxLength == 25 && campos[1].MaxLength == 100);
        campos[0].Text = "Conferir prazos";
        Foto("novo-lembrete");
        Exigir(central.Rolagem.ScrollableHeight == 0);
        var relogio = Pagina().Children.OfType<WrapPanel>().First().Children.OfType<StackPanel>().Single();
        ((ComboBox)relogio.Children[0]).SelectedIndex = 14;
        ((ComboBox)relogio.Children[2]).SelectedIndex = 37;
        Botao("Salvar");
        if (b.Itens(true).Count == 0) Botao("Salvar"); // depois das 14h37, a data de hoje pede o segundo clique
        Foto("lembretes");
        Exigir(b.Itens(true).Single().Titulo == "Conferir prazos" && central.Rolagem.ScrollableWidth == 0);
        Exigir(b.Itens(true).Single().Agenda!.Quando.TimeOfDay == new TimeSpan(14, 37, 0));
        Clicar(central.Daily);
        Exigir(central.FindName("PermissoesGlobais") == null);
        StackPanel Cartao(int indice) => (StackPanel)Pagina().Children.OfType<StackPanel>().Last().Children.OfType<Border>().ElementAt(indice).Child;
        void AcaoRito(int indice, string nome) => Clicar(Cartao(indice).Children.OfType<Panel>().SelectMany(p => p.Children.OfType<Button>()).First(x => Equals(x.Content, nome)));
        Foto("ritos");
        AcaoRito(0, "Abrir Daily");
        Botao("+ Atividade");
        Pagina().Children.OfType<TextBox>().First().Text = "Finalizei o cadastro";
        Clicar(central.Bugs);
        Exigir(Pagina().Children.OfType<TextBox>().First().Text == "Finalizei o cadastro");
        Botao("Salvar");
        Pagina().Children.OfType<TextBox>().First().Text = "Revisei o cadastro";
        Botao("Concluir");
        var encontro = b.Itens(true).Single(r => r.Ata != null);
        Exigir(encontro.Ata!.Finalizada && encontro.Ata.Atividades.Single().Titulo == "Finalizei o cadastro");
        AcaoRito(0, "Abrir Daily");
        Botao("Reabrir");
        Exigir(Pagina().Children.OfType<TextBox>().First().Text == "Revisei o cadastro");
        Botao("Concluir");
        Exigir(b.Itens(true).Single(r => r.Ata != null).Id == encontro.Id);
        Botao("Histórico");
        Foto("historico");
        Botao("‹ Ritos");
        Botao("+ Novo rito");
        Pagina().Children.OfType<TextBox>().First().Text = "Revisão do time";
        Foto("novo-rito");
        Botao("Salvar");
        Exigir(b.Itens(true).Single(x => x.Agenda!.Categoria == Categoria.Personalizado).Agenda!.Frequencia == Frequencia.Diaria);
        AcaoRito(0, "Editar");
        Foto("configurar-daily");
        Botao("Cancelar");
        Clicar(central.Ajustes);
        Clicar(menu.DadosRitos);
        Foto("armazenamento");
        Exigir(central.TituloPagina.Text == "Dados e armazenamento");
        Clicar(central.Daily);
        var dataDaDaily = Cartao(0).Children.OfType<WrapPanel>().First().Children.OfType<Button>().ElementAt(1).Content;
        AcaoRito(3, "Editar");
        ((ComboBox)Pagina().Children.OfType<WrapPanel>().First().Children.OfType<ComboBox>().First()).SelectedIndex = 4;
        var periodicidade = Pagina().Children.OfType<WrapPanel>().ElementAt(1);
        periodicidade.Children.OfType<ComboBox>().First().SelectedIndex = 4;
        var questoes = Pagina().Children.OfType<StackPanel>().Last().Children.OfType<TextBox>().Single();
        questoes.Text = "O que funcionou?\nO que melhorar?";
        Botao("Salvar");
        var ritoTime = b.Itens(true).Single(x => x.Agenda!.Categoria == Categoria.Personalizado);
        Exigir(ritoTime.Agenda!.Plano!.Intervalo == 2 && ritoTime.Agenda.Plano.Perguntas.Length == 2);
        AcaoRito(3, "›");
        Exigir(Equals(dataDaDaily, Cartao(0).Children.OfType<WrapPanel>().First().Children.OfType<Button>().ElementAt(1).Content));
        AcaoRito(3, "Abrir Revisão do time");
        Exigir(Pagina().Children.OfType<TextBox>().Count() == 2);
        Pagina().Children.OfType<TextBox>().First().Text = "Planejamento";
        Botao("‹ Voltar");
        Exigir(b.Itens(true).Any(x => x.Ata?.Rito == ritoTime.Id && x.Ata.Respostas[0] == "Planejamento"));
        Foto("ritos-amplo", 1650, 1080);
        Console.WriteLine("OK: perguntas próprias, navegação independente e salvamento ao sair.");
        int minutos = 0;
        var convite = new Convite(new(false, 0, "Daily", "") {
            Agenda = new(DateTime.Now, Frequencia.Diaria, 1) { Categoria = Categoria.Convite }
        }, 1, (n, abrir) => minutos = n, () => { });
        Clicar(convite.Mais);
        Clicar(convite.Mais);
        Clicar(convite.Menos);
        Clicar(convite.Adiar);
        Exigir(minutos == 10 && Equals(convite.Abrir.Content, "Abrir Daily"));
        Clicar((Button)central.FindName("Bugs"));
        var inicial = b.Projetos().Single(p => p.Id == b.Opcao("ultimo/True"));
        var agente = b.Acesso(new("Codex", inicial.Caminho, false, "", "", ""));
        var cabecalho = Pagina().Children.OfType<DockPanel>().First();
        var caneta = ((StackPanel)cabecalho.Children[0]).Children.OfType<Button>().Single();
        var selecao = (ComboBox)cabecalho.Children[1];
        void Apelidar(string texto)
        {
            Clicar(caneta);
            var painel = Pagina().Children.OfType<StackPanel>().First();
            var campo = painel.Children.OfType<TextBox>().Single();
            Exigir(campo.MaxLength == Limites.Apelido);
            campo.Text = texto;
            Clicar((Button)painel.Children.OfType<WrapPanel>().Single().Children[0]);
        }
        Falha<ArgumentException>(() => b.Alterar(inicial with { Nome = new string('a', Limites.Apelido + 1) }));
        Apelidar("Loja de testes");
        Exigir((PastaTrabalho)selecao.SelectedItem with { Contagem = "" } == (inicial with { Nome = "Loja de testes" }));
        Exigir(b.Projetos().Single(p => p.Id == inicial.Id).Caminho == inicial.Caminho);
        Exigir(b.Acesso(new("Codex", inicial.Caminho, false, "", "", "")) == agente);
        var original = b.Itens().Single(i => i.Bug);
        Exigir(original.Projeto == inicial.Id);
        Falha<ArgumentException>(() => b.Salvar(original with { Tags = new string('a', Limites.Tags + 1) }));
        Falha<ArgumentException>(() => b.Salvar(original with { Texto = new string('b', Limites.Descricao + 1) }));
        central.Contorno.Opacity = 1;
        Foto("bugs");
        central.Contorno.Opacity = 0;
        Apelidar("");
        Exigir(b.Projetos().Single(p => p.Id == inicial.Id).Nome == inicial.Original);
        Console.WriteLine("OK: apelido, restauração do nome, permissões e limites.");
        Botao("Projeto e agentes");
        Foto("permissoes", 790);
        Exigir(Reabrir().Agentes.Bugs.Criar && painelAgentes.CriarBugs.IsChecked == true);
        Botao("‹ Voltar");
        Botao("+ Novo bug");
        Pagina().Children.OfType<TextBox>().First().Text = "Bug manual";
        Botao("Salvar");
        Exigir(b.Itens().Any(i => i.Titulo == "Bug manual"));
        Clicar((Button)central.FindName("Notas"));
        Exigir(((StackPanel)Pagina().Children.OfType<DockPanel>().First().Children[0]).Children.Count == 0);
        Botao("+ Nova anotação");
        Pagina().Children.OfType<TextBox>().First().Text = "Nota manual";
        Clicar((Button)central.FindName("Bugs"));
        Exigir(b.Itens().Any(i => i.Titulo == "Nota manual"));
        void Rapida(bool bug)
        {
            var busca = Pagina().Children.OfType<TextBox>().Single();
            busca.Text = "manual";
            var lista = Pagina().Children.OfType<StackPanel>().Last();
            var bloco = lista.Children.OfType<StackPanel>().Single();
            var faixa = (DockPanel)((Border)bloco.Children[0]).Child;
            var icones = (StackPanel)faixa.Children[0];
            Exigir(icones.Children.Count == 2);
            Clicar((Button)icones.Children[0]);
            var editor = (StackPanel)bloco.Children[1];
            var campos = editor.Children.OfType<TextBox>().ToArray();
            Exigir(campos[0].MaxLength == Limites.Titulo && campos[1].MaxLength == Limites.Texto(bug) && campos[2].MaxLength == Limites.Tags);
            campos[1].Text = "Texto alterado";
            campos[2].Text = "tags";
            Foto(bug ? "bug-laterais" : "nota-laterais", 1680);
            Exigir(central.Resumo.Visibility == Visibility.Visible && central.AoVivo.Source == ativo.Tela);
            Exigir(Grid.GetRow(central.Resumo) == 0 && Grid.GetColumn(central.Companhia) == 2);
            Foto(bug ? "bug-compacto" : "nota-compacta", (int)central.MinWidth, (int)central.MinHeight);
            Rect Caixa(FrameworkElement item) => new(item.TranslatePoint(new Point(), tela), item.RenderSize);
            var resumo = Caixa(central.Resumo);
            var companhia = Caixa(central.Companhia);
            Exigir(resumo.Top >= Caixa(central.Rolagem).Bottom && resumo.Top == companhia.Top);
            Exigir(resumo.Width > 0 && resumo.Right < companhia.Left && companhia.Right <= tela.ActualWidth);
            Exigir(companhia.Contains(Caixa(central.AoVivo)) && central.AoVivo.ActualHeight > 0 && companhia.Bottom <= tela.ActualHeight);
            Exigir(campos[1].Text == "Texto alterado" && busca.Text == "manual");
            var acoes = editor.Children.OfType<WrapPanel>().Single();
            Clicar((Button)acoes.Children[1]);
            Exigir(!b.Itens().Any(i => i.Bug == bug && i.Tags == "tags"));
            bloco = lista.Children.OfType<StackPanel>().Single();
            faixa = (DockPanel)((Border)bloco.Children[0]).Child;
            Clicar((Button)((StackPanel)faixa.Children[0]).Children[0]);
            editor = (StackPanel)bloco.Children[1];
            campos = editor.Children.OfType<TextBox>().ToArray();
            campos[1].Text = "Texto alterado";
            campos[2].Text = "tags";
            Clicar((Button)editor.Children.OfType<WrapPanel>().Single().Children[0]);
            Exigir(busca.Text == "manual" && busca.IsEnabled && b.Itens().Any(i => i.Bug == bug && i.Tags == "tags" && i.Texto == "Texto alterado"));
        }
        Rapida(true);
        Clicar((Button)central.FindName("Notas"));
        Rapida(false);
        Foto("notas",790);
        var listaNotas = Pagina().Children.OfType<StackPanel>().Last();
        var blocoNota = listaNotas.Children.OfType<StackPanel>().Single();
        var faixaNota = (DockPanel)((Border)blocoNota.Children[0]).Child;
        Clicar((Button)((StackPanel)faixaNota.Children[0]).Children[0]);
        var editorNota = (StackPanel)blocoNota.Children[1];
        Clicar(editorNota.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Single(x => Equals(x.Content, "Criar bug")));
        Exigir(Pagina().Children.OfType<TextBox>().First().Text == "Nota manual");
        Pagina().Children.OfType<ComboBox>().First().SelectedIndex = 1;
        Botao("Salvar");
        var notaOriginal = b.Itens().Single(r => !r.Bug && r.Titulo == "Nota manual");
        Exigir(b.Relacionados(notaOriginal.Id).Any(id => b.Atual(id)!.Bug));
        Clicar(central.Lembretes);
        AcaoRito(0, "Editar");
        Pagina().Children.OfType<TextBox>().Last().Text = "Descrição para o bug";
        Botao("Criar bug");
        Exigir(Pagina().Children.OfType<TextBox>().ElementAt(1).Text == "Descrição para o bug");
        Pagina().Children.OfType<ComboBox>().First().SelectedIndex = 1;
        Botao("Salvar");
        var origem = b.Itens(true).Single(r => r.Agenda!.Categoria == Categoria.Lembrete);
        Exigir(b.Relacionados(origem.Id).Any(id => b.Atual(id)!.Bug));
        Console.WriteLine("OK: criação de bugs vinculados na edição rápida da nota e edição do lembrete.");
        Console.WriteLine("OK: editar e cancelar diretamente nas duas listas, preservando a busca.");
        var avatar = new Personagem(config) { PodeFechar = true };
        avatar.Show();
        central.Width = 790;
        central.Height = 520;
        central.Show();
        void EsperarLayout() => central.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        EsperarLayout();
        Exigir(central.ActualWidth >= central.MinWidth - 1 && central.ActualHeight >= central.MinHeight - 1);
        Clicar(central.Daily);
        EsperarLayout();
        var filtroProjeto = Pagina().Children.OfType<DockPanel>().First().Children.OfType<ComboBox>().Single();
        Exigir(((PastaTrabalho)filtroProjeto.Items[0]).Id == -1);
        Exigir(filtroProjeto.Items[1] is PastaTrabalho { Id: 0, Nome: "Sem vínculo com projeto" });
        filtroProjeto.IsDropDownOpen = true;
        EsperarLayout();
        var opcao = (ComboBoxItem)filtroProjeto.ItemContainerGenerator.ContainerFromIndex(1);
        var selecionada = (ComboBoxItem)filtroProjeto.ItemContainerGenerator.ContainerFromIndex(0);
        Exigir(selecionada.IsSelected);
        var destaque = new[] { selecionada, opcao }.FirstOrDefault(item => item.IsHighlighted);
        if (destaque != null)
        {
            var fundo = (Border)destaque.Template.FindName("Opcao", destaque);
            Exigir(fundo.Background.ToString() == "#FF30616A");
        }
        Exigir(selecionada.Foreground.ToString() == "#FFF2FAFA" && opcao.Foreground.ToString() == "#FFF2FAFA");
        var opcoes = (FrameworkElement)((System.Windows.Controls.Primitives.Popup)filtroProjeto.Template.FindName("PART_Popup", filtroProjeto)).Child;
        var captura = new RenderTargetBitmap((int)opcoes.ActualWidth, (int)opcoes.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        captura.Render(opcoes);
        var pngFiltro = new PngBitmapEncoder();
        pngFiltro.Frames.Add(BitmapFrame.Create(captura));
        using (var arquivoFiltro = File.Create(Path.Combine(AppContext.BaseDirectory, "projetos-filtro.png"))) pngFiltro.Save(arquivoFiltro);
        filtroProjeto.IsDropDownOpen = false;
        EsperarLayout();
        Console.WriteLine("OK: rótulo e contraste do filtro de projetos.");
        var faixaDia = Cartao(0).Children.OfType<WrapPanel>().First();
        var popup = faixaDia.Children.OfType<System.Windows.Controls.Primitives.Popup>().Single();
        Clicar((Button)popup.PlacementTarget);
        EsperarLayout();
        Exigir(popup.IsOpen);
        var calendario = (StackPanel)((Border)popup.Child).Child;
        var bordaCalendario = (FrameworkElement)popup.Child;
        var fotoCalendario = new RenderTargetBitmap((int)bordaCalendario.ActualWidth, (int)bordaCalendario.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        fotoCalendario.Render(bordaCalendario);
        var pngCalendario = new PngBitmapEncoder();
        pngCalendario.Frames.Add(BitmapFrame.Create(fotoCalendario));
        using (var arquivoCalendario = File.Create(Path.Combine(AppContext.BaseDirectory, "calendario.png"))) pngCalendario.Save(arquivoCalendario);
        var grade = calendario.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
        Clicar(calendario.Children.OfType<WrapPanel>().First().Children.OfType<Button>().Last());
        EsperarLayout();
        Exigir(grade.Children.OfType<Button>().Count() >= 28);
        var diaEscolhido = grade.Children.OfType<Button>().First(x => x.IsEnabled);
        string dataEscolhida = System.Windows.Automation.AutomationProperties.GetName(diaEscolhido);
        Clicar(diaEscolhido);
        EsperarLayout();
        Exigir(!popup.IsOpen && Cartao(0).Children.OfType<WrapPanel>().First().Children.OfType<Button>()
            .Any(x => x.Content?.ToString()?.Contains(dataEscolhida) == true));
        Clicar(central.Notas);
        var area = Tela.AreaDe(Tela.Onde(avatar));
        bool dispensou = false;
        var janelaAviso = new Convite(new(false, 0, "Revisar a entrega", "Conferir os últimos ajustes da Central.")
        { Agenda = new(DateTime.Now, Frequencia.Unica, 1) }, 1, (_, _) => throw new Exception(), () => dispensou = true)
            { Owner = avatar };
        janelaAviso.Show();
        EsperarLayout();
        foreach (bool lado in new[] { true, false })
        {
            var tamanho = Tela.Onde(avatar);
            Tela.Mover(avatar, lado ? area.Left : area.Right - tamanho.Width, area.Top + 50);
            EsperarLayout();
            var local = Tela.Onde(avatar);
            var card = Tela.Onde(janelaAviso);
            Exigir(lado ? card.Left >= local.Right : card.Right <= local.Left);
            Exigir(area.Contains(card));
        }
        var imagem = new RenderTargetBitmap((int)janelaAviso.ActualWidth, (int)janelaAviso.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        imagem.Render((FrameworkElement)janelaAviso.Content);
        var codificador = new PngBitmapEncoder();
        codificador.Frames.Add(BitmapFrame.Create(imagem));
        using (var arquivoAviso = File.Create(Path.Combine(AppContext.BaseDirectory, "convite.png"))) codificador.Save(arquivoAviso);
        Clicar(janelaAviso.Fechar);
        Exigir(dispensou && !janelaAviso.IsVisible);
        Console.WriteLine("OK: calendário, hora e minuto, arraste do avatar e X do aviso.");
        foreach (bool direita in new[] { true, false })
        {
            var tamanho = Tela.Onde(avatar);
            Tela.Mover(avatar, direita ? area.Left : area.Right - tamanho.Width, area.Bottom - tamanho.Height);
            EsperarLayout();
            avatar.JanelinhaProjetos.IsOpen = true;
            EsperarLayout();
            var onde = Tela.Onde(avatar);
            var inicio = avatar.Projetos.PointToScreen(new Point());
            var fim = avatar.Projetos.PointToScreen(new Point(avatar.Projetos.ActualWidth, avatar.Projetos.ActualHeight));
            if (area.Width >= onde.Width + fim.X - inicio.X)
                Exigir(direita ? inicio.X >= onde.Right : fim.X <= onde.Left);
            Exigir(fim.Y <= area.Bottom + 1);
            avatar.JanelinhaProjetos.IsOpen = false;
            central.PosicionarAoLado(avatar);
            EsperarLayout();
            var janela = Tela.Onde(central);
            if (area.Width >= onde.Width + janela.Width)
                Exigir(direita ? janela.Left >= onde.Right : janela.Right <= onde.Left);
            Console.WriteLine($"OK: avatar {onde.X}, projetos {inicio.X}, Central {janela.X}.");
        }
        void Aguardar(Func<bool> pronto)
        {
            var limite = DateTime.UtcNow.AddSeconds(8);
            while (!pronto() && DateTime.UtcNow < limite) { EsperarLayout(); Thread.Sleep(10); }
            Exigir(pronto());
        }
        var fila = avatar.Fila;
        var canal = "Claudenete.Teste." + Guid.NewGuid();
        using var servidor = new CanalAprovacoes(avatar.Dispatcher, (p, ct) => fila.Pedir(p, ct), canal);
        var escuta = servidor.Escutar();
        int toques = 0;
        avatar.TocouSino += () => toques++;
        avatar.Ocupar(2, false);
        var pastaExemplo = new PastaTrabalho(1, "loja", @"C:\Projetos\loja", false);
        var exemplo = new Pedido("Codex", pastaExemplo.Caminho, true, "Teste de aprovação", "Detalhes do registro", "1").ComProjeto(pastaExemplo);
        var primeiro = Task.Run(() => CanalAprovacoes.Consultar(exemplo, canal));
        Aguardar(() => toques == 1);
        var nota = (exemplo with { Bug = false, Titulo = "Revisar o fluxo de pagamento", Texto = "Conferir o resumo do pedido antes da confirmação.", Chave = "2" })
            .ComProjeto(pastaExemplo with { Nome = "Loja virtual" });
        var segundo = Task.Run(() => CanalAprovacoes.Consultar(nota, canal));
        Aguardar(() => toques == 2);
        Exigir(avatar.Pendencias.Text == "2" && avatar.Pensamento.IsVisible && !fila.IsVisible);
        Clicar(avatar.Sino);
        EsperarLayout();
        Exigir(fila.IsVisible && fila.Titulo.Text == exemplo.Titulo);
        Exigir(fila.Pasta.Text == "Codex\nC:\\Projetos\\loja");
        Clicar(fila.Proximo);
        Exigir(fila.Titulo.Text == nota.Titulo && fila.Pasta.Text == "Codex\nLoja virtual · C:\\Projetos\\loja");
        Clicar(avatar.Sino);
        Exigir(!fila.IsVisible && !primeiro.IsCompleted && !segundo.IsCompleted);
        Clicar(avatar.Sino);
        Aguardar(() => fila.Sim.IsEnabled);
        foreach (var (nome, janela) in new (string, Window)[] { ("sino", avatar), ("aprovacoes", fila) })
        {
            var bmp = new RenderTargetBitmap((int)janela.ActualWidth, (int)janela.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render((FrameworkElement)janela.Content);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var arquivo = File.Create(Path.Combine(AppContext.BaseDirectory, nome + ".png"));
            png.Save(arquivo);
        }
        Clicar(fila.Sim);
        Aguardar(() => segundo.IsCompleted);
        Exigir(segundo.Result == true && !primeiro.IsCompleted && avatar.Pendencias.Text == "1" && !fila.Sim.IsEnabled);
        Clicar(fila.Nao);
        Aguardar(() => primeiro.IsCompleted);
        Exigir(primeiro.Result == false && !avatar.Sino.IsVisible && !fila.IsVisible && avatar.Pensamento.IsVisible);
        using var cancelado = new CancellationTokenSource();
        var teste = fila.Pedir(exemplo, cancelado.Token, true);
        cancelado.Cancel();
        Aguardar(() => teste.IsCompleted);
        Exigir(!teste.Result && !avatar.Sino.IsVisible);
        servidor.Dispose();
        Aguardar(() => escuta.IsCompletedSuccessfully);
        Console.WriteLine("OK: sino, balão, fila, aprovação e recusa por canal local, cancelamento.");
        avatar.Close();
        central.Close();
        Console.WriteLine("OK: navegação, criação manual e salvamento de nota ao trocar de aba.");
    }
}
