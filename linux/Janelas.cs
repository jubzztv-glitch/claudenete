using System.Runtime.InteropServices;
using System.Text;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Claudenete;

/// <summary>As janelas dos outros programas, pelo X11. No Wayland, só aparecem as que ainda usam o X11. Usar na thread da janela.</summary>
static partial class Janelas
{
    public record Janela(nint Id, int Processo, string Titulo);

    /// <summary>Também enchem a tela, mas não são jogo: navegadores, vídeo, apresentação, máquina virtual e onde o Claude roda.
    /// O Linux corta o nome do programa em 15 letras.</summary>
    static readonly string[] NaoSaoJogo =
    [
        "chrome", "chromium", "firefox", "brave", "opera", "vivaldi", "msedge", "epiphany",
        "vlc", "mpv", "totem", "celluloid", "showtime", "spotify", "discord", "obs", "soffice", "evince", "papers", "eog", "loupe",
        "code", "cursor", "windsurf", "codium", "claude", "copilot", "codex", "idea", "gnome-", "ptyxis", "kgx", "konsole", "plasma", "xfce", "tilix", "kitty", "alacritty", "xterm",
        "blender", "gimp", "virtualbox", "vmware", "remmina", "zoom", "teams", "slack",
    ];

    /// <summary>Da de trás para a da frente.</summary>
    public static List<Janela> Abertas() =>
        [.. Longos(Raiz, "_NET_CLIENT_LIST_STACKING").Select(id => new Janela((nint)id, (int)Longos((nint)id, "_NET_WM_PID").FirstOrDefault(),
            Encoding.UTF8.GetString(Bytes((nint)id, "_NET_WM_NAME"))))];

    /// <summary>Pede ao sistema para trazer a janela para a frente, como a barra de tarefas pede.</summary>
    public static void Focar(nint janela)
    {
        const int comoBarra = 2;
        Pedir(janela, "_NET_ACTIVE_WINDOW", comoBarra);
    }

    /// <summary>Mostra uma janela nossa sem tirar o teclado do programa em que a pessoa está.</summary>
    public static void SemTomarFoco(Window janela, Action mostrar)
    {
        if (Tela.Servidor == 0 || janela.TryGetPlatformHandle() is not { Handle: var id and not 0 }) { mostrar(); return; }
        const int cardinal = 6, trocar = 0;
        nint nunca = 0;
        XChangeProperty(Tela.Servidor, id, XInternAtom(Tela.Servidor, "_NET_WM_USER_TIME", 0), cardinal, 32, trocar, ref nunca, 1);
        XFlush(Tela.Servidor);
        var antes = Longos(Raiz, "_NET_ACTIVE_WINDOW").FirstOrDefault();
        mostrar();
        if (antes == 0 || antes == id) return;
        // Nem todo sistema atende ao pedido acima. Quem der o foco a ela mesmo assim o recebe de volta.
        int vezes = 0;
        var relogio = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        relogio.Tick += (_, _) =>
        {
            bool tomou = Longos(Raiz, "_NET_ACTIVE_WINDOW").FirstOrDefault() == id;
            if (tomou) Focar((nint)antes);
            if (tomou || ++vezes >= 10) relogio.Stop();
        };
        relogio.Start();
    }

    /// <summary>Mantém uma janela nossa por cima das outras. O sistema esquece isso quando ela se esconde, e o Avalonia só pede uma vez.</summary>
    public static void Firmar(Window janela)
    {
        if (!janela.IsVisible || janela.WindowState == WindowState.Minimized || janela.TryGetPlatformHandle() is not { Handle: var id and not 0 }) return;
        var tem = Longos(id, "_NET_WM_STATE");
        foreach (var jeito in janela.ShowInTaskbar ? new[] { "_NET_WM_STATE_ABOVE" } : ["_NET_WM_STATE_ABOVE", "_NET_WM_STATE_SKIP_TASKBAR"])
        {
            const int por = 1, programaComum = 1;
            var qual = XInternAtom(Tela.Servidor, jeito, 0);
            if (!tem.Contains(qual)) Pedir(id, "_NET_WM_STATE", por, qual, 0, programaComum);
        }
    }

