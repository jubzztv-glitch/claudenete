namespace Claudenete;

/// <summary>Acha programas instalados.</summary>
static class Programas
{
    /// <summary>Aberta pelo menu do sistema, ela pode não ter estas pastas no PATH.</summary>
    static readonly string[] Extras = [Path.Combine(Casa, ".local/bin"), "/usr/local/bin", "/usr/bin", "/bin", "/snap/bin"];

    public static string Casa => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public static string? Achar(string nome) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries).Concat(Extras)
            .Select(pasta => Path.Combine(pasta, nome)).FirstOrDefault(File.Exists);
}
