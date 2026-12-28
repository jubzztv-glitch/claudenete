#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false

// Confere as trocas de momento com um relógio de mentira: dotnet run testes/humor.cs
using Claudenete;

var falhas = 0;

void Caso(string nome, Momento esperado, int avisos, params (double segundos, Evento? evento)[] passos)
{
    var humor = new Humor();
    var agora = DateTime.UtcNow;
    var tocou = 0;
    humor.Avisar += (_, _) => tocou++;
    foreach (var (segundos, evento) in passos)
    {
        agora = agora.AddSeconds(segundos);
        if (evento is null) humor.Passar(agora); else humor.Receber(evento, agora);
    }
    var certo = humor.Atual == esperado && tocou == avisos;
    if (!certo) falhas++;
    Console.WriteLine($"{(certo ? "ok   " : "FALHA")} {nome}: {humor.Atual}, {tocou} aviso(s)");
}

Evento pedido = new("UserPromptSubmit"), usa = new("PreToolUse", "Bash"), usou = new("PostToolUse", "Bash"),
    permissao = new("PermissionRequest", "Bash"), fim = new("Stop");

Caso("pedido", Momento.Pedido, 0, (0, pedido));
Caso("pedido vira trabalho sozinho", Momento.Trabalhando, 0, (0, pedido), (5, null));
Caso("ferramenta", Momento.Trabalhando, 0, (0, pedido), (1, usa));
Caso("fim avisa", Momento.Terminou, 1, (0, pedido), (1, usa), (9, fim));
Caso("dois fins avisam duas vezes", Momento.Terminou, 2, (0, fim), (1, fim));
Caso("fim volta ao normal", Momento.Ociosa, 1, (0, fim), (31, null));
Caso("ainda está no celular", Momento.Ociosa, 1, (0, fim), (31, null), (47, null));
Caso("cochila", Momento.Cochilando, 1, (0, fim), (31, null), (49, null));
Caso("permissão chega antes da ferramenta", Momento.Esperando, 1, (0, permissao), (0.2, usa));
Caso("permissão avisa uma vez só", Momento.Esperando, 1, (0, usa), (0.1, permissao), (6, new("Notification", null, "permission_prompt")));
Caso("permissão dada", Momento.Trabalhando, 1, (0, permissao), (0.5, usou));
Caso("pergunta", Momento.Esperando, 1, (0, new("PreToolUse", "AskUserQuestion")));
Caso("aviso de parado não conta", Momento.Terminou, 1, (0, fim), (5, new("Notification", null, "idle_prompt")));
Caso("erro", Momento.Erro, 1, (0, pedido), (1, new("StopFailure")));
Caso("interrompido", Momento.Ociosa, 0, (0, pedido), (1, usa), (1, new("Interrupt")));
Caso("sem notícia", Momento.Ociosa, 0, (0, usa), (901, null));
Caso("evento desconhecido", Momento.Ociosa, 0, (0, new("Outro")));

// A chamada de voz: aberta (true) ou fechada (false) no meio dos passos.
void Chamada(string nome, Momento esperado, params (double segundos, object? passo)[] passos)
{
    var humor = new Humor();
    var agora = DateTime.UtcNow;
    foreach (var (segundos, passo) in passos)
    {
        agora = agora.AddSeconds(segundos);
        if (passo is bool aberta) humor.Chamada(aberta, agora);
        else if (passo is Evento evento) humor.Receber(evento, agora);
        else humor.Passar(agora);
    }
    if (humor.Atual != esperado) falhas++;
    Console.WriteLine($"{(humor.Atual == esperado ? "ok   " : "FALHA")} {nome}: {humor.Atual}");
}
Chamada("a chamada acorda ela", Momento.Conversando, (60, null), (1, true));
Chamada("na chamada não cochila", Momento.Conversando, (0, true), (600, null));
Chamada("na chamada, trabalha normal", Momento.Trabalhando, (0, true), (1, usa), (1, null));
Chamada("abrir a chamada não interrompe o trabalho", Momento.Trabalhando, (0, usa), (1, true));
Chamada("depois de terminar, volta a conversar", Momento.Conversando, (0, true), (1, fim), (31, null));
Chamada("desligou, fica ociosa", Momento.Ociosa, (0, true), (300, null), (1, false), (40, null));
Chamada("bem depois de desligar, cochila", Momento.Cochilando, (0, true), (300, null), (1, false), (49, null));

