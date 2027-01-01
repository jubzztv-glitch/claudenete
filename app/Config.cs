using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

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
    public double? LarguraCentral { get; set; }
    public double? AlturaCentral { get; set; }
    public bool PaineisRecolhidos { get; set; } // só os de baixo: nas laterais sobra espaço
    public int Versao { get; set; } = 2;
    public PreferenciasAgentes Agentes { get; set; } = new();
    public string AvatarAtivo { get; set; } = Catalogo.Original;
    public Dictionary<string, Perfil> Perfis { get; set; } = [];
    string? indisponivel;
    internal void UsarOriginal() => indisponivel = AvatarAtivo;
    internal void Escolher(string id) => (AvatarAtivo, indisponivel) = (id, null);
    [JsonIgnore] public Avatar Atual => Catalogo.Obter(AvatarAtivo == indisponivel ? Catalogo.Original : AvatarAtivo);
    [JsonIgnore] public Perfil Perfil => Perfis.TryGetValue(Atual.Id, out var p) && p != null ? p : Perfis[Atual.Id] = new()
    {
        Aparencia = Figurino.Conferir(null, Atual.Id),
        Personalidade = Atual.Bicho ? "Padrão" : "",
        Som = Atual.Bicho ? Atual.SomDaBatida! : Aviso.Padrao
    };
    [JsonIgnore] public string Som { get => Perfil.Som; set => Perfil.Som = value; }
    [JsonIgnore] public int Volume { get => Perfil.Volume; set => Perfil.Volume = value; }
    [JsonIgnore] public string Personalidade { get => Perfil.Personalidade; set => Perfil.Personalidade = value; }
    [JsonIgnore] public AparenciaAvatar Aparencia { get => Perfil.Aparencia; set => Perfil.Aparencia = value; }
    public bool Silencioso { get; set; }
    public bool SilenciarEmJogo { get; set; } = true;
    public bool AbrirComWindows { get; set; } = true;
    public bool AbrirComClaude { get; set; } = true;
    public string AbrirEm { get; set; } = ""; // o último lugar escolhido para abrir projetos
    public string AbrirCom { get; set; } = ""; // e o agente
    public Dictionary<string, DateTime> Pastas { get; set; } = []; // as que já estiveram na lista de projetos, e quando foram usadas

#if LINUX
    public bool AparecerNoAviso { get; set; } = true;
    public bool MinimizarSozinha { get; set; }
#endif

    public static Config Converter(string json)
    {
        var config = JsonSerializer.Deserialize<Config>(json) ?? new();
        config.Perfis ??= [];
        config.Pastas ??= [];
        config.Agentes ??= new();
        config.Agentes.Bugs ??= new();
        config.Agentes.Anotacoes ??= new();
        config.Agentes.Lembretes ??= new();
        config.Agentes.Daily ??= new();
        if (config.Perfis.Count == 0)
            config.Perfis[Catalogo.Original] = JsonSerializer.Deserialize<Perfil>(json) ?? new();
        config.Versao = 2;
        config.AvatarAtivo = config.Atual.Id;
        config.Perfil.Conferir(config.Atual);
        return config;
    }

    public static Config Ler()
    {
        foreach (var caminho in new[] { Arquivo, Arquivo + ".bak" })
        {
            try
            {
                var config = Converter(File.ReadAllText(caminho));
                if (caminho != Arquivo) config.Agentes.Ativa = false;
                return config;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
        }
        return new();
    }

    public void Salvar() => SalvarEm(Pasta);

    internal bool SalvarEm(string pasta)
    {
        var arquivo = Path.Combine(pasta, "config.json");
        var temporario = arquivo + ".tmp";
        try
        {
            Directory.CreateDirectory(pasta);
            File.WriteAllText(temporario, JsonSerializer.Serialize(this));
            if (File.Exists(arquivo)) File.Replace(temporario, arquivo, arquivo + ".bak");
            else File.Move(temporario, arquivo);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}

public sealed class PreferenciasAgentes
{
    // A antiga chave Ativa era só uma prévia. Exigir adesão explícita à autorização global.
    [JsonPropertyName("AtivaGlobal")]
    public bool Ativa { get; set; }
    public bool Claude { get; set; }
    public bool Codex { get; set; }
    public bool Copilot { get; set; }
    public bool EditarDeOutros { get; set; }
    public PermissaoAgentes Bugs { get; set; } = new();
    public PermissaoAgentes Anotacoes { get; set; } = new();
    public PermissaoAgentes Lembretes { get; set; } = new();
    public PermissaoAgentes Daily { get; set; } = new();
}

public sealed class PermissaoAgentes
{
    public bool Criar { get; set; }
    public bool Editar { get; set; }
    public bool Confirmar { get; set; } = true;
}
