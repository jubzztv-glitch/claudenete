using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Claudenete;

/// <summary>Uma sessão aberta do Claude Code, do registro que ele mesmo mantém: em que processo e programa ela roda.</summary>
public partial record Sessao(string Id, int Processo, string Pasta, string Programa, string Titulo, bool Parada = false, DateTime Desde = default)
{
    /// <summary>No meio de um trabalho ou esperando resposta. As versões que não contam o estado ficam de fora.</summary>
    public bool Ocupada => !Parada && Desde != default;

    public static Dictionary<string, Sessao> Ler(string raiz)
    {
        var achadas = new Dictionary<string, Sessao>();
        try
        {
            foreach (var arquivo in Directory.EnumerateFiles(raiz, "*.json")) // ao lado há chaves (.key), que não interessam
                if (LerUma(arquivo) is { } sessao) achadas[sessao.Id] = sessao;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return achadas;
    }

    /// <summary>As deste computador. O registro de uma que caiu fica para trás, então confere se o processo existe.</summary>
    public static Dictionary<string, Sessao> Ler()
    {
        var todas = Ler(Path.Combine(Projeto.PastaDoClaude, "sessions"));
        foreach (var (id, sessao) in todas)
            if (!Vive(sessao.Processo)) todas.Remove(id);
        return todas;
    }

    /// <summary>Janela fechada sem despedida: a conversa parada que não está mais no registro já acabou. O Codex e o Copilot
    /// não têm registro, e as paradas deles se acumulariam na lista.</summary>
    public static bool Acabou(Aberta aberta, Dictionary<string, Sessao> sessoes) =>
        aberta.Momento == Momento.Ociosa && (aberta.Agente != Evento.Claude || sessoes.Count > 0 && !sessoes.ContainsKey(aberta.Sessao));

    static bool Vive(int processo)
    {
#if LINUX
        // O nome do processo pode ser o da versão (2.1.330); a linha de comando diz quem ele é.
        try { return File.ReadAllText($"/proc/{processo}/cmdline").Contains("claude", StringComparison.OrdinalIgnoreCase); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
#else
        try { using var p = Process.GetProcessById(processo); return p.ProcessName is "claude" or "node" or "bun"; }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return false; }
#endif
    }

    static Sessao? LerUma(string arquivo)
    {
        try
        {
            using var aberto = new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var json = JsonDocument.Parse(aberto);
            if (json.RootElement is not { ValueKind: JsonValueKind.Object } raiz) return null;
            string Texto(string campo) => raiz.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
            return Texto("sessionId") is { Length: > 0 } id && raiz.TryGetProperty("pid", out var pid) && pid.TryGetInt32(out var processo)
                ? new(id, processo, Projeto.Arrumar(Texto("cwd")) ?? "", Texto("entrypoint"), Texto("name"),
                    Texto("status") == "idle", raiz.TryGetProperty("statusUpdatedAt", out var mudou) && mudou.TryGetInt64(out var hora) ? DateTime.UnixEpoch.AddMilliseconds(hora) : default) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException
            or InvalidOperationException or ArgumentOutOfRangeException) { return null; } // um campo de outro tipo
    }

#if !LINUX
    /// <summary>Traz para a frente a janela onde a conversa está. Falso se não achou nenhuma.</summary>
    public static bool Mostrar(Sessao? sessao, string pasta)
    {
        if (sessao is { Pasta.Length: > 0 }) pasta = sessao.Pasta;
        if (sessao?.Programa == "claude-desktop")
        {
            Process.Start(new ProcessStartInfo("claude://code/main-window") { UseShellExecute = true })?.Dispose();
            return true;
        }
        if (sessao is not null && sessao.Programa != "claude-vscode" && Focar(JanelaDoTerminal(sessao.Processo))) return true;
        // O VS Code e os parentes dele, com a pasta já aberta, só trazem a janela dela.
        if (sessao is not null && Editor(sessao.Processo) is { } editor && Directory.Exists(pasta))
        {
            Process.Start(new ProcessStartInfo(editor) { ArgumentList = { pasta }, WorkingDirectory = pasta })?.Dispose();
            return true;
        }
        if (sessao is not null && sessao.Programa != "claude-vscode" && Ancestral(sessao.Processo) is { } dono && dono.Nome != "Code") return Focar(dono.Janela);
        if (pasta == "" || !Directory.Exists(pasta) || Destino.Achar().Find(d => d.Nome == "VS Code") is not { } code) return false;
        code.Abrir(pasta);
        return true;
    }

    /// <summary>Traz o terminal onde este programa está rodando.</summary>
    public static bool MostrarTerminal(string programa)
    {
        foreach (var processo in Process.GetProcessesByName(programa))
            using (processo)
                if (Focar(JanelaDoTerminal(processo.Id))) return true;
        return false;
    }

    /// <summary>O terminal novo do Windows não é pai do processo; quem sabe dele é o console.</summary>
    static nint JanelaDoTerminal(int processo)
    {
        const uint donoDeTodos = 3;
        if (!AttachConsole(processo)) return 0;
        try { return GetConsoleWindow() is var console and not 0 ? GetAncestor(console, donoDeTodos) : 0; }
        finally { FreeConsole(); }
    }

    /// <summary>O VS Code ou um parente dele, se a conversa roda dentro de um: o caminho do programa.</summary>
    public static string? Editor(int processo) => Ancestral(processo, Editores) is { Caminho: { } caminho } ? caminho : null;

    static readonly string[] Editores = ["Code", "Code - Insiders", "Cursor", "Windsurf", "VSCodium"];

    /// <summary>O primeiro programa com janela, subindo de quem abriu o processo. Com nomes, o primeiro que tiver um deles.</summary>
    static (string Nome, nint Janela, string? Caminho)? Ancestral(int processo, string[]? nomes = null)
    {
        const int longe = 12;
        try
        {
            for (var i = 0; i < longe && processo > 0; i++)
            {
                using var p = Process.GetProcessById(processo);
                if (nomes is null && p.MainWindowHandle != 0) return (p.ProcessName, p.MainWindowHandle, null);
                if (nomes is null && p.ProcessName == "Code") return ("Code", 0, null);
                if (nomes?.Contains(p.ProcessName, StringComparer.OrdinalIgnoreCase) == true) return (p.ProcessName, 0, p.MainModule?.FileName);
                if (p.MainWindowHandle != 0) return null; // a conversa está na janela de outro programa
                if (NtQueryInformationProcess(p.Handle, 0, out var dados, Marshal.SizeOf<Dados>(), out _) != 0) return null;
                processo = (int)dados.Pai;
            }
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception) { } // já fechou, ou não é nosso
        return null;
    }

    static bool Focar(nint janela)
    {
        const int restaurar = 9;
        if (janela == 0 || !IsWindowVisible(janela)) return false;
        if (IsIconic(janela)) ShowWindow(janela, restaurar);
        return SetForegroundWindow(janela);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Dados { public nint Saida, Peb, Afinidade, Prioridade, Id, Pai; }

    [LibraryImport("ntdll.dll")] private static partial int NtQueryInformationProcess(nint processo, int oQue, out Dados dados, int tamanho, out int lido);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool AttachConsole(int processo);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool FreeConsole();
    [LibraryImport("kernel32.dll")] private static partial nint GetConsoleWindow();
    [LibraryImport("user32.dll")] private static partial nint GetAncestor(nint janela, uint qual);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool IsWindowVisible(nint janela);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool IsIconic(nint janela);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool ShowWindow(nint janela, int como);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetForegroundWindow(nint janela);
#endif
}
