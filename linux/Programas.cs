namespace Claudenete;

/// <summary>Acha programas instalados.</summary>
static class Programas
{
    /// <summary>Aberta pelo menu do sistema, ela pode não ter estas pastas no PATH.</summary>
    static readonly string[] Extras = [Path.Combine(Casa, ".local/bin"), "/usr/local/bin", "/usr/bin", "/bin", "/snap/bin"];

    public static string Casa => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public static string? Achar(string nome) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Concat(Extras)
            .Select(pasta => Path.Combine(pasta, nome)).FirstOrDefault(Executavel);

    public static string Literal(string texto) => "'" + texto.Replace("'", "'\\''") + "'";

    static bool Executavel(string arquivo)
    {
        if (!File.Exists(arquivo)) return false;
        try { return OperatingSystem.IsWindows() || (File.GetUnixFileMode(arquivo) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    public static string? Agente(string nome)
    {
        if (Achar(nome) is { } instalado) return instalado;
        var nvm = Environment.GetEnvironmentVariable("NVM_DIR") is { Length: > 0 } dir ? dir : Path.Combine(Casa, ".nvm");
        if (Mais(Path.Combine(nvm, "versions/node"), "*", "bin/" + nome) is { } node) return node;
        var extensoes = Path.Combine(Casa, ".vscode/extensions");
        return nome switch
        {
            "claude" => Mais(extensoes, "anthropic.claude-code-*", "resources/native-binary/claude"),
            "codex" => Mais(extensoes, "openai.chatgpt-*", "bin/linux-x86_64/codex"),
            _ => null
        };
    }

    static string? Mais(string raiz, string pastas, string arquivo)
    {
        try
        {
            return new DirectoryInfo(raiz).EnumerateDirectories(pastas).OrderByDescending(d => d.LastWriteTimeUtc)
                .Select(d => Path.Combine(d.FullName, arquivo)).FirstOrDefault(Executavel);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
}
