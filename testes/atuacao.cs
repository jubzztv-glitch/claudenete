#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false

// Confere o que ela faz a cada quadro, com um relógio de mentira: dotnet run testes/atuacao.cs
using Claudenete;

var falhas = 0;
var inicio = DateTime.UtcNow;

void Certo(string nome, bool sim, object? achou = null)
{
    if (!sim) falhas++;
    Console.WriteLine($"{(sim ? "ok   " : "FALHA")} {nome}{(achou is null ? "" : $": {achou}")}");
}

List<Cena> Rodar(Atuacao a, double segundos, double desde = 0) =>
    [.. Enumerable.Range(0, (int)(segundos * 12)).Select(k => a.Passar(inicio.AddSeconds(desde + k / 12.0)))];

// O mesmo, dizendo também em que quadros saiu o som do toc-toc.
(List<Cena> Cenas, List<int> Sons) Ouvir(Atuacao a, double segundos)
{
    var sons = new List<int>();
    return ([.. Enumerable.Range(0, (int)(segundos * 12)).Select(k => { var c = a.Passar(inicio.AddSeconds(k / 12.0)); if (a.Bateu) sons.Add(k); return c; })], sons);
}
var batidas = new List<Cena>();

bool EParada(Cena c) => c.Sequencia is "soprar" or "celular" or "bocejar";

var ela = new Atuacao(new Random(7));
ela.Pedir("neutral", true);
var hora = Rodar(ela, 3600);
var comeco = hora.FindIndex(EParada);
Certo("os quadros nunca pulam", hora.Zip(hora.Skip(1)).All(p => p.Second.Quadro % Atuacao.Volta == (p.First.Quadro + 1) % Atuacao.Volta));
Certo("ociosa, espera uns 10 segundos", comeco is >= 8 * 12 and <= 12 * 12, $"{comeco / 12.0:0.0} s");
Certo("sopra a franja duas vezes, inteiras", hora.Skip(comeco).Take(96).Select((c, k) => c.Sequencia == "soprar" && c.Quadro == k % 48).All(sim => sim));
var lendo = hora.Skip(comeco + 96).ToList();
Certo("pega o celular e não larga mais", lendo.All(c => c.Sequencia == "celular") && lendo[0].Quadro == 0 && lendo.Skip(24).All(c => c.Quadro is >= 24 and < 72));
Certo("lendo, só anda para a frente ou recomeça a volta", lendo.Zip(lendo.Skip(1)).All(q => q.Second.Quadro == q.First.Quadro + 1 || (q.First.Quadro, q.Second.Quadro) == (71, 24)));
var voltas = lendo.Skip(24).Chunk(48).ToList();
var risos = voltas.Count(v => v[0].Cara == "celular_riso");
Certo("sorri só em algumas voltas, sem mudar no meio de uma", voltas.All(v => v.All(c => c.Cara == v[0].Cara)) && risos * 1.0 / voltas.Count is > 0.15 and < 0.35, $"{risos} de {voltas.Count}");
foreach (var fase in new[] { 5, 17, 40 })      // o tédio pode começar em qualquer ponto da respiração
{
    ela = new Atuacao(new Random(7));
    ela.Pedir("happy", false);
    Rodar(ela, fase / 12.0);
    ela.Pedir("neutral", true);
    var espera = Rodar(ela, 30, fase / 12.0).FindIndex(EParada) / 12.0;
    Certo($"entediada a partir do quadro {fase}, espera de 8 a 12 segundos", espera is >= 8 and <= 12.1, $"{espera:0.0} s");
}
ela = new Atuacao(new Random(7));
ela.Pedir("neutral", false);
Certo("pisca", Rodar(ela, 60).Any(c => c.Cara == "neutral_fechado"));

