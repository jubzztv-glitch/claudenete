using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Claudenete;

internal static class Limites
{
    public const int TituloLembrete = 25, TextoLembrete = 100;
    public const int Apelido = 60, Busca = 150, Titulo = 200, Tags = 250;
    public const int Descricao = 16000, Nota = 50000, Passos = 6000, Esperado = 3000, Solucao = 8000, Comentario = 2000;
    public static int Texto(bool bug) => bug ? Descricao : Nota;
    public static void Validar(string campo, string texto, int limite, string? anterior = null)
    {
        if (texto.Length > limite && texto != anterior)
            throw new ArgumentException($"{campo} aceita até {limite} caracteres.");
    }
}

internal record PastaTrabalho(long Id, string Nome, string Caminho, bool Favorita)
{
    public const string SemVinculo = "Sem vínculo com projeto";
    public string Destaque => (Favorita ? "★ " : "") + Nome;
    public string Local => Caminho == "" ? "" : "  ·  " + Caminho;
    public string Original => new DirectoryInfo(Caminho).Name;
    public override string ToString() => Destaque + Local;
}

internal enum Categoria { Lembrete, Atividade, Resumo, Convite, Fechamento, Almoco, Personalizado }
internal enum Frequencia { Unica, Diaria, Semanal, Mensal }

internal record Compromisso(DateTime Quando, Frequencia Frequencia, int Dia, DateTime? Adiado = null, bool Concluido = false)
{
    public Plano? Plano { get; init; }
    public Categoria Categoria { get; init; }
    public bool Dispensado { get; init; }
    public bool Convite => Categoria is Categoria.Convite or Categoria.Fechamento or Categoria.Almoco or Categoria.Personalizado;
    public string Nome => Categoria switch
    {
        Categoria.Convite => "Daily", Categoria.Fechamento => "Fechamento", Categoria.Almoco => "Almoço",
        Categoria.Personalizado => "Rito", _ => "Lembrete"
    };
    public bool Notificar => Plano?.Avisar != false && Plano?.Oculto != true && !Dispensado && !Concluido && (Convite || Categoria == Categoria.Lembrete);
    public DateTime Vencimento => Adiado ?? Quando;
    public string Resumo => Plano != null ? $"{Quando:dd/MM/yyyy HH:mm} · {Plano.Descrever()}" : $"{Quando:dd/MM/yyyy HH:mm} · {Frequencia switch
    {
        Frequencia.Diaria => "Diário", Frequencia.Semanal => "Semanal", Frequencia.Mensal => "Mensal", _ => "Uma vez"
    }}";

    public Compromisso Concluir(DateTime agora, int trabalho = 62)
    {
        if (Plano != null)
        {
            var depois = agora > Quando ? agora : Quando;
            var dia = Plano.Buscar(depois.Date, 1, trabalho, depois.TimeOfDay < Quando.TimeOfDay);
            return this with { Quando = dia?.Add(Quando.TimeOfDay) ?? Quando, Concluido = dia == null, Adiado = null };
        }
        if (Frequencia == Frequencia.Unica) return this with { Concluido = true, Adiado = null };
        var proxima = Quando;
        do
        {
            if (Frequencia == Frequencia.Mensal)
            {
                var mes = proxima.AddMonths(1);
                proxima = mes.AddDays(Math.Min(Dia, DateTime.DaysInMonth(mes.Year, mes.Month)) - mes.Day);
            }
            else proxima = proxima.AddDays(Frequencia == Frequencia.Semanal ? 7 : 1);
        } while (proxima <= agora);
        return this with { Quando = proxima, Adiado = null };
    }
}

internal record Registro(bool Bug, long Projeto, string Titulo, string Texto)
{
    public Ata? Ata { get; init; }
    public Compromisso? Agenda { get; init; }
    public long Id { get; init; }
    public int Revisao { get; init; }
    public string Origem { get; init; } = "Manual";
    public string Estado { get; init; } = "Aberto";
    public string Prioridade { get; init; } = "Média";
    public string Passos { get; init; } = "";
    public string Esperado { get; init; } = "";
    public string Solucao { get; init; } = "";
    public string Tags { get; init; } = "";
    public string[] Comentarios { get; init; } = [];
    public bool Fixada { get; init; }
    public bool Excluido { get; init; }
    public DateTime Criado { get; init; } = DateTime.UtcNow;
    public DateTime Alterado { get; init; }
    public string Markdown => Ata != null ? $"# {Titulo} · {Ata.Data:dd/MM/yyyy}\n\n{Ata.Conteudo()}" : $"# {Titulo}\n\n{Texto}\n\n" +
        (Agenda?.Categoria == Categoria.Resumo ? $"## Próximos passos\n{Passos}\n\n## Impedimentos\n{Esperado}\n\n" : "") +
        (Bug ? $"**{Estado} · {Prioridade}**\n\n## Passos\n{Passos}\n\n## Esperado\n{Esperado}\n\n## Solução\n{Solucao}\n\n" : "") +
        $"{Tags}\n\n{string.Join("\n\n", Comentarios)}";
}

