using System.Text;

namespace Claudenete;

/// <summary>O que o Linux conta sobre os processos em /proc.</summary>
static class Processos
{
    public static string Nome(int processo) => Encoding.UTF8.GetString(Ler(processo, "comm")).TrimEnd('\n');

    /// <summary>O processo, quem o abriu, quem abriu esse e assim por diante.</summary>
    public static List<int> Linhagem(int processo)
    {
        const int longe = 20;
        var linhagem = new List<int>();
        while (processo > 1 && linhagem.Count < longe)
        {
            linhagem.Add(processo);
            // "12 (nome qualquer) S 7 ...": o nome pode ter espaço e parêntese, então conta a partir do último.
            var ficha = Encoding.UTF8.GetString(Ler(processo, "stat"));
            var campos = ficha[(ficha.LastIndexOf(')') + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (campos.Length < 2 || !int.TryParse(campos[1], out processo)) break;
        }
        return linhagem;
    }

    /// <summary>Uma variável de quando o processo começou. Nula se não houver.</summary>
    public static string? Variavel(int processo, string nome) =>
        Encoding.UTF8.GetString(Ler(processo, "environ")).Split('\0').FirstOrDefault(v => v.StartsWith(nome + "="))?[(nome.Length + 1)..];

    static byte[] Ler(int processo, string oQue)
    {
        try { return File.ReadAllBytes($"/proc/{processo}/{oQue}"); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }
}
