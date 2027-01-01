namespace Claudenete;

public enum Momento { Ociosa, Cochilando, Conversando, Pedido, Trabalhando, Esperando, Terminou, Erro }

/// <summary>Uma conversa que ela acompanha, para mostrar no painel.</summary>
public partial record Aberta(string Sessao, string Projeto, string Assunto, string Pasta, Momento Momento, DateTime Desde,
    string Agente = Evento.Claude, string Transcricao = "");

/// <summary>Traduz os hooks em momentos. Cada conversa tem o seu, e ela mostra o mais urgente.
/// Não conhece janela nem relógio: a hora vem de fora.</summary>
public class Humor
{
    static readonly TimeSpan ReacaoAoPedido = TimeSpan.FromSeconds(4);
    static readonly TimeSpan Comemoracao = TimeSpan.FromSeconds(30);
    /// <summary>Uns 10 segundos parada, 8 soprando a franja e 30 no celular; depois a Atuacao guarda, boceja e dorme.</summary>
    public static readonly TimeSpan AteCochilar = TimeSpan.FromSeconds(48);
    static readonly TimeSpan SemNoticia = TimeSpan.FromMinutes(15);
    /// <summary>Uma conversa que caiu sem se despedir não pode ficar esperando resposta para sempre.</summary>
    static readonly TimeSpan Esquecimento = TimeSpan.FromHours(2);
    static readonly TimeSpan Corrida = TimeSpan.FromSeconds(1.5);

    /// <summary>Do mais urgente para o menos. O pedido passa na frente do fim porque dura só 4 segundos.</summary>
    static readonly Momento[] Urgencia = [Momento.Esperando, Momento.Erro, Momento.Pedido, Momento.Terminou, Momento.Trabalhando];

    class Conversa
    {
        public Momento Momento = Momento.Ociosa;
        public DateTime Desde, Ultimo, Pedido;
        public string Projeto = "", Assunto = "", Pasta = "", Transcricao = "", Agente = Evento.Claude;
#if LINUX
        public List<int>? Linhagem;
#endif
        public string Encerrado = ""; // o último turno que acabou, nos agentes que dizem o turno
        public string? Espera; // a ferramenta que pediu a resposta
    }

    /// <summary>Um aviso por vez: o seguinte só sai depois deste tempo.</summary>
    public static readonly TimeSpan EntreAvisos = TimeSpan.FromSeconds(5);

    record Chamado(string Sessao, Momento Momento, string Nome, string Pasta);

    readonly Dictionary<string, Conversa> conversas = [];
    readonly List<Chamado> fila = [];
    (string Sessao, DateTime Quando)? avisado; // o último aviso que saiu
    DateTime desde = DateTime.UtcNow;
    bool chamada;

    /// <summary>As que o registro do Claude Code diz que estão abertas e no meio de algo: destas ela não desiste, por mais que demorem.</summary>
    public IReadOnlySet<string> Ocupadas { get; set; } = new HashSet<string>();

    public string PastaDoAviso { get; private set; } = "";
    /// <summary>A conversa que chamou por último, mesmo que o silêncio tenha engolido o aviso.</summary>
    public string UltimaQueChamou { get; private set; } = "";
    public Momento Atual { get; private set; } = Momento.Ociosa;
    public event Action<Momento>? Mudou;
    /// <summary>O momento e o nome da conversa que chamou, com o agente na frente.</summary>
    public event Action<Momento, string>? Avisar;
    /// <summary>Em silêncio só sai o aviso de fim. Erro também é fim: o Claude parou.</summary>
    public bool Quieta { get; set; }

