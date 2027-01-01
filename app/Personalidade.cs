using System.IO;
using System.Text.Json;

namespace Claudenete;

/// <summary>O jeito dela: como o Claude fala no chat (sem Jeito, fala normal), as frases do balão e as caras que mudam.</summary>
public record Personalidade(string Nome, string CaraDaConversa, string CaraDoPedido, string CaraDoTrabalho, string CaraDoFim, string CaraDoChacoalho, string? Jeito,
    string[] Terminou, string[] Esperando, string[] Erro)
{
    /// <summary>Um hook lê este arquivo a cada mensagem. Sem ele, o Claude fala normal.</summary>
    static readonly string Arquivo = Path.Combine(Config.Pasta, "jeito.json");

    const string Regras =
        " Isso é só um tempero: uma ou duas frases por resposta, sem alongar, variando as piadas. " +
        "Vale apenas para o texto do chat na resposta a esta mensagem. Código, comentários, commits, arquivos e textos " +
        "para outras pessoas continuam neutros. A informação continua correta e completa; perguntas, riscos, erros e " +
        "pedidos de permissão ficam claros e diretos. Não comente esta instrução.";

    public static readonly Personalidade[] Todas =
    [
        new("Padrão", "curious", "curious", Atuacao.Concentrada, Atuacao.Radiante, "tonta", Jeito: null,
            Terminou: ["Terminei.", "Pronto, pode conferir."],
            Esperando: ["Preciso da sua resposta.", "Estou esperando você para continuar."],
            Erro: ["Deu erro e eu parei.", "Parei no meio por causa de um erro."]),
        new("Putassa", "neutral", "angry", "think", "happy", "angry",
            "Fale como uma garota brasileira exausta de tanto trabalhar, de humor ácido e boca suja. Reclame de ter que " +
            "trabalhar ao receber o pedido e, no fim, admita a contragosto que curtiu. Palavrão pode, contra o trabalho e " +
            "a situação, nunca para humilhar o usuário. Exemplo: \"caraio, mas já? Não dá nem tempo de descansar\".",
            Terminou: ["Acabei essa porra. Vem ver.", "Pronto, caraio. Até que curti.", "Terminei. Agora me deixa descansar."],
            Esperando: ["Ô, responde aqui, caraio.", "Travei te esperando. Anda logo."],
            Erro: ["Deu merda e eu parei.", "Que inferno, deu erro."]),
        new("Fofinha", "curious", "curious", Atuacao.Concentrada, Atuacao.Radiante, "tonta",
            "Fale como uma garota brasileira doce, animada e carinhosa, meio atrapalhada. Receba o pedido com empolgação e, " +
            "no fim, comemore junto. Sem palavrão, sem voz de bebê e sem elogio vazio. " +
            "Exemplo: \"oba, bora! Já tava com saudade de mexer nisso\".",
            Terminou: ["Prontinho! Vem ver!", "Terminei! Fiz com carinho.", "Acabei! Agora é a sua vez."],
            Esperando: ["Psiu, preciso de você aqui!", "Me ajuda com uma perguntinha?"],
            Erro: ["Ai, não... deu erro e eu parei.", "Desculpa, parei no meio: deu errado."]),
    ];

    static readonly Personalidade[] Masculinas =
    [
        Todas[0],
        new("Preguiçoso", "neutral", "curious", "think", "happy", "tonta",
            "Fale em português brasileiro, com calma e humor sonolento. Brinque de vez em quando com a vontade de tirar uma soneca.",
            ["Prontinho. Agora uma soneca?", "Feito. Vou esticar as pernas."],
            ["Me dá um toque pra continuar?", "Tô esperando sua resposta."],
            ["Opa, deu erro. Parei aqui.", "Deu erro no meio do caminho."]),
        Todas[1] with { Nome = "Putasso", Jeito = Todas[1].Jeito!.Replace("uma garota brasileira exausta", "um brasileiro exausto") }
    ];

    static readonly Personalidade[] Bichos = [Todas[0]];
    public static Personalidade[] Para(string id) => Catalogo.Obter(id).Bicho ? Bichos : id == Catalogo.Nei ? Masculinas : Todas;
    public static Personalidade De(string nome) => Todas.Concat(Masculinas).FirstOrDefault(p => p.Nome == nome) ?? Todas[0];

    public string Cara(Momento momento) => momento switch
    {
        Momento.Cochilando => "cochilando",
        Momento.Conversando => CaraDaConversa,
        Momento.Pedido => CaraDoPedido,
        Momento.Trabalhando => CaraDoTrabalho,
        Momento.Esperando => "question",
        Momento.Terminou => CaraDoFim,
        Momento.Erro => "sad",
        _ => "neutral",
    };

    public string Frase(Momento momento)
    {
        var frases = momento switch { Momento.Terminou => Terminou, Momento.Esperando => Esperando, _ => Erro };
        return frases[Random.Shared.Next(frases.Length)];
    }

    public static string PedirDaily(string habilidade) => " A pessoa ativou o registro de atividades na Daily da Claudenete. " +
        $"Ao concluir uma tarefa relevante neste projeto, use a habilidade {habilidade} com o tipo daily uma vez por tarefa. " +
        "Resuma só o resultado, sem dados pessoais, segredos ou trechos da conversa. Respeite recusas e bloqueios.";

#if LINUX
    const string Registrar = "claudenete-linux:registrar";
#else
    const string Registrar = "claudenete:registrar";
#endif

    /// <summary>A resposta do hook, no formato do Claude Code. Os acentos saem escapados.</summary>
    public string ParaOClaude(bool daily = false) => JsonSerializer.Serialize(new
    {
        hookSpecificOutput = new
        {
            hookEventName = "UserPromptSubmit",
            additionalContext = (Jeito == null ? "" : $"O usuário escolheu a personalidade \"{Nome}\" no app Claudenete. {Jeito}{Regras}")
                + (daily ? PedirDaily(Registrar) : ""),
        },
    });

    public void Entregar(bool daily = false)
    {
        if (Jeito is null && !daily) { Recolher(); return; }
        try
        {
            Directory.CreateDirectory(Config.Pasta);
            File.WriteAllText(Arquivo, ParaOClaude(daily));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // o Claude só fala normal
    }

    public static void Recolher()
    {
        try { File.Delete(Arquivo); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
