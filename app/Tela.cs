using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;
using Retangulo = System.Drawing.Rectangle;

namespace Claudenete;

/// <summary>Posição em pixels de verdade: os monitores podem ter escalas diferentes e o WPF se perde entre eles.</summary>
static partial class Tela
{
    const int SemTamanho = 0x1, SemOrdem = 0x4, SemAtivar = 0x10;
    const int EstiloEstendido = -20, NaoAtiva = 0x08000000;

    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int Esquerda, Topo, Direita, Base; }

    [StructLayout(LayoutKind.Sequential)]
    readonly struct Ponto(int x, int y) { public readonly int X = x, Y = y; }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint janela, out Rect r);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint janela, nint depois, int x, int y, int largura, int altura, uint opcoes);

    [LibraryImport("user32.dll")]
    private static partial nint WindowFromPoint(Ponto ponto);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static partial nint GetWindowLongPtr(nint janela, int indice);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial nint SetWindowLongPtr(nint janela, int indice, nint valor);

    static nint Alca(Window janela) => new WindowInteropHelper(janela).EnsureHandle();

    public static Retangulo Onde(Window janela)
    {
        GetWindowRect(Alca(janela), out var r);
        return Retangulo.FromLTRB(r.Esquerda, r.Topo, r.Direita, r.Base);
    }

    public static void Mover(Window janela, int x, int y) =>
        SetWindowPos(Alca(janela), 0, x, y, 0, 0, SemTamanho | SemOrdem | SemAtivar);

    public static void Ajustar(Window janela, Retangulo r) =>
        SetWindowPos(Alca(janela), 0, r.X, r.Y, r.Width, r.Height, SemOrdem | SemAtivar);

    public static bool CursorSobre(Window janela)
    {
        var alca = new WindowInteropHelper(janela).Handle;
        var cursor = Forms.Cursor.Position;
        return alca != 0 && WindowFromPoint(new(cursor.X, cursor.Y)) == alca;
    }

    /// <summary>A janela nunca rouba o foco, nem com clique: o jogo segue na frente.</summary>
    public static void NuncaAtivar(Window janela) =>
        SetWindowLongPtr(Alca(janela), EstiloEstendido, GetWindowLongPtr(Alca(janela), EstiloEstendido) | NaoAtiva);

    /// <summary>O 2º monitor, ou o único que houver.</summary>
    public static Retangulo AreaPreferida() =>
        (Forms.Screen.AllScreens.FirstOrDefault(t => !t.Primary) ?? Forms.Screen.PrimaryScreen!).WorkingArea;

    public static Retangulo AreaDe(Retangulo r) => Forms.Screen.FromRectangle(r).WorkingArea;

    internal static Retangulo AoLado(Retangulo avatar, Retangulo area, int largura, int altura, int folga)
    {
        largura = Math.Min(largura, area.Width);
        altura = Math.Min(altura, area.Height);
        int direita = area.Right - avatar.Right, esquerda = avatar.Left - area.Left;
        // Se nenhum lado comporta a janela, cobrir o mínimo possível do personagem.
        bool usarDireita = direita >= largura || (esquerda < largura && direita >= esquerda);
        int x = usarDireita ? avatar.Right + folga : avatar.Left - largura - folga;
        int y = avatar.Top + (avatar.Height - altura) / 2;
        return new(Math.Clamp(x, area.Left, area.Right - largura),
                   Math.Clamp(y, area.Top, area.Bottom - altura), largura, altura);
    }

    public static bool Visivel(Retangulo r) => Forms.Screen.AllScreens.Any(t =>
    {
        var parte = Retangulo.Intersect(t.WorkingArea, r);
        return parte.Width >= r.Width / 4 && parte.Height >= r.Height / 4;
    });
}
