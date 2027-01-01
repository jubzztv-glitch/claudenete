#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
#:property AssemblyName=TesteAgentes

// Confere o Codex e o Copilot ao lado do Claude, numa pasta de mentira: dotnet run testes/agentes.cs
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Claudenete;

var falhas = 0;
void Caso(string nome, bool certo, object? veio = null)
{
    if (!certo) falhas++;
    Console.WriteLine($"{(certo ? "ok   " : "FALHA")} {nome}{(certo ? "" : $": {veio}")}");
}
Evento? Ler(string agente, string nome, object dados) => Evento.Ler(JsonSerializer.SerializeToElement(dados), agente, nome);
var id = Guid.NewGuid().ToString();

// Os eventos.
var codex = Ler("Codex", "UserPromptSubmit", new { session_id = id, cwd = @"C:\x\loja\", prompt = "arruma", turn_id = "t1", transcript_path = @"C:\a.jsonl" });
Caso("pedido do Codex", codex is { Agente: "Codex", Projeto: "loja", Assunto: "arruma", Turno: "t1", Transcricao: @"C:\a.jsonl" }, codex);
Caso("ajudante não conta", Ler("Codex", "Stop", new { session_id = id, agent_id = "a" }) is null);
Caso("agente desconhecido não conta", Ler("Outro", "Stop", new { session_id = id }) is null);
Caso("sem sessão não conta", Ler("Copilot", "Stop", new { cwd = "x" }) is null);
Caso("Copilot com o nome do outro jeito", Ler("Copilot", "Notification", new { sessionId = id, notification_type = "permission_prompt" }) is { Sessao: var s, Tipo: "permission_prompt" } && s == id);
Caso("Copilot se recupera do erro", Ler("Copilot", "ErrorOccurred", new { session_id = id, recoverable = true }) is null);
Caso("Copilot para no erro", Ler("Copilot", "ErrorOccurred", new { session_id = id, recoverable = false })?.Nome == "StopFailure");
Caso("Copilot interrompido", Ler("Copilot", "SessionEnd", new { session_id = id, reason = "abort" })?.Nome == "Interrupt");
Caso("conversa do Copilot só com nome de pasta válido", FimDeTurno.DoCopilot(@"..\..\x") == "" && FimDeTurno.DoCopilot(id).EndsWith($@"{id}\events.jsonl"));
Caso("o do Claude continua igual", Evento.Ler(JsonSerializer.SerializeToElement(new { hook_event_name = "Stop", session_id = "a" })) is { Agente: "Claude", Nome: "Stop" });

// Dois agentes no mesmo projeto.
var humor = new Humor();
var nomes = new List<string>();
humor.Avisar += (_, nome) => nomes.Add(nome);
var agora = DateTime.UtcNow;
humor.Receber(new("UserPromptSubmit", Sessao: "c", Projeto: "loja", Assunto: "um"), agora);
humor.Receber(codex!, agora);
humor.Receber(new("Stop", Sessao: "c", Projeto: "loja"), agora.AddSeconds(1));
humor.Receber(new("Stop", Sessao: id, Projeto: "loja", Agente: "Codex", Turno: "t1"), agora.AddSeconds(10));
Caso("o aviso diz qual agente", string.Join("|", nomes) == "Claude · loja|Codex · loja", string.Join("|", nomes));
humor.Receber(new("PostToolUse", "Bash", Sessao: id, Agente: "Codex", Turno: "t1"), agora.AddSeconds(11));
humor.Receber(new("Stop", Sessao: id, Agente: "Codex", Turno: "t1"), agora.AddSeconds(12));
Caso("hook atrasado não reabre nem avisa de novo", humor.Andamento().Quantas == 0 && nomes.Count == 2, nomes.Count);
humor.Receber(new("UserPromptSubmit", Sessao: id, Agente: "Codex", Turno: "t2"), agora.AddSeconds(13));
Caso("o turno seguinte vale", humor.Andamento().Quantas == 1);
Caso("a lista leva o agente", humor.Abertas().Single(a => a.Sessao == id).Agente == "Codex");
Caso("parada do Codex sai da lista", Sessao.Acabou(new(id, "", "", "", Momento.Ociosa, agora, "Codex"), []) && !Sessao.Acabou(new(id, "", "", "", Momento.Terminou, agora, "Codex"), []));

// O fim que só a conversa gravada conta.
var pedido = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
string Codex(int seg, string tipo) => JsonSerializer.Serialize(new { timestamp = pedido.AddSeconds(seg), type = "event_msg", payload = new { type = tipo, turn_id = "t9" } });
string Copilot(int seg, string tipo) => JsonSerializer.Serialize(new { type = tipo, data = new { texto = "\"abort\"" }, timestamp = pedido.AddSeconds(seg) });
Evento? Fim(string agente, int seg, params string[] linhas) => FimDeTurno.Ler(agente, id, linhas, pedido, pedido.AddSeconds(seg));
Caso("Codex terminou", Fim("Codex", 20, "cortada\"task_complete\"", Codex(1, "task_started"), Codex(9, "task_complete"), "") is { Nome: "Stop", Turno: "t9", Agente: "Codex" });
Caso("Codex terminou agora: espera o hook", Fim("Codex", 10, Codex(9, "task_complete")) is null);
Caso("Codex parou no erro", Fim("Codex", 20, Codex(1, "task_started"), Codex(8, "error"), Codex(9, "task_complete"))?.Nome == "StopFailure");
Caso("erro do turno anterior não conta", Fim("Codex", 20, Codex(1, "error"), Codex(2, "task_started"), Codex(9, "task_complete"))?.Nome == "Stop");
Caso("Codex interrompido", Fim("Codex", 20, Codex(1, "task_started"), Codex(9, "turn_aborted"))?.Nome == "Interrupt");
Caso("Codex trabalhando", Fim("Codex", 20, Codex(1, "task_complete"), Codex(2, "task_started")) is null);
Caso("fim de antes do pedido", Fim("Codex", 20, Codex(-1, "task_complete")) is null);
Caso("Copilot cancelado no VS Code", Fim("Copilot", 20, Copilot(1, "user.message"), Copilot(5, "abort"), Copilot(6, "assistant.turn_end"))?.Nome == "Interrupt");
Caso("Copilot trabalhando", Fim("Copilot", 20, Copilot(1, "abort"), Copilot(2, "user.message"), Copilot(6, "assistant.turn_end")) is null);

// Conectar e desconectar.
var temp = Directory.CreateTempSubdirectory("claudenete-").FullName;
try
{
    var casa = Directory.CreateDirectory(Path.Combine(temp, "codex")).FullName;
    var arquivo = Path.Combine(casa, "hooks.json");
    const string dela = """{"description":"meu","hooks":{"Stop":[{"hooks":[{"type":"command","command":"outro"}]}]}}""";
    File.WriteAllText(arquivo, dela);
    var ligacao = new Ligacao("Codex", casa, @"C:\D'água\Claudenete.exe");
    Caso("começa desligada", !ligacao.Ligada && ligacao.Existe);
    ligacao.Ligar(); ligacao.Ligar();
    var hooks = JsonNode.Parse(File.ReadAllText(arquivo))!["hooks"]!;
    Caso("liga sem repetir e deixa o da pessoa na frente", ligacao.Ligada && hooks["Stop"]!.AsArray().Count == 2 && hooks["Stop"]![0]!.ToJsonString().Contains("outro") && hooks["UserPromptSubmit"]!.AsArray().Count == 2, hooks);
    var habilidade = File.ReadAllText(Path.Combine(casa, "skills", "claudenete-registrar", "SKILL.md"));
    Caso("a habilidade sabe quem é, o caminho e o sandbox", habilidade.Contains(@"& 'C:\D''água\Claudenete.exe' --registrar Codex nota") && habilidade.Contains("require_escalated") && !habilidade.Contains('{') && !habilidade.Contains('\r'));
    ligacao.Desligar();
    Caso("desliga e devolve o que era dela", JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(arquivo)), JsonNode.Parse(dela)) && !Directory.Exists(Path.Combine(casa, "skills", "claudenete-registrar")), File.ReadAllText(arquivo));
    File.WriteAllText(arquivo, "{estragado");
    var recusou = false;
    try { ligacao.Ligar(); } catch (InvalidOperationException) { recusou = true; }
    Caso("arquivo que não entende fica como está", recusou && File.ReadAllText(arquivo) == "{estragado");
    File.Delete(arquivo);
    ligacao.Ligar(); ligacao.Desligar();
    Caso("sem hooks da pessoa, não sobra arquivo", !File.Exists(arquivo));

    var copilot = new Ligacao("Copilot", Path.Combine(temp, "copilot"), @"C:\Claudenete.exe");
    Caso("sem o Copilot", !copilot.Existe && !copilot.Ligada);
    copilot.Ligar();
    var doCopilot = JsonNode.Parse(File.ReadAllText(Path.Combine(temp, "copilot", "hooks", "claudenete.json")))!;
    Caso("Copilot sem o hook que nega ferramenta", (int)doCopilot["version"]! == 1 && doCopilot["hooks"]!["PreToolUse"] is null && doCopilot["hooks"]!["Stop"] is not null && doCopilot["hooks"]!["SessionStart"] is not null);

    // Os comandos como o agente os roda, com uma porta fechada: fim normal, sem nada escrito.
    (int Codigo, string Saida, long Ms) Rodar(string programa, params string[] args)
    {
        var inicio = new ProcessStartInfo(programa) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) inicio.ArgumentList.Add(a);
        var relogio = Stopwatch.StartNew();
        using var p = Process.Start(inicio)!;
        p.StandardInput.Write("{}"); p.StandardInput.Close();
        var saida = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, saida, relogio.ElapsedMilliseconds);
    }
    ligacao.Ligar();
    string Fechada(string texto) => texto.Replace($":{Escuta.Porta}/", ":48999/");
    var comando = Fechada((string)JsonNode.Parse(File.ReadAllText(arquivo))!["hooks"]!["Stop"]![0]!["hooks"]![0]!["command"]!);
    var noPowerShell = Rodar("powershell", "-NoProfile", "-Command", comando);
    Caso("o comando do Codex passa pelo PowerShell", noPowerShell is { Codigo: 0, Saida: "" }, noPowerShell);
    var partes = doCopilot["hooks"]!["Stop"]![0]!["args"]!.AsArray().Select(a => Fechada((string)a!)).ToArray();
    var direto = Rodar((string)doCopilot["hooks"]!["Stop"]![0]!["exec"]!, partes);
    Caso("com ela fechada, o do Copilot acaba logo", direto is { Codigo: 0, Saida: "", Ms: < 1500 }, direto);
    Console.WriteLine($"      {direto.Ms} ms com a porta fechada");

    // Com alguém ouvindo, os dois chegam inteiros.
    using var ouvido = new System.Net.HttpListener();
    ouvido.Prefixes.Add("http://127.0.0.1:48998/");
    ouvido.Start();
    string Recebido(Action mandar)
    {
        var chegou = ouvido.GetContextAsync();
        mandar();
        if (!chegou.Wait(5000)) return "nada";
        using var corpo = new StreamReader(chegou.Result.Request.InputStream);
        var texto = $"{chegou.Result.Request.Url!.AbsolutePath} {chegou.Result.Request.Headers["X-Claudenete"]} {corpo.ReadToEnd()}";
        chegou.Result.Response.Close();
        return texto;
    }
    var veio = Recebido(() => Task.Run(() => Rodar("powershell", "-NoProfile", "-Command", comando.Replace("48999", "48998"))));
    Caso("chega o do Codex", veio == "/evento/Codex/Stop 1 {}", veio);
    veio = Recebido(() => Task.Run(() => Rodar("cmd", partes.Select(a => a.Replace("48999", "48998")).ToArray())));
    Caso("chega o do Copilot", veio == "/evento/Copilot/Stop 1 {}", veio);
}
finally { Directory.Delete(temp, true); }

// Onde abrir neste computador.
foreach (var grupo in Destino.Achar().GroupBy(d => d.Agente))
    Console.WriteLine($"      {grupo.Key}: {string.Join(", ", grupo.Select(d => d.Nome))}");
var estranha = @"C:\ação & cia; 100% #1";
var app = Destino.Achar().Find(d => d is { Agente: "Codex", Nome: "App" })?.Preparar(estranha).FileName;
Caso("o app do Codex recebe a pasta inteira", app is null || app.StartsWith("codex://new?path=") && Uri.UnescapeDataString(app.Split("path=")[1]) == estranha && !app.Contains('&') && !app.Contains('#'), app);
Console.WriteLine($"      pastas do Codex e do Copilot: {Agentes.Projetos().Count}");
return falhas;
