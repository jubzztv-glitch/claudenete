using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;

namespace Claudenete;

/// <summary>Abrir sozinha, junto com o Windows ou com o Claude.</summary>
public static class Abertura
{
    /// <summary>Quem abre sozinho usa isto: com ela já aberta, não acontece nada, nem se estiver escondida.</summary>
    public const string Discreta = "--discreta";

    const string AoEntrar = @"Software\Microsoft\Windows\CurrentVersion\Run", Nome = "Claudenete";

    /// <summary>O hook de começo de conversa abre este atalho, se ele existir (plugin/claudenete/hooks/hooks.json).</summary>
    static readonly string Atalho = Path.Combine(Config.Pasta, "abrir.lnk");

    /// <summary>Falso se o Windows não deixou. Refeito a cada abertura, porque o programa pode ter mudado de pasta.</summary>
    public static bool Aplicar(Config config)
    {
        try
        {
            ComWindows(config.AbrirComWindows);
            ComClaude(config.AbrirComClaude);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException or COMException) { return false; }
    }

    // Quem desliga pelo Gerenciador de Tarefas continua desligado: o Windows anota isso em outro lugar.
    static void ComWindows(bool sim)
    {
        using var chave = Registry.CurrentUser.CreateSubKey(AoEntrar);
        if (sim) chave.SetValue(Nome, $"\"{Environment.ProcessPath}\" {Discreta}");
        else chave.DeleteValue(Nome, throwOnMissingValue: false);
    }

    static void ComClaude(bool sim)
    {
        if (!sim) { File.Delete(Atalho); return; }
        Directory.CreateDirectory(Config.Pasta);
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!)!;
        var atalho = shell.CreateShortcut(Atalho);
        atalho.TargetPath = Environment.ProcessPath;
        atalho.Arguments = Discreta;
        atalho.Save();
    }
}