internal enum Recurso { Bug, Nota, Lembrete, Daily }

internal static class Autorizacao
{
    public static PreferenciasAgentes Ler(string raiz)
    {
        try { return Config.Converter(File.ReadAllText(Path.Combine(raiz, "config.json"))).Agentes; }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    public static PermissaoAgentes Regras(this PreferenciasAgentes p, Recurso tipo) => tipo switch
    {
        Recurso.Bug => p.Bugs,
        Recurso.Nota => p.Anotacoes,
        Recurso.Lembrete => p.Lembretes,
        Recurso.Daily => p.Daily,
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };

    public static Permissao Avaliar(this PreferenciasAgentes p, string agente, Recurso tipo, string? autor = null)
    {
        bool habilitado = agente switch
        {
            "Claude" => p.Claude, "Codex" => p.Codex, "Copilot" => p.Copilot, _ => false
        };
        if (!p.Ativa || !habilitado) return Permissao.Bloquear;
        var regras = p.Regras(tipo);
        if (autor == null ? !regras.Criar : !regras.Editar || (autor != agente && !p.EditarDeOutros))
            return Permissao.Bloquear;
        return regras.Confirmar ? Permissao.Perguntar : Permissao.Permitir;
    }
}

internal enum Permissao { Bloquear, Perguntar, Permitir }
internal record Pedido(string Agente, string Pasta, bool Bug, string Titulo, string Texto, string Chave)
{
    public long Alvo { get; init; }
    public Compromisso? Agenda { get; init; }
    public Recurso Tipo => Agenda?.Categoria == Categoria.Atividade ? Recurso.Daily : Agenda != null ? Recurso.Lembrete : Bug ? Recurso.Bug : Recurso.Nota;
    public string Detalhes => Agenda == null || Tipo == Recurso.Daily ? Texto : Agenda.Resumo + "\n" + Texto;
    public string Pergunta() => $"Permitir {(Alvo == 0 ? "criar" : "editar")} {(Tipo == Recurso.Daily ? "atividade da Daily" : Agenda?.Categoria == Categoria.Personalizado ? "rito" : Agenda != null ? "lembrete" : Bug ? "bug" : "anotação")}{(Alvo == 0 ? "" : $" #{Alvo}")}?";
    public string? Apelido { get; init; }

    public Pedido ComProjeto(PastaTrabalho projeto) => this with
    {
        Pasta = projeto.Caminho,
        Apelido = projeto.Nome == projeto.Original ? null : projeto.Nome
    };

    public string Identificacao() => $"{Agente}\n" +
        (string.IsNullOrWhiteSpace(Apelido) ? Pasta : $"{Apelido} · {Pasta}");
}
internal record Versao(Registro Item, string Acao);

/// <summary>Uma conexão por operação de interface ou solicitação local. Revisões são imutáveis.</summary>
internal sealed partial class Caderno : IDisposable
{
    readonly SqliteConnection db;
    readonly string backups, diretorio;
    static string Normalizar(string pasta) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(pasta));
    static string Chave(string pasta) => OperatingSystem.IsWindows() ? Normalizar(pasta).ToUpperInvariant() : Normalizar(pasta);
    public static readonly string[] Agentes = ["Claude", "Codex", "Copilot"];
    const string MigracaoAgenda = """
        create table if not exists agenda(id integer primary key, vencimento integer, reserva integer default 0);
        create index if not exists proximos on agenda(vencimento);
        pragma user_version=2;
        """;