    public void Receber(Evento e, DateTime agora)
    {
        if (e.Nome == "SessionEnd")
        {
            conversas.Remove(e.Sessao);
            fila.RemoveAll(x => x.Sessao == e.Sessao);
            Decidir(agora);
            return;
        }
        if (!conversas.TryGetValue(e.Sessao, out var c)) conversas[e.Sessao] = c = new() { Desde = agora, Agente = e.Agente };
        if (e.Turno != "")
        {
            if (c.Encerrado == e.Turno) return; // os hooks do Codex correm soltos, e este chegou depois do fim
            if (e.Nome is "Stop" or "StopFailure" or "Interrupt") c.Encerrado = e.Turno;
        }
#if LINUX
        if (e.Linhagem is { Count: > 0 }) c.Linhagem = e.Linhagem;
#endif
        c.Ultimo = agora;
        if (c.Projeto == "") (c.Projeto, c.Pasta) = (e.Projeto, e.Pasta); // vale o primeiro: a pasta muda se o Claude andar por aí
        if (e.Assunto != "") c.Assunto = e.Assunto;
        if (e.Transcricao != "") c.Transcricao = e.Transcricao;
        if (e.Nome == "UserPromptSubmit") c.Pedido = agora;

        var antes = c.Momento;
        var novo = Traduzir(e, c, agora);
        if (novo != Momento.Esperando) c.Espera = null;
        else if (Pergunta(e)) c.Espera = e.Ferramenta;
        Ir(c, novo, agora);
        Decidir(agora);
        var chama = e.Nome is "Stop" or "StopFailure" || novo == Momento.Esperando && antes != novo;
        if (chama || antes != novo) fila.RemoveAll(x => x.Sessao == e.Sessao); // o que ela ia dizer já ficou velho
        if (chama) fila.Add(new(e.Sessao, novo, Nome(c), c.Pasta));
        Chamar(agora);
    }

    /// <summary>Solta o próximo da fila, se já deu tempo de ler o anterior. A mesma conversa não espera por ela mesma.</summary>
    void Chamar(DateTime agora)
    {
        if (Quieta)
        {
            if (fila.FindLast(x => x.Momento == Momento.Esperando) is { } engolido) UltimaQueChamou = engolido.Sessao;
            fila.RemoveAll(x => x.Momento == Momento.Esperando);
        }
        if (fila.Count == 0) return;
        var proximo = fila[0];
        if (avisado is { } ultimo && agora - ultimo.Quando < EntreAvisos && ultimo.Sessao != proximo.Sessao) return;
        fila.RemoveAt(0);
        avisado = (proximo.Sessao, agora);
        UltimaQueChamou = proximo.Sessao;
        PastaDoAviso = proximo.Pasta;
        Avisar?.Invoke(proximo.Momento, proximo.Nome);
    }

    /// <summary>Todas as conversas abertas: primeiro as que pedem atenção, por último as paradas.</summary>
    public List<Aberta> Abertas() =>
        [.. conversas.OrderBy(x => Array.IndexOf(Urgencia, x.Value.Momento) is var i and >= 0 ? i : int.MaxValue).ThenByDescending(x => x.Value.Desde)
            .Select(x => new Aberta(x.Key, x.Value.Projeto, x.Value.Assunto, x.Value.Pasta, x.Value.Momento, x.Value.Desde, x.Value.Agente, x.Value.Transcricao)
#if LINUX
                { Linhagem = x.Value.Linhagem }
#endif
            )];

    /// <summary>Quantas conversas estão no meio de um trabalho, e se alguma espera resposta.</summary>
    public (int Quantas, bool Espera) Andamento() =>
        (conversas.Values.Count(c => c.Momento is Momento.Pedido or Momento.Trabalhando or Momento.Esperando),
            conversas.Values.Any(c => c.Momento == Momento.Esperando));

    /// <summary>Das que estão no meio de um trabalho: a sessão, onde a conversa está gravada, a hora do último pedido e a da última notícia.</summary>
    public List<(string Sessao, string Transcricao, DateTime Pedido, DateTime Ultimo, string Agente)> EmAndamento() =>
        [.. conversas.Where(x => x.Value.Momento is Momento.Pedido or Momento.Trabalhando or Momento.Esperando)
            .Select(x => (x.Key, x.Value.Transcricao, x.Value.Pedido, x.Value.Ultimo, x.Value.Agente))];

