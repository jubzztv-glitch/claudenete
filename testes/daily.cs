#:project ../linux/Claudenete.csproj
#:property PublishAot=false

// Confere a daily com conversas e um repositório de mentira, sem chamar o Claude: dotnet run testes/daily.cs
using System.Diagnostics;
using System.Text.Json;
using Claudenete;

var falhas = 0;
void Caso(string nome, bool certo, object? veio = null)
{
    if (!certo) falhas++;
    Console.WriteLine($"{(certo ? "ok   " : "FALHA")} {nome}{(certo ? "" : $": {veio}")}");
}

DateTime Em(int dia, int hora) => new(2026, 12, dia, hora, 0, 0, DateTimeKind.Local);
Conversa C(string titulo, params DateTime[] quando) => new("/p/loja", titulo, [.. quando.Select(q => (q, "pedido " + titulo))]);
string Titulos(Daily d) => string.Join(" | ", d.Conversas.Select(c => c.Titulo));

// 28/12/2026 é segunda.
var d = Daily.Recortar(Em(30, 9), [C("anteontem", Em(28, 10)), C("ontem", Em(29, 23), Em(28, 9)), C("hoje", Em(30, 8))], []);
Caso("só o dia anterior", Titulos(d) == "ontem" && d.Conversas[0].Pedidos.Count == 1, Titulos(d));
Caso("chama de ONTEM", d.Compor(d.Listar()).StartsWith("ONTEM\n\nloja\n• ontem"), d.Compor(d.Listar()));
d = Daily.Recortar(Em(28, 9), [C("quinta", Em(24, 10)), C("sexta", Em(25, 10)), C("domingo", Em(27, 10))], []);
Caso("na segunda, a sexta e o fim de semana", Titulos(d) == "sexta | domingo" && d.Compor(d.Listar()).StartsWith("DESDE SEXTA, 25/12\n"), d.Compor(d.Listar()));
d = Daily.Recortar(Em(30, 9), [C("quarta", Em(23, 10)), C("quinta", Em(24, 10))], []);
Caso("depois de folga, o último dia com algo", Titulos(d) == "quinta" && d.Compor(d.Listar()).StartsWith("QUINTA, 24/12\n"), d.Compor(d.Listar()));
Caso("sem nada, fica vazia", Daily.Recortar(Em(30, 9), [], []).Vazia);
d = Daily.Recortar(Em(30, 9), [C("a", Em(29, 9)), C("b", Em(29, 9)) with { Pasta = "/p/bar" }], []);
var blocos = d.Listar();
Caso("um bloco por projeto, e o HOJE", string.Join('|', blocos.Select(b => b.Titulo)) == "loja|bar|HOJE", string.Join('|', blocos));
Caso("sem mexer, o Claude recebe os pedidos", d.Material(blocos).Contains("pedido a") && !d.Material(blocos).Contains("HOJE"), d.Material(blocos));
blocos = [blocos[0] with { Texto = "• mudei" }, blocos[2] with { Texto = "• deploy" }];
Caso("tirado não vai, e do mudado vai só o texto novo", d.Material(blocos) is var m && m.Contains("mudei") && m.Contains("deploy") && !m.Contains("pedido") && !m.Contains("bar"), d.Material(blocos));
Caso("copia o que ficou", d.Compor(blocos) == "ONTEM\n\nloja\n• mudei\n\nHOJE\n• deploy", d.Compor(blocos));
blocos = d.Separar("ONTEM\n• fiz\n• testei\n\nHOJE\n• seguir");
Caso("texto do Claude vira blocos", blocos is [{ Titulo: "ONTEM", Texto: "• fiz\n• testei" }, { Titulo: "HOJE", Texto: "• seguir" }] && d.Compor(blocos) == "ONTEM\n• fiz\n• testei\n\nHOJE\n• seguir", d.Compor(blocos));
Caso("fora do formato, nada se perde", d.Separar("só isto") is [{ Texto: "só isto" }]);
d = Daily.Recortar(Em(30, 9), [], Enumerable.Range(1, 9).Select(i => new Commit("/p/loja", Em(29, i), $"c{i}")).Append(new("/p/loja", Em(29, 20), "c1")));
Caso("muitos commits viram um resumo, sem repetir", d.Commits.Count == 9 && d.Compor(d.Listar()).Contains("• e mais 3 commits"), d.Compor(d.Listar()));

var config = new Config();
Caso("às 9h chama", Daily.NaHora(config, Em(30, 9)));
Caso("antes, não", !Daily.NaHora(config, Em(30, 8)));
Caso("à noite, não", !Daily.NaHora(config, Em(30, 20)));
Caso("no sábado, não", !Daily.NaHora(config, Em(26, 9)));
Caso("uma vez por dia", !Daily.NaHora(new() { DailyDia = "2026-12-30" }, Em(30, 9)) && Daily.NaHora(new() { DailyDia = "2026-12-29" }, Em(30, 9)));
Caso("desligada, não", !Daily.NaHora(new() { Daily = Daily.Desligada }, Em(30, 9)));

