namespace Claudenete;

public sealed record Avatar(string Id, string Nome, string Pacote, string[] Sons, string? SomDaBatida, bool Bicho = false)
{
    public string[] Tedio { get; init; } = ["soprar", "soprar", "celular"];
    public bool Deita { get; init; }

    public SomDoAviso Conferir(SomDoAviso som) =>
        new(Sons.Contains(som.Som) ? som.Som : Aviso.Padrao, Math.Clamp(som.Volume, 0, 100));
}

public static class Catalogo
{
    // O nome é Claudenei. O identificador ficou o antigo, porque já está gravado nas configurações salvas.
    public const string Nei = "claudinei";
    public const string Original = "claudenete";
    static readonly string[] Comuns = ["Gota", Aviso.Padrao, "Vidro", "Sopro", "Toque", "Robozinha"];
    public static readonly Avatar[] Todos = [
        new(Original, "Claudenete", "busto.zip", [.. Comuns, Aviso.TocToc], Aviso.TocToc),
        new(Nei, "Claudenei", "claudinei.zip", [.. Comuns, Aviso.TocToc], Aviso.TocToc)
            { Tedio = ["cocar", "bracos", "celular"], Deita = true },
        new("kyra", "Kyra", "kyra.bicho", [.. Comuns, "Latido"], "Latido", true),
        new("lua", "Lua", "lua.bicho", [.. Comuns, "Latidinho"], "Latidinho", true),
        new("estrela", "Estrela", "estrela.bicho", [.. Comuns, "Miado"], "Miado", true)
    ];

    public static Avatar Obter(string id) => Todos.FirstOrDefault(a => a.Id == id) ?? Todos[0];
}

public sealed record SomDoAviso(string Som = Aviso.Padrao, int Volume = Aviso.VolumePadrao);

public sealed class Perfil
{
    public string Personalidade { get; set; } = "";
    public AparenciaAvatar Aparencia { get; set; } = new();
    public string Som { get; set; } = Aviso.Padrao;
    public int Volume { get; set; } = Aviso.VolumePadrao;
    static readonly StringComparer Comparador = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    public Dictionary<string, SomDoAviso> Projetos { get; set; } = new(Comparador);

    public SomDoAviso AvisoPara(string? pasta) =>
        pasta != null && Projeto.Arrumar(pasta) is { } chave && Projetos.TryGetValue(chave, out var ajuste)
            ? ajuste : new(Som, Volume);

    public void Definir(string? pasta, SomDoAviso ajuste)
    {
        if (pasta == null) (Som, Volume) = (ajuste.Som, ajuste.Volume);
        else if (Projeto.Arrumar(pasta) is { } chave) Projetos[chave] = ajuste;
    }

    public void Conferir(Avatar avatar)
    {
        Aparencia = Figurino.Conferir(Aparencia, avatar.Id);
        Personalidade = Claudenete.Personalidade.Para(avatar.Id).FirstOrDefault(p => p.Nome == Personalidade)?.Nome ?? "Padrão";
        Definir(null, avatar.Conferir(new(Som, Volume)));
        var anteriores = Projetos;
        Projetos = new(Comparador);
        if (anteriores != null)
            foreach (var (pasta, ajuste) in anteriores)
                if (ajuste != null) Definir(pasta, avatar.Conferir(ajuste));
    }
}
