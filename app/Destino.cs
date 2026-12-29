using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Claudenete;

/// <summary>Um lugar onde dá para abrir um projeto. Só entra na lista o que existe neste computador.</summary>
public partial record Destino(string Nome, string Dica, Func<string, ProcessStartInfo> Preparar)
{
    const uint SoProtocolo = 0x1000, SemPalpite = 0x400;
    const int Executavel = 2, NomeDoPrograma = 4;

    [LibraryImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int AssocQueryString(uint opcoes, int oQue, string protocolo, string? acao, [Out] char[]? saida, ref uint tamanho);

    public static List<Destino> Achar()
    {
        var achados = new List<Destino>();
        if (Associado("vscode", Executavel) is { } code && File.Exists(code))
            achados.Add(new("VS Code", "Abre a pasta", pasta => new(code) { ArgumentList = { pasta }, WorkingDirectory = pasta }));
        if (AcharIntelliJ() is { } idea)
            achados.Add(new(IntelliJ, DicaDoIntelliJ, pasta => new(idea) { ArgumentList = { pasta }, WorkingDirectory = pasta }));
        if (AcharClaude() is not null)
            // Procura de novo na hora: a extensão muda de pasta a cada versão. O Windows abre no terminal preferido da pessoa.
            achados.Add(new("Terminal", "Abre o Claude Code, já na pasta", pasta => new(AcharClaude() ?? "claude") { UseShellExecute = true, WorkingDirectory = pasta }));
        if (Associado("claude", NomeDoPrograma) is not null)
            achados.Add(new("App", "Começa uma conversa na pasta", pasta => new($"claude://code/new?folder={Uri.EscapeDataString(pasta)}") { UseShellExecute = true }));
        return achados;
    }

    public void Abrir(string pasta) => Process.Start(Preparar(pasta))?.Dispose();

    const string IntelliJ = "IntelliJ", DicaDoIntelliJ = "Abre a pasta. Lá, com o plugin Claude Code, use Ctrl+Esc";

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
    static string? AcharClaude()
    {
        var casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var pastas = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Append(Path.Combine(casa, ".local", "bin"));
        foreach (var pasta in pastas)
        foreach (var nome in new[] { "claude.exe", "claude.cmd" })
            if (Path.Combine(pasta.Trim('"'), nome) is var arquivo && File.Exists(arquivo)) return arquivo;
        try
        {
            return new DirectoryInfo(Path.Combine(casa, ".vscode", "extensions")).EnumerateDirectories("anthropic.claude-code-*")
                .OrderByDescending(d => d.CreationTimeUtc)
                .Select(d => Path.Combine(d.FullName, "resources", "native-binary", "claude.exe")).FirstOrDefault(File.Exists);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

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
}