    public Caderno(string raiz)
    {
        diretorio = raiz;
        backups = Directory.CreateDirectory(Path.Combine(raiz, "backups")).FullName;
        var arquivo = Path.Combine(Directory.CreateDirectory(Path.Combine(raiz, "dados")).FullName, "claudenete.db");
        db = Abrir(arquivo);
        try
        {
            var versao = Numero("pragma user_version");
            if (versao > 3) throw new InvalidOperationException("Atualize a Claudenete para abrir estes dados.");
            if (versao == 0)
            {
                if (Numero("select count(*) from sqlite_master") > 0) Backup("antes-da-migracao");
                using var tx = db.BeginTransaction();
                transacao = tx;
                Executar("""
                    create table if not exists projetos(id integer primary key, nome text, caminho text, chave text unique, favorita integer default 0);
                    create table if not exists opcoes(nome text primary key, valor integer);
                    create table if not exists itens(id integer primary key autoincrement, revisao integer);
                    create table if not exists historico(id integer, revisao integer, dados text, acao text, primary key(id,revisao));
                    create table if not exists vinculos(a integer,b integer,primary key(a,b));
                    create table if not exists pedidos(agente text, projeto integer, chave text, dados text, item integer, primary key(agente,projeto,chave));
                    pragma user_version=1;
                    """);
                tx.Commit();
                transacao = null;
            }
            if (versao < 2)
            {
                if (versao == 1) Backup($"antes-da-agenda-{DateTime.Now:yyyyMMdd-HHmmssfff}", false);
                using var tx = db.BeginTransaction();
                transacao = tx;
                Executar(MigracaoAgenda);
                tx.Commit();
                transacao = null;
            }
            if (versao < 3)
            {
                if (versao == 2) Backup($"antes-dos-ritos-{DateTime.Now:yyyyMMdd-HHmmssfff}", false);
                using var tx = db.BeginTransaction();
                transacao = tx;
                Executar(MigracaoRitos);
                tx.Commit();
                transacao = null;
            }
            Diario();
        }
        catch { db.Dispose(); throw; }
    }
    static SqliteConnection Abrir(string arquivo, bool leitura = false)
    {
        var c = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = arquivo,
            Pooling = false,
            DefaultTimeout = 2,
            Mode = leitura ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWriteCreate
        }.ToString());
        c.Open();
        return c;
    }
    public long VersaoDados => Numero("pragma data_version");
    public void Dispose() => db.Dispose();
    SqliteCommand Comando(string sql, params object[] valores)
    {
        var cmd = db.CreateCommand();
        cmd.Transaction = transacao;
        cmd.CommandText = sql;
        for (int i = 0; i < valores.Length; i++) cmd.Parameters.AddWithValue("$" + i, valores[i]);
        return cmd;
    }
    SqliteTransaction? transacao;
    int Executar(string sql, params object[] args) { using var cmd = Comando(sql, args); return cmd.ExecuteNonQuery(); }
    long Numero(string sql, params object[] args) { using var cmd = Comando(sql, args); return Convert.ToInt64(cmd.ExecuteScalar()); }
    List<T> Ler<T>(string sql, Func<SqliteDataReader, T> ler, params object[] args)
    {
        using var cmd = Comando(sql, args);
        using var dados = cmd.ExecuteReader();
        List<T> lista = [];
        while (dados.Read()) lista.Add(ler(dados));
        return lista;
    }
    public long Opcao(string nome) => Numero("select valor from opcoes where nome=$0", nome);
    public void Opcao(string nome, long valor) => Executar("insert or replace into opcoes values($0,$1)", nome, valor);
    public List<PastaTrabalho> Projetos() => Ler("select * from projetos order by favorita desc,nome collate nocase",
        r => new PastaTrabalho(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetBoolean(4)));
    public long Adicionar(string pasta)
    {
        if (!Directory.Exists(pasta)) throw new IOException("Pasta indisponível.");
        pasta = Normalizar(pasta);
        Executar("insert or ignore into projetos(nome,caminho,chave) values($0,$1,$2)", new DirectoryInfo(pasta).Name, pasta, Chave(pasta));
        return ProjetoId(pasta);
    }
    long ProjetoId(string pasta) => Numero("select id from projetos where chave=$0", Chave(pasta));
    public void Alterar(PastaTrabalho p)
    {
        if (p.Nome.Trim() == "" || p.Nome.Any(char.IsControl)) throw new ArgumentException("Informe um nome em uma linha.");
        if (p.Nome.Trim() != p.Original && p.Nome.Length > Limites.Apelido)
            Limites.Validar("Apelido", p.Nome.Trim(), Limites.Apelido, Projetos().Single(x => x.Id == p.Id).Nome);
        if (ProjetoId(p.Caminho) != p.Id && !Directory.Exists(p.Caminho)) throw new IOException("Pasta indisponível.");
        using var tx = db.BeginTransaction();
        transacao = tx;
        try
        {
            if (ProjetoId(p.Caminho) != p.Id) Executar("delete from opcoes where nome like $0", $"agente/{p.Id}/%");
            Executar("update projetos set nome=$0,caminho=$1,chave=$2,favorita=$3 where id=$4", p.Nome.Trim(), Normalizar(p.Caminho), Chave(p.Caminho), p.Favorita, p.Id);
            tx.Commit();
        }
        finally { transacao = null; }
    }
    public List<Registro> Itens(bool agenda = false) => Ler("select dados from itens join historico using(id,revisao) where (id in (select id from agenda))=$0",
        r => JsonSerializer.Deserialize<Registro>(r.GetString(0))!, agenda);

    public void Programar(Categoria categoria, TimeSpan? hora, DateTime agora)
    {
        if (categoria is not (Categoria.Convite or Categoria.Fechamento or Categoria.Almoco)) throw new ArgumentException("Aviso inválido.");
        var anterior = Itens(true).SingleOrDefault(r => r.Agenda!.Categoria == categoria);
        if (hora == null)
        {
            if (anterior != null) Excluir(anterior);
            return;
        }
        if (anterior?.Agenda?.Quando.TimeOfDay == hora) return;
        if (hora.Value < TimeSpan.Zero || hora.Value >= TimeSpan.FromDays(1))
            throw new ArgumentOutOfRangeException(nameof(hora));
        var quando = agora.Date + hora.Value;
        if (quando < agora.Date.AddHours(agora.Hour).AddMinutes(agora.Minute)) quando = quando.AddDays(1);
        string titulo = categoria switch
        {
            Categoria.Convite => "Vamos preparar a Daily?",
            Categoria.Almoco => "Hora de almoçar!",
            _ => "Hora de fechar o expediente"
        };
        var item = anterior ?? new Registro(false, 0, titulo, "");
        Salvar(item with { Agenda = new(quando, Frequencia.Diaria, quando.Day) { Categoria = categoria } }, "Horário do aviso");
    }

    public void Dispensar(Registro item, DateTime agora)
    {
        var a = item.Agenda!;
        Salvar(item with { Agenda = a.Frequencia == Frequencia.Unica
            ? a with { Dispensado = true, Adiado = null } : a.Concluir(agora, DiasTrabalho) }, "Aviso dispensado");
    }

    public Registro Resolver(Registro item, DateTime agora, int minutos = 0)
    {
        var a = item.Agenda!;
        if (!a.Notificar && !a.Dispensado) throw new InvalidOperationException("Este registro não tem aviso pendente.");
        var alterado = minutos > 0 ? a with { Adiado = agora.AddMinutes(minutos), Dispensado = false } : a.Concluir(agora, DiasTrabalho);
        return Salvar(item with { Agenda = alterado }, minutos > 0 ? "Adiamento" : "Conclusão");
    }

    public Registro? Reservar(DateTime agora, out int total)
    {
        using var tx = db.BeginTransaction();
        transacao = tx;
        try
        {
            total = (int)Numero("select count(*) from agenda where vencimento <= $0", agora.Ticks);
            if (total == 0) return null;
            long id = Numero("select id from agenda where vencimento <= $0 and reserva <= $0 order by vencimento,id limit 1", agora.Ticks);
            if (id == 0) return null;
            Executar("update agenda set reserva=$0 where id=$1", agora.AddMinutes(2).Ticks, id);
            var item = Atual(id);
            tx.Commit();
            return item;
        }
        finally { transacao = null; }
    }

    public Registro? Atual(long id) => Ler("select dados from itens join historico using(id,revisao) where id=$0", r => JsonSerializer.Deserialize<Registro>(r.GetString(0))!, id).SingleOrDefault();
    public List<Versao> Historico(long id) => Ler("select dados,acao from historico where id=$0 order by revisao desc",
        r => new Versao(JsonSerializer.Deserialize<Registro>(r.GetString(0))!, r.GetString(1)), id);
    /// <summary>Quem fez a última mudança. O Origem do registro diz só quem criou.</summary>
    public string UltimoAutor(Registro r)
    {
        var acao = Ler("select acao from historico where id=$0 and revisao=$1", x => x.GetString(0), r.Id, r.Revisao).SingleOrDefault() ?? "";
        return Agentes.FirstOrDefault(a => acao.EndsWith(" por " + a)) ?? "Você";
    }
    public long[] Relacionados(long id) => Ler("select b from vinculos where a=$0 union select a from vinculos where b=$0", r => r.GetInt64(0), id).ToArray();
    public void Vincular(long a, long b)
    {
        if (a != b) Executar("insert or ignore into vinculos values($0,$1)", Math.Min(a, b), Math.Max(a, b));
    }
    public void Excluir(Registro item)
    {
        using var tx = db.BeginTransaction();
        transacao = tx;
        try
        {
            Remover(item);
            tx.Commit();
        }
        finally { transacao = null; }
    }

    void Remover(Registro item)
    {
        Executar("delete from encontros where item=$0", item.Id);
        if (Executar("delete from itens where id=$0 and revisao=$1", item.Id, item.Revisao) != 1)
            throw new InvalidOperationException("O registro mudou. Atualize a lista antes de excluir.");
        Executar("delete from agenda where id=$0", item.Id);
        Executar("delete from historico where id=$0", item.Id);
        Executar("delete from vinculos where a=$0 or b=$0", item.Id);
        // Preserve somente o identificador da solicitação para impedir recriação por repetição.
        Executar("update pedidos set dados='', item=0 where item=$0", item.Id);
    }

    public Registro Salvar(Registro item, string acao = "Edição manual", long vinculo = 0)
    {
        using var tx = db.BeginTransaction();
        transacao = tx;
        try
        {
            var salvo = Gravar(item, acao);
            if (vinculo > 0) Vincular(salvo.Id, vinculo);
            tx.Commit();
            return salvo;
        }
        finally { transacao = null; }
    }
    Registro Gravar(Registro item, string acao)
    {
        if (item.Titulo.Trim() == "") throw new ArgumentException("Informe o título.");
        Limites.Validar("Título", item.Titulo, Limites.Titulo);
        // Campos antigos acima do limite continuam legíveis e não impedem mudanças em outros campos.
        Registro? anterior = null;
        void Conferir(string campo, string valor, int limite, Func<Registro,string> ler)
        {
            if (valor.Length <= limite) return;
            anterior ??= Ler("select dados from itens join historico using(id,revisao) where id=$0",
                r => JsonSerializer.Deserialize<Registro>(r.GetString(0)), item.Id).SingleOrDefault();
            Limites.Validar(campo, valor, limite, anterior == null ? null : ler(anterior));
        }
        if (item.Agenda?.Categoria is Categoria.Lembrete or Categoria.Personalizado)
        {
            Conferir("Título", item.Titulo, Limites.TituloLembrete, x => x.Titulo);
            Conferir("Descrição", item.Texto, Limites.TextoLembrete, x => x.Texto);
        }
        Conferir(item.Bug ? "Descrição" : "Conteúdo", item.Texto, Limites.Texto(item.Bug), x => x.Texto);
        Conferir("Tags", item.Tags, Limites.Tags, x => x.Tags);
        Conferir("Passos", item.Passos, Limites.Passos, x => x.Passos);
        Conferir("Comportamento esperado", item.Esperado, Limites.Esperado, x => x.Esperado);
        Conferir("Solução", item.Solucao, Limites.Solucao, x => x.Solucao);
        if ((item.Bug || item.Projeto != 0) && Numero("select count(*) from projetos where id=$0", item.Projeto) == 0)
            throw new ArgumentException("Selecione um projeto.");
        if (item.Id == 0)
        {
            Executar("insert into itens(revisao) values(0)");
            item = item with { Id = Numero("select last_insert_rowid()") };
        }
        if (Executar("update itens set revisao=revisao+1 where id=$0 and revisao=$1", item.Id, item.Revisao) != 1)
            throw new InvalidOperationException("Outra edição foi salva. Copie suas alterações antes de recarregar.");
        item = item with { Revisao = item.Revisao + 1, Alterado = DateTime.UtcNow };
        Executar("insert into historico values($0,$1,$2,$3)", item.Id, item.Revisao, JsonSerializer.Serialize(item), acao);
        if (item.Ata is { } ata)
        {
            if (Numero("select count(*) from encontros where rito=$0 and dia=$1 and item<>$2", ata.Rito, ata.Data.Date.Ticks, item.Id) != 0)
                throw new InvalidOperationException("Este encontro já foi salvo. Reabra pelo histórico.");
            Executar("insert or replace into encontros values($0,$1,$2)", ata.Rito, ata.Data.Date.Ticks, item.Id);
        }
        if (item.Agenda is { } ag)
            Executar("insert or replace into agenda(id,vencimento) values($0,$1)", item.Id, ag.Notificar ? ag.Vencimento.Ticks : DBNull.Value);
        return item;
    }

