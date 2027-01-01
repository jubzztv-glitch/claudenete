using System.Collections;
using System.ComponentModel;
using System.Diagnostics;

namespace Claudenete;

public partial record Destino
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

    static string? AcharClaude() => Programas.Agente("claude");

    public static ProcessStartInfo Link(string endereco) => new(Programas.Achar("xdg-open") ?? "xdg-open", [endereco]);

    /// <summary>Pelo comando (snap, ou o que a pessoa criou), pelo Toolbox, pelo atalho do menu de programas ou descompactado em /opt.</summary>
    static string? AcharIntelliJ()
    {
        foreach (var nome in new[] { "idea", "intellij-idea", "intellij-idea-ultimate", "intellij-idea-community", "idea.sh" })
            if (Programas.Achar(nome) is { } comando) return comando;
        var dados = Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } outra ? outra : Path.Combine(Programas.Casa, ".local/share");
        return Listar(Path.Combine(dados, "JetBrains/Toolbox/scripts"), "idea*").FirstOrDefault()
            ?? new[] { Path.Combine(dados, "applications"), "/usr/share/applications" }.SelectMany(pasta => Listar(pasta, "jetbrains-idea*.desktop"))
                .Select(NoAtalho).FirstOrDefault(File.Exists)
            ?? new[] { "/opt", Programas.Casa }.SelectMany(pasta => Listar(pasta, "idea*")).Select(pasta => Path.Combine(pasta, "bin/idea.sh")).FirstOrDefault(File.Exists);

        static string[] Listar(string pasta, string quais)
        {
            try { return [.. Directory.EnumerateFileSystemEntries(pasta, quais).OrderByDescending(File.GetLastWriteTimeUtc)]; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
        }

        // Exec="/opt/idea/bin/idea" %f
        static string? NoAtalho(string atalho)
        {
            try { return File.ReadLines(atalho).FirstOrDefault(l => l.StartsWith("Exec="))?[5..].Trim() is { } exec ? exec.StartsWith('"') ? exec.Split('"')[1] : exec.Split(' ')[0] : null; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
        }
    }

    static (string Caminho, Func<string, string[]> Antes)? AcharTerminal()
    {
        foreach (var (programa, antes) in Terminais)
            if (Programas.Achar(programa) is { } caminho) return (caminho, antes);
        return null;
    }

    /// <summary>Pelo bash interativo, que carrega o que a pessoa configurou: sem isso um Claude instalado com o nvm não acha o Node.</summary>
    static ProcessStartInfo NoTerminal(string programa, string pasta)
    {
        var (caminho, antes) = AcharTerminal()!.Value;
        return new(caminho, [.. antes(pasta), "bash", "-ic", $"exec {Programas.Literal(programa)}"]) { WorkingDirectory = pasta };
    }

    static bool TemApp(string protocolo)
    {
        if (Programas.Achar("xdg-mime") is not { } pergunta) return false;
        try
        {
            using var p = Process.Start(new ProcessStartInfo(pergunta, ["query", "default", $"x-scheme-handler/{protocolo}"])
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