// Cortar no meio: entedia de novo e muda de cara alguns quadros depois de a parada começar.
List<Cena> Cortar(string parada, int depois, string cara)
{
    var k = hora.FindIndex(c => c.Sequencia == parada) + depois;
    ela = new Atuacao(new Random(7));
    ela.Pedir("neutral", true);
    Rodar(ela, k / 12.0);
    ela.Pedir(cara, false);
    ela.Pedir(cara, false); // o app pode repetir o pedido: não muda nada
    return Rodar(ela, 60, k / 12.0);
}
var corte = Cortar("soprar", 10, "angry");
Certo("um pedido corta a parada na hora, sem pular quadro", corte[0] is { Sequencia: "parada", Quadro: 10 } && corte[0].Cara.StartsWith("angry"), corte[0]);
foreach (var depois in new[] { 12, 60, 150 })
{
    corte = Cortar("celular", depois, "angry");
    var guarda = corte.TakeWhile(c => c.Sequencia == "celular").ToList();
    Certo($"com o celular na mão há {depois} quadros, guarda e só então reage", guarda.Count == 10 && guarda[0].Quadro == 77 && guarda[^1].Quadro == 86
        && corte[10] is { Sequencia: "parada", Quadro: 39 } && corte.Skip(10).All(c => c.Cara.StartsWith("angry")), corte[10]);
}
Certo("antes de o celular aparecer, corta na hora", Cortar("celular", 5, "angry")[0].Sequencia == "parada");
Certo("chacoalhada, fica tonta na hora", Cortar("celular", 60, "tonta")[0].Sequencia == "tonta");
corte = Cortar("celular", 60, "cochilando");
var fim = corte.TakeWhile(c => c.Sequencia == "celular").ToList();
var bocejo = corte.Skip(fim.Count).TakeWhile(c => c.Sequencia == "bocejar").ToList();
Certo("para cochilar, guarda com calma", fim[^1].Quadro == 95 && fim.Count <= 96, $"{fim.Count / 12.0:0.0} s");
Certo("boceja uma vez, inteiro, e dorme", bocejo.Select(c => c.Quadro).SequenceEqual(Enumerable.Range(0, 48)) && corte.Skip(fim.Count + 48).All(c => c is { Sequencia: "parada", Cara: "cochilando" }));

// A cena toda, com a hora de cochilar que o Humor usa, a partir de qualquer ponto da respiração.
foreach (var fase in new[] { 0, 13, 30, 47 })
{
    ela = new Atuacao(new Random(fase));
    ela.Pedir("happy", false);
    Rodar(ela, fase / 12.0);
    ela.Pedir("neutral", true);
    var cena = Rodar(ela, Humor.AteCochilar.TotalSeconds, fase / 12.0);
    ela.Pedir("cochilando", false);
    cena.AddRange(Rodar(ela, 60, fase / 12.0 + Humor.AteCochilar.TotalSeconds));
    double Dura(string s) => cena.Count(c => c.Sequencia == s) / 12.0;
    var roteiro = string.Join(' ', cena.Select(c => c.Cara == "cochilando" ? "dorme" : c.Sequencia).Aggregate(new List<string>(), (l, s) => { if (l.Count == 0 || l[^1] != s) l.Add(s); return l; }));
    Certo($"o tédio inteiro, começando no quadro {fase}", roteiro == "parada soprar celular bocejar dorme" && Dura("soprar") == 8 && Dura("bocejar") == 4 && Dura("celular") is >= 28 and <= 36,
        $"{roteiro}; celular por {Dura("celular"):0} s; dorme aos {cena.FindIndex(c => c.Cara == "cochilando") / 12.0:0} s");
}

ela.Pedir("neutral", true);
var denovo = Rodar(ela, 40, 1000);
Certo("ociosa de novo, o tédio recomeça do sopro", denovo.First(EParada).Sequencia == "soprar" && denovo[^1].Sequencia == "celular");

foreach (var (cara, sequencia) in new[] { ("tonta", "tonta"), ("cochilando", "parada"), ("happy", "parada"), (Atuacao.Radiante, "parada") })
{
    ela = new Atuacao(new Random(7));
    ela.Pedir(cara, false);
    var cenas = Rodar(ela, 600);
    Certo($"{cara} toca {sequencia}, sem paradas", cenas.Skip(cara == "cochilando" ? 96 : 0).All(c => c.Sequencia == sequencia));
    if (cara == Atuacao.Radiante) Certo("radiante não pisca", cenas.All(c => c.Cara == cara));
    if (cara == "cochilando") Certo("dormindo não pisca", cenas.Skip(96).All(c => c.Cara == cara));
}