foreach (var (texto, some) in new[] { ("senha: abc123", "abc123"), ("a senha é Xyz9", "Xyz9"), ("Authorization: Bearer abc.def", "abc.def"), ("cpf 123.456.789-09", "456"), ("cnpj 12345678000199", "5678"),
    ("use ghp_0123456789abcdefABCD", "ghp"), ("id 3f2504e0-4f89-11d3-9a0c-0305e82c3301", "4f89"), ("\"api_key\": \"q1w2\"", "q1w2") })
    Caso($"tira segredo: {some}", !Daily.Limpar(texto).Contains(some), Daily.Limpar(texto));
const string Comum = "renovar o token do Qase no loja-de-bolos-testes-automatizados-robot em 29/12";
Caso("não mexe no texto comum", Daily.Limpar(Comum) == Comum, Daily.Limpar(Comum));

// Fora da pasta temporária do sistema, que a daily ignora.
var temp = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, $"daily-{Guid.NewGuid():N}")).FullName;
try
{
    var repo = Directory.CreateDirectory(Path.Combine(temp, "todos", "loja é")).FullName;
    var dentro = Directory.CreateDirectory(Path.Combine(repo, "src")).FullName;
    void Git(params string[] a)
    {
        var p = new ProcessStartInfo("git", ["-C", repo, "-c", "commit.gpgsign=false", "-c", "core.hooksPath=/dev/null", .. a]) { RedirectStandardOutput = true };
        p.Environment["GIT_AUTHOR_DATE"] = p.Environment["GIT_COMMITTER_DATE"] = DateTime.Now.AddDays(-1).ToString("yyyy-MM-ddTHH:mm:ss");
        using var r = Process.Start(p)!; r.StandardOutput.ReadToEnd(); r.WaitForExit();
    }
    Git("init", "-q"); Git("config", "user.email", "eu@x.y"); Git("config", "user.name", "Eu");
    Git("commit", "-q", "--allow-empty", "-m", "meu commit");
    Git("commit", "-q", "--allow-empty", "--author=Outra <outra@x.y>", "-m", "commit de outra pessoa");
    var commits = Daily.LerCommits([Path.Combine(temp, "todos")], DateTime.Now.AddDays(-3));
    Caso("só os meus commits, no repositório de dentro", commits is [{ Assunto: "meu commit" }] && commits[0].Pasta == repo, string.Join(" | ", commits));

    string U(object conteudo, object? mais = null)
    {
        var tudo = new Dictionary<string, object> { ["type"] = "user", ["cwd"] = dentro, ["timestamp"] = "2026-12-29T15:00:00.000Z", ["message"] = new { content = conteudo } };
        if (mais is not null) foreach (var p in mais.GetType().GetProperties()) tudo[p.Name] = p.GetValue(mais)!;
        return JsonSerializer.Serialize(tudo);
    }
    var guardada = Directory.CreateDirectory(Path.Combine(temp, "projects", "x")).FullName;
    File.WriteAllLines(Path.Combine(guardada, "a.jsonl"), ["""{"type":"ai-title","aiTitle":"Título"}""", U("de outra pasta", new { cwd = temp }), U("arruma <x-y>lixo</x-y> o menu"), U(new[] { new { type = "text", text = "em partes" } }),
        U(new[] { new { type = "tool_result", content = "resultado" } }), U("meta", new { isMeta = true }), U("resumo", new { isCompactSummary = true }), U("ajudante", new { isSidechain = true }),
        U("aviso", new { origin = new { kind = "task-notification" } }), U("[Request interrupted by user]"), U("velho", new { timestamp = "2026-01-01T00:00:00Z" }), "{\"type\":\"user\",quebrada"]);
    File.WriteAllLines(Path.Combine(guardada, "b.jsonl"), [U("sem título ainda")]);
    File.WriteAllLines(Path.Combine(guardada, "c.jsonl"), [U("cd ..")]);
    var lidas = Daily.LerConversas(Path.Combine(temp, "projects"), new(2026, 12, 20)).OrderBy(c => c.Titulo).ToList();
    var veio = string.Join(" | ", lidas.Select(c => $"{c.Titulo}@{Path.GetFileName(c.Pasta)}: {string.Join(',', c.Pedidos.Select(p => p.Texto))}"));
    Caso("só o que a pessoa pediu, na raiz do repositório", veio.Contains("Título@loja é: de outra pasta,arruma o menu,em partes") && lidas.Count == 2, veio);
    Caso("sem título, vale o pedido", lidas.Any(c => c.Titulo == "sem título ainda"), veio);
    Caso("sem nenhuma conversa, não quebra", Daily.LerConversas(Path.Combine(temp, "nada"), default).Count == 0);
}
finally { Directory.Delete(temp, true); }

Console.WriteLine($"{falhas} falhas");
return falhas;