#if LINUX
    static string Regra(long projeto, bool bug, string agente) => $"agente/{projeto}/{bug}/{agente}";
    public Permissao Acesso(long projeto, bool bug, string agente) => (Permissao)Opcao(Regra(projeto, bug, agente));
    public void Acesso(long projeto, bool bug, string agente, Permissao modo) => Opcao(Regra(projeto, bug, agente), (long)modo);

#else
    public Permissao Acesso(Pedido p, Registro? alvo = null)
    {
        var regras = Autorizacao.Ler(diretorio);
        var modo = regras.Avaliar(p.Agente, p.Tipo, alvo?.Origem);
        if (p.Agenda?.Categoria != Categoria.Personalizado) return modo;
        // Um rito personalizado é um lembrete listado em Ritos. Respeitar os dois controles.
        var rito = regras.Avaliar(p.Agente, Recurso.Daily, alvo?.Origem);
        if (modo == Permissao.Bloquear || rito == Permissao.Bloquear) return Permissao.Bloquear;
        return modo == Permissao.Perguntar || rito == Permissao.Perguntar ? Permissao.Perguntar : Permissao.Permitir;
    }

    public long Solicitar(Pedido p, Func<PastaTrabalho, Pedido, bool> confirmar)
    {
        if (p.Agenda != null && (p.Bug || p.Agenda.Categoria is not (Categoria.Atividade or Categoria.Lembrete or Categoria.Personalizado)))
            throw new ArgumentException("Categoria inválida.");
        if (!Agentes.Contains(p.Agente) || !Path.IsPathFullyQualified(p.Pasta) || !Directory.Exists(p.Pasta)
            || p.Titulo.Trim().Length is 0 or > Limites.Titulo || p.Texto.Length > Limites.Texto(p.Bug) || p.Chave.Trim().Length is 0 or > 128
            || p.Titulo.Any(char.IsControl) || p.Texto.Contains('\0')) throw new ArgumentException("Pedido inválido.");
        var id = ProjetoId(p.Pasta);
        Registro? alvo = null;
        if (p.Alvo != 0)
        {
            alvo = Atual(p.Alvo);
            if (alvo == null || alvo.Excluido || alvo.Projeto != id || alvo.Bug != p.Bug || alvo.Agenda?.Categoria != p.Agenda?.Categoria)
                throw new UnauthorizedAccessException();
        }
        if (p.Tipo == Recurso.Lembrete)
        {
            Limites.Validar("Título", p.Titulo, Limites.TituloLembrete, alvo?.Titulo);
            Limites.Validar("Descrição", p.Texto, Limites.TextoLembrete, alvo?.Texto);
        }
        var modo = Acesso(p, alvo);
        if (id == 0 || modo is not (Permissao.Permitir or Permissao.Perguntar)) throw new UnauthorizedAccessException();
        var dados = p.Tipo == Recurso.Daily ? JsonSerializer.Serialize(new { p.Alvo, p.Tipo, p.Titulo, p.Texto })
            : p.Agenda != null ? JsonSerializer.Serialize(new { p.Alvo, p.Agenda, p.Titulo, p.Texto })
            : p.Alvo == 0 ? JsonSerializer.Serialize(new { p.Bug, p.Titulo, p.Texto })
            : JsonSerializer.Serialize(new { p.Alvo, p.Bug, p.Titulo, p.Texto });
        long Repetido()
        {
            var anterior = Ler("select dados,item from pedidos where agente=$0 and projeto=$1 and chave=$2",
                r => (Dados: r.GetString(0), Id: r.GetInt64(1)), p.Agente, id, p.Chave).SingleOrDefault();
            if (anterior.Dados == "") throw new InvalidOperationException("Pedido excluído.");
            if (anterior.Id != 0 && anterior.Dados != dados) throw new InvalidOperationException("Chave já usada com outro conteúdo.");
            return anterior.Id;
        }
        if (Repetido() is var anterior && anterior != 0) return anterior;
        if (modo == Permissao.Perguntar && !confirmar(Projetos().Single(x => x.Id == id), p)) throw new OperationCanceledException();
        using var tx = db.BeginTransaction();
        transacao = tx;
        try
        {
            if (ProjetoId(p.Pasta) != id || Acesso(p, alvo) != modo || !Directory.Exists(p.Pasta)) throw new UnauthorizedAccessException();
            if (Repetido() is var existente && existente != 0) return existente;
            if (alvo != null && (Atual(alvo.Id) is not { } atual
                || atual.Projeto != id || atual.Origem != alvo.Origem || atual.Criado != alvo.Criado))
                throw new UnauthorizedAccessException();
            var agenda = p.Tipo == Recurso.Daily ? alvo?.Agenda : p.Agenda;
            if (agenda != null && alvo?.Agenda?.Plano is { } plano && p.Tipo != Recurso.Daily)
                agenda = agenda with { Plano = plano with { Inicio = agenda.Quando.Date, Unidade = agenda.Frequencia,
                    Intervalo = 1, Dias = 0, Fim = null } };
            var item = alvo != null
                ? Gravar(alvo with { Titulo = p.Titulo, Texto = p.Texto, Agenda = agenda }, "Edição por " + p.Agente)
                : Gravar(new Registro(p.Bug, id, p.Titulo, p.Texto) { Origem = p.Agente, Agenda = p.Agenda }, "Criação por " + p.Agente);
            Executar("insert into pedidos values($0,$1,$2,$3,$4)", p.Agente, id, p.Chave, dados, item.Id);
            tx.Commit();
            return item.Id;
        }
        finally { transacao = null; }
    }

