using System.IO;
using System.Text.Json;

namespace Claudenete;

/// <summary>O que ela lembra entre uma abertura e outra. Posição em pixels da tela.</summary>
public class Config
{
    /// <summary>No Linux, ~/.config/Claudenete. DoNotVerify: sem ele o caminho vem vazio quando a pasta ainda não existe.</summary>
    public static readonly string Pasta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Claudenete");
    static readonly string Arquivo = Path.Combine(Pasta, "config.json");

    public int? X { get; set; }
    public int? Y { get; set; }
    public double Largura { get; set; } = 340; // esta não é em pixels: acompanha a escala do monitor
    public string Som { get; set; } = Aviso.Padrao;
    public int Volume { get; set; } = Aviso.VolumePadrao; // de 0 a 100
    public string Personalidade { get; set; } = "";
    public bool Silencioso { get; set; }
    public bool SilenciarEmJogo { get; set; } = true;
    public bool AbrirComWindows { get; set; } = true;
    public bool AbrirComClaude { get; set; } = true;
    public string Daily { get; set; } = "Lista"; // Desligada, Lista ou Claude; por enquanto, só no Linux
    public int DailyHora { get; set; } = 9 * 60; // em minutos desde a meia-noite
    public string DailyDia { get; set; } = ""; // o último dia em que ela chamou
    public bool AparecerNoAviso { get; set; } = true; // minimizada ou na bandeja, ela vem avisar e volta; por enquanto, só no Linux
    public bool MinimizarSozinha { get; set; } // depois de um tempo sem ninguém mexer nela; por enquanto, só no Linux
    public string AbrirEm { get; set; } = ""; // o último lugar escolhido para abrir projetos
    public Dictionary<string, DateTime> Pastas { get; set; } = []; // as que já estiveram na lista de projetos, e quando foram usadas

    public static Config Ler()
    {
        try { return JsonSerializer.Deserialize<Config>(File.ReadAllText(Arquivo)) ?? new(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    public void Salvar()
    {
        try
        {
            Directory.CreateDirectory(Pasta);
            File.WriteAllText(Arquivo, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // só perde a lembrança
    }
}
