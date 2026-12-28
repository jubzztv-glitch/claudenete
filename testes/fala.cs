#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false

// Confere a boca seguindo a voz: dotnet run testes/fala.cs
using Claudenete;

var falhas = 0;
void Certo(string nome, bool sim, object? achou = null)
{
    if (!sim) falhas++;
    Console.WriteLine($"{(sim ? "ok   " : "FALHA")} {nome}{(achou is null ? "" : $": {achou}")}");
}
List<int?> Falar(Fala fala, IEnumerable<int> volumes, float vezes = 1) => [.. volumes.Select(v => fala.Passar(v / 100f * vezes))];

// Volume por quadro, em centésimos, medido numa chamada de verdade em 28/12/2026.
int[] voz = [38, 38, 34, 18, 2, 9, 62, 62, 32, 32, 26, 25, 51, 51, 37, 30, 25, 49, 49, 45, 34, 29, 33, 38, 38, 16, 16, 34, 34, 31, 8, 47, 56, 56, 26, 11, 6, 6, 4,
    0, 0, 0, 0, 0, 0, 31, 31, 41, 45, 45, 44, 18, 21, 21, 24, 24, 24, 38, 38, 37, 14, 26, 26, 23, 23, 27, 27, 26, 17, 10, 6, 1, 17, 17, 18, 20, 22, 22, 14, 31, 34,
    34, 15, 15, 10, 14, 16, 16, 14, 14, 7, 1, 0, 0, 0, 0, 6, 23, 43, 52, 52, 37, 37, 36, 32, 22, 22, 18, 20, 20, 19, 19, 15, 15, 13, 3, 12, 12, 16, 16, 14, 19, 19];
var bocas = Falar(new(), voz);
Console.WriteLine(string.Concat(bocas.Select(b => b?.ToString() ?? "-")));
var parte = Enumerable.Range(0, Fala.Aberturas).Select(k => bocas.Count(b => b == k) * 1.0 / bocas.Count).ToArray();
Certo("usa todas as aberturas, nenhuma demais", parte.All(p => p is > 0.04 and < 0.6), string.Join(' ', parte.Select(p => $"{p:P0}")));
Certo("fecha nas pausas", Enumerable.Range(39, 6).All(k => bocas[k] is 0 or null));
Certo("não fica travada", !Enumerable.Range(0, bocas.Count - 3).Any(k => bocas[k] > 0 && bocas.Skip(k).Take(4).Distinct().Count() == 1));
Certo("em silêncio, vale a boca da cara", Falar(new(), new int[100]).All(b => b is null));
var depois = Falar(new(), voz.Concat(new int[20]));
Certo("para de falar, solta a boca em menos de um segundo", depois.Skip(voz.Length + 8).All(b => b is null) && depois[voz.Length + 2] == 0);
var baixa = Falar(new(), Enumerable.Repeat(voz, 8).SelectMany(v => v), 0.2f).Skip(voz.Length * 7).ToList();
Certo("com o volume baixo, ainda abre bem", baixa.Any(b => b == 3) && baixa.Any(b => b == 1));
using (var pacote = System.IO.Compression.ZipFile.OpenRead("personagem/pronto/busto.zip"))
    Certo("as bocas estão no pacote", Enumerable.Range(0, Fala.Aberturas).All(k => pacote.GetEntry($"caras/fala_{k}") is not null));

return falhas;
