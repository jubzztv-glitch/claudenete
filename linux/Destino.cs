using System.Collections;
using System.ComponentModel;
using System.Diagnostics;

namespace Claudenete;

/// <summary>Um lugar onde dá para abrir um projeto. Só entra na lista o que existe neste computador.</summary>
public record Destino(string Nome, string Dica, Func<string, ProcessStartInfo> Preparar)
{
    /// <summary>Cada terminal pede a pasta e o comando do seu jeito. Do padrão do Ubuntu para os outros.</summary>
    static readonly (string Programa, Func<string, string[]> Antes)[] Terminais =
    [
        ("gnome-terminal", pasta => [$"--working-directory={pasta}", "--"]),
        ("ptyxis", pasta => ["--new-window", $"--working-directory={pasta}", "--"]),
        ("kgx", pasta => [$"--working-directory={pasta}", "--"]),
        ("konsole", pasta => ["--workdir", pasta, "-e"]),
        ("xfce4-terminal", pasta => [$"--working-directory={pasta}", "-x"]),
        ("tilix", pasta => [$"--working-directory={pasta}", "-e"]),
        ("kitty", pasta => ["--directory", pasta]),
        ("alacritty", pasta => ["--working-directory", pasta, "-e"]),
        ("x-terminal-emulator", _ => ["-e"]),
        ("xterm", _ => ["-e"]),
    ];

    public static List<Destino> Achar()
    {
        var achados = new List<Destino>();
        if (Programas.Achar("code") is { } code)
            achados.Add(new("VS Code", "Abre a pasta no VS Code", pasta => new(code, [pasta]) { WorkingDirectory = pasta }));
        if (AcharClaude() is not null && AcharTerminal() is not null)
            achados.Add(new("Terminal", "Abre o Claude Code num terminal, já na pasta", NoTerminal));
        if (TemApp())
            achados.Add(new("App", "Começa uma conversa na pasta, no app do Claude", pasta => Link($"claude://code/new?folder={Uri.EscapeDataString(pasta)}")));
        return achados;
    }

    public void Abrir(string pasta) => Process.Start(Preparar(pasta))?.Dispose();

    public static ProcessStartInfo Link(string endereco) => new(Programas.Achar("xdg-open") ?? "xdg-open", [endereco]);

    static (string Caminho, Func<string, string[]> Antes)? AcharTerminal()
    {
        foreach (var (programa, antes) in Terminais)
            if (Programas.Achar(programa) is { } caminho) return (caminho, antes);
        return null;
    }

    /// <summary>Pelo bash interativo, que carrega o que a pessoa configurou: sem isso um Claude instalado com o nvm não acha o Node.</summary>
    static ProcessStartInfo NoTerminal(string pasta)
    {
        var (caminho, antes) = AcharTerminal()!.Value;
        var claude = (AcharClaude() ?? "claude").Replace("'", "'\\''");
        return new(caminho, [.. antes(pasta), "bash", "-ic", $"exec '{claude}'"]) { WorkingDirectory = pasta };
    }

    /// <summary>O que a pessoa instalou ou, na falta dele, o que vem dentro da extensão do VS Code.</summary>
    static string? AcharClaude()
    {
        if (Programas.Achar("claude") is { } instalado) return instalado;
        return Mais(".nvm/versions/node", "*", "bin/claude") ?? Mais(".vscode/extensions", "anthropic.claude-code-*", "resources/native-binary/claude");

        static string? Mais(string raiz, string pastas, string arquivo)
        {
            try
            {
                return new DirectoryInfo(Path.Combine(Programas.Casa, raiz)).EnumerateDirectories(pastas).OrderByDescending(d => d.LastWriteTimeUtc)
                    .Select(d => Path.Combine(d.FullName, arquivo)).FirstOrDefault(File.Exists);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
        }
    }

    static bool TemApp()
    {
        if (Programas.Achar("xdg-mime") is not { } pergunta) return false;
        try
        {
            using var p = Process.Start(new ProcessStartInfo(pergunta, ["query", "default", "x-scheme-handler/claude"])
                { RedirectStandardOutput = true, RedirectStandardError = true })!;
            var resposta = p.StandardOutput.ReadToEndAsync();
            if (p.WaitForExit(1500)) return resposta.Result.Trim() != "";
            p.Kill();
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException or AggregateException) { }
        return false;
    }

    /// <summary>Aberta pelo Claude Code, ela herda as variáveis daquela conversa, e o que ela abrisse pensaria que faz parte dela.</summary>
    public static void EsquecerConversa()
    {
        foreach (var nome in Environment.GetEnvironmentVariables().Cast<DictionaryEntry>().Select(v => (string)v.Key).ToArray())
            if (nome != "CLAUDE_CONFIG_DIR" && new[] { "CLAUDE", "VSCODE_", "ELECTRON_" }.Any(p => nome.StartsWith(p, StringComparison.Ordinal)))
                Environment.SetEnvironmentVariable(nome, null);
    }
}