#endif
    public string[] Copias() => Directory.GetFiles(backups, "*.db").OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
    public void Diario()
    {
        if (Numero("select count(*) from itens") == 0) return;
        var nome = $"diario-{DateTime.Now:yyyy-MM-dd}";
        if (File.Exists(Path.Combine(backups, nome + ".db"))) return;
        Backup(nome, substituir: false);
        foreach (var arquivo in Directory.GetFiles(backups, "diario-*.db").OrderDescending().Skip(7)) File.Delete(arquivo);
    }
    public void Backup(string nome, bool substituir = true)
    {
        var destino = Path.Combine(backups, nome + ".db");
        var temp = destino + Guid.NewGuid() + ".tmp";
        try
        {
            using (var copia = Abrir(temp)) db.BackupDatabase(copia);
            // Dois clientes podem concluir a cópia diária juntos. A primeira cópia publicada vence.
            try { File.Move(temp, destino, substituir); }
            catch (IOException) when (!substituir && File.Exists(destino)) { }
            catch (UnauthorizedAccessException) when (!substituir && File.Exists(destino)) { }
        }
        finally { File.Delete(temp); }
    }
    public void Restaurar(string arquivo)
    {
        if (!Copias().Contains(arquivo)) throw new IOException("Cópia indisponível.");
        using var copia = Abrir(arquivo, true);
        using var cmd = copia.CreateCommand();
        cmd.CommandText = "pragma integrity_check";
        if ((string?)cmd.ExecuteScalar() != "ok") throw new IOException("Cópia danificada.");
        cmd.CommandText = "pragma user_version";
        if (Convert.ToInt64(cmd.ExecuteScalar()) is not (1 or 2 or 3)) throw new IOException("Formato incompatível.");
        Backup($"antes-de-restaurar-{DateTime.Now:yyyyMMdd-HHmmssfff}");
        // Remova as autorizações antes de publicar a cópia, inclusive para clientes concorrentes.
        using var limpa = Abrir(":memory:");
        copia.BackupDatabase(limpa);
        using var limpar = limpa.CreateCommand();
        limpar.CommandText = MigracaoAgenda + "; " + MigracaoRitos + "; update agenda set reserva=0; delete from opcoes where nome like 'agente/%'";
        limpar.ExecuteNonQuery();
        limpa.BackupDatabase(db);
    }
}
