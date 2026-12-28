#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false

// Confere o que conta como chacoalhar, com mouse e relógio de mentira: dotnet run testes/chacoalho.cs
using Claudenete;

var falhas = 0;

// Vai de ponta em ponta em passos pequenos, como o mouse de verdade.
void Caso(string nome, bool esperado, double segundosPorPonta, params (int x, int y)[] pontas)
{
    const int passos = 10;
    var chacoalho = new Chacoalho();
    var agora = DateTime.UtcNow;
    var sentiu = false;
    chacoalho.Pegar(pontas[0].x, pontas[0].y);
    for (var i = 1; i < pontas.Length; i++)
        for (var p = 1; p <= passos; p++)
        {
            agora = agora.AddSeconds(segundosPorPonta / passos);
            var (de, ate) = (pontas[i - 1], pontas[i]);
            sentiu |= chacoalho.Mover(de.x + (ate.x - de.x) * p / passos, de.y + (ate.y - de.y) * p / passos, agora);
        }
    if (sentiu != esperado) falhas++;
    Console.WriteLine($"{(sentiu == esperado ? "ok   " : "FALHA")} {nome}: {(sentiu ? "chacoalhou" : "nada")}");
}

(int, int)[] lados = [(0, 0), (150, 0), (0, 0), (150, 0), (0, 0), (150, 0)];

Caso("de um lado para o outro", true, 0.15, lados);
Caso("para cima e para baixo", true, 0.15, (0, 0), (0, 150), (0, 0), (0, 150), (0, 0), (0, 150));
Caso("na diagonal, em outro monitor", true, 0.15, (-900, 0), (-800, 100), (-900, 0), (-800, 100), (-900, 0), (-800, 100));
Caso("devagar", false, 0.8, lados);
Caso("arrastar reto", false, 0.2, (0, 0), (1500, 300));
Caso("arrastar e corrigir", false, 0.2, (0, 0), (800, 0), (700, 0), (760, 0));
Caso("tremidinha da mão", false, 0.05, (0, 0), (15, 0), (0, 0), (15, 0), (0, 0), (15, 0), (0, 0));

return falhas;
