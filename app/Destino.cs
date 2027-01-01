using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Claudenete;

/// <summary>Um lugar onde dá para abrir um projeto com um dos agentes. Só entra na lista o que existe neste computador.</summary>
public partial record Destino(string Nome, string Dica, Func<string, ProcessStartInfo> Preparar, string Agente = Evento.Claude)
{
#if !LINUX
    const uint SoProtocolo = 0x1000, SemPalpite = 0x400;
    const int Executavel = 2, NomeDoPrograma = 4;

    [LibraryImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int AssocQueryString(uint opcoes, int oQue, string protocolo, string? acao, [Out] char[]? saida, ref uint tamanho);

    static bool TemApp(string protocolo) => Associado(protocolo, NomeDoPrograma) is not null;
    static ProcessStartInfo Link(string endereco) => new(endereco) { UseShellExecute = true };
#endif

    public static List<Destino> Achar()
    {
        var achados = new List<Destino>();
#if LINUX
        var code = Programas.Achar("code");
        bool terminal = AcharTerminal() != null;
#else
        bool terminal = true;
        var code = Associado("vscode", Executavel) is { } programa && File.Exists(programa) ? programa : null;
#endif
        var idea = AcharIntelliJ();
        void Editores(string agente, string noCode, string noIntelliJ)
        {
            if (code is not null) achados.Add(new("VS Code", noCode, pasta => new(code) { ArgumentList = { pasta }, WorkingDirectory = pasta }, agente));
            if (idea is not null) achados.Add(new("IntelliJ", noIntelliJ, pasta => new(idea) { ArgumentList = { pasta }, WorkingDirectory = pasta }, agente));
        }

        Editores(Evento.Claude, "Abre a pasta", "Abre a pasta. Lá, com o plugin Claude Code, use Ctrl+Esc");
        if (terminal && AcharClaude() is not null)
            // Procura de novo na hora: a extensão muda de pasta a cada versão. O Windows abre no terminal preferido da pessoa.
            achados.Add(new("Terminal", "Abre o Claude Code, já na pasta", pasta => NoTerminal(AcharClaude() ?? "claude", pasta)));
        if (TemApp("claude"))
            achados.Add(new("App", "Começa uma conversa na pasta", pasta => Link($"claude://code/new?folder={Uri.EscapeDataString(pasta)}")));

        var codex = Agentes.Codex() is not null;
        var appDoCodex = TemApp("codex");
        if (codex || appDoCodex)
        {
            Editores(Evento.Codex, "Abre a pasta. O Codex fica na barra lateral", "Abre a pasta. O Codex fica no AI Chat");
            if (terminal && codex) achados.Add(new("Terminal", "Abre o Codex, já na pasta", pasta => NoTerminal(Agentes.Codex() ?? "codex", pasta), Evento.Codex));
            if (appDoCodex)
                achados.Add(new("App", "Começa uma conversa na pasta", pasta => Link($"codex://new?path={Uri.EscapeDataString(pasta)}"), Evento.Codex));
        }
        if (Agentes.UsaCopilot())
        {
            // O app do Copilot fica de fora: o link dele só aceita repositório do GitHub, não uma pasta daqui.
            Editores(Evento.Copilot, "Abre a pasta. O chat do Copilot abre com Ctrl+Alt+I", "Abre a pasta. O Copilot fica no plugin dele");
            if (terminal && Agentes.Copilot() is not null)
                achados.Add(new("Terminal", "Abre o Copilot, já na pasta", pasta => NoTerminal(Agentes.Copilot() ?? "copilot", pasta), Evento.Copilot));
        }
        return achados;
    }

    public void Abrir(string pasta) => Process.Start(Preparar(pasta))?.Dispose();

#if !LINUX
    static ProcessStartInfo NoTerminal(string programa, string pasta) => new(programa) { UseShellExecute = true, WorkingDirectory = pasta };

    static string? AcharIntelliJ() =>
        AcharIntelliJ(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "JetBrains"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")) // onde o Toolbox instala
        // Instalado em outra pasta: o Windows guarda o comando de abrir arquivos com ele, com o programa entre aspas.
        ?? ((Registry.GetValue(@"HKEY_CLASSES_ROOT\Applications\idea64.exe\shell\open\command", null, null) as string)?.Split('"') is [_, var programa, ..]
            && File.Exists(programa) ? programa : null);

    /// <summary>O mais novo dos que houver nas pastas onde ele costuma ficar.</summary>
    public static string? AcharIntelliJ(params string[] onde) =>
        onde.SelectMany(raiz =>
            {
                try { return Directory.GetDirectories(raiz, "IntelliJ IDEA*"); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
            })
            .Select(pasta => Path.Combine(pasta, "bin", "idea64.exe")).Where(File.Exists).MaxBy(File.GetLastWriteTimeUtc);

    static string? Associado(string protocolo, int oQue)
    {
        uint tamanho = 1024;
        var saida = new char[tamanho];
        return AssocQueryString(SoProtocolo | SemPalpite, oQue, protocolo, null, saida, ref tamanho) == 0 && tamanho > 1
            ? new string(saida, 0, (int)tamanho - 1) : null;
    }

    /// <summary>O que a pessoa instalou ou, na falta dele, o que vem dentro da extensão do VS Code.</summary>
    static string? AcharClaude() =>
        Agentes.AcharPrograma("claude", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"))
            ?? Agentes.NaExtensao("anthropic.claude-code", "resources", "native-binary", "claude.exe");

    /// <summary>Aberta pelo Claude Code, ela herda as variáveis daquela conversa, e o que ela abrisse pensaria que
    /// faz parte dela. Ficam só as que a pessoa configurou no Windows.</summary>
    public static void EsquecerConversa()
    {
        foreach (var nome in Environment.GetEnvironmentVariables().Cast<DictionaryEntry>().Select(v => (string)v.Key).ToArray())
        {
            if (nome.Equals("CLAUDE_CONFIG_DIR", StringComparison.OrdinalIgnoreCase)) continue; // diz onde estão as conversas
            if (!new[] { "CLAUDE", "VSCODE_", "ELECTRON_" }.Any(p => nome.StartsWith(p, StringComparison.OrdinalIgnoreCase))) continue;
            Environment.SetEnvironmentVariable(nome, Environment.GetEnvironmentVariable(nome, EnvironmentVariableTarget.User)
                ?? Environment.GetEnvironmentVariable(nome, EnvironmentVariableTarget.Machine));
        }
    }
#endif
}
