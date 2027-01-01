#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false

// Confere a lista de projetos e o que ela manda abrir, sem abrir nada: dotnet run testes/projetos.cs
using System.Text.Json;
using Claudenete;

var falhas = 0;
void Caso(string nome, bool certo, object? veio = null)
{
    if (!certo) falhas++;
    Console.WriteLine($"{(certo ? "ok   " : "FALHA")} {nome}{(certo ? "" : $": {veio}")}");
}

var temp = Directory.CreateTempSubdirectory("claudenete-").FullName;
try
{
    string Pasta(string nome) => Directory.CreateDirectory(Path.Combine(temp, "casa", nome)).FullName;
    void Conversa(string guardada, int horas, params string[] linhas)
    {
        var arquivo = Path.Combine(Directory.CreateDirectory(Path.Combine(temp, "projects", guardada)).FullName, $"{Guid.NewGuid()}.jsonl");
        File.WriteAllLines(arquivo, linhas);
        File.SetLastWriteTimeUtc(arquivo, DateTime.UtcNow.AddHours(-horas));
    }
    string Cwd(string pasta) => JsonSerializer.Serialize(new { type = "user", cwd = pasta });

    var velho = Pasta("velho"); var novo = Pasta("ação & cia; 100% #1"); var rascunho = Pasta(@"rascunho\x"); var vizinho = Pasta("rascunho2");
    Conversa("a", 50, "{\"type\":\"summary\"}", "linha quebrada", "[1]", "{\"cwd\":7}", Cwd(velho), Cwd(novo));
    Conversa("b", 3, Cwd(novo));
    Conversa("c", 5, Cwd(char.ToLower(novo[0]) + novo[1..] + "\\"));
    Conversa("d", 1, Cwd(Path.Combine(temp, "casa", "apagado")));
    Conversa("e", 1, Cwd(rascunho));
    Conversa("f", 9, Cwd(vizinho));
    Conversa("g", 1, Cwd(@"\\servidor\pasta"), Cwd(@"C:\"));
    Conversa("h", 1); Conversa("h", 60, Cwd(velho));
    Directory.CreateDirectory(Path.Combine(temp, "projects", "vazia"));

    var lista = Projeto.Listar(Path.Combine(temp, "projects"), [Path.Combine(temp, "casa", "rascunho")]);
    var nomes = string.Join(" | ", lista.Select(p => p.Nome));
    Caso("do mais novo para o mais antigo, sem repetir, sem apagado, rascunho nem rede", nomes == "ação & cia; 100% #1 | rascunho2 | velho", nomes);
    Caso("vale a conversa mais recente", (DateTime.UtcNow - lista[0].Quando).TotalHours is > 2.9 and < 3.1, lista[0].Quando);
    Caso("nunca usou o Claude Code", Projeto.Listar(Path.Combine(temp, "nada"), []).Count == 0);

    // O Claude Code apagou a conversa da "velho"; "aberta" ainda não tem conversa; "apagado" não existe mais.
    var aberta = Pasta("aberta");
    var juntos = Projeto.Juntar(lista.Where(p => p.Pasta != velho), new Dictionary<string, DateTime>
    {
        [velho] = DateTime.UtcNow.AddDays(-40), [aberta] = DateTime.UtcNow, [Path.Combine(temp, "casa", "apagado")] = DateTime.UtcNow,
        [vizinho.ToUpperInvariant()] = DateTime.UtcNow.AddDays(-3),
    });
    nomes = string.Join(" | ", juntos.Select(p => p.Nome));
    Caso("junta as lembradas, sem repetir nem trazer apagada", nomes == "aberta | ação & cia; 100% #1 | rascunho2 | velho", nomes);
    Caso("lembrada mais velha não atrasa a data", (DateTime.UtcNow - juntos[2].Quando).TotalHours is > 8.9 and < 9.1, juntos[2].Quando);

    string Faz(double horas) => Projeto.HaQuanto(TimeSpan.FromHours(horas));
    var tempos = string.Join(", ", new[] { 0, 0.5, 5, 30, 72, 24 * 70 }.Select(Faz));
    Caso("há quanto tempo", tempos == "agora, há 30 min, há 5 h, há 1 dia, há 3 dias, há 2 meses", tempos);

    var destinos = Destino.Achar();
    Console.WriteLine($"      neste computador: {string.Join(", ", destinos.Select(d => $"{d.Agente} {d.Nome}"))}");
    foreach (var d in destinos)
    {
        var p = d.Preparar(novo);
        var certo = d.Nome switch
        {
            "VS Code" or "IntelliJ" => p.ArgumentList.Single() == novo && File.Exists(p.FileName) && !p.UseShellExecute,
            "Terminal" => p.WorkingDirectory == novo && File.Exists(p.FileName) && p.ArgumentList.Count == 0 && p.Arguments == "",
            _ => Uri.UnescapeDataString(p.FileName.Split(d.Agente == "Codex" ? "?path=" : "?folder=")[1]) == novo && !p.FileName.Contains('&') && !p.FileName.Contains('#'),
        };
        Caso($"{d.Nome} do {d.Agente} recebe a pasta inteira", certo, $"{p.FileName} {p.Arguments}");
    }

    void Programa(string pasta, int horas)
    {
        var arquivo = Path.Combine(Pasta(Path.Combine(pasta, "bin")), "idea64.exe");
        File.WriteAllText(arquivo, "");
        File.SetLastWriteTimeUtc(arquivo, DateTime.UtcNow.AddHours(-horas));
    }
    Programa(@"JetBrains\IntelliJ IDEA 2025.1", 90); Programa(@"JetBrains\PyCharm 2026.3", 1);
    Programa(@"Toolbox\IntelliJ IDEA Community Edition", 5);
    Directory.CreateDirectory(Path.Combine(temp, "casa", "Toolbox", "IntelliJ IDEA Vazio"));
    var idea = Destino.AcharIntelliJ(Path.Combine(temp, "casa", "JetBrains"), Path.Combine(temp, "casa", "Toolbox"), Path.Combine(temp, "nada"));
    Caso("acha o IntelliJ mais novo, sem confundir com os irmãos", idea?.Contains("Community Edition") == true, idea);
    Caso("sem IntelliJ", Destino.AcharIntelliJ(Path.Combine(temp, "nada")) is null);

    var registro = Directory.CreateDirectory(Path.Combine(temp, "sessions")).FullName;
    File.WriteAllText(Path.Combine(registro, "7.json"), JsonSerializer.Serialize(new { pid = 7, sessionId = "s7", cwd = @"c:\x\y", entrypoint = "cli", name = "Título é" }));
    File.WriteAllText(Path.Combine(registro, "8.json"), JsonSerializer.Serialize(new { pid = 8, sessionId = "s8" }));
    File.WriteAllText(Path.Combine(registro, "9.json"), "{\"pid\":9");
    File.WriteAllText(Path.Combine(registro, "7.abc.key"), "segredo");
    var sessoes = Sessao.Ler(registro);
    Caso("lê as sessões abertas e pula a estragada", sessoes.Count == 2 && sessoes["s7"] == new Sessao("s7", 7, @"C:\x\y", "cli", "Título é")
        && sessoes["s8"] == new Sessao("s8", 8, "", "", ""), string.Join(" ", sessoes.Values));
    Caso("sem registro nenhum", Sessao.Ler(Path.Combine(temp, "nada")).Count == 0);

    Environment.SetEnvironmentVariable("CLAUDECODE", "1");
    Environment.SetEnvironmentVariable("CLAUDE_CODE_SESSION_ID", "x");
    Environment.SetEnvironmentVariable("ELECTRON_RUN_AS_NODE", "1");
    Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", temp);
    Destino.EsquecerConversa();
    Caso("esquece a conversa que a abriu", new[] { "CLAUDECODE", "CLAUDE_CODE_SESSION_ID", "ELECTRON_RUN_AS_NODE" }.All(v => Environment.GetEnvironmentVariable(v) is null));
    Caso("continua sabendo onde estão as conversas", Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") == temp);
}
finally { Directory.Delete(temp, true); }
return falhas;
