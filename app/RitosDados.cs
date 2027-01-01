using System.IO;
using System.Text.Json;

namespace Claudenete;

internal enum Modelo { Aviso, Daily, Fechamento, Reuniao, Personalizado }

// Dias em bits de domingo a sábado. -1 acompanha a preferência global, 0 segue a data inicial.
internal record Plano(DateTime Inicio, Frequencia Unidade, int Intervalo = 1, int Dias = 0, DateTime? Fim = null)
{
    public bool Avisar { get; init; } = true;
    public bool Oculto { get; init; }
    public Modelo Modelo { get; init; }
    public string[] Perguntas { get; init; } = [];
    public static readonly string[] Semana = ["Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb"];

    public bool Ocorre(DateTime data, int trabalho)
    {
        data = data.Date;
        if (data < Inicio.Date || data > Fim?.Date) return false;
        int delta = (data - Inicio.Date).Days;
        int dias = Dias < 0 ? trabalho : Dias;
        return Unidade switch
        {
            Frequencia.Unica => delta == 0,
            Frequencia.Diaria => delta % Intervalo == 0 && (dias == 0 || (dias & (1 << (int)data.DayOfWeek)) != 0),
            Frequencia.Semanal => ((delta + ((int)Inicio.DayOfWeek + 6) % 7) / 7) % Intervalo == 0
                && (dias == 0 ? data.DayOfWeek == Inicio.DayOfWeek : (dias & (1 << (int)data.DayOfWeek)) != 0),
            _ => ((data.Year - Inicio.Year) * 12 + data.Month - Inicio.Month) % Intervalo == 0
                && data.Day == Math.Min(Inicio.Day, DateTime.DaysInMonth(data.Year, data.Month))
        };
    }

    public DateTime? Buscar(DateTime referencia, int sentido, int trabalho, bool incluir = false)
    {
        var dia = referencia.Date;
        if (!incluir)
        {
            if (sentido < 0 && dia == DateTime.MinValue || sentido > 0 && dia == DateTime.MaxValue.Date) return null;
            dia = dia.AddDays(sentido);
        }
        if (Unidade == Frequencia.Unica)
            return (sentido > 0 ? dia <= Inicio.Date : dia >= Inicio.Date) ? Inicio.Date : null;
        if (sentido > 0 && dia < Inicio.Date) dia = Inicio.Date;
        if (sentido < 0 && dia > Fim?.Date) dia = Fim.Value.Date;
        for (int i = 0; i <= 32 * Intervalo + 7 && dia >= Inicio.Date && !(dia > Fim?.Date); i++)
        {
            if (Ocorre(dia, trabalho)) return dia;
            if (sentido < 0 && dia == DateTime.MinValue || sentido > 0 && dia == DateTime.MaxValue.Date) break;
            dia = dia.AddDays(sentido);
        }
        return null;
    }

    public string Descrever()
    {
        string unidade = Unidade switch { Frequencia.Diaria => "dias", Frequencia.Semanal => "semanas", _ => "meses" };
        if (Unidade == Frequencia.Unica) return "Uma vez";
        if (Dias == -1 && Intervalo == 1) return "Dias de trabalho";
        string regra = Intervalo > 1 ? $"A cada {Intervalo} {unidade}" :
            Unidade == Frequencia.Diaria ? "Todos os dias" : Unidade == Frequencia.Semanal ? "Semanal" : "Mensal";
        return Dias <= 0 ? regra : regra + " · " + string.Join(", ", Semana.Where((_, i) => (Dias & 1 << i) != 0));
    }
}

internal record Captura(long Id, long Projeto, string Pasta, string Titulo, string Texto);
internal record Ata(long Rito, string Nome, DateTime Data, string[] Perguntas, string[] Respostas, Captura[] Atividades, bool Finalizada)
{
    public string? Projeto { get; init; }
    public DateTime? Referencia { get; init; }
    /// <summary>As que a pessoa tirou da lista, para não voltarem sozinhas.</summary>
    public long[]? Removidas { get; init; }
    public bool Conhece(long id) => Atividades.Any(a => a.Id == id) || Removidas?.Contains(id) == true;
    public Ata Filtrar(long projeto) => projeto < 0 ? this : this with
    {
        Atividades = Atividades.Where(a => a.Projeto == projeto).ToArray()
    };

