using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Claudenete;

/// <summary>Um programa com som aberto no Windows e o volume dele agora, de 0 a 1.</summary>
public readonly record struct Som(int Processo, string Programa, bool Tocando, float Volume);

/// <summary>Lê o volume que cada programa está tocando, o mesmo número do misturador do Windows.
/// Não captura nem grava som, e não chega perto do microfone.</summary>
public sealed class Ouvido : IDisposable
{
    readonly IMMDeviceEnumerator aparelhos = (IMMDeviceEnumerator)new MMDeviceEnumerator();
    readonly List<(int Processo, string Programa, IAudioSessionControl2 Sessao)> abertas = [];

    /// <summary>Procura de novo quem está com som aberto, em todas as saídas ligadas. Sem dizer o programa, traz todos.</summary>
    public int Procurar(string? programa = null)
    {
        Soltar();
        if (aparelhos.EnumAudioEndpoints(0, 1, out var saidas) != 0) return 0; // saídas de som, ativas
        saidas.GetCount(out var quantas);
        for (var i = 0; i < quantas; i++)
        {
            if (saidas.Item(i, out var saida) != 0) continue;
            var qual = typeof(IAudioSessionManager2).GUID;
            if (saida.Activate(ref qual, 23, 0, out var objeto) == 0)
            {
                var gerente = (IAudioSessionManager2)objeto;
                var sessoes = 0;
                if (gerente.GetSessionEnumerator(out var lista) == 0) lista.GetCount(out sessoes);
                for (var k = 0; k < sessoes; k++)
                {
                    if (lista.GetSession(k, out var sessao) != 0) continue;
                    sessao.GetProcessId(out var processo);
                    var nome = Nome(processo);
                    if (programa is null || nome == programa) abertas.Add((processo, nome, sessao));
                    else Marshal.ReleaseComObject(sessao);
                }
                if (lista is not null) Marshal.ReleaseComObject(lista);
                Marshal.ReleaseComObject(gerente);
            }
            Marshal.ReleaseComObject(saida);
        }
        Marshal.ReleaseComObject(saidas);
        return abertas.Count;
    }

    /// <summary>O volume de agora dos que o Procurar achou. Quem fechou some da lista.</summary>
    public IEnumerable<Som> Ouvir()
    {
        foreach (var (processo, programa, sessao) in abertas)
        {
            if (sessao.GetState(out var estado) != 0 || estado == 2) continue; // 1: tocando; 2: acabou
            if (((IAudioMeterInformation)sessao).GetPeakValue(out var volume) != 0) continue;
            yield return new(processo, programa, estado == 1, volume);
        }
    }

    static string Nome(int processo)
    {
        try { using var p = Process.GetProcessById(processo); return p.ProcessName; }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return ""; } // já fechou
    }

    void Soltar()
    {
        foreach (var (_, _, sessao) in abertas) Marshal.ReleaseComObject(sessao);
        abertas.Clear();
    }

    public void Dispose()
    {
        Soltar();
        Marshal.ReleaseComObject(aparelhos);
    }
}

// As partes do Windows que dizem o volume. Só o que é usado tem nome certo; o resto guarda o lugar na tabela.
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumerator;

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    [PreserveSig] int EnumAudioEndpoints(int sentido, int estados, out IMMDeviceCollection aparelhos);
}

[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection
{
    [PreserveSig] int GetCount(out int quantos);
    [PreserveSig] int Item(int qual, out IMMDevice aparelho);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    [PreserveSig] int Activate(ref Guid qual, int contexto, nint opcoes, [MarshalAs(UnmanagedType.IUnknown)] out object objeto);
}

[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionManager2
{
    [PreserveSig] int Vago1();
    [PreserveSig] int Vago2();
    [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator lista);
}

[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionEnumerator
{
    [PreserveSig] int GetCount(out int quantas);
    [PreserveSig] int GetSession(int qual, out IAudioSessionControl2 sessao);
}

[ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionControl2
{
    [PreserveSig] int GetState(out int estado);
    [PreserveSig] int Vago1();
    [PreserveSig] int Vago2();
    [PreserveSig] int Vago3();
    [PreserveSig] int Vago4();
    [PreserveSig] int Vago5();
    [PreserveSig] int Vago6();
    [PreserveSig] int Vago7();
    [PreserveSig] int Vago8();
    [PreserveSig] int Vago9();
    [PreserveSig] int Vago10();
    [PreserveSig] int GetProcessId(out int processo);
}

[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioMeterInformation
{
    [PreserveSig] int GetPeakValue(out float volume);
}
