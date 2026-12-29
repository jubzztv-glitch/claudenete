using System.Diagnostics;

namespace Claudenete;

public partial record Sessao
{
    /// <summary>Traz para a frente a janela onde a conversa está. Falso se não achou, como nas do terminal, que ela ainda não sabe achar.</summary>
    public static bool Mostrar(Sessao? sessao, string pasta)
    {
        if (sessao is { Pasta.Length: > 0 }) pasta = sessao.Pasta;
        if (sessao?.Programa == "claude-desktop")
        {
            Process.Start(Destino.Link("claude://code/main-window"))?.Dispose();
            return true;
        }
        if (sessao is not null && sessao.Programa != "claude-vscode") return false;
        // O VS Code com a pasta já aberta só traz a janela dela.
        if (!Directory.Exists(pasta) || Destino.Achar().Find(d => d.Nome == "VS Code") is not { } code) return false;
        code.Abrir(pasta);
        return true;
    }
}
