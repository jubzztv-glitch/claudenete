#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false

// Simula dez minutos de piscadas com um relógio de mentira: dotnet run testes/piscada.cs
using Claudenete;

var piscada = new Piscada(new Random(7));
var agora = DateTime.UtcNow;
var comeco = agora;
var (fechadas, ordemCerta, antes, ultima) = (0, true, Olhos.Abertos, agora);
var esperas = new List<double>();
for (; agora < comeco.AddMinutes(10); agora = agora.AddSeconds(1 / 12.0))
{
    var olhos = piscada.Passar(agora);
    if (Math.Abs((int)olhos - (int)antes) > 1) ordemCerta = false;      // nunca pula o meio
    if (antes == olhos && olhos != Olhos.Abertos) ordemCerta = false;   // nunca para no meio
    if (olhos == Olhos.Fechados)
    {
        fechadas++;
        esperas.Add((agora - ultima).TotalSeconds);
        ultima = agora;
    }
    antes = olhos;
}
var duplas = esperas.Count(e => e < 1);
var certo = ordemCerta && fechadas is > 100 and < 200 && duplas > 0 && esperas.Max() < 7;
Console.WriteLine($"{(certo ? "ok   " : "FALHA")} {fechadas} piscadas em 10 minutos, {duplas} duplas, maior espera {esperas.Max():0.0} s");
return certo ? 0 : 1;
