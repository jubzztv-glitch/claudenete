using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Claudenete;

/// <summary>O que interessa de um hook do Claude Code.</summary>
public partial record Evento(string Nome, string? Ferramenta = null, string? Tipo = null,
    string Sessao = "", string Projeto = "", string Assunto = "", string Pasta = "", string Transcricao = "")
{
    const int MaiorAssunto = 40;

    /// <summary>Nulo se não for um hook.</summary>
    public static Evento? Ler(JsonElement json)
    {
        if (Texto(json, "hook_event_name") is not { } nome) return null;
        var pasta = AcharPasta(Texto(json, "cwd"), Texto(json, "transcript_path"));
        return new(nome, Texto(json, "tool_name"), Texto(json, "notification_type"), Texto(json, "session_id") ?? "",
            Path.GetFileName(pasta), Resumir(Texto(json, "prompt")), pasta, Texto(json, "transcript_path") ?? "");
    }

    static string? Texto(JsonElement json, string campo) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty(campo, out var valor)
            && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;

    /// <summary>O Claude pode estar numa pasta de dentro. A do projeto é a que dá nome à pasta onde ele guarda a
    /// conversa, com tudo que não é letra sem acento nem número trocado por traço.</summary>
    static string AcharPasta(string? pasta, string? transcricao)
    {
        var guardada = Path.GetFileName(Path.GetDirectoryName(transcricao));
        for (var p = pasta; !string.IsNullOrEmpty(p); p = Path.GetDirectoryName(p))
            if (NaoSimples().Replace(p, "-").Equals(guardada, StringComparison.OrdinalIgnoreCase)) return p;
        return pasta?.TrimEnd('/', '\\') ?? "";
    }

    /// <summary>O começo do pedido, sem os trechos entre etiquetas que o editor junta a ele.</summary>
    static string Resumir(string? pedido)
    {
        var limpo = Espacos().Replace(Etiquetas().Replace(pedido ?? "", " "), " ").Trim();
        return limpo.Length <= MaiorAssunto ? limpo : limpo[..MaiorAssunto].TrimEnd() + "…";
    }

    [GeneratedRegex("[^a-zA-Z0-9]")] private static partial Regex NaoSimples();
    [GeneratedRegex(@"<([\w-]+)[^>]*>.*?</\1>", RegexOptions.Singleline)] private static partial Regex Etiquetas();
    [GeneratedRegex(@"\s+")] private static partial Regex Espacos();
}
