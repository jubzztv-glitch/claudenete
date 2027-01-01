#:project ../linux/Claudenete.csproj
#:package Avalonia.Headless@11.3.24
#:property PublishAot=false
#:property AssemblyName=TesteAgentesLinux

// dotnet run testes/agentes-linux.cs (no Windows, com o Git Bash em Arquivos de Programas)
using System.Diagnostics;
using System.Net;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Claudenete;

static void Caso(string nome, bool certo)
{
    if (!certo) throw new Exception("FALHA " + nome);
    Console.WriteLine("ok    " + nome);
}

var temp = Directory.CreateTempSubdirectory("claudenete-linux-").FullName;
var projeto = Directory.CreateDirectory(Path.Combine(temp, "ação d'água $x")).FullName;
var raiz = Environment.CurrentDirectory;
var bin = Directory.CreateDirectory(Path.Combine(projeto, "bin")).FullName;
string Bash(string arquivo) => arquivo.Replace('\\', '/');
var bash = OperatingSystem.IsWindows() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "usr", "bin", "bash.exe") : "/bin/bash";
string Rodar(string linha, bool interativo = false, string entrada = "{}")
{
    var inicio = new ProcessStartInfo(bash, ["--noprofile", "--norc", interativo ? "-ic" : "-c", linha])
    {
        RedirectStandardInput = true, RedirectStandardError = true, RedirectStandardOutput = true, WorkingDirectory = projeto
    };
    inicio.Environment["PATH"] = OperatingSystem.IsWindows() ? "/mingw64/bin:/usr/bin:/bin" : "/usr/bin:/bin";
    inicio.Environment["HOME"] = Bash(temp);
    inicio.Environment["XDG_DATA_HOME"] = Bash(projeto);
    inicio.Environment["XDG_CONFIG_HOME"] = Bash(projeto);
    using var p = Process.Start(inicio)!;
    try { p.StandardInput.Write(entrada); p.StandardInput.Close(); }
    catch (IOException) { } // o comando não lê a entrada e já terminou
    if (!p.WaitForExit(4000)) throw new TimeoutException(linha);
    var erro = p.StandardError.ReadToEnd();
    if (p.ExitCode != 0 || !interativo && erro != "") throw new Exception($"{linha} ({p.ExitCode}): {erro}");
    return p.StandardOutput.ReadToEnd();
}
void Criar(string caminho, string texto)
{
    Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
    File.WriteAllText(caminho, "#!/bin/sh\n" + texto + "\n");
    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(caminho, UnixFileMode.UserRead | UnixFileMode.UserExecute);
}
void Clicar(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
try
{
    Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", Path.Combine(temp, "claude"));
    Environment.SetEnvironmentVariable("HOME", temp);
    var nvm = Path.Combine(projeto, "nvm");
    Environment.SetEnvironmentVariable("NVM_DIR", nvm);
    var programa = Path.Combine(projeto, "Claudenete", "Claudenete");
    Criar(programa, """printf '%s\n' "$@" """);
    var exemplo = File.ReadAllText(Path.Combine(raiz, "plugin/claudenete-linux/skills/registrar/SKILL.md"));
    void Habilidade(string agente, string texto)
    {
        var comando = texto.Replace("\r", "").Split("```bash\n")[1].Split("```")[0];
        Caso($"Bash literal do {agente}", texto.Contains("--editar " + agente) && !texto.Contains("PowerShell") &&
            texto.Contains("require_escalated") == (agente == Evento.Codex) &&
            Rodar(comando) == $"--registrar\n{agente}\nnota\ntarefa-123-nota\nValidar a importação\nConferir \"pedidos\" d'água.\nManter $valor e `data` literais.\n");
    }
    Habilidade(Evento.Claude, exemplo);
    Caso("nome da habilidade do plugin", Personalidade.Todas[0].ParaOClaude(true).Contains("claudenete-linux:registrar"));
    var humor = new Humor();
    var nomes = new List<string>();
    humor.Avisar += (_, nome) => nomes.Add(nome);
    var agora = DateTime.UtcNow;
    var dados = System.Text.Json.JsonSerializer.SerializeToElement(new { sessionId = "a", cwd = projeto, notificationType = "permission_prompt" });
    humor.Receber(Evento.Ler(dados, Evento.Copilot, "Notification")! with { Linhagem = [99] }, agora);
    humor.Receber(new("UserPromptSubmit", Sessao: "b", Pasta: projeto, Projeto: Path.GetFileName(projeto), Agente: Evento.Codex), agora);
    Caso("dois agentes e o terminal de quem chamou", humor.Andamento() == (2, true) && humor.Abertas().First().Linhagem is [99]);
    humor.Receber(new("Stop", Sessao: "b", Agente: Evento.Codex), agora.AddSeconds(8));
    Caso("balões dos dois agentes", nomes.SequenceEqual(new[] { "Copilot · " + Path.GetFileName(projeto), "Codex · " + Path.GetFileName(projeto) }));
    using var ouvido = new HttpListener();
    ouvido.Prefixes.Add("http://127.0.0.1:48997/");
    ouvido.Start();
    foreach (var agente in Ligacao.Quais)
    {
        var codex = agente == Evento.Codex;
        var casa = Directory.CreateDirectory(Path.Combine(projeto, agente)).FullName;
        Environment.SetEnvironmentVariable(agente.ToUpperInvariant() + "_HOME", casa);
        var arquivo = Path.Combine(casa, codex ? "hooks.json" : "hooks/claudenete.json");
        var ligacao = new Ligacao(agente, FimDeTurno.Casa(agente), Bash(programa));
        var skill = Path.Combine(casa, "skills/claudenete-registrar/SKILL.md");
        var original = """{"description":"meu","hooks":{"Stop":[{"matcher":"x","hooks":[{"type":"command","command":"echo daily-codex.json"}]}],"Outro":[]}}""";
        if (codex)
        {
            foreach (var ruim in new[] { "{", """{"hooks":{"Stop":{}}}""" })
            {
                File.WriteAllText(arquivo, ruim);
                try { ligacao.Ligar(); throw new Exception("Aceitou hooks inválidos"); }
                catch (InvalidOperationException) { Caso("hooks inválidos preservados", File.ReadAllText(arquivo) == ruim && !File.Exists(skill)); }
            }
            File.WriteAllText(arquivo, original);
        }
        ligacao.Ligar();
        ligacao.Ligar();
        var json = JsonNode.Parse(File.ReadAllText(arquivo))!;
        var hooks = json["hooks"]!;
        Caso($"conecta {agente} sem duplicar", Ligacao.De(agente).Ligada && (codex
            ? hooks["Stop"]!.AsArray().Count == 2 && hooks["UserPromptSubmit"]![0]!["hooks"]![0]!["async"]!.GetValue<bool>()
            : (int)json["version"]! == 1 && hooks["PreToolUse"] == null && hooks["Stop"]!.AsArray().Count == 1));
        string[] eventos = codex ? ["UserPromptSubmit", "PreToolUse", "PostToolUse", "PermissionRequest", "Stop", "Interrupt", "SessionEnd"]
            : ["UserPromptSubmit", "PostToolUse", "PostToolUseFailure", "Notification", "ErrorOccurred", "Stop", "SessionEnd"];
        foreach (var nome in eventos)
        {
            var item = codex ? hooks[nome]![nome == "Stop" ? 1 : 0]!["hooks"]![0]! : hooks[nome]![0]!;
            var comando = (string)item[codex ? "command" : "bash"]!;
            if ((string)item["type"]! != "command" || (int)item[codex ? "timeout" : "timeoutSec"]! != 3 ||
                !comando.Contains($"127.0.0.1:{Escuta.Porta}/evento/{agente}/{nome}") || !comando.Contains("X-Claudenete:1") ||
                System.Text.RegularExpressions.Regex.IsMatch(comando, @"(--connect-timeout|-m) \d+[.,]") || // em português o curl recusa o ponto
                !comando.Contains("--data-binary @-") || !comando.Contains("X-Claudenete-Pid:$$") || comando.Contains("cmd.exe"))
                throw new Exception(comando);
        }
        if (!codex)
        {
            var certo = File.ReadAllText(arquivo);
            File.WriteAllText(arquivo, certo.Replace("--connect-timeout 1 ", "--connect-timeout 0.3 "));
            Caso("Copilot já conectado tinha o hook antigo", File.ReadAllText(arquivo) != certo);
            ligacao.Atualizar();
            Caso("Copilot já conectado ganha o hook novo", File.ReadAllText(arquivo) == certo);
        }
        var stop = (codex ? hooks["Stop"]![1]!["hooks"]![0]!["command"]! : hooks["Stop"]![0]!["bash"]!).GetValue<string>();
        var fechado = stop.Replace($":{Escuta.Porta}/", ":48999/");
        Caso($"hook do {agente} silencioso sem servidor e sem curl", Rodar(fechado) == "" && Rodar(fechado.Replace("curl ", "curl-inexistente ")) == "");
        const string entrada = """{"session_id":"123","cwd":"/projeto com espaço"}""";
        var envio = Task.Run(() => Rodar(stop.Replace($":{Escuta.Porta}/", ":48997/"), entrada: entrada));
        var req = ouvido.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
        using var leitor = new StreamReader(req.Request.InputStream);
        Caso($"evento do {agente} chega inteiro", req.Request.Url!.AbsolutePath == $"/evento/{agente}/Stop" &&
            req.Request.Headers["X-Claudenete"] == "1" && int.TryParse(req.Request.Headers["X-Claudenete-Pid"], out var pid) && pid > 0 &&
            leitor.ReadToEnd() == entrada);
        req.Response.Close();
        Caso("resposta silenciosa", envio.Result == "");
        var contexto = (codex ? hooks["UserPromptSubmit"]![1]!["hooks"]![0]!["command"]! : hooks["SessionStart"]![0]!["bash"]!).GetValue<string>();
        Caso($"sem contexto do {agente}", Rodar(contexto) == "");
        File.WriteAllText(Path.Combine(projeto, "Claudenete", $"daily-{agente.ToLowerInvariant()}.json"), "{}");
        Caso($"contexto do {agente} no XDG", Rodar(contexto) == "{}");
        Habilidade(agente, File.ReadAllText(skill));
        if (codex)
        {
            var alheio = JsonNode.Parse("""{"type":"command","command":"echo outra coisa"}""");
            hooks["Stop"]![1]!["hooks"]!.AsArray().Add(alheio);
            // Um hook nosso de outra versão, com o comando diferente, também precisa sair.
            hooks["Stop"]![1]!["hooks"]!.AsArray().Add(new JsonObject { ["type"] = "command", ["command"] = $"curl --jeito-antigo http://127.0.0.1:{Escuta.Porta}/evento/Codex/Stop" });
            File.WriteAllText(arquivo, json.ToJsonString());
            var antes = JsonNode.Parse(original)!;
            antes["hooks"]!["Stop"]!.AsArray().Add(new JsonObject { ["hooks"] = new JsonArray(alheio!.DeepClone()) });
            original = antes.ToJsonString();
        }
        ligacao.Desligar();
        Caso($"desconecta {agente} sem apagar hooks alheios", !ligacao.Ligada && !File.Exists(skill) &&
            (codex ? JsonNode.DeepEquals(JsonNode.Parse(original), JsonNode.Parse(File.ReadAllText(arquivo))) : !File.Exists(arquivo)));
    }

    Criar(Path.Combine(bin, "gnome-terminal"), "exit 0");
    Criar(Path.Combine(bin, "xdg-mime"), "exit 1");
    Criar(Path.Combine(bin, "code"), "exit 0");
    Criar(Path.Combine(bin, "idea"), "exit 0");
    foreach (var agente in Caderno.Agentes)
        Criar(Path.Combine(nvm, "versions/node/v22/bin", agente.ToLowerInvariant()), $"printf '{agente}'");
    var path = Environment.GetEnvironmentVariable("PATH");
    Environment.SetEnvironmentVariable("PATH", bin);
    var destinos = Destino.Achar();
    foreach (var agente in Caderno.Agentes)
    {
        var executavel = Programas.Agente(agente.ToLowerInvariant())!;
        Caso($"achou {agente} na pasta temporária", executavel.StartsWith(nvm));
        var terminal = destinos.Single(d => d.Agente == agente && d.Nome == "Terminal").Preparar(projeto);
        var argsTerminal = terminal.ArgumentList;
        Caso($"abre {agente} pelo bash interativo com nvm", terminal.WorkingDirectory == projeto && argsTerminal[0] == "--working-directory=" + projeto &&
            argsTerminal[2] == "bash" && argsTerminal[3] == "-ic" && argsTerminal[4] == "exec " + Programas.Literal(executavel) &&
            Rodar(argsTerminal[4].Replace(Programas.Literal(executavel), Programas.Literal(Bash(executavel))), true) == agente);
        Caso($"IntelliJ com {agente}", destinos.Single(d => d.Agente == agente && d.Nome == "IntelliJ").Preparar(projeto).ArgumentList.Single() == projeto);
    }
    Environment.SetEnvironmentVariable("PATH", path);
    Environment.CurrentDirectory = projeto;
    var cfg = new Config();
    using var banco = new Caderno(temp);
    banco.Adicionar(projeto);
    string[] criar = ["--registrar", "Copilot", "nota", "t1", "Título", "Texto"];
    Caso("bloqueado por padrão", PedidoLocal.Executar(criar, temp) == 3);
    cfg.Agentes.Ativa = cfg.Agentes.Copilot = cfg.Agentes.Anotacoes.Criar = cfg.Agentes.Anotacoes.Editar = true;
    cfg.Agentes.Anotacoes.Confirmar = false;
    Caso("criação e repetição", cfg.SalvarEm(temp) && PedidoLocal.Executar(criar, temp) == 0 && PedidoLocal.Executar(criar, temp) == 0);
    var id = banco.Itens().Single().Id.ToString();
    Caso("edição", PedidoLocal.Executar(["--editar", "Copilot", "nota", "t2", "Editado", "ok", id], temp) == 0 && banco.Itens().Single().Titulo == "Editado");
    Caso("entrada inválida e conflito", PedidoLocal.Executar(["--editar"], temp) == 2 && PedidoLocal.Executar([.. criar[..5], "outro"], temp) == 5);

    AppBuilder.Configure<App>().UseSkia().UseHeadless(new() { UseHeadlessDrawing = false }).WithInterFont().SetupWithoutStarting();
    var central = new Central(cfg, new Opcoes(), () => { }) { RaizTeste = temp };
    central.PainelAgentes.Testar.IsVisible = true;
    central.Show();
    Clicar(central.Agentes);
    var opcoes = central.PainelAgentes;
    Caso("Agentes na Central", opcoes.IsVisible && opcoes.Geral.IsChecked == true);
    void Clique(Control item)
    {
        var ponto = item.TranslatePoint(item.Bounds.Center - item.Bounds.TopLeft, central)!.Value;
        central.MouseMove(ponto);
        central.MouseDown(ponto, Avalonia.Input.MouseButton.Left);
        central.MouseUp(ponto, Avalonia.Input.MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
    Dispatcher.UIThread.RunJobs();
    void Foto(Window janela, string nome)
    {
        Dispatcher.UIThread.RunJobs();
        using var foto = janela.CaptureRenderedFrame()!;
        foto.Save(Path.Combine(raiz, "linux/bin", nome + ".png"));
    }
    Foto(central, "agentes");
    Clique(opcoes.Geral);
    Caso("chave geral mantém conexões", !Autorizacao.Ler(temp).Ativa && !opcoes.Codex.IsEffectivelyEnabled && opcoes.Ligacoes.IsEffectivelyEnabled);
    Clique(opcoes.Geral);
    Clique(opcoes.CriarBugs);
    Caso("permissão por recurso", Autorizacao.Ler(temp).Bugs.Criar && Autorizacao.Ler(temp).Bugs.Confirmar);
    var lista = new Lista();
    var onde = new Window { Content = lista, SizeToContent = SizeToContent.WidthAndHeight };
    lista.Encher(destinos, [], cfg);
    lista.Perguntar(projeto);
    onde.Show();
    Foto(onde, "abrir");
    var escolhas = lista.QuaisAgentes.Children.OfType<Button>().ToArray();
    Caso("três agentes em Abrir com", escolhas.Length == 3);
    Destino? escolhido = null;
    lista.Escolheu += (d, _) => escolhido = d;
    foreach (var botao in escolhas)
    {
        Clicar(botao);
        Clicar(lista.Destinos.Children.OfType<Button>().Last());
        Caso($"escolhe {botao.Content}", escolhido?.Agente == (string)botao.Content! && escolhido.Nome == "Terminal");
    }
    onde.Close();
    Clique(opcoes.Codex);
    Caso("chave do Codex persiste", Autorizacao.Ler(temp).Codex);
    Clique(opcoes.Ligacoes.GetVisualDescendants().OfType<Button>().First());
    Foto(central, "codex");
    Caso("aviso do Codex", opcoes.AvisoDaLigacao.Text!.Contains("/hooks"));
    Clique(opcoes.Ligacoes.GetVisualDescendants().OfType<Button>().Last());
    Caso("aviso do Copilot", opcoes.TituloDaLigacao.Text!.Contains("conversa nova"));
    Foto(central, "copilot");
    central.Close();
    var fila = new Aprovacoes();
    var pedido = new Pedido("Copilot", projeto, false, "Título", "Texto", "t1");
    var um = fila.Pedir(pedido, default);
    var dois = fila.Pedir(pedido with { Agente = "Codex" }, default);
    fila.Alternar();
    Caso("aprovação identifica o agente", fila.Acao.Text!.Contains("Copilot") && fila.Quem.Length == 2);
    Foto(fila, "fila");
    Clicar(fila.Nao);
    Dispatcher.UIThread.RunJobs();
    Caso("recusa e troca de agente", um.IsCompletedSuccessfully && !um.Result && fila.Acao.Text!.Contains("Codex") && !fila.Sim.IsEnabled);
    void Esperar(Func<bool> pronto)
    {
        var tempo = Stopwatch.StartNew();
        var espera = new DispatcherFrame();
        using var timer = DispatcherTimer.Run(() =>
        {
            if (!pronto() && tempo.ElapsedMilliseconds < 3000) return true;
            espera.Continue = false;
            return false;
        }, TimeSpan.FromMilliseconds(10));
        Dispatcher.UIThread.PushFrame(espera);
        if (!pronto()) throw new TimeoutException();
    }
    Esperar(() => fila.Sim.IsEnabled);
    Clicar(fila.Sim);
    Dispatcher.UIThread.RunJobs();
    Caso("aprova só o segundo", dois.IsCompletedSuccessfully && dois.Result && !fila.IsVisible);
    if (!OperatingSystem.IsWindows())
    {
        var curto = CanalAprovacoes.Endereco("/home/eu/.config/Claudenete");
        var longa = "/home/" + new string('ã', 60) + "/.config/Claudenete";
        var tmpdir = Environment.GetEnvironmentVariable("TMPDIR");
        Environment.SetEnvironmentVariable("TMPDIR", projeto);
        Caso("o canal não muda com o TMPDIR", Path.GetTempPath().StartsWith(projeto) && curto == "/home/eu/.config/Claudenete/aprovacoes.sock" &&
            CanalAprovacoes.Endereco("/home/eu/.config/Claudenete") == curto);
        var curtinho = CanalAprovacoes.Endereco(longa);
        Caso("pasta comprida demais ganha um caminho curto e fixo", curtinho.StartsWith("/tmp/claudenete-") && curtinho.Length < 104 &&
            curtinho != CanalAprovacoes.Endereco(longa + "2"));
        Environment.SetEnvironmentVariable("TMPDIR", tmpdir);
    }
    var nomeCanal = Guid.NewGuid().ToString();
    using var canal = new CanalAprovacoes(Dispatcher.UIThread, (p, ct) => fila.Pedir(p, ct), nomeCanal);
    _ = canal.Escutar();
    var cliente = Task.Run(() => CanalAprovacoes.Consultar(pedido, nomeCanal));
    Esperar(() => fila.Quem.Length == 1);
    fila.Alternar();
    Clicar(fila.Nao);
    Esperar(() => cliente.IsCompleted);
    Caso("recusa pelo canal de aprovação", cliente.Result == false);
    fila.Close();
    var avatar = new Personagem(cfg) { PodeFechar = true };
    avatar.Show();
    _ = avatar.Fila.Pedir(pedido, default);
    Foto(avatar, "sino");
    Caso("sino com nome do agente", avatar.Sino.IsVisible && avatar.QuemPede.Text == "Copilot");
    avatar.Close();
    foreach (bool aceitar in new[] { false, true })
    {
        using var abriu = Window.WindowOpenedEvent.AddClassHandler<Confirmacao>((janela, _) =>
            Dispatcher.UIThread.Post(() =>
            {
                if (aceitar) Clicar(janela.Sim);
                else janela.Close();
            }));
        Caso($"confirmação local, aceitar={aceitar}", PedidoLocal.Confirmar(banco.Projetos().Single(), pedido) == aceitar);
    }
}
finally
{
    Environment.CurrentDirectory = raiz;
    Directory.Delete(temp, true);
}
