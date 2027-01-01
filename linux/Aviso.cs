using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Platform;

namespace Claudenete;

/// <summary>O som do aviso, tocado pelo programa de som que o sistema tiver. As opções são geradas por sons/fazer.py.</summary>
public class Aviso
{
    public const string Padrao = "Madeira";
    /// <summary>Neste ela também bate na tela, e o som sai na batida.</summary>
    public const string TocToc = "Toc-toc";
    public const int VolumePadrao = 50; // o som como foi gerado; em 100 fica 4 vezes mais forte, ainda sem estourar
    public static readonly string[] Nomes = Catalogo.Todos.SelectMany(a => a.Sons).Distinct().ToArray();

    const int CabecalhoWav = 44;
    /// <summary>Do mais comum no Ubuntu para o menos. O aplay vai direto na placa, então fica por último.</summary>
    static readonly string[] Tocadores = ["paplay", "pw-play", "aplay"];

    string pronto = "";

    internal void TocarSino(int volume) => Notificar("sino", volume);
    internal void TocarDaily(int volume) => Notificar("daily", volume);
    internal void TocarLembrete(int volume) => Notificar("lembrete", volume);

    void Notificar(string nome, int volume)
    {
        Carregar(nome, volume, nome + ".wav");
        Tocar();
    }

    /// <summary>Devolve o som que ficou valendo: o padrão, se o nome não existir.</summary>
    public string Escolher(string nome, int volume)
    {
        if (!Nomes.Contains(nome)) nome = Padrao;
        Carregar(nome, volume, "aviso.wav");
        return nome;
    }

    void Carregar(string nome, int volume, string destino)
    {
        pronto = Path.Combine(Config.Pasta, destino);
        var recurso = new Uri($"avares://Claudenete/sons/{nome.ToLowerInvariant()}.wav");
        using var arquivo = AssetLoader.Open(recurso);
        using var memoria = new MemoryStream();
        arquivo.CopyTo(memoria);
        var wav = memoria.ToArray();
        var ganho = Math.Pow((double)volume / VolumePadrao, 2);
        foreach (ref var amostra in MemoryMarshal.Cast<byte, short>(wav.AsSpan(CabecalhoWav)))
            amostra = (short)Math.Clamp(amostra * ganho, short.MinValue, short.MaxValue);
        try
        {
            Directory.CreateDirectory(Config.Pasta);
            File.WriteAllBytes(pronto, wav);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // fica sem som, ou com o anterior
    }

    public void Tocar()
    {
        if (Tocadores.Select(Programas.Achar).FirstOrDefault(t => t is not null) is not { } tocador) return;
        try { Process.Start(new ProcessStartInfo(tocador, [pronto]) { RedirectStandardError = true })?.Dispose(); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException) { }
    }
}