// Várias conversas: o que aparece e quem chamou, passo a passo.
void Varias(string nome, Momento esperado, string chamou, params (double segundos, Evento? evento)[] passos)
{
    var humor = new Humor();
    var agora = DateTime.UtcNow;
    List<string> nomes = [];
    humor.Avisar += (_, conversa) => nomes.Add(conversa);
    foreach (var (segundos, evento) in passos)
    {
        agora = agora.AddSeconds(segundos);
        if (evento is null) humor.Passar(agora); else humor.Receber(evento, agora);
    }
    var certo = humor.Atual == esperado && string.Join(" | ", nomes) == chamou;
    if (!certo) falhas++;
    Console.WriteLine($"{(certo ? "ok   " : "FALHA")} {nome}: {humor.Atual}, chamou [{string.Join(" | ", nomes)}]");
}
Evento A(Evento e) => e with { Sessao = "a", Projeto = "jogo" };
Evento B(Evento e) => e with { Sessao = "b", Projeto = "site" };
Evento C(Evento e) => e with { Sessao = "c", Projeto = "jogo" };
Evento erro = new("StopFailure"), parou = new("Interrupt"), fechou = new("SessionEnd");

Varias("trabalho não esconde quem espera", Momento.Esperando, "jogo", (0, A(permissao)), (3, B(usa)), (1, B(usou)));
Varias("respondida, mostra a outra trabalhando", Momento.Trabalhando, "jogo", (0, A(permissao)), (3, B(usa)), (1, A(fechou)));
Varias("duas esperando avisam as duas", Momento.Esperando, "jogo | site", (0, A(permissao)), (3, B(permissao)), (2, null));
Varias("respondi uma, a outra ainda espera", Momento.Esperando, "jogo | site", (0, A(permissao)), (3, B(permissao)), (3, A(usou)));
Varias("fim aparece com a outra trabalhando", Momento.Terminou, "site", (0, A(usa)), (1, B(fim)), (1, A(usou)));
Varias("depois do fim, volta ao trabalho da outra", Momento.Trabalhando, "site", (0, A(usa)), (1, B(fim)), (31, null));
Varias("fim não esconde quem espera, mas avisa", Momento.Esperando, "jogo | site", (0, A(permissao)), (3, B(fim)), (2, null));
Varias("erro na frente do fim", Momento.Erro, "jogo | site", (0, A(erro)), (1, B(fim)), (4, null));
Varias("reage ao pedido durante o fim da outra", Momento.Pedido, "jogo", (0, A(fim)), (1, B(pedido)));
Varias("interromper uma não para a outra", Momento.Trabalhando, "", (0, A(usa)), (1, B(usa)), (1, A(parou)));
Varias("fechar quem espera libera ela", Momento.Ociosa, "jogo", (0, A(permissao)), (3, A(fechou)));
Varias("quem caiu esperando é esquecida", Momento.Trabalhando, "jogo", (0, A(permissao)), (7100, B(usa)), (110, null));
Varias("fim de uma conversa dormindo não acorda", Momento.Cochilando, "", (60, null), (1, A(fechou)));
Varias("no mesmo projeto, diz o assunto", Momento.Terminou, "jogo: arruma o pulo",
    (0, A(pedido with { Assunto = "arruma o pulo" })), (1, C(usa)), (9, A(fim)));
Varias("fechou a outra, só o projeto", Momento.Terminou, "jogo",
    (0, A(pedido with { Assunto = "arruma o pulo" })), (1, C(usa)), (1, C(fechou)), (9, A(fim)));

// A fila: um aviso por vez, de 5 em 5 segundos.
Evento D(Evento e) => e with { Sessao = "d", Projeto = "loja" };
Varias("três fins juntos: na hora, só o primeiro", Momento.Terminou, "jogo", (0, A(fim)), (0.1, B(fim)), (0.1, D(fim)), (4, null));
Varias("cinco segundos depois, o segundo", Momento.Terminou, "jogo | site", (0, A(fim)), (0.1, B(fim)), (0.1, D(fim)), (5, null), (4.5, null));
Varias("mais cinco, o terceiro", Momento.Terminou, "jogo | site | loja", (0, A(fim)), (0.1, B(fim)), (0.1, D(fim)), (5, null), (5, null), (5, null));
Varias("respondida na fila, não avisa mais", Momento.Terminou, "jogo", (0, A(fim)), (1, B(permissao)), (1, B(usou)), (10, null));
Varias("fechada na fila, não avisa mais", Momento.Terminou, "jogo", (0, A(fim)), (1, B(fim)), (1, B(fechou)), (10, null));
Varias("na fila, vale o aviso mais novo dela", Momento.Terminou, "jogo | site", (0, A(fim)), (1, B(permissao)), (1, B(usou)), (1, B(fim)), (10, null), (10, null));

var quieta = new Humor { Quieta = true };
List<Momento> saiu = [];
quieta.Avisar += (momento, _) => saiu.Add(momento);
var hora = DateTime.UtcNow;
quieta.Receber(A(permissao), hora);
quieta.Receber(B(fim), hora.AddSeconds(1));
var silencio = saiu is [Momento.Terminou];
if (!silencio) falhas++;
Console.WriteLine($"{(silencio ? "ok   " : "FALHA")} em silêncio só avisa o fim, e sem esperar: {string.Join(", ", saiu)}");

