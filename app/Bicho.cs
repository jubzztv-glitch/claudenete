using System.IO;

namespace Claudenete;

internal record CorDePelo(string id, string nome, int[][] tons);
internal record Pelagem(string id, string nome, CorDePelo[] cores)
{
    public CorDePelo Cor(string idCor) => cores.FirstOrDefault(c => c.id == idCor) ?? cores[0];
}

internal sealed class Bicho : IDisposable
{
    internal record Sequencia(int quadros, bool olhos, bool fala, int entra);
    internal record Ficha(int versao, string id, int largura, int altura, double por_segundo,
        Pelagem[] pelagens, Dictionary<string, Sequencia> sequencias, Dictionary<string, string>? cenas);
    readonly record struct Par(string Fixo, string Pelo);
    internal Ficha Dados => pacote.Ficha;
    readonly PacoteDeBicho pacote;
    readonly byte[] pesos;
    readonly ulong[] tons = new ulong[4];
    readonly Dictionary<(string, int, int), Par> nomes = [];
    readonly Dictionary<string, Dictionary<string, string>> caras = [];
    readonly Dictionary<string, string> gerais = [];
    Pelagem? atual;
    string? destino, anterior;
    int entrou, sair;

    public Pelagem[] Pelagens => Dados.pelagens;
    public Pelagem Pelo(string id) => Pelagens.FirstOrDefault(p => p.id == id) ?? Pelagens[0];

    public Bicho(string caminho, string id, int largura, int altura)
    {
        pacote = new PacoteDeBicho(caminho);
        try
        {
            Conferir(id, largura, altura);
            pesos = new byte[largura * altura * 4];
            foreach (var pelo in Pelagens)
            {
                pacote.Ler($"{pelo.id}/parada/fixo_00", pesos);
                pacote.Ler($"{pelo.id}/parada/pelo_00", pesos);
            }
        }
        catch { pacote.Dispose(); throw; }
    }

    public void Dispose() => pacote.Dispose();

    void Conferir(string id, int largura, int altura)
    {
        if (Dados.versao != 1 || Dados.id != id || Dados.largura != largura || Dados.altura != altura ||
            Dados.por_segundo != 12 || Dados.sequencias == null || !Dados.sequencias.ContainsKey("parada") ||
            Dados.sequencias.Values.Any(s => s == null || s.quadros <= 0 || s.entra < 0) ||
            Dados.sequencias.Values.Sum(s => (long)s.quadros + s.entra) > 10000 ||
            Pelagens is not { Length: > 0 } || Pelagens.Any(p => p == null || string.IsNullOrEmpty(p.id) ||
                p.cores is not { Length: > 0 } || p.cores.Any(c => c == null || string.IsNullOrEmpty(c.id) ||
                    c.tons is not { Length: 4 } || c.tons.Any(t => t is not { Length: 3 } || t.Any(v => (uint)v > 255)))))
            throw new InvalidDataException("Ficha de bicho incompatível.");
        foreach (var (chave, nome) in Dados.cenas ?? [])
        {
            if (nome == null || !Dados.sequencias.ContainsKey(nome)) throw new InvalidDataException(chave);
            int barra = chave.IndexOf('/');
            if (barra < 0) gerais[chave] = nome;
            else
            {
                var cena = chave[..barra];
                if (!caras.TryGetValue(cena, out var mapa)) caras[cena] = mapa = [];
                mapa[chave[(barra + 1)..]] = nome;
            }
        }
    }

    static readonly string[] variantes = ["", "_fala1", "_fala2", "_fala3",
        "_fechado", "_fechado_fala1", "_fechado_fala2", "_fechado_fala3", "_meio"];

    public void Vestir(AparenciaAvatar visual)
    {
        var pelo = Pelo(visual.Cabelo);
        var cores = pelo.Cor(visual.CorCabelo).tons;
        // 21 bits por canal: mesmo quatro pesos de 255 somados não invadem o canal vizinho.
        for (int i = 0; i < 4; i++)
            tons[i] = ((ulong)cores[i][0] << 42) + ((ulong)cores[i][1] << 21) + (uint)cores[i][2];
        if (pelo == atual) return;
        atual = pelo;
        nomes.Clear();
        foreach (var (nome, s) in Dados.sequencias)
        {
            string raiz = $"{pelo.id}/{nome}/";
            void Guardar(int k, int v, string fim) =>
                nomes[(nome, k, v)] = new(raiz + "fixo_" + fim, raiz + "pelo_" + fim);
            // Os índices negativos distinguem a passagem do laço: -1 é e0, -2 é e1.
            for (int k = 0; k < s.entra; k++) Guardar(-1 - k, 0, $"e{k}");
            for (int k = 0; k < s.quadros; k++)
                for (int v = 0; v < variantes.Length; v++)
                    if ((v < 4 || s.olhos) && (v % 4 == 0 || s.fala))
                        Guardar(k, v, $"{k:00}{variantes[v]}");
        }
    }

    string Resolver(string cena, ReadOnlySpan<char> cara)
    {
        if (caras.TryGetValue(cena, out var mapa) &&
            mapa.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(cara, out var nome)) return nome;
        if (gerais.TryGetValue(cena, out nome)) return nome;
        return Dados.sequencias.ContainsKey(cena) ? cena : "parada";
    }

    public void Desenhar(Cena cena, int? boca, byte[] quadro)
    {
        var cara = cena.Cara.AsSpan();
        int olho = cara.EndsWith("_meio") ? 8 : cara.EndsWith("_fechado") ? 4 : 0;
        string nome = Resolver(cena.Sequencia, olho == 8 ? cara[..^5] : olho == 4 ? cara[..^8] : cara);
        var s = Dados.sequencias[nome];
        if (destino != nome)
        {
            if (sair == 0) (anterior, sair) = (destino, entrou);
            if (cena.Sequencia is "toctoc" or "cafe" or "celular" or "soprar" or "bocejar" or "tonta")
                sair = Math.Min(sair, 4);
            (destino, entrou) = (nome, 0);
        }
        int fala = s.fala && boca is >= 1 and <= 3 ? boca.Value : 0;
        if (!s.olhos || (olho == 8 && s.fala && boca != null)) olho = 0;
        if (cena.Sequencia == "toctoc" && cena.Quadro >= Atuacao.Batida) (sair, entrou) = (0, s.entra);
        Par par;
        if (sair > 0)
        {
            par = nomes[(anterior!, -sair, 0)];
            sair--;
        }
        else if (entrou < s.entra)
        {
            entrou++;
            par = nomes[(nome, -entrou, 0)];
        }
        else par = nomes[(nome, cena.Quadro % s.quadros, olho + fala)];
        pacote.Ler(par.Fixo, quadro);
        pacote.Ler(par.Pelo, pesos);
        Pintar(quadro);
    }

    void Pintar(Span<byte> pixels)
    {
        ulong a = tons[0], b = tons[1], c = tons[2], d = tons[3];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int alfa = pixels[i+3];
            if (alfa == 0)
            {
                pixels[i] = pixels[i+1] = pixels[i+2] = 0;
                continue;
            }
            ulong soma = pesos[i]*a + pesos[i+1]*b + pesos[i+2]*c + pesos[i+3]*d;
            if (soma == 0) continue;
            for (int j = 0; j < 3; j++, soma >>= 21)
                pixels[i+j] = (byte)Math.Min(alfa, pixels[i+j] + ((int)(soma & 0x1fffff) + 127) / 255);
        }
    }
}
