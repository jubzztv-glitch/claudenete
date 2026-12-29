using System.IO;
using System.Text.Json;

namespace Claudenete;

/// <summary>Uma pasta em que a pessoa já usou o Claude Code, ou que abriu pela lista.</summary>
public record Projeto(string Pasta, DateTime Quando)
{
    static readonly string Casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static readonly char Barra = Path.DirectorySeparatorChar;
    /// <summary>No Linux, maiúscula e minúscula são pastas diferentes.</summary>
    static readonly StringComparer Igual = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>Onde o Claude Code guarda as coisas dele.</summary>
    public static string PastaDoClaude =>
        Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") is { Length: > 0 } outra ? outra : Path.Combine(Casa, ".claude");

    public string Nome => Path.GetFileName(Pasta);

    /// <summary>Do mais recente para o mais antigo. O Claude Code guarda as conversas de cada projeto numa pasta,
    /// e o começo de cada conversa diz onde ela foi aberta (cwd).</summary>
    public static List<Projeto> Listar(string raiz, IEnumerable<string> fora)
    {
        var pular = fora.Select(f => f.TrimEnd(Barra) + Barra).ToArray();
        var achados = new Dictionary<string, Projeto>(Igual);
        try
        {
            foreach (var guardada in new DirectoryInfo(raiz).EnumerateDirectories())
            {
                if (Ler(guardada) is not { } projeto || pular.Any(p => (projeto.Pasta + Barra).StartsWith(p, StringComparison.OrdinalIgnoreCase))) continue;
                if (!Directory.Exists(projeto.Pasta)) continue;
                if (!achados.TryGetValue(projeto.Pasta, out var outro) || outro.Quando < projeto.Quando) achados[projeto.Pasta] = projeto;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // nunca usou o Claude Code
        return [.. achados.Values.OrderByDescending(p => p.Quando)];
    }

    /// <summary>Os deste computador, sem as pastas de rascunho do Windows e do próprio Claude.</summary>
    public static List<Projeto> Listar()
    {
        var todos = Listar(Path.Combine(PastaDoClaude, "projects"),
            [Path.GetTempPath(), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), PastaDoClaude]);
        todos.RemoveAll(p => p.Pasta.Equals(Casa, StringComparison.OrdinalIgnoreCase));
        return todos;
    }

    /// <summary>Soma as que ela lembra: a recém-aberta ainda não tem conversa, e o Claude Code apaga as conversas antigas.</summary>
    public static List<Projeto> Juntar(IEnumerable<Projeto> doClaude, IEnumerable<KeyValuePair<string, DateTime>> lembradas) =>
        [.. doClaude.Concat(lembradas.Select(l => new Projeto(l.Key, l.Value)))
            .GroupBy(p => p.Pasta, Igual)
            .Select(g => g.MaxBy(p => p.Quando)!)
            .Where(p => Directory.Exists(p.Pasta))
            .OrderByDescending(p => p.Quando)];

    static Projeto? Ler(DirectoryInfo guardada)
    {
        const int conversas = 3, linhas = 50; // a pasta costuma vir na quinta linha
        foreach (var arquivo in guardada.EnumerateFiles("*.jsonl").OrderByDescending(a => a.LastWriteTimeUtc).Take(conversas))
        {
            try
            {
                using var aberto = new FileStream(arquivo.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var texto = new StreamReader(aberto);
                for (var i = 0; i < linhas && texto.ReadLine() is { } linha; i++)
                    if (LerPasta(linha) is { } pasta) return new(pasta, arquivo.LastWriteTimeUtc);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        return null;
    }

    static string? LerPasta(string linha)
    {
        try
        {
            using var json = JsonDocument.Parse(linha);
            if (json.RootElement.ValueKind != JsonValueKind.Object || !json.RootElement.TryGetProperty("cwd", out var cwd)
                || cwd.ValueKind != JsonValueKind.String) return null;
            return Arrumar(cwd.GetString()!);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Só aceita pasta deste computador: uma de rede desligada travaria a lista.</summary>
    public static string? Arrumar(string pasta)
    {
        if (!OperatingSystem.IsWindows()) return pasta.StartsWith('/') && pasta.TrimEnd('/') is { Length: > 0 } inteira ? inteira : null;
        pasta = pasta.Replace('/', '\\').TrimEnd('\\');
        return pasta.Length > 3 && char.IsAsciiLetter(pasta[0]) && pasta[1] == ':' && pasta[2] == '\\'
            ? char.ToUpperInvariant(pasta[0]) + pasta[1..] : null;
    }

    public static string HaQuanto(TimeSpan faz) => faz switch
    {
        { TotalMinutes: < 2 } => "agora",
        { TotalHours: < 1 } => $"há {(int)faz.TotalMinutes} min",
        { TotalDays: < 1 } => $"há {(int)faz.TotalHours} h",
        { TotalDays: < 2 } => "há 1 dia",
        { TotalDays: < 60 } => $"há {(int)faz.TotalDays} dias",
        _ => $"há {(int)(faz.TotalDays / 30)} meses",
    };
}