// O painel: quem pede atenção primeiro, e a conta do que está em andamento.
{
    var humor = new Humor();
    var comeco = DateTime.UtcNow;
    void Manda(string sessao, string nome, int segundo, string? ferramenta = null) =>
        humor.Receber(new(nome, ferramenta, Sessao: sessao, Projeto: "p" + sessao, Pasta: @"C:\p" + sessao), comeco.AddSeconds(segundo));
    void Confere(string nome, string esperado)
    {
        var (quantas, espera) = humor.Andamento();
        var veio = $"{string.Join(" ", humor.Abertas().Select(a => $"{a.Projeto}:{a.Momento}"))} | {quantas}{(espera ? " espera" : "")}";
        if (veio != esperado) falhas++;
        Console.WriteLine($"{(veio == esperado ? "ok   " : "FALHA")} painel {nome}: {veio}");
    }
    Confere("vazio", " | 0");
    Manda("a", "UserPromptSubmit", 0); Manda("b", "UserPromptSubmit", 1); Manda("b", "PreToolUse", 2, "Bash"); Manda("c", "UserPromptSubmit", 3);
    Confere("três trabalhando", "pc:Pedido pa:Pedido pb:Trabalhando | 3");
    Manda("a", "PermissionRequest", 4, "Bash"); Manda("c", "Interrupt", 5);
    Confere("uma espera, uma parou", "pa:Esperando pb:Trabalhando pc:Ociosa | 2 espera");
    Manda("a", "SessionEnd", 6); Manda("b", "Stop", 7);
    Confere("nenhuma trabalhando", "pb:Terminou pc:Ociosa | 0");
    humor.Passar(comeco.AddSeconds(60));
    Confere("depois de comemorar", "pb:Ociosa pc:Ociosa | 0");
}

// Um clique nela leva à conversa que chamou por último.
{
    var humor = new Humor();
    var comeco = DateTime.UtcNow;
    void Manda(string sessao, string nome, double segundo) => humor.Receber(new(nome, Sessao: sessao), comeco.AddSeconds(segundo));
    void Confere(string nome, string esperado)
    {
        if (humor.UltimaQueChamou != esperado) falhas++;
        Console.WriteLine($"{(humor.UltimaQueChamou == esperado ? "ok   " : "FALHA")} quem chamou, {nome}: {humor.UltimaQueChamou}");
    }
    Manda("a", "UserPromptSubmit", 0);
    Confere("ninguém ainda", "");
    Manda("a", "Stop", 1); Manda("b", "Stop", 2);
    Confere("o aviso da segunda ainda está na fila", "a");
    humor.Passar(comeco.AddSeconds(7));
    Confere("saiu o da segunda", "b");
    humor.Quieta = true;
    Manda("a", "PermissionRequest", 20);
    Confere("em silêncio, sem aviso", "a");
}

// A leitura do que o Claude Code manda.
void Lendo(string nome, string json, Evento? esperado)
{
    var lido = Evento.Ler(System.Text.Json.JsonDocument.Parse(json).RootElement);
    if (lido != esperado) falhas++;
    Console.WriteLine($"{(lido == esperado ? "ok   " : "FALHA")} {nome}: {lido}");
}
const string Guardada = @"C:\\Users\\eu\\.claude\\projects\\c--Users-eu-meu-jogo-2-\\x.jsonl";
Lendo("projeto pela raiz", $$"""{"hook_event_name":"Stop","session_id":"s","cwd":"c:\\Users\\eu\\meu jogo 2é","transcript_path":"{{Guardada}}"}""", new("Stop", Sessao: "s", Projeto: "meu jogo 2é", Pasta: @"c:\Users\eu\meu jogo 2é"));
Lendo("projeto de uma pasta de dentro", $$"""{"hook_event_name":"Stop","session_id":"s","cwd":"C:\\Users\\eu\\meu jogo 2é\\src\\a","transcript_path":"{{Guardada}}"}""", new("Stop", Sessao: "s", Projeto: "meu jogo 2é", Pasta: @"C:\Users\eu\meu jogo 2é"));
Lendo("sem a conversa guardada, vale a pasta", """{"hook_event_name":"Stop","cwd":"C:\\x\\y\\"}""", new("Stop", Projeto: "y", Pasta: @"C:\x\y"));
Lendo("pedido limpo e cortado", """{"hook_event_name":"UserPromptSubmit","prompt":"<ide_opened_file>abc\nd</ide_opened_file>\nBora  fazer a parte de separar as sessões do app"}""",
    new("UserPromptSubmit", Assunto: "Bora fazer a parte de separar as sessões…"));
Lendo("não é hook", """{"a":1}""", null);
Lendo("não é objeto", "[]", null);

return falhas;
