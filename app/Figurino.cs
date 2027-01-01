using System.IO;
using System.Text.Json;

namespace Claudenete;

/// <summary>IDs persistidos independem dos rótulos e da integração de chat.</summary>
public sealed record AparenciaAvatar(string Cabelo = "longo", string Roupa = "trico",
                            string CorCabelo = "cobre", string CorRoupa = "petroleo", bool Barba = false, bool Bigode = false);

public record Cor(string Id, string Nome, byte R, byte G, byte B);

public static class Figurino
{
    public static readonly Dictionary<string, string> Cabelos = new()
    {
        ["longo"] = "Longo ondulado", ["curto"] = "Curto ondulado", ["coques"] = "Dois coques"
    };
    public static readonly Cor[] Fios = [
        new("cobre", "Cobre", 214, 108, 49), new("cacau", "Castanho", 111, 67, 50),
        new("mel", "Loiro mel", 237, 185, 95), new("ameixa", "Ameixa", 146, 69, 118)];
    public static readonly Cor[] Tecidos = [
        new("petroleo", "Petróleo", 54, 86, 94), new("vinho", "Vinho", 148, 51, 74),
        new("salvia", "Sálvia", 91, 146, 121), new("lavanda", "Lavanda", 147, 124, 185)];

    public static readonly Dictionary<string, string> CortesNei = new()
    {
        ["normal"] = "Normal", ["careca"] = "Careca", ["comprido"] = "Comprido", ["baguncado"] = "Bagunçado"
    };
    public static readonly Dictionary<string, string> RoupasNei = new()
    {
        ["camiseta"] = "Camiseta", ["social"] = "Camisa social", ["moletom"] = "Moletom com capuz"
    };

    public static AparenciaAvatar Conferir(AparenciaAvatar? v, string id = Catalogo.Original)
    {
        if (Catalogo.Obter(id).Bicho) return new(v?.Cabelo ?? "", CorCabelo: v?.CorCabelo ?? "");
        if (id == Catalogo.Nei)
        {
            if (v == null || v.Roupa == "trico") return new("normal", "camiseta", "cacau");
            return new(
                v.Cabelo != null && CortesNei.ContainsKey(v.Cabelo) ? v.Cabelo : "normal",
                v.Roupa != null && RoupasNei.ContainsKey(v.Roupa) ? v.Roupa : "camiseta",
                Fios.FirstOrDefault(c => c.Id == v.CorCabelo)?.Id ?? "cacau",
                Tecidos.FirstOrDefault(c => c.Id == v.CorRoupa)?.Id ?? "petroleo", v.Barba, v.Bigode);
        }
        return v is null ? new() : new(
            v.Cabelo is not null && Cabelos.ContainsKey(v.Cabelo) ? v.Cabelo : "longo",
            "trico",
            Fios.FirstOrDefault(c => c.Id == v.CorCabelo)?.Id ?? Fios[0].Id,
            Tecidos.FirstOrDefault(c => c.Id == v.CorRoupa)?.Id ?? Tecidos[0].Id);
    }

    public static Pacote? Abrir(string busto)
    {
        if (Path.GetFileName(busto) != "busto.zip") return null;
        try { return new Pacote(Path.Combine(Path.GetDirectoryName(busto)!, "figurino.zip")); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException) { return null; }
    }

    static Cor Buscar(Cor[] cores, string id)
    {
        foreach (var cor in cores)
            if (cor.Id == id) return cor;
        throw new InvalidOperationException(id);
    }

    // O material cobre e o tricô petróleo têm paletas distintas no render original.
    // Preserva a luz local, o traço escuro e o alfa pré-multiplicado.
    // No Claudenei o brilho do cabelo puxa para a luz, e os riscos amarelos do toc-toc não são cabelo.
    public static void Pintar(Span<byte> pixels, AparenciaAvatar v, bool caneca, bool nei = false)
    {
        var fio = Buscar(Fios, v.CorCabelo);
        var tecido = Buscar(Tecidos, v.CorRoupa);
        bool pintarFio = fio != Fios[0], pintarTecido = tecido != Tecidos[0];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int b = pixels[i], g = pixels[i+1], r = pixels[i+2], a = pixels[i+3];
            if (a == 0) continue;
            if (pintarFio && r > g + 30 && g > b + 8 && r > 65 && b < 110)
            {
                if (caneca && (Math.Abs(r-226) + Math.Abs(g-116) + Math.Abs(b-62) < 12 ||
                               Math.Abs(r-170) + Math.Abs(g-78) + Math.Abs(b-46) < 12 ||
                               nei && Math.Abs(r-84) + Math.Abs(g-48) + Math.Abs(b-34) < 9)) continue; // o café
                int brilho = Math.Max(0, r - 214);
                if (nei)
                {
                    if (g * 4 > r * 3) continue;
                    pixels[i] = Clarear(b * fio.B / 49, 160, brilho, a);
                    pixels[i+1] = Clarear(g * fio.G / 108, 205, brilho, a);
                    pixels[i+2] = Clarear(r * fio.R / 214, 255, brilho, a);
                    continue;
                }
                pixels[i] = (byte)Math.Min(a, b * fio.B / 49 + brilho);
                pixels[i+1] = (byte)Math.Min(a, g * fio.G / 108);
                pixels[i+2] = (byte)Math.Min(a, r * fio.R / 214);
            }
            else if (pintarTecido && b > r + 10 && g > r + 6 && b <= 100 && b > g)
            {
                pixels[i] = (byte)Math.Min(a, tecido.B * b / 94);
                pixels[i+1] = (byte)Math.Min(a, tecido.G * g / 86);
                pixels[i+2] = (byte)Math.Min(a, tecido.R * r / 54);
            }
        }
    }

    /// <summary>36 é o brilho mais forte do cabelo cobre: vale uns dois quintos do caminho até a luz.</summary>
    static byte Clarear(int cor, int luz, int brilho, int alfa) =>
        (byte)Math.Clamp(cor + (luz - cor) * brilho * 38 / 3600, 0, alfa);

    /// <summary>Põe barba, bigode e sobrancelha numa cara, na cor do cabelo. Os quatro canais de pelos vêm de
    /// gerar_claudinei.py, em 4096 avos: barba, bigode, sobrancelha e quanto o pelo ali é escuro.</summary>
    public static void Pentear(Span<short> cara, ReadOnlySpan<short> pelos, AparenciaAvatar v)
    {
        const int um = 4096;
        var fio = Buscar(Fios, v.CorCabelo);
        // A cara é guardada como fração da cor da pele: azul, verde e vermelho.
        ReadOnlySpan<int> cheio = [fio.B * um / 220, fio.G * um / 238, fio.R * um / 254];
        for (int i = 0; i < cara.Length; i += 4)
        {
            int total = pelos[i] + pelos[i+1] + pelos[i+2];
            if (total == 0) continue;
            int cobre = (v.Barba ? pelos[i] : 0) + (v.Bigode ? pelos[i+1] : 0) + pelos[i+2];
            if (cobre == 0) continue;
            int escuro = Math.Min(cobre, pelos[i+3] * cobre / total);
            int tom = (cobre - escuro) * 84 / 100 + escuro * 40 / 100;
            for (int c = 0; c < 3; c++)
                cara[i+c] = (short)((cara[i+c] * (um - Math.Min(um, cobre)) + cheio[c] * tom) / um);
        }
    }
}