// O esforço da fofinha, e as caras que o app pede precisam existir no pacote.
ela = new Atuacao(new Random(7));
ela.Pedir(Atuacao.Concentrada, false);
var trabalho = new List<Cena>();
for (var k = 0; k < 600; k++)
{
    trabalho.AddRange(Rodar(ela, 1, k));
    ela.Pedir(Atuacao.Concentrada, false); // cada ferramenta que o Claude usa repete o pedido
}
var tensos = trabalho.Count(c => c.Sequencia == "esforco") * 1.0 / trabalho.Count(c => c.Sequencia != "cafe");
Certo("fora do café, reveza entre digitar solta e se esforçar", tensos is > 0.5 and < 0.9, $"{tensos:P0}");
Certo("o esforço e o café entram e saem sem pular quadro", trabalho.Zip(trabalho.Skip(1)).All(p => p.First.Sequencia != p.Second.Sequencia
    ? p.Second.Quadro == 0 && p.First.Quadro % 48 == 47 && (p.First.Sequencia == "notebook" || p.First.Quadro == 95)
    : p.Second.Quadro == p.First.Quadro + 1 || (p.First.Sequencia, p.First.Quadro, p.Second.Quadro) is ("esforco", 71, 24) or ("notebook", 47, 0)));
Certo("torce a boca só no esforço, e sempre passando pelo meio do caminho", trabalho.Zip(trabalho.Skip(1)).All(p => p.Second.Cara.Contains("_torce") ? p.Second.Sequencia == "esforco" && (p.First.Cara.Contains("_torce") || p.First.Cara.Contains("_puxa")) : true));
Certo("pisca com a boca torta", trabalho.Any(c => c.Cara == "concentrada_torce_fechado"));
foreach (var (cara, ociosa) in new[] { ("happy", false), ("question", false), ("tonta", false), ("neutral", true) })
{
    ela = new Atuacao(new Random(7));
    ela.Pedir(Atuacao.Concentrada, false);
    var antes = Rodar(ela, 4)[^1];
    ela.Pedir(cara, ociosa);
    var depois = Rodar(ela, 1, 4)[0];
    Certo($"no meio do esforço, muda para {cara} na hora", antes.Sequencia == "esforco" && depois.Sequencia != "esforco" && depois.Cara.StartsWith(cara), depois);
}

// O café, nas duas.
var turnos = new List<(string Nome, List<Cena> Cenas)>();
foreach (var nome in new[] { "Padrão", "Putassa", "Fofinha" })
{
    var cara = Personalidade.De(nome).Cara(Momento.Trabalhando);
    ela = new Atuacao(new Random(11));
    ela.Pedir(cara, false);
    var turno = Rodar(ela, 3600);
    turnos.Add((nome, turno));
    var goles = turno.Select((c, k) => (c, k)).Where(p => p.c is { Sequencia: "cafe", Quadro: 0 }).Select(p => p.k / 12.0).ToList();
    var entre = goles.Zip(goles.Skip(1), (a, b) => b - a).ToList();
    Certo($"{nome}: primeiro café com uns 30 segundos de trabalho", goles[0] is >= 30 and <= 36, $"{goles[0]:0} s");
    Certo($"{nome}: depois, um a cada 30 e poucos segundos", entre.All(s => s is >= 30 and <= 36), $"{goles.Count} por hora, de {entre.Min():0} a {entre.Max():0} s");
    Certo($"{nome}: toma inteiro", turno.Count(c => c.Sequencia == "cafe" && c.Quadro == 95) >= goles.Count - 1 && turno.Count(c => c.Sequencia == "cafe") >= (goles.Count - 1) * 96);
    Certo($"{nome}: a cara é a dela", turno.Where(c => c is { Sequencia: "cafe", Quadro: 60 }).All(c => c.Cara == (nome == "Putassa" ? "celular_riso" : "cafe_feliz")));

    ela = new Atuacao(new Random(11));
    ela.Pedir(cara, false);
    Rodar(ela, goles[0] + 2);
    ela.Pedir("question", false);
    Certo($"{nome}: uma pergunta corta o café na hora", Rodar(ela, 1, 100).All(c => c.Sequencia == "parada" && c.Cara.StartsWith("question")));
    ela.Pedir(cara, false);
    var volta = Rodar(ela, 60, 101).FindIndex(c => c.Sequencia == "cafe") / 12.0;
    Certo($"{nome}: sem o gole, tenta de novo logo", volta is >= 7 and <= 25, $"{volta:0} s");
}
ela = new Atuacao(new Random(11));
var picado = new List<Cena>();
for (var k = 0; k < 12; k++) // tarefas de 5 segundos, com 5 de descanso
{
    ela.Pedir("think", false);
    picado.AddRange(Rodar(ela, 5, k * 10));
    ela.Pedir("happy", false);
    Rodar(ela, 5, k * 10 + 5);
}
Certo("tarefas curtas também somam até o café", picado.Any(c => c.Sequencia == "cafe"));
Certo("a padrão usa as caras da fofinha", Enum.GetValues<Momento>().All(m => Personalidade.De("Padrão").Cara(m) == Personalidade.De("Fofinha").Cara(m)) && Personalidade.De("Padrão").CaraDoChacoalho == Personalidade.De("Fofinha").CaraDoChacoalho);
foreach (var nome in new[] { "Putassa", "Putasso" })
{
    ela = new Atuacao(new Random(7));
    ela.Pedir("neutral", true);
    Rodar(ela, 2);
    ela.Pedir(Personalidade.De(nome).CaraDoChacoalho, false);
    Certo($"{nome}, chacoalhado, fica com raiva e não tonto", Rodar(ela, 3, 2).All(c => c.Sequencia == "parada" && c.Cara.StartsWith("angry")));
}
Certo("só a padrão não muda o jeito do Claude", Personalidade.Todas.Where(p => p.Jeito is null).Select(p => p.Nome).SequenceEqual(["Padrão"]));
Certo("quem abre pela primeira vez recebe a padrão", Personalidade.De("").Nome == "Padrão");
Certo("a putassa não termina radiante", Personalidade.De("Fofinha").Cara(Momento.Terminou) == Atuacao.Radiante && Personalidade.De("Putassa").Cara(Momento.Terminou) == "happy");
Certo("a putassa não se esforça assim", Personalidade.De("Fofinha").Cara(Momento.Trabalhando) == Atuacao.Concentrada && Personalidade.De("Putassa").Cara(Momento.Trabalhando) == "think");