    static void Pedir(nint janela, string assunto, long dado0, long dado1 = 0, long dado2 = 0, long dado3 = 0)
    {
        const int mensagem = 33, paraOSistema = 0x180000; // SubstructureRedirect e SubstructureNotify
        var recado = new Recado
        {
            Tipo = mensagem, Janela = janela, Assunto = XInternAtom(Tela.Servidor, assunto, 0), Formato = 32,
            Dado0 = dado0, Dado1 = dado1, Dado2 = dado2, Dado3 = dado3,
        };
        XSendEvent(Tela.Servidor, Raiz, 0, paraOSistema, ref recado);
        XFlush(Tela.Servidor);
    }

    public static bool JogoNaFrente()
    {
        if (Longos(Raiz, "_NET_ACTIVE_WINDOW").FirstOrDefault() is not (var frente and not 0)) return false;
        var telaCheia = XInternAtom(Tela.Servidor, "_NET_WM_STATE_FULLSCREEN", 0);
        if (!Longos((nint)frente, "_NET_WM_STATE").Contains(telaCheia)) return false;
        var nome = Processos.Nome((int)Longos((nint)frente, "_NET_WM_PID").FirstOrDefault());
        return !NaoSaoJogo.Any(n => nome.StartsWith(n, StringComparison.OrdinalIgnoreCase));
    }

    static nint Raiz => Tela.Servidor == 0 ? 0 : XDefaultRootWindow(Tela.Servidor);

    /// <summary>O X11 entrega os números de 32 bits em campos do tamanho de um long.</summary>
    static long[] Longos(nint janela, string qual) => MemoryMarshal.Cast<byte, long>(Bytes(janela, qual)).ToArray();

    static byte[] Bytes(nint janela, string qual)
    {
        const int maximo = 4096;
        if (janela == 0) return [];
        // Se a janela acabou de fechar, vem um erro, que o Avalonia já trata, e nada para ler.
        if (XGetWindowProperty(Tela.Servidor, janela, XInternAtom(Tela.Servidor, qual, 0), 0, maximo, 0, 0, out _, out var formato, out var quantos, out _, out var dados) != 0
            || dados == 0) return [];
        try
        {
            var lido = new byte[(int)quantos * (formato == 32 ? sizeof(long) : formato / 8)];
            Marshal.Copy(dados, lido, 0, lido.Length);
            return lido;
        }
        finally { XFree(dados); }
    }

    /// <summary>O XClientMessageEvent. O espaço no fim completa o tamanho do XEvent.</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct Recado
    {
        public int Tipo;
        public nint Serie;
        public int Enviado;
        public nint Servidor, Janela, Assunto;
        public int Formato;
        public long Dado0, Dado1, Dado2, Dado3, Dado4;
        long a, b, c, d, e, f, g, h, i, j, k, l;
    }

    [LibraryImport("libX11.so.6")] private static partial nint XDefaultRootWindow(nint servidor);
    [LibraryImport("libX11.so.6", StringMarshalling = StringMarshalling.Utf8)] private static partial nint XInternAtom(nint servidor, string nome, int soSeExistir);
    [LibraryImport("libX11.so.6")] private static partial int XGetWindowProperty(nint servidor, nint janela, nint qual, nint inicio, nint tamanho, int apagar,
        nint tipo, out nint veioTipo, out int formato, out nint quantos, out nint sobrou, out nint dados);
    [LibraryImport("libX11.so.6")] private static partial int XChangeProperty(nint servidor, nint janela, nint qual, nint tipo, int formato, int modo, ref nint dados, int quantos);
    [LibraryImport("libX11.so.6")] private static partial int XSendEvent(nint servidor, nint janela, int espalhar, nint mascara, ref Recado recado);
    [LibraryImport("libX11.so.6")] private static partial int XFlush(nint servidor);
    [LibraryImport("libX11.so.6")] private static partial int XFree(nint dados);
}
