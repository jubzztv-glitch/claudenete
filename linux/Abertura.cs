namespace Claudenete;

/// <summary>Abrir sozinha, junto com o sistema ou com o Claude.</summary>
public static class Abertura
{
    /// <summary>Quem abre sozinho usa isto: com ela já aberta, não acontece nada, nem se estiver escondida.</summary>
    public const string Discreta = "--discreta";

    static readonly string AoEntrar = Path.Combine(Path.GetDirectoryName(Config.Pasta)!, "autostart", "claudenete.desktop");

    /// <summary>O hook de começo de conversa abre este atalho, se ele existir (plugin/claudenete-linux/hooks/hooks.json).</summary>
    static readonly string Atalho = Path.Combine(Config.Pasta, "abrir");

    /// <summary>O nome para mostrar no menu: Ubuntu, Debian...</summary>
    public static string Sistema
    {
        get
        {
            try
            {
                return File.ReadLines("/etc/os-release").FirstOrDefault(l => l.StartsWith("NAME="))?[5..].Trim('"') is { Length: > 0 and <= 12 } nome ? nome : "Sistema";
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "Sistema"; }
        }
    }

    /// <summary>Quem a desliga nos aplicativos de sessão continua com ela desligada: o sistema anota isso no próprio atalho.
    /// Desligar e ligar no menu dela refaz o atalho.</summary>
    static bool DesligadaPeloSistema() =>
        File.Exists(AoEntrar) && File.ReadLines(AoEntrar).Any(l => l.Replace(" ", "") is "Hidden=true" or "X-GNOME-Autostart-enabled=false");

    /// <summary>Falso se o sistema não deixou. Refeito a cada abertura, porque o programa pode ter mudado de pasta.</summary>
    public static bool Aplicar(Config config)
    {
        try
        {
            // Num sistema novo a pasta ainda não existe, e apagar um arquivo dentro dela seria erro.
            Directory.CreateDirectory(Path.GetDirectoryName(AoEntrar)!);
            if (!config.AbrirComWindows) File.Delete(AoEntrar);
            else if (!DesligadaPeloSistema())
            {
                File.WriteAllText(AoEntrar, $"""
                    [Desktop Entry]
                    Type=Application
                    Name=Claudenete
                    Exec="{Environment.ProcessPath}" {Discreta}
                    Icon=claudenete
                    X-GNOME-Autostart-Delay=5

                    """);
            }
            File.Delete(Atalho);
            if (config.AbrirComClaude)
            {
                Directory.CreateDirectory(Config.Pasta);
                File.CreateSymbolicLink(Atalho, Environment.ProcessPath!);
            }
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
