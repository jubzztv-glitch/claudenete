#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property UseWPF=true
#:property PublishAot=false

// dotnet run -c Release testes/blocos.cs -- <pasta original> <pasta nova>
// Cada pacote antigo é uma referência independente: confere até os bytes invisíveis.
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using Claudenete;

if (args.Length != 2) throw new ArgumentException("Informe as pastas original e nova.");
using var original = ZipFile.OpenRead(Path.Combine(args[0], "busto.zip"));
bool comFigurino = File.Exists(Path.Combine(args[0], "figurino.zip"));
var fichas = original.Entries.Where(e => e.Name == "sequencia.json").ToDictionary(
    e => e.FullName.Split('/')[0], e =>
    {
        using var s = e.Open();
        return JsonSerializer.Deserialize<JsonElement>(s);
    });
foreach (string nome in comFigurino ? new[] { "busto.zip", "figurino.zip" } : new[] { "busto.zip" })
{
    using var antes = ZipFile.OpenRead(Path.Combine(args[0], nome));
    using var depois = new Pacote(Path.Combine(args[1], nome));
    var a = new byte[antes.Entries.Max(e => e.Length)];
    var b = new byte[a.Length];
    // A primeira referência também incluía máscaras de roupas retiradas da beta.
    var mantidas = antes.Entries.Where(e => !e.FullName.StartsWith("roupas/")).ToArray();
    foreach (var entrada in mantidas)
    {
        var chave = entrada.FullName;
        var tamanho = (int)entrada.Length;
        using var fluxo = entrada.Open();
        fluxo.ReadExactly(a.AsSpan(0, tamanho));
        int largura = 1;
        if (chave.Contains("/tapado_") || chave.Contains("/liso_"))
        {
            var ficha = fichas[chave.Split('/')[^2]];
            var rosto = ficha.GetProperty("rosto");
            largura = chave.Contains("/tapado_") ? rosto[2].GetInt32() - rosto[0].GetInt32() : ficha.GetProperty("largura").GetInt32();
        }
        depois.Ler(chave, b.AsSpan(0, tamanho), largura);
        if (!a.AsSpan(0, tamanho).SequenceEqual(b.AsSpan(0, tamanho))) throw new Exception(chave);
    }
    Console.WriteLine($"{nome}: {mantidas.Length} entradas idênticas.");
}

var linha = new Thread(() =>
{
    var cenas = fichas.SelectMany(f => Enumerable.Range(0, f.Value.GetProperty("sobe").GetArrayLength())
        .Select(k => new Cena(f.Key, k, "neutral"))).ToArray();
    var processo = Process.GetCurrentProcess();
    var roupas = new List<AparenciaAvatar> { new() };
    if (comFigurino) roupas.Add(new("coques", "trico", "ameixa", "vinho"));
    foreach (var roupa in roupas)
    foreach (var pasta in args)
    {
        using var busto = new Busto(Path.Combine(pasta, "busto.zip")) { Aparencia = roupa };
        foreach (var cena in cenas.Take(48)) busto.Desenhar(cena);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        var tempos = new double[cenas.Length];
        var cpu = processo.TotalProcessorTime;
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < cenas.Length; i++)
        {
            long inicio = Stopwatch.GetTimestamp();
            busto.Desenhar(cenas[i]);
            tempos[i] = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
        }
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        cpu = processo.TotalProcessorTime - cpu;
        if (busto.TemFigurino != comFigurino) throw new Exception("Figurino inesperado ou ausente");
        Array.Sort(tempos);
        Console.WriteLine($"{pasta} {roupa.Cabelo} ({tempos.Length} quadros): CPU {cpu.TotalMilliseconds / tempos.Length:F2} ms/q, média {tempos.Average():F2} ms, p95 {tempos[(int)(tempos.Length*.95)]:F2} ms, máximo {tempos[^1]:F2} ms, alocados {bytes / tempos.Length} B/q");
    }
});
linha.SetApartmentState(ApartmentState.STA);
linha.Start();
linha.Join();
