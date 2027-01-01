using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Claudenete;

/// <summary>Liga o Codex e o Copilot a ela: os hooks contam o que eles fazem, e a habilidade ensina a registrar na Central.
/// Fica tudo na pasta da pessoa, e só muda quando ela clica em Conectar ou Desconectar. O Claude tem o plugin.</summary>
internal sealed class Ligacao(string agente, string casa, string programa)
{
    public static readonly string[] Quais = [Evento.Codex, Evento.Copilot];
    static readonly JsonSerializerOptions Formato = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static Ligacao De(string agente) => new(agente, FimDeTurno.Casa(agente), Environment.ProcessPath!);

    bool Codex => agente == Evento.Codex;
    string Hooks => Codex ? Path.Combine(casa, "hooks.json") : Path.Combine(casa, "hooks", "claudenete.json");
    string Habilidade => Path.Combine(casa, "skills", "claudenete-registrar", "SKILL.md");
    /// <summary>O que só os nossos hooks têm.</summary>
    string[] Marcas => [$"127.0.0.1:{Escuta.Porta}/evento/{agente}/", ArquivoDaily(agente)];

    /// <summary>Usa o agente neste computador: sem isso não há o que conectar.</summary>
    public bool Existe => Directory.Exists(casa);

    public bool Ligada
    {
        get
        {
            try { return File.Exists(Hooks) && File.ReadAllText(Hooks).Contains(Marcas[0]); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        }
    }

#if LINUX
    string Contexto => "cat \"${XDG_CONFIG_HOME:-$HOME/.config}/Claudenete/" + ArquivoDaily(agente) + "\" 2>/dev/null";
#else
    string Contexto => $"cd /d %APPDATA%\\Claudenete 2>nul && type {ArquivoDaily(agente)} 2>nul";
#endif

    public void Ligar()
    {
        var dados = Codex ? Ler() : new JsonObject { ["version"] = 1 }; // no Copilot o arquivo é inteiro nosso
        var hooks = SemNossos(dados);
        void Somar(string nome, JsonObject nosso)
        {
            if (hooks[nome] is JsonArray lista) lista.Add(nosso);
            else hooks[nome] = new JsonArray(nosso);
        }
        foreach (var nome in Eventos) Somar(nome, Entrada(nome));
        // O do Codex é lido a cada pedido; o Copilot só aceita contexto no começo da conversa.
        if (Codex) Somar("UserPromptSubmit", Grupo(Comando(Contexto), false));
        else Somar("SessionStart", Execucao(Contexto));

        dados["hooks"] = hooks;
        EscreverHabilidade();
        Gravar(Hooks, dados.ToJsonString(Formato));
    }

    public void Desligar()
    {
        if (Codex && File.Exists(Hooks))
        {
            var dados = Ler();
            var hooks = SemNossos(dados);
            dados["hooks"] = hooks;
            if (hooks.Count == 0 && dados.Count == 1) File.Delete(Hooks);
            else Gravar(Hooks, dados.ToJsonString(Formato));
        }
        else File.Delete(Hooks);
        if (Path.GetDirectoryName(Habilidade) is { } pasta && Directory.Exists(pasta))
        {
#if LINUX
            File.Delete(Habilidade);
            if (!Directory.EnumerateFileSystemEntries(pasta).Any()) Directory.Delete(pasta);
#else
            Directory.Delete(pasta, true);
#endif
        }
    }

    /// <summary>Numa versão nova ou instalada em outro lugar, a habilidade acompanha. Os hooks não mudam sozinhos: o Codex pediria
    /// para a pessoa aprovar tudo de novo.</summary>
    public void Atualizar()
    {
        try
        {
            if (!Ligada) return;
#if LINUX
            // O Copilot não pede aprovação, e o arquivo é inteiro nosso: dá para trocar sozinho o hook que não funcionava em português.
            if (!Codex && File.ReadAllText(Hooks).Contains("--connect-timeout 0.3")) { Ligar(); return; }
#endif
            EscreverHabilidade();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Trace.WriteLine($"A habilidade do {agente} ficou como estava: {e.Message}"); }
    }

    string[] Eventos => Codex
        ? ["UserPromptSubmit", "PreToolUse", "PostToolUse", "PermissionRequest", "Stop", "Interrupt", "SessionEnd"]
        // Sem o PreToolUse: no Copilot, se ele falhar, a ferramenta é negada.
        : ["UserPromptSubmit", "PostToolUse", "PostToolUseFailure", "Notification", "ErrorOccurred", "Stop", "SessionEnd"];

    string Linha(string nome) =>
#if LINUX
        // Tempo sempre inteiro: em português o curl do Ubuntu 22.04 espera vírgula, recusa o 0.3 e não envia nada.
        $"curl -q -s -o /dev/null --noproxy '*' --connect-timeout 1 -m 1 -H X-Claudenete:1 -H X-Claudenete-Pid:$$ --data-binary @- http://127.0.0.1:{Escuta.Porta}/evento/{agente}/{nome} >/dev/null 2>&1";
#else
        $"%SystemRoot%\\System32\\curl.exe -s -o nul --noproxy * --connect-timeout 0.3 -m 1 -H X-Claudenete:1 --data-binary @- http://127.0.0.1:{Escuta.Porta}/evento/{agente}/{nome} >nul 2>nul";
#endif

    JsonObject Entrada(string nome)
    {
        var linha = Linha(nome);
        // Estes três o Codex espera: soltos, ele poderia fechar antes de entregar.
        return Codex ? Grupo(Comando(linha), nome is not ("Stop" or "Interrupt" or "SessionEnd")) : Execucao(linha);
    }

#if LINUX
    static string Comando(string linha) => $"sh -c {Programas.Literal(linha + " || :")} 2>/dev/null || :";

    static JsonObject Execucao(string linha) => new()
        { ["type"] = "command", ["bash"] = Comando(linha), ["timeoutSec"] = 3 };
#else
    /// <summary>Entre aspas, para valer no cmd e no PowerShell, e sempre com fim normal: ela fechada não pode atrapalhar o agente.</summary>
    static string Comando(string linha) => $"{Cmd} /d /s /c \"{linha} & exit /b 0\"";
    static readonly string Cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");

    static JsonObject Execucao(string linha) => new()
        { ["type"] = "command", ["exec"] = Cmd, ["args"] = new JsonArray("/d", "/s", "/c", $"{linha} & exit /b 0"), ["timeoutSec"] = 3 };
#endif

    static JsonObject Grupo(string comando, bool solto)
    {
        var hook = new JsonObject { ["type"] = "command", ["command"] = comando, ["timeout"] = 3 };
        if (solto) hook["async"] = true;
        return new() { ["hooks"] = new JsonArray(hook) };
    }

    /// <summary>O arquivo do Codex pode ter hooks da pessoa. Se não der para entender, é melhor não mexer.</summary>
    JsonObject Ler()
    {
        if (!File.Exists(Hooks)) return [];
        try
        {
#if LINUX
            if (new FileInfo(Hooks).LinkTarget != null)
                throw new InvalidOperationException($"O arquivo {Hooks} é um link. Não mexi nele.");
#endif
            if (JsonNode.Parse(File.ReadAllText(Hooks)) is JsonObject dados && dados["hooks"] is null or JsonObject)
            {
#if LINUX
                if (dados.ContainsKey("hooks") && (dados["hooks"] is not JsonObject hooks || hooks.Any(p => p.Value is not JsonArray)))
                    throw new JsonException("Lista de hooks inválida.");
#endif
                return dados;
            }
        }
        catch (JsonException e) { Trace.WriteLine(e.Message); }
#if LINUX
        catch (ArgumentException e) { Trace.WriteLine(e.Message); } // chave duplicada
#endif
        throw new InvalidOperationException($"Não entendi o arquivo {Hooks}, e não mexi nele.");
    }

    JsonObject SemNossos(JsonObject dados)
    {
        var hooks = (dados["hooks"] as JsonObject)?.DeepClone() as JsonObject ?? [];
        foreach (var (nome, grupos) in hooks.ToArray())
        {
            if (grupos is not JsonArray lista) continue;
#if LINUX
            if (lista.Count == 0) continue;
            foreach (var grupo in lista.OfType<JsonObject>().ToArray())
            {
                if (grupo["hooks"] is not JsonArray comandos || comandos.Count == 0) continue;
                foreach (var item in comandos.OfType<JsonObject>().ToArray())
                    // Pelo endereço, e não pelo comando inteiro: os de uma versão anterior também saem.
                    if (item["command"] is JsonValue valor && valor.TryGetValue<string>(out var linha) &&
                        (linha.Contains(Marcas[0]) || linha.Contains("/Claudenete/" + Marcas[1]))) comandos.Remove(item);
                if (comandos.Count == 0) lista.Remove(grupo);
            }
#else
            foreach (var grupo in lista.ToArray())
                if (grupo is not null && Marcas.Any(grupo.ToJsonString(Formato).Contains)) lista.Remove(grupo);
#endif
            if (lista.Count == 0) hooks.Remove(nome);
        }
        return hooks;
    }

    void EscreverHabilidade()
    {
        using var recurso = new StreamReader(typeof(Ligacao).Assembly.GetManifestResourceStream("registrar.md")!);
        var sandbox = Codex ? "\nO comando grava na pasta da pessoa e fala com o app aberto, e de dentro do sandbox nada disso funciona. Peça para rodar fora dele logo na primeira vez, " +
            "com `sandbox_permissions` em `require_escalated` e uma justificativa curta, como \"Salvar a anotação na Claudenete\".\n" : "";
#if LINUX
        var texto = recurso.ReadToEnd().Replace("\r\n", "\n").Replace("name: registrar", "name: claudenete-registrar")
            .Replace(" Claude.", $" {agente}.").Replace(" Claude ", $" {agente} ")
            .Replace("Exemplo de criação:", sandbox + "\nExemplo de criação:")
            .Replace("programa=\"${XDG_DATA_HOME:-$HOME/.local/share}/Claudenete/Claudenete\"", "programa=" + Programas.Literal(programa));
#else
        var texto = recurso.ReadToEnd().Replace("\r\n", "\n").Replace("{AGENTE}", agente).Replace("{SANDBOX}", sandbox).Replace("{PROGRAMA}", programa.Replace("'", "''"));
#endif
        if (!File.Exists(Habilidade) || File.ReadAllText(Habilidade) != texto) Gravar(Habilidade, texto);
    }

    static void Gravar(string arquivo, string texto)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(arquivo)!);
#if LINUX
        var temporario = arquivo + "." + Path.GetRandomFileName();
        using (var saida = new FileStream(temporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(temporario, File.Exists(arquivo) ? File.GetUnixFileMode(arquivo) : UnixFileMode.UserRead | UnixFileMode.UserWrite);
            saida.Write(Encoding.UTF8.GetBytes(texto));
        }
        File.Move(temporario, arquivo, true);
#else
        File.WriteAllText(arquivo + ".tmp", texto, new UTF8Encoding(false));
        File.Move(arquivo + ".tmp", arquivo, true);
#endif
    }

    static string ArquivoDaily(string agente) => $"daily-{agente.ToLowerInvariant()}.json";

    /// <summary>O pedido de registrar na Daily, que os hooks entregam a cada um. Sem permissão, ou com ela fechada, não há pedido.</summary>
    public static void EntregarDaily(PreferenciasAgentes? regras)
    {
        foreach (var agente in Quais)
        {
            var arquivo = Path.Combine(Config.Pasta, ArquivoDaily(agente));
            try
            {
                if (regras is null || regras.Avaliar(agente, Recurso.Daily) == Permissao.Bloquear) { File.Delete(arquivo); continue; }
                var texto = Personalidade.PedirDaily("claudenete-registrar").Trim();
                Directory.CreateDirectory(Config.Pasta);
                File.WriteAllText(arquivo, agente == Evento.Codex
                    ? JsonSerializer.Serialize(new { hookSpecificOutput = new { hookEventName = "UserPromptSubmit", additionalContext = texto } })
                    : JsonSerializer.Serialize(new { additionalContext = texto }));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Trace.WriteLine($"O {agente} não vai registrar sozinho: {e.Message}"); }
        }
    }
}
