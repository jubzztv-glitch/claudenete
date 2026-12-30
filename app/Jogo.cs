using System.Diagnostics;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace Claudenete;

/// <summary>Diz se há um jogo em tela cheia na frente. Só olha a janela e o nome do programa, sem tocar no jogo.</summary>
public static partial class Jogo
{
    const int Estilo = -16;
    const nint ComTitulo = 0x00C00000;

    /// <summary>Também enchem a tela, mas não são jogo: o Windows, navegadores, vídeo, apresentação e onde o Claude roda.</summary>
    static readonly HashSet<string> NaoSaoJogo = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost", "SearchApp", "LockApp", "LogonUI", "SnippingTool", "ScreenClippingHost",
        "chrome", "msedge", "firefox", "brave", "opera", "vivaldi",
        "vlc", "mpc-hc64", "mpc-be64", "PotPlayerMini64", "Microsoft.Media.Player", "Netflix", "Spotify", "Discord", "obs64", "POWERPNT", "mstsc",
        "Code", "Code - Insiders", "Cursor", "Windsurf", "VSCodium", "idea64", "claude", "WindowsTerminal", "conhost", "cmd", "powershell", "pwsh", "devenv", "blender",
    };

    public static bool NaFrente()
    {
        var janela = GetForegroundWindow();
        if (janela == 0 || !GetWindowRect(janela, out var r)) return false;
        if (!System.Drawing.Rectangle.FromLTRB(r.Esquerda, r.Topo, r.Direita, r.Base).Contains(Forms.Screen.FromHandle(janela).Bounds)) return false;
        // Com a barra de tarefas escondida, uma janela maximizada comum também cobre a tela.
        if (IsZoomed(janela) && (GetWindowLongPtr(janela, Estilo) & ComTitulo) == ComTitulo) return false;
        GetWindowThreadProcessId(janela, out var processo);
        if (processo == Environment.ProcessId) return false;
        try
        {
            using var dono = Process.GetProcessById(processo);
            return !NaoSaoJogo.Contains(dono.ProcessName);
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return false; } // acabou de fechar
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int Esquerda, Topo, Direita, Base; }

    [LibraryImport("user32.dll")] private static partial nint GetForegroundWindow();
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetWindowRect(nint janela, out Rect r);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool IsZoomed(nint janela);
    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static partial nint GetWindowLongPtr(nint janela, int indice);
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint janela, out int processo);
}
