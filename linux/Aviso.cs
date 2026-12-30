using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Platform;

namespace Claudenete;

/// <summary>O som do aviso, tocado pelo programa de som que o sistema tiver. As opções são geradas por sons/fazer.py.</summary>
public class Aviso
{
    public const string Padrao = "Madeira";
    public const string TocToc = "Toc-toc";
    /// <summary>O au-au da Kyra, feito por personagem/cachorra/latido.py: um latido em cada batida.</summary>
    public const string Latido = "Latido";
    public const int VolumePadrao = 50; // o som como foi gerado; em 100 fica 4 vezes mais forte, ainda sem estourar
    public static readonly string[] Nomes = ["Gota", Padrao, "Vidro", "Sopro", "Toque", "Robozinha", TocToc, Latido];
    /// <summary>Nestes ela bate na tela, e o som sai na batida.</summary>
    public static bool Bate(string nome) => nome is TocToc or Latido;

    const int CabecalhoWav = 44;
    /// <summary>Do mais comum no Ubuntu para o menos. O aplay vai direto na placa, então fica por último.</summary>
    static readonly string[] Tocadores = ["paplay", "pw-play", "aplay"];

    static readonly string Pronto = Path.Combine(Config.Pasta, "aviso.wav");

    /// <summary>Devolve o som que ficou valendo: o padrão, se o nome não existir.</summary>
    public string Escolher(string nome, int volume)
    {
        if (!Nomes.Contains(nome)) nome = Padrao;
        using var arquivo = AssetLoader.Open(new Uri($"avares://Claudenete/sons/{nome.ToLowerInvariant()}.wav"));
        using var memoria = new MemoryStream();
        arquivo.CopyTo(memoria);
        var wav = memoria.ToArray();
        var ganho = Math.Pow((double)volume / VolumePadrao, 2);
        foreach (ref var amostra in MemoryMarshal.Cast<byte, short>(wav.AsSpan(CabecalhoWav)))
            amostra = (short)Math.Clamp(amostra * ganho, short.MinValue, short.MaxValue);
        try
        {
            Directory.CreateDirectory(Config.Pasta);
            File.WriteAllBytes(Pronto, wav);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // fica sem som, ou com o anterior
        return nome;
    }

    public void Tocar()
    {
        if (Tocadores.Select(Programas.Achar).FirstOrDefault(t => t is not null) is not { } tocador) return;
        try { Process.Start(new ProcessStartInfo(tocador, [Pronto]) { RedirectStandardError = true })?.Dispose(); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException) { }
    }
}
