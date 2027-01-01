using System.IO;
using System.Text;
using System.Text.Json;

namespace Claudenete;

/// <summary>O fim que não chegou por hook: cancelado no VS Code, o Copilot não avisa ninguém, e o Codex pode fechar antes de
/// avisar. Os dois anotam o fim na conversa gravada.</summary>
public static class FimDeTurno
{
    const int Trecho = 64 * 1024;
    /// <summary>Se o fim foi normal, o hook chega antes disto.</summary>
    static readonly TimeSpan Despedida = TimeSpan.FromSeconds(3);

    /// <summary>Onde o Codex ou o Copilot guarda as coisas dele.</summary>
    public static string Casa(string agente)
    {
        var (variavel, pasta) = agente == Evento.Codex ? ("CODEX_HOME", ".codex") : ("COPILOT_HOME", ".copilot");
        return Environment.GetEnvironmentVariable(variavel) is { Length: > 0 } outra ? outra
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), pasta);
    }

    /// <summary>A conversa gravada de uma sessão do Copilot. Vazio se o nome não servir para pasta.</summary>
    public static string DoCopilot(string sessao) =>
        Guid.TryParse(sessao, out _) ? Path.Combine(Casa(Evento.Copilot), "session-state", sessao, "events.jsonl") : "";

    /// <summary>Nulo se ainda está trabalhando, ou se acabou há pouco e o hook pode estar a caminho.</summary>
    public static Evento? Procurar(string agente, string sessao, string transcricao, DateTime pedido, DateTime agora)
    {
        if (!transcricao.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase)) return null;
        try
        {
            using var aberto = new FileStream(transcricao, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            aberto.Seek(-Math.Min(Trecho, aberto.Length), SeekOrigin.End);
            using var texto = new StreamReader(aberto, Encoding.UTF8);
            return Ler(agente, sessao, texto.ReadToEnd().Split('\n'), pedido, agora);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; } // sem gravação valem os prazos
    }

    public static Evento? Ler(string agente, string sessao, IReadOnlyList<string> linhas, DateTime pedido, DateTime agora)
    {
        string[] marcas = agente == Evento.Codex ? ["task_complete", "turn_aborted", "task_started", "error"] : ["abort", "user.message"];
        Evento? fim = null;
        for (var i = linhas.Count - 1; i >= 0; i--)
        {
            if (!marcas.Any(m => linhas[i].Contains($"\"{m}\"")) || Marca(agente, linhas[i]) is not var (tipo, quando, turno)) continue;
            if (fim is not null) // achado o fim, falta saber se foi por erro: isso vem antes dele, no mesmo turno
            {
                if (tipo == "error") return fim with { Nome = "StopFailure" };
                if (tipo == "task_started") break;
                continue;
            }
            if (tipo is "task_started" or "user.message") return null;
            if (tipo == "error" || !marcas.Contains(tipo)) continue;
            if (quando <= pedido || agora - quando < Despedida) return null;
            fim = new(tipo == "task_complete" ? "Stop" : "Interrupt", Sessao: sessao, Agente: agente, Turno: turno);
            if (fim.Nome == "Interrupt") return fim;
        }
        return fim;
    }

    static (string Tipo, DateTime Quando, string Turno)? Marca(string agente, string linha)
    {
        try
        {
            using var json = JsonDocument.Parse(linha);
            var raiz = json.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object || !raiz.TryGetProperty("timestamp", out var hora)
                || hora.ValueKind != JsonValueKind.String || !hora.TryGetDateTime(out var quando)) return null;
            if (agente == Evento.Copilot) return (Texto(raiz, "type"), quando.ToUniversalTime(), "");
            return Texto(raiz, "type") == "event_msg" && raiz.TryGetProperty("payload", out var dados) && dados.ValueKind == JsonValueKind.Object
                ? (Texto(dados, "type"), quando.ToUniversalTime(), Texto(dados, "turn_id")) : null;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { return null; } // a primeira do pedaço vem cortada, e a última pode estar pela metade
    }

    static string Texto(JsonElement json, string campo) =>
        json.TryGetProperty(campo, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString()! : "";
}