// O toc-toc.
foreach (var (cara, ociosa) in new[] { (Atuacao.Radiante, false), ("question", false), ("sad", false), ("neutral", true) })
{
    ela = new Atuacao(new Random(7));
    ela.Pedir(Atuacao.Concentrada, false);
    Rodar(ela, 5.5);
    ela.Pedir(cara, ociosa);
    ela.Bater();
    var (batendo, sons) = Ouvir(ela, 4);
    batidas.AddRange(batendo);
    Certo($"bate na hora, inteira, com a cara {cara}", batendo.Select((c, k) => c.Sequencia == "toctoc" && c.Quadro == k && c.Cara.StartsWith(cara)).All(sim => sim));
    Certo($"o som sai uma vez, na batida ({cara})", sons.SequenceEqual([Atuacao.Batida]), string.Join(' ', sons));
    var (solta, _) = Ouvir(ela, 1);
    Certo("depois volta à pose parada, sem salto", solta[0] is { Sequencia: "parada", Quadro: 0 }, solta[0]);
}
ela = new Atuacao(new Random(7));
ela.Pedir("neutral", true);
Rodar(ela, 30);
ela.Bater();
var (guardando, tardio) = Ouvir(ela, 3);
var bateu = guardando.FindIndex(c => c.Sequencia == "toctoc");
Certo("com o celular na mão, guarda antes de bater", guardando[0].Sequencia == "celular" && bateu is > 6 and <= 13 && tardio.SequenceEqual([bateu + Atuacao.Batida]), $"{bateu / 12.0:0.0} s");
foreach (var cara in new[] { "tonta", Atuacao.Concentrada })
{
    ela = new Atuacao(new Random(7));
    ela.Pedir(Atuacao.Radiante, false);
    ela.Bater();
    Ouvir(ela, 0.25);
    ela.Pedir(cara, false);
    var (cortado, som) = Ouvir(ela, 2);
    Certo($"cortado pela {cara} antes da batida, o som sai na hora", som.SequenceEqual([0]) && cortado.All(c => c.Sequencia != "toctoc"));
}
ela = new Atuacao(new Random(7));
ela.Pedir("tonta", false);
ela.Bater();
var (rodando, zonzo) = Ouvir(ela, 2);
Certo("chacoalhada, só o som", zonzo.SequenceEqual([0]) && rodando.All(c => c.Sequencia == "tonta"));