    public string Conteudo() => string.Join("\n\n", new[] {
        string.Join("\n", Atividades.Select(a => $"• {a.Pasta} · {a.Titulo}" + (a.Texto == "" ? "" : "\n" + a.Texto)))
    }.Concat(Perguntas.Zip(Respostas, (p, r) => p + "\n" + r)).Where(t => t != ""));
}

internal sealed partial class Caderno
{
    const string MigracaoRitos = """
        create table if not exists encontros(rito integer, dia integer, item integer unique, primary key(rito,dia));
        pragma user_version=3;
        """;

    public int DiasTrabalho => Opcao("semana") is > 0 and <= 127 ? (int)Opcao("semana") : 62;
    public void Semana(int mascara, DateTime agora)
    {
        if (mascara is < 1 or > 127) throw new ArgumentException("Selecione pelo menos um dia de trabalho.");
        if (DiasTrabalho == mascara) return;
        using var tx = db.BeginTransaction();
        transacao = tx;
        try
        {
            Opcao("semana", mascara);
            foreach (var r in Itens(true).Where(r => r.Agenda!.Plano?.Dias == -1 && !r.Agenda.Concluido && r.Agenda.Adiado == null && r.Agenda.Vencimento > agora))
            {
                var a = r.Agenda!;
                // Com a semana nova, um rito perto do fim pode ficar sem nenhuma data: ele se encerra, em vez de impedir a troca.
                var novo = a.Plano!.Avisar && Proxima(a.Plano, a.Quando.TimeOfDay, agora) == null
                    ? a with { Concluido = true } : Agendar(a.Plano, a.Categoria, a.Quando.TimeOfDay, agora);
                Gravar(r with { Agenda = novo }, "Dias de trabalho");
            }
            tx.Commit();
        }
        finally { transacao = null; }
    }

    DateTime? Proxima(Plano plano, TimeSpan hora, DateTime agora) =>
        plano.Buscar(agora.Date.Add(hora).AddMinutes(1) <= agora ? agora.Date.AddDays(1) : agora.Date, 1, DiasTrabalho, true);

    public Compromisso Agendar(Plano plano, Categoria categoria, TimeSpan hora, DateTime agora)
    {
        if (plano.Intervalo is < 1 or > 365 || plano.Fim < plano.Inicio.Date)
            throw new ArgumentException("Confira o intervalo e a data de término.");
        var dia = Proxima(plano, hora, agora);
        if (plano.Unidade == Frequencia.Unica) dia = plano.Inicio.Date;
        if (dia == null && plano.Avisar) throw new ArgumentException("Nenhuma ocorrência futura neste período.");
        return new((dia ?? plano.Inicio.Date) + hora, plano.Unidade, plano.Inicio.Day) { Plano = plano, Categoria = categoria };
    }

    public static long ChaveRito(Registro r) => r.Agenda!.Categoria == Categoria.Personalizado ? r.Id : -(long)r.Agenda.Categoria;
    public static Ata LerAta(Registro r)
    {
        if (r.Ata != null) return r.Ata;
        bool fechamento = r.Titulo.StartsWith("Fechamento", StringComparison.OrdinalIgnoreCase);
        return new(fechamento ? -(long)Categoria.Fechamento : -(long)Categoria.Convite,
            r.Titulo, r.Agenda!.Quando.Date, ["Realizações", "Próximos passos", "Impedimentos"],
            [r.Texto, r.Passos, r.Esperado], [], true);
    }

    public Registro? Encontro(long rito, DateTime dia)
    {
        var id = Numero("select item from encontros where rito=$0 and dia=$1", rito, dia.Date.Ticks);
        if (id != 0) return Atual(id);
        // A beta v2 permitia vários resumos no mesmo dia. Os anteriores continuam no histórico.
        return Itens(true).Where(r => r.Ata == null && r.Agenda!.Categoria == Categoria.Resumo &&
            r.Agenda.Quando.Date == dia.Date && LerAta(r).Rito == rito).MaxBy(r => r.Alterado);
    }

    public Registro SalvarAta(Registro? anterior, Ata ata, long projeto = 0, bool automatica = false)
    {
        var r = anterior ?? new Registro(false, projeto, ata.Nome, "")
        {
            Agenda = new(ata.Data.Date, Frequencia.Unica, ata.Data.Day) { Categoria = Categoria.Resumo }
        };
        return Salvar(r with { Ata = ata, Texto = "", Passos = "", Esperado = "" }, automatica ? Automatica : "Registro do rito");
    }

