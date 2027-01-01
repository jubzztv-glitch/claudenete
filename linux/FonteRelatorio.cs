using Avalonia.Platform;
using PdfSharp.Fonts;

namespace Claudenete;

// A mesma fonte embutida da Central, mesmo sem fontes instaladas no sistema.
internal sealed class FonteRelatorio : IFontResolver
{
    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(isBold ? "Inter-Bold" : "Inter-Regular");

    public byte[] GetFont(string faceName)
    {
        using var fonte = AssetLoader.Open(new Uri($"avares://Avalonia.Fonts.Inter/Assets/{faceName}.ttf"));
        using var memoria = new MemoryStream();
        fonte.CopyTo(memoria);
        return memoria.ToArray();
    }
}