    static bool Pergunta(Evento e) => e.Nome == "PermissionRequest" || e.Nome == "PreToolUse" && e.Ferramenta is "AskUserQuestion" or "ExitPlanMode" or "request_user_input";

    static Momento Traduzir(Evento e, Conversa c, DateTime agora) => e.Nome switch
    {
        "UserPromptSubmit" => Momento.Pedido,
        _ when Pergunta(e) => Momento.Esperando,
        "Notification" when e.Tipo is "permission_prompt" or "agent_needs_input" or "elicitation_dialog" or "elicitation_url_dialog" => Momento.Esperando,
        // O pedido de permissão sai junto com este hook e pode chegar antes dele.
        "PreToolUse" when c.Momento == Momento.Esperando && agora - c.Desde < Corrida => Momento.Esperando,
        // Outra ferramenta, rodando ao mesmo tempo, terminou: a pergunta continua na tela.
        "PostToolUse" or "PostToolUseFailure" when c.Momento == Momento.Esperando && c.Espera is { } quem && e.Ferramenta != quem => Momento.Esperando,
        "PreToolUse" or "PostToolUse" or "PostToolUseFailure" => Momento.Trabalhando,
        "Stop" => Momento.Terminou,
        "StopFailure" => Momento.Erro,
        "Interrupt" => Momento.Ociosa,
        _ => c.Momento,
    };

    /// <summary>O agente, o projeto e, com outra conversa dele aberta ali, também o começo do último pedido.</summary>
    string Nome(Conversa c) => $"{c.Agente} · " +
        (c.Assunto != "" && conversas.Values.Any(outra => outra != c && outra.Projeto == c.Projeto && outra.Agente == c.Agente)
            ? $"{c.Projeto}: {c.Assunto}" : c.Projeto);

    /// <summary>Com a chamada de voz aberta ela conversa, em vez de ficar entediada ou dormir.</summary>
    public void Chamada(bool aberta, DateTime agora)
    {
        if (aberta == chamada) return;
        chamada = aberta;
        Decidir(agora);
    }

    public void Passar(DateTime agora)
    {
        foreach (var (sessao, c) in conversas)
        {
            var tempo = agora - c.Desde;
            if (c.Momento is Momento.Trabalhando or Momento.Esperando && Ocupadas.Contains(sessao)) continue;
            if (agora - c.Ultimo >= Esquecimento) conversas.Remove(sessao);
            else if (c.Momento == Momento.Pedido && tempo >= ReacaoAoPedido) Ir(c, Momento.Trabalhando, agora);
            else if (c.Momento is Momento.Terminou or Momento.Erro && tempo >= Comemoracao) Ir(c, Momento.Ociosa, agora);
            else if (c.Momento == Momento.Trabalhando && agora - c.Ultimo >= SemNoticia) Ir(c, Momento.Ociosa, agora);
        }
        Decidir(agora);
        Chamar(agora);
        if (Atual == Momento.Ociosa && agora - desde >= AteCochilar) Mostrar(Momento.Cochilando, agora);
    }

    static void Ir(Conversa c, Momento novo, DateTime agora)
    {
        if (novo != c.Momento) (c.Momento, c.Desde) = (novo, agora);
    }

    void Decidir(DateTime agora)
    {
        var parada = chamada ? Momento.Conversando : Atual == Momento.Cochilando ? Atual : Momento.Ociosa;
        Mostrar(Urgencia.FirstOrDefault(m => conversas.Values.Any(c => c.Momento == m), parada), agora);
    }

    void Mostrar(Momento novo, DateTime agora)
    {
        if (novo == Atual) return;
        (Atual, desde) = (novo, agora);
        Mudou?.Invoke(novo);
    }
}
