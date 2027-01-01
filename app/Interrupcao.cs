using System.IO;
using System.Text;
using System.Text.Json;

namespace Claudenete;

/// <summary>Vê, no fim da conversa gravada pelo Claude Code, se a pessoa o interrompeu.
/// O hook Interrupt só existe desde a versão 2.1.335. Nas anteriores, a conversa conta, e também o registro de sessões,
/// que serve quando a pessoa interrompe antes de ele escrever qualquer coisa.</summary>
public static class Interrupcao
{
    const int Fim = 64 * 1024; // a marca é curta e fica na última mensagem
    const string Marca = "[Request interrupted by user";

    /// <summary>Se o fim foi normal, a despedida (Stop) chega antes disto.</summary>
    static readonly TimeSpan Despedida = TimeSpan.FromSeconds(3);
    static bool conferindo;

    /// <summary>Confere as conversas no meio de um trabalho e conta as que pararam sem avisar, como o hook contaria. Chamar na thread da janela.</summary>
    public static async Task Conferir(Humor humor)
    {
        if (conferindo || humor.EmAndamento() is not { Count: > 0 } andando) return;
        conferindo = true;
        HashSet<string> ocupadas = []; // se a leitura falhar, valem só os prazos
        try
        {
            (var paradas, ocupadas) = await Task.Run(() =>
            {
                var sessoes = Sessao.Ler();
                var paradas = andando.Select(a => (Conversa: a, Fim: a.Agente != Evento.Claude ? FimDeTurno.Procurar(a.Agente, a.Sessao, a.Transcricao, a.Pedido, DateTime.UtcNow)
                    : Houve(a.Transcricao, a.Pedido) || sessoes.TryGetValue(a.Sessao, out var s) && Parou(s, a.Pedido, a.Ultimo, DateTime.UtcNow)
                        ? new Evento("Interrupt", Sessao: a.Sessao) : null)).Where(p => p.Fim is not null).ToList();
                return (paradas, sessoes.Values.Where(s => s.Ocupada).Select(s => s.Id).ToHashSet());
            });
            // Enquanto lia, pode ter chegado um pedido novo.
            var agora = humor.EmAndamento();
            foreach (var (conversa, fim) in paradas)
                if (agora.Contains(conversa)) humor.Receber(fim!, DateTime.UtcNow);
        }
        finally { (conferindo, humor.Ocupadas) = (false, ocupadas); } // uma falha não pode impedir as próximas conferências
    }

    /// <summary>O registro diz que ela ficou parada depois do pedido, e já faz um tempo que nada chega.</summary>
    public static bool Parou(Sessao sessao, DateTime pedido, DateTime ultimo, DateTime agora) =>
        sessao.Parada && sessao.Desde > pedido && agora - sessao.Desde > Despedida && agora - ultimo > Despedida;

    /// <summary>Verdade se a última mensagem é a de interrupção, e veio depois do último pedido.</summary>
    public static bool Houve(string transcricao, DateTime pedido)
    {
        if (!transcricao.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            using var aberto = new FileStream(transcricao, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            aberto.Seek(-Math.Min(Fim, aberto.Length), SeekOrigin.End);
            using var texto = new StreamReader(aberto, Encoding.UTF8);
            foreach (var linha in texto.ReadToEnd().Split('\n').Reverse())
                if (Mensagem(linha) is { } ultima) return ultima.Interrompeu && ultima.Quando > pedido;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        return false;
    }

    /// <summary>Nulo se a linha não for uma mensagem da conversa principal: há também anotações e, em versões antigas, os ajudantes.</summary>
    static (bool Interrompeu, DateTime Quando)? Mensagem(string linha)
    {
        if (linha.Length < 2) return null;
        try
        {
            using var json = JsonDocument.Parse(linha);
            var raiz = json.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object || Texto(raiz, "type") is not { } tipo || tipo is not ("user" or "assistant")) return null;
            if (raiz.TryGetProperty("isSidechain", out var ajudante) && ajudante.ValueKind == JsonValueKind.True) return null;
            var quando = raiz.TryGetProperty("timestamp", out var hora) && hora.ValueKind == JsonValueKind.String && hora.TryGetDateTime(out var lida)
                ? lida.ToUniversalTime() : DateTime.MinValue;
            return (tipo == "user" && Dita(raiz), quando);
        }
        catch (JsonException) { return null; } // a primeira do pedaço vem cortada
        catch (InvalidOperationException) { return (false, default); } // texto com um emoji pela metade: é mensagem, mas não a marca
    }

    static bool Dita(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("message", out var mensagem) || mensagem.ValueKind != JsonValueKind.Object
            || !mensagem.TryGetProperty("content", out var conteudo)) return false;
        if (conteudo.ValueKind == JsonValueKind.String) return Comeca(conteudo.GetString());
        return conteudo.ValueKind == JsonValueKind.Array && conteudo.EnumerateArray().Any(p => p.ValueKind == JsonValueKind.Object && Comeca(Texto(p, "text")));
    }

    static bool Comeca(string? texto) => texto?.StartsWith(Marca, StringComparison.Ordinal) == true;

    static string? Texto(JsonElement json, string campo) =>
        json.TryGetProperty(campo, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;
}
