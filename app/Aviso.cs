using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;

namespace Claudenete;

/// <summary>O som do aviso. As opções são geradas por sons/fazer.py.</summary>
public class Aviso
{
    public const string Padrao = "Madeira";
    /// <summary>Neste ela também bate na tela, e o som sai na batida.</summary>
    public const string TocToc = "Toc-toc";
    public const int VolumePadrao = 50; // o som como foi gerado; em 100 fica 4 vezes mais forte, ainda sem estourar
    public static readonly string[] Nomes = Catalogo.Todos.SelectMany(a => a.Sons).Distinct().ToArray();

    const int CabecalhoWav = 44;

    SoundPlayer? som;

    /// <summary>Devolve o som que ficou valendo: o padrão, se o nome não existir.</summary>
    public string Escolher(string nome, int volume)
    {
        if (!Nomes.Contains(nome)) nome = Padrao;
        Carregar(nome, volume);
        return nome;
    }

    internal void TocarLembrete(int volume)
    {
        Carregar("lembrete", volume);
        Tocar();
    }

    internal void TocarDaily(int volume)
    {
        Carregar("daily", volume);
        Tocar();
    }

    internal void TocarSino(int volume)
    {
        Carregar("sino", volume);
        Tocar();
    }

    void Carregar(string nome, int volume)
    {
        using var arquivo = Application.GetResourceStream(
            new Uri($"pack://application:,,,/Claudenete;component/sons/{nome.ToLowerInvariant()}.wav")).Stream;
        using var memoria = new MemoryStream();
        arquivo.CopyTo(memoria);
        var wav = memoria.ToArray();

        // O SoundPlayer não tem volume, então ele é aplicado no próprio som.
        var ganho = Math.Pow((double)volume / VolumePadrao, 2);
        foreach (ref var amostra in MemoryMarshal.Cast<byte, short>(wav.AsSpan(CabecalhoWav)))
            amostra = (short)Math.Clamp(amostra * ganho, short.MinValue, short.MaxValue);

        som?.Stop(); // o Windows toca direto da memória do som antigo
        som?.Dispose();
        som = new SoundPlayer(new MemoryStream(wav));
        som.Load();
    }

    public void Tocar() => som?.Play();
}