    /// <summary>A Daily vai do último dia de trabalho até a véspera, para não perder o fim de semana. O fechamento é só o próprio dia.</summary>
    public static DateTime FimDoPeriodo(DateTime referencia, DateTime dia) => dia.Date > referencia.Date ? dia.Date.AddDays(-1) : referencia.Date;

    public static bool NoPeriodo(Registro r, DateTime referencia, DateTime dia) => r.Agenda?.Categoria == Categoria.Atividade
        && r.Agenda.Quando.Date >= referencia.Date && r.Agenda.Quando.Date <= FimDoPeriodo(referencia, dia);

    public Captura[] Capturar(DateTime referencia, DateTime dia, long projeto)
    {
        var nomes = Projetos().ToDictionary(p => p.Id, p => p.Nome);
        return Itens(true).Where(r => NoPeriodo(r, referencia, dia) && (projeto < 0 || r.Projeto == projeto)).Select(r =>
            new Captura(r.Id, r.Projeto, nomes.GetValueOrDefault(r.Projeto, PastaTrabalho.SemVinculo), r.Titulo, r.Texto)).ToArray();
    }

    public static bool RegistroRito(Registro r) => r.Agenda?.Categoria is Categoria.Resumo or Categoria.Atividade;
    public long Tamanho => new FileInfo(db.DataSource).Length;
    public long TamanhoBackups => Copias().Sum(p => new FileInfo(p).Length);
    public long Estimar(IEnumerable<Registro> itens) => itens.Sum(r =>
        Numero("select sum(length(cast(dados as blob))) from historico where id=$0", r.Id));
    public static DateTime? Corte(int prazo, DateTime hoje) => prazo switch
    {
        1 => hoje.Date.AddDays(-30), 2 => hoje.Date.AddDays(-60), 3 => hoje.Date.AddDays(-90),
        4 => hoje.Date.AddMonths(-6), 5 => hoje.Date.AddYears(-1), _ => null
    };

    public List<Registro> Expirados(DateTime antes) => Itens(true).Where(r => RegistroRito(r) && !r.Fixada
        && r.Agenda!.Quando.Date < antes.Date).ToList();

    public void Manutencao(DateTime hoje)
    {
        if (Corte((int)Opcao("retencao"), hoje) is not { } corte || Opcao("limpeza") > hoje.Date.AddDays(-7).Ticks) return;
        LimparHistorico(Expirados(corte), hoje, true);
    }

    public void LimparHistorico(List<Registro> itens, DateTime hoje, bool automatica = false)
    {
        using (var tx = db.BeginTransaction())
        {
            transacao = tx;
            try
            {
                var corte = automatica ? Corte((int)Opcao("retencao"), hoje) : null;
                if (automatica && corte == null) return;
                foreach (var r in itens)
                {
                    var atual = Atual(r.Id);
                    if (atual == null || atual.Revisao != r.Revisao || atual.Criado != r.Criado || atual.Fixada ||
                        !RegistroRito(atual) || atual.Agenda!.Quando.Date >= corte)
                        throw new InvalidOperationException("O histórico mudou. Confira os registros novamente.");
                }
                if (itens.Count > 0 && Opcao("arquivar") == 1)
                {
                    var pasta = Directory.CreateDirectory(Path.Combine(diretorio, "exportacoes")).FullName;
                    var arquivo = Path.Combine(pasta, $"ritos-{DateTime.Now:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.json");
                    using var destino = new FileStream(arquivo, FileMode.CreateNew, FileAccess.Write);
                    JsonSerializer.Serialize(destino, itens);
                    destino.Flush(true);
                }
                foreach (var r in itens) Remover(r);
                if (automatica) Opcao("limpeza", hoje.Date.Ticks);
                tx.Commit();
            }
            finally { transacao = null; }
        }
        if (itens.Count > 0 && Numero("pragma freelist_count") > 0)
        {
            try { Executar("vacuum"); }
            catch (Microsoft.Data.Sqlite.SqliteException ex) { System.Diagnostics.Trace.WriteLine(ex); }
        }
    }
}
