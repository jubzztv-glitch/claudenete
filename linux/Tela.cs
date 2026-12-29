using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;

namespace Claudenete;

/// <summary>Posições em pixels de verdade, porque os monitores podem ter escalas diferentes.</summary>
static partial class Tela
{
    public static PixelRect Onde(Window janela) =>
        new(janela.Position, PixelSize.FromSize(janela.ClientSize, janela.RenderScaling));

    /// <summary>O 2º monitor, ou o único que houver.</summary>
    public static PixelRect AreaPreferida(Window janela)
    {
        var todas = janela.Screens.All;
        return (todas.FirstOrDefault(t => !t.IsPrimary) ?? todas.FirstOrDefault())?.WorkingArea ?? new PixelRect(0, 0, 1280, 720);
    }

    public static PixelRect AreaDe(Window janela, PixelRect r) =>
        janela.Screens.ScreenFromBounds(r)?.WorkingArea ?? AreaPreferida(janela);

    public static bool Visivel(Window janela, PixelRect r) => janela.Screens.All.Any(t =>
    {
        var parte = t.WorkingArea.Intersect(r);
        return parte.Width >= r.Width / 4 && parte.Height >= r.Height / 4;
    });

    /// <summary>A conversa com o X11, à parte da que o Avalonia mantém. Zero se não houver.</summary>
    public static readonly nint Servidor = OperatingSystem.IsLinux() ? XOpenDisplay(null) : 0;

    /// <summary>Onde está o mouse na tela. O da janela não serve para arrastar: ela anda junto com ele.</summary>
    public static PixelPoint Mouse()
    {
        if (Servidor == 0) return default;
        XQueryPointer(Servidor, XDefaultRootWindow(Servidor), out _, out _, out var x, out var y, out _, out _, out _);
        return new(x, y);
    }

    [LibraryImport("libX11.so.6", StringMarshalling = StringMarshalling.Utf8)] private static partial nint XOpenDisplay(string? qual);
    [LibraryImport("libX11.so.6")] private static partial nint XDefaultRootWindow(nint servidor);
    [LibraryImport("libX11.so.6")] private static partial int XQueryPointer(nint servidor, nint janela, out nint raiz, out nint filha,
        out int x, out int y, out int dentroX, out int dentroY, out uint botoes);
}
