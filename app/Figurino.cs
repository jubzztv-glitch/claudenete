using System.IO;
using System.Text.Json;

namespace Claudenete;

/// <summary>IDs persistidos independem dos rótulos e da integração de chat.</summary>
public sealed record AparenciaAvatar(string Cabelo = "longo", string Roupa = "trico",
                            string CorCabelo = "cobre", string CorRoupa = "petroleo");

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

    public static AparenciaAvatar Conferir(AparenciaAvatar? v) => v is null ? new() : new(
        v.Cabelo is not null && Cabelos.ContainsKey(v.Cabelo) ? v.Cabelo : "longo",
        "trico",
        Fios.FirstOrDefault(c => c.Id == v.CorCabelo)?.Id ?? Fios[0].Id,
        Tecidos.FirstOrDefault(c => c.Id == v.CorRoupa)?.Id ?? Tecidos[0].Id);

    public static Pacote? Abrir(string busto)
    {
        if (Path.GetFileName(busto) != "busto.zip") return null;
        try { return new Pacote(Path.Combine(Path.GetDirectoryName(busto)!, "figurino.zip")); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException) { return null; }
    }

    // O material cobre e o tricô petróleo têm paletas distintas no render original.
    // Preserva a luz local, o traço escuro e o alfa pré-multiplicado.
    public static void Pintar(Span<byte> pixels, AparenciaAvatar v, bool caneca)
    {
        var fio = Fios.First(c => c.Id == v.CorCabelo);
        var tecido = Tecidos.First(c => c.Id == v.CorRoupa);
        bool pintarFio = fio != Fios[0], pintarTecido = tecido != Tecidos[0];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int b = pixels[i], g = pixels[i+1], r = pixels[i+2], a = pixels[i+3];
            if (a == 0) continue;
            if (pintarFio && r > g + 30 && g > b + 8 && r > 65 && b < 110)
            {
                if (caneca && (Math.Abs(r-226) + Math.Abs(g-116) + Math.Abs(b-62) < 12 ||
                               Math.Abs(r-170) + Math.Abs(g-78) + Math.Abs(b-46) < 12)) continue;
                int brilho = Math.Max(0, r - 214);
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
}