var nei = Catalogo.Obter(Catalogo.Nei);
var ele = new Atuacao { Personagem = nei };
ele.Pedir("neutral", true);
var tedio = Rodar(ele, 24);
Certo("coça, cruza os braços e pega o celular", tedio.Skip(96).Take(144).Select((c, k) =>
    c.Sequencia == (k < 48 ? "cocar" : k < 96 ? "bracos" : "celular") && c.Quadro == k % 48).All(sim => sim));
ele = new Atuacao { Personagem = nei };
ele.Pedir("neutral", true);
Rodar(ele, 9);
ele.Personagem = Catalogo.Todos[0];
Certo("troca no meio da coçada", ele.Passar(inicio) is { Sequencia: "parada", Quadro: 12 });

Atuacao Dormir(int quadros)
{
    var a = new Atuacao { Personagem = nei };
    a.Pedir("cochilando", false);
    Rodar(a, quadros / 12d);
    return a;
}
ele = Dormir(0);
var noite = Rodar(ele, 15);
Certo("boceja, deita e dorme sem pular quadro", noite.Select((c, k) =>
    c.Quadro == k % 48 && (k < 48 ? c.Sequencia == "bocejar" :
        c.Cara == "cochilando" && c.Sequencia == (k < 60 ? "adormecer" : "dormindo"))).All(sim => sim));
foreach (int n in new[] { 0, 4, 7, 11, 32, 93 })
{
    ele = Dormir(49 + n);
    ele.Pedir("think", false);
    var volta = Rodar(ele, 1);
    int ultimo = Math.Min(n, 11), duracao = ultimo / 2 + 1;
    Certo($"levanta a partir de {n} e trabalha", volta.Take(duracao).Select((c, k) =>
        c == new Cena("adormecer", ultimo - 2*k, "cochilando")).All(sim => sim)
        && volta[duracao] == new Cena("notebook", (49 + n + duracao) % 48, "think"));
}
ele = Dormir(72);
ele.Bater();
var (toques, somSono) = Ouvir(ele, 9);
Certo("levanta, bate uma vez e volta a dormir", toques.Take(6).Select(c => c.Quadro).SequenceEqual([11,9,7,5,3,1])
    && toques.Skip(6).Take(48).Select((c,k) => c.Sequencia == "toctoc" && c.Quadro == k).All(sim => sim)
    && somSono.SequenceEqual([6 + Atuacao.Batida]) && toques[54] == new Cena("adormecer",0,"cochilando"));
ele = Dormir(72);
ele.Pedir("happy", false);
Rodar(ele, 0.25);
ele.Pedir("cochilando", false);
var recaida = Rodar(ele, 3);
Certo("termina de levantar e deita sem bocejar", recaida.Take(3).Select(c => c.Quadro).SequenceEqual([5,3,1])
    && recaida[3] == new Cena("parada",30,"cochilando") && recaida[21] == new Cena("adormecer",0,"cochilando"));
ele = Dormir(72);
ele.Pedir("tonta", false);
Certo("chacoalho dormindo corta na hora", ele.Passar(inicio) == new Cena("tonta",24,"tonta"));
ele = Dormir(72);
ele.Bater();
ele.Pedir("tonta", false);
var (tonto, aviso) = Ouvir(ele, 1);
Certo("chacoalho corta o sono sem perder o som", tonto[0] == new Cena("tonta",24,"tonta") && aviso.SequenceEqual([0]));
ele = Dormir(72);
ele.Personagem = Catalogo.Todos[0];
Certo("trocar dormindo mantém o cochilo sentado", ele.Passar(inicio) == new Cena("parada",24,"cochilando"));

using (var pacote = new Pacote("personagem/pronto/busto.zip"))
{
    var faltam = trabalho.Concat(turnos.SelectMany(t => t.Cenas)).Concat(batidas).Append(new("parada", 0, Atuacao.Radiante)).SelectMany(c => new[] { $"caras/{c.Cara}", $"{c.Sequencia}/liso_{c.Quadro:00}" }).Distinct().Where(n => !pacote.Contem(n)).ToList();
    Certo("o pacote tem tudo o que ela pede trabalhando", faltam.Count == 0, faltam.Count == 0 ? null : string.Join(' ', faltam));
}

return falhas;
