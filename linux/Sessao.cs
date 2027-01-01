using System.ComponentModel;
using System.Diagnostics;

namespace Claudenete;

public partial record Evento
{
    internal List<int>? Linhagem { get; init; }
}

public partial record Aberta
{
    internal List<int>? Linhagem { get; init; }
}

public partial record Sessao
{
    public static bool Mostrar(Aberta aberta)
    {
        if (aberta.Agente == Evento.Claude) return Mostrar(Ler().GetValueOrDefault(aberta.Sessao), aberta.Pasta);
        // O shell do hook já saiu. A conversa, o terminal e o editor continuam na mesma linhagem.
        if (aberta.Linhagem is { } origem && IrAoTerminal(origem, aberta.Projeto)) return true;
        if (aberta.Transcricao == "") return false;
        var cliente = Agentes.Cliente(aberta);
        var editor = cliente.Contains("idea", StringComparison.OrdinalIgnoreCase) || cliente.Contains("jetbrains", StringComparison.OrdinalIgnoreCase)
            ? "IntelliJ" : cliente.Contains("vscode", StringComparison.OrdinalIgnoreCase) ? "VS Code" : null;
        if (editor == null || !Directory.Exists(aberta.Pasta) || Destino.Achar().Find(d => d.Nome == editor) is not { } destino) return false;
        destino.Abrir(aberta.Pasta);
        return true;
    }

    /// <summary>Traz para a frente a janela onde a conversa está. Falso se não achou nenhuma.</summary>
    public static bool Mostrar(Sessao? sessao, string pasta)
    {
        if (sessao is { Pasta.Length: > 0 }) pasta = sessao.Pasta;
        if (sessao?.Programa == "claude-desktop")
        {
            Process.Start(Destino.Link("claude://code/main-window"))?.Dispose();
            return true;
        }
        if (sessao is not null && sessao.Programa != "claude-vscode") return IrAoTerminal(sessao.Processo, Path.GetFileName(pasta));
        // O VS Code e os parentes dele, com a pasta já aberta, só trazem a janela dela. Sem o comando, vai direto à janela.
        if (sessao is not null && Parente(sessao.Processo) is { } parente)
        {
            if (!Directory.Exists(pasta) || Programas.Achar(parente) is not { } comando) return IrAoTerminal(sessao.Processo, Path.GetFileName(pasta));
            Process.Start(new ProcessStartInfo(comando, [pasta]) { WorkingDirectory = pasta })?.Dispose();
            return true;
        }
        if (!Directory.Exists(pasta) || Destino.Achar().Find(d => d.Nome == "VS Code") is not { } code) return false;
        code.Abrir(pasta);
        return true;
    }

    /// <summary>O editor parente do VS Code em que a conversa roda. Nulo se for o próprio VS Code, ou nenhum.</summary>
    static string? Parente(int processo) =>
        Processos.Linhagem(processo).Select(p => Processos.Nome(p).ToLowerInvariant()).FirstOrDefault(n => n is "code-insiders" or "cursor" or "windsurf" or "codium");

    /// <summary>Um terminal, ou o de dentro do VS Code ou do IntelliJ: o primeiro programa com janela, subindo de quem abriu o processo.</summary>
    static bool IrAoTerminal(int processo, string projeto) => IrAoTerminal(Processos.Linhagem(processo), projeto);

    static bool IrAoTerminal(List<int> linhagem, string projeto)
    {
        var janelas = Janelas.Abertas();
        foreach (var dono in linhagem)
        {
            if (Processos.Nome(dono).StartsWith("gnome-terminal") &&
                linhagem.Select(p => Processos.Variavel(p, "GNOME_TERMINAL_SCREEN")).FirstOrDefault(a => a != null) is { } aba && IrParaAba(aba)) return true;
            var dele = janelas.FindAll(j => j.Processo == dono);
            if (dele.Count == 0) continue;
            // Várias janelas do mesmo programa: o VS Code e o IntelliJ põem a pasta no título. Sem isso, vale a usada por último.
            Janelas.Focar((dele.FindLast(j => projeto != "" && j.Titulo.Contains(projeto, StringComparison.OrdinalIgnoreCase)) ?? dele[^1]).Id);
            return true;
        }
        return false;
    }

    /// <summary>O terminal do Ubuntu tem um só processo para todas as janelas, mas sabe ir para a aba certa: é o que a busca do sistema usa.</summary>
    static bool IrParaAba(string aba)
    {
        if (Programas.Achar("gdbus") is not { } gdbus) return false;
        // A hora no relógio do X11, que é o do sistema desde que ligou. Sem ela, o Ubuntu acha que a janela quer roubar a vez e não a traz para a frente.
        var agora = (uint)(long)Stopwatch.GetElapsedTime(0).TotalMilliseconds; // dá a volta a cada 49 dias, como o do X11
        try
        {
            using var p = Process.Start(new ProcessStartInfo(gdbus, ["call", "--session", "--timeout", "1", "--dest", "org.gnome.Terminal",
                "--object-path", "/org/gnome/Terminal/SearchProvider", "--method", "org.gnome.Shell.SearchProvider2.ActivateResult",
                Path.GetFileName(aba).Replace('_', '-'), "[]", $"{agora}"]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            return p.WaitForExit(1500) && p.ExitCode == 0;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException) { return false; }
    }
}
