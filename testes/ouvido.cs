#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property UseWPF=true
#:property PublishAot=false

// Mostra o volume de cada programa que está tocando som e guarda os números, sem gravar o som. Na pasta do projeto:
//   dotnet run testes/ouvido.cs -- [segundos] [arquivo.csv] [programa]
// Com um programa (claude), só olha ele, e a conta dos segundos começa quando ele fizer som. Espera até 10 minutos.
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Claudenete;

var segundos = args.Length > 0 ? int.Parse(args[0]) : 20;
using var saida = args.Length > 1 ? new StreamWriter(args[1]) { AutoFlush = true } : null;
saida?.WriteLine("ms,processo,programa,tocando,volume");
var programa = args.Length > 2 ? args[2] : null;
using var ouvido = new Ouvido();
if (programa is not null)
{
    var espera = Stopwatch.StartNew();
    while (ouvido.Procurar(programa) == 0 || !ouvido.Ouvir().Any(s => s.Volume > 0.005f))
    {
        if (espera.Elapsed.TotalMinutes >= 10) { Console.WriteLine($"{programa} não fez som em 10 minutos"); return; }
        Thread.Sleep(250);
    }
    Console.WriteLine($"{programa} fez som às {DateTime.Now:HH:mm:ss}");
}
var inicio = Stopwatch.StartNew();
var procurou = -1000L;
var (maior, leituras, demora) = (new Dictionary<string, float>(), 0, TimeSpan.Zero);
while (inicio.Elapsed.TotalSeconds < segundos)
{
    if (inicio.ElapsedMilliseconds - procurou >= 1000)
    {
        procurou = inicio.ElapsedMilliseconds;
        ouvido.Procurar(programa);
        demora += inicio.Elapsed - TimeSpan.FromMilliseconds(procurou);
    }
    foreach (var som in ouvido.Ouvir())
    {
        var quem = $"{som.Programa} ({som.Processo})";
        if (maior.TryAdd(quem, 0)) Console.WriteLine($"{inicio.Elapsed.TotalSeconds:0.0} s: {quem} abriu som");
        maior[quem] = Math.Max(maior[quem], som.Volume);
        if (som.Tocando) saida?.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{inicio.ElapsedMilliseconds},{som.Processo},{som.Programa},{som.Tocando},{som.Volume:0.0000}"));
    }
    leituras++;
    Thread.Sleep(10);
}
foreach (var (quem, volume) in maior) Console.WriteLine($"{quem}: volume máximo {volume:0.000}");
Console.WriteLine($"{leituras} leituras; procurar levou {demora.TotalMilliseconds / (inicio.Elapsed.TotalSeconds):0.0} ms por segundo");
