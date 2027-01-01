using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace Claudenete;

/// <summary>Onde o Codex e o Copilot moram neste computador: os programas, as pastas em que já trabalharam e as janelas.</summary>
static partial class Agentes
{
    static readonly string Casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

#if !LINUX
    /// <summary>O primeiro que existir no PATH e nas pastas a mais.</summary>
    public static string? AcharPrograma(string nome, params string[] amais)
    {
        foreach (var pasta in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Concat(amais))
        foreach (var fim in new[] { ".exe", ".cmd" })
            if (Path.Combine(pasta.Trim('"'), nome + fim) is var arquivo && File.Exists(arquivo)) return arquivo;
        return null;
    }

    /// <summary>Dentro da versão mais nova de uma extensão do VS Code.</summary>
    public static string? NaExtensao(string nome, params string[] caminho)
    {
        try
        {
            return new DirectoryInfo(Path.Combine(Casa, ".vscode", "extensions")).EnumerateDirectories(nome + "-*")
                .OrderByDescending(d => d.CreationTimeUtc).Select(d => Path.Combine([d.FullName, .. caminho])).FirstOrDefault(p => File.Exists(p) || Directory.Exists(p));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; } // sem VS Code
    }

    static readonly string Npm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm");

    /// <summary>O que a pessoa instalou ou, na falta dele, o que vem dentro da extensão do VS Code.</summary>
    public static string? Codex() => AcharPrograma("codex", Npm, Path.Combine(Casa, ".local", "bin"))
        ?? NaExtensao("openai.chatgpt", "bin", "windows-x86_64", "codex.exe");

    public static string? Copilot() => AcharPrograma("copilot", Npm, Path.Combine(Local, "Microsoft", "WinGet", "Links"));

#else
    public static string? Codex() => Programas.Agente("codex");
    public static string? Copilot() => Programas.Agente("copilot");
#endif

    /// <summary>O Copilot já vem com o VS Code, então só conta para quem já conversou com ele ou o instalou no terminal.</summary>
    public static bool UsaCopilot() => Copilot() is not null || Conversas(Evento.Copilot).Any();

    /// <summary>As conversas gravadas, da mais nova para a mais antiga.</summary>
    static IEnumerable<FileInfo> Conversas(string agente)
    {
        var codex = agente == Evento.Codex;
        var opcoes = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = codex ? 3 : 1, IgnoreInaccessible = true };
        var raiz = new DirectoryInfo(Path.Combine(FimDeTurno.Casa(agente), codex ? "sessions" : "session-state"));
        try { return raiz.Exists ? [.. raiz.EnumerateFiles(codex ? "rollout-*.jsonl" : "workspace.yaml", opcoes).OrderByDescending(f => f.LastWriteTimeUtc)] : []; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; } // nunca usou
    }

    /// <summary>As pastas em que eles já trabalharam. Só as conversas mais recentes: o Codex guarda milhares.</summary>
    public static List<Projeto> Projetos()
    {
        const int bastante = 300;
        string[] fora = [Path.GetTempPath(), Local, FimDeTurno.Casa(Evento.Codex), FimDeTurno.Casa(Evento.Copilot)];
        var comparar = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var barra = Path.DirectorySeparatorChar;
        var achados = new Dictionary<string, Projeto>(StringComparer.FromComparison(comparar));
        foreach (var agente in new[] { Evento.Codex, Evento.Copilot })
        foreach (var conversa in Conversas(agente).Take(bastante))
        {
            if (Campo(conversa.FullName, "cwd") is not { } bruta || Projeto.Arrumar(bruta) is not { } pasta) continue;
            if (pasta.Equals(Casa, comparar) || fora.Any(f => f != "" && (pasta + barra).StartsWith(f.TrimEnd(barra) + barra, comparar))) continue;
            if (!achados.TryGetValue(pasta, out var outro) || outro.Quando < conversa.LastWriteTimeUtc) achados[pasta] = new(pasta, conversa.LastWriteTimeUtc);
        }
        return [.. achados.Values];
    }

    /// <summary>Um campo do começo da conversa: JSON no Codex, "nome: valor" no Copilot. Lê pouco, porque a primeira linha do
    /// Codex traz também as instruções inteiras dele.</summary>
    public static string? Campo(string arquivo, string campo)
    {
        const int comeco = 4096;
        try
        {
            using var aberto = new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var leitor = new StreamReader(aberto);
            var texto = new char[comeco];
            var inicio = new string(texto, 0, leitor.ReadBlock(texto, 0, comeco));
            if (arquivo.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase))
                return Regex.Match(inicio, $@"^{campo}: *(.+?)\r?$", RegexOptions.Multiline) is { Success: true } linha ? linha.Groups[1].Value.Trim('"', '\'') : null;
            return Regex.Match(inicio, $"\"{campo}\":(\"(?:[^\"\\\\]|\\\\.)*\")") is { Success: true } achado
                ? System.Text.Json.JsonSerializer.Deserialize<string>(achado.Groups[1].Value) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { return null; }
    }

    public static string Cliente(Aberta aberta)
    {
        var codex = aberta.Agente == Evento.Codex;
        var arquivo = codex ? aberta.Transcricao : Path.Combine(Path.GetDirectoryName(aberta.Transcricao) ?? "", "workspace.yaml");
        return Campo(arquivo, codex ? "originator" : "client_name") ?? "";
    }

#if !LINUX
    /// <summary>Leva à conversa. Quem a abriu está escrito no começo dela: o app, o VS Code ou o terminal.</summary>
    public static bool Mostrar(Aberta aberta)
    {
        var codex = aberta.Agente == Evento.Codex;
        var quem = Cliente(aberta);
        if (codex && quem.Contains("Desktop") && Guid.TryParse(aberta.Sessao, out _))
        {
            Process.Start(new ProcessStartInfo($"codex://threads/{aberta.Sessao}") { UseShellExecute = true })?.Dispose();
            return true;
        }
        if (!quem.Contains("vscode", StringComparison.OrdinalIgnoreCase) && Sessao.MostrarTerminal(codex ? "codex" : "copilot")) return true;
        return Sessao.Mostrar(null, aberta.Pasta);
    }
#endif
}
