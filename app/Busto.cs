using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
#if LINUX
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
#else
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
#endif

namespace Claudenete;

/// <summary>Desenha o busto 3D, a partir do busto.zip feito por personagem/busto/gerar.py. Os quadros vêm sem olhos
/// nem boca: a cara é encaixada na hora, por baixo da franja e dos óculos, então serve qualquer uma.
/// Cada quadro é lido do disco na hora (uns 4 ms), então nada fica guardado na memória.
/// O Claudinei vem do claudinei.zip, ao lado, feito por gerar_claudinei.py com as mesmas medidas.</summary>
public sealed class Busto : IDisposable
{
    record Ficha(int largura, int altura, double por_segundo, int[] rosto, double[] sobe, double[] anda, string?[]? caras,
        double[]? gira, double[]? eixo);

    // Iguais em gerar.py: quanto a cara muda a cor da pele, em 4096 avos, com linhas de quarto em quarto de ponto.
    const int Um = 4096, Fatias = 4, Folga = 20;
    /// <summary>Altura, no desenho de 1024, em que a boca começa: embaixo do nariz e acima de todas as bocas.</summary>
    const double AlturaDaBoca = 402;

    Pacote? arquivo;
    public string Caminho { get; }
    Pacote? extras;
    bool procurou;
    // Um avatar no visual original não precisa abrir o pacote opcional nem carregar seu índice.
    public bool TemFigurino
    {
        get
        {
            if (!procurou)
            {
                procurou = true;
                extras = Figurino.Abrir(Caminho);
            }
            return extras != null;
        }
    }
    byte[]? anterior;
    int troca;

    internal void IniciarTroca()
    {
        anterior = (byte[])quadro.Clone();
        troca = 0;
    }

    // O anterior desce, o novo entra de baixo. A atuação continua durante a troca.
    void Exibir()
    {
        if (anterior != null)
        {
            troca++;
            var origem = troca < 4 ? anterior : quadro;
            int linhas = (int)(medidas.altura * Math.Pow(Math.Min(troca, 8-troca) / 4d, 2));
            int deslocamento = linhas * medidas.largura * 4;
            Buffer.BlockCopy(origem, 0, quadro, deslocamento, quadro.Length - deslocamento);
            Array.Clear(quadro, 0, deslocamento);
            if (troca >= 8) anterior = null;
        }
        Mostrar();
    }
    string personagem = Catalogo.Original;
    AparenciaAvatar aparencia = new();
    short[]? pelos;
    bool Nei => personagem == Catalogo.Nei;

    internal Bicho? Animal { get; private set; }
    internal Personagens Pacotes { get; set; } = Personagens.Padrao;
    string Onde(Avatar avatar) => avatar.Bicho ? Pacotes.Local(avatar) :
        avatar.Id == Catalogo.Original ? Caminho : Path.Combine(Path.GetDirectoryName(Caminho)!, avatar.Pacote);
    public bool Tem(Avatar avatar) => File.Exists(Onde(avatar));

    /// <summary>Sem o pacote do outro, continua quem estava.</summary>
    public string Personagem
    {
        get => personagem;
        set
        {
            var novo = Catalogo.Obter(value);
            if (novo.Id == personagem) return;
            Pacote? pacote = null;
            Bicho? bicho = null;
            try
            {
                if (novo.Bicho) bicho = new Bicho(Onde(novo), novo.Id, medidas.largura, medidas.altura);
                else
                {
                    pacote = new Pacote(Onde(novo));
                    using var texto = pacote.Abrir("parada/sequencia.json");
                    var f = JsonSerializer.Deserialize<Ficha>(texto);
                    if (f == null || (f.largura, f.altura) != (medidas.largura, medidas.altura) ||
                        f.rosto == null || !f.rosto.SequenceEqual(medidas.rosto)) throw new InvalidDataException();
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
            {
                pacote?.Dispose();
                return;
            }
            fichas.Clear();
            Animal?.Dispose();
            arquivo?.Dispose();
            arquivo = pacote;
            Animal = bicho;
            personagem = novo.Id;
            Aparencia = Figurino.Conferir(aparencia, personagem);
        }
    }

    public AparenciaAvatar Aparencia
    {
        get => aparencia;
        set
        {
            aparencia = Nei ? Figurino.Conferir(value, personagem) : value;
            Animal?.Vestir(aparencia);
            caminhos.Clear();
            bocas.Clear(); // a barba e a sobrancelha têm a cor do cabelo
            (caraPronta, bocaPronta) = (null, null);
        }
    }
    readonly Dictionary<string, Ficha> fichas = [];
    readonly Ficha medidas;
    readonly byte[] quadro, tapado;
    readonly short[] cara, linhaDaCara;
    readonly Dictionary<int, short[]> bocas = []; // só a parte de baixo do rosto, uns 700 KB cada
    string? caraPronta;
    int? bocaPronta;

    public WriteableBitmap Tela { get; }
    public TimeSpan Passo => TimeSpan.FromSeconds(1 / medidas.por_segundo);

    public Busto(string caminho)
    {
        Caminho = Path.GetFullPath(caminho);
        arquivo = new Pacote(Caminho);
        try { medidas = Abrir("parada"); } // todas têm as mesmas medidas: o gerar.py confere
        catch { arquivo.Dispose(); throw; }
        quadro = new byte[medidas.largura * medidas.altura * 4];
        tapado = new byte[quadro.Length];
        cara = new short[(AlturaRosto + 2 * Folga) * Fatias * LarguraDaCara * 4];
        linhaDaCara = new short[medidas.largura * 4];
#if LINUX
        Tela = new WriteableBitmap(new PixelSize(medidas.largura, medidas.altura), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
    }

    void Mostrar()
    {
        using var tela = Tela.Lock();
        for (var y = 0; y < medidas.altura; y++)
            Marshal.Copy(quadro, y * medidas.largura * 4, tela.Address + y * tela.RowBytes, medidas.largura * 4);
    }
#else
        Tela = new WriteableBitmap(medidas.largura, medidas.altura, 96, 96, PixelFormats.Pbgra32, null);
    }

    void Mostrar()
    {
        Tela.Lock();
        try
        {
            Marshal.Copy(quadro, 0, Tela.BackBuffer, quadro.Length);
            Tela.AddDirtyRect(new Int32Rect(0, 0, medidas.largura, medidas.altura));
        }
        finally { Tela.Unlock(); }
    }
#endif

    /// <summary>O pedaço da tela onde a cara entra. É o da parada, ou maior quando a cabeça inclina e leva o rosto para fora dele.</summary>
    int[] rosto = [];
    int LarguraRosto => medidas.rosto[2] - medidas.rosto[0];
    int AlturaRosto => medidas.rosto[3] - medidas.rosto[1];
    int LarguraDaCara => LarguraRosto + 2 * Folga;
    int InicioDaBoca => (int)((AlturaDaBoca * medidas.largura / 1024 - medidas.rosto[1] + Folga) * Fatias) * LarguraDaCara * 4;

    /// <summary>Desenha um quadro e devolve a cara que ficou: soprar, bocejar, tonta e celular trazem as delas.
    /// Falando, a boca é a da fala, em qualquer cara.</summary>
    public string Desenhar(Cena cena, int? boca = null)
    {
        if (Animal != null)
        {
            Animal.Desenhar(cena, boca, quadro);
            Exibir();
            return cena.Cara;
        }
        var ficha = Abrir(cena.Sequencia);
        var k = cena.Quadro % ficha.sobe.Length;
        var nome = ficha.caras?[k] ?? cena.Cara;
        rosto = ficha.gira == null ? medidas.rosto : ficha.rosto;
        Vestir(cena.Sequencia, k);
        var inteira = caraPronta != nome || (boca is null && bocaPronta is not null);
        if (inteira) LerCara(nome, cara);
        if (boca is { } qual && (inteira || bocaPronta != boca)) Boca(qual).CopyTo(cara.AsSpan(InicioDaBoca));
        (caraPronta, bocaPronta) = (nome, boca);
        Encaixar(ficha.sobe[k], ficha.anda[k], ficha.gira?[k] ?? 0, ficha.eixo);
        Exibir();
        return boca is null ? nome : $"{nome} fala_{boca}";
    }

    readonly Dictionary<(string, int), (string Liso, string Frente)> caminhos = [];

    void Vestir(string sequencia, int k)
    {
        var v = Aparencia;
        bool extra = !Nei && v.Cabelo != "longo" && TemFigurino && extras != null;
        if (!caminhos.TryGetValue((sequencia, k), out var par))
        {
            string pasta = Nei ? $"{v.Cabelo}-{v.Roupa}/" : extra ? $"{v.Cabelo}/" : "";
            par = ($"{pasta}{sequencia}/liso_{k:00}", $"{pasta}{sequencia}/tapado_{k:00}");
            caminhos[(sequencia, k)] = par;
        }
        var pacote = extra ? extras! : arquivo!;
        var frente = tapado.AsSpan(0, (rosto[2] - rosto[0]) * (rosto[3] - rosto[1]) * 4);
        try
        {
            pacote.Ler(par.Liso, quadro, medidas.largura);
            pacote.Ler(par.Frente, frente, rosto[2] - rosto[0]);
        }
        catch (Exception e) when (extra && e is IOException or InvalidDataException)
        {
            pacote.Dispose();
            extras = null;
            caminhos.Clear();
            Vestir(sequencia, k);
            return;
        }
        if (v.CorCabelo != "cobre" || v.CorRoupa != "petroleo")
        {
            Figurino.Pintar(quadro, v, sequencia == "cafe", Nei);
            Figurino.Pintar(frente, v, sequencia == "cafe", Nei);
        }
    }

    short[] Boca(int qual)
    {
        if (bocas.TryGetValue(qual, out var pronta)) return pronta;
        var inteira = new short[cara.Length];
        LerCara($"fala_{qual}", inteira);
        return bocas[qual] = inteira[InicioDaBoca..];
    }

    void LerCara(string nome, short[] destino)
    {
        arquivo!.Ler($"caras/{nome}", MemoryMarshal.AsBytes(destino.AsSpan()), LarguraDaCara);
        if (!Nei) return;
        pelos ??= new short[destino.Length];
        arquivo!.Ler($"pelos/{nome}", MemoryMarshal.AsBytes(pelos.AsSpan()), LarguraDaCara);
        Figurino.Pentear(destino, pelos, aparencia);
    }

    Ficha Abrir(string sequencia)
    {
        if (fichas.TryGetValue(sequencia, out var ficha)) return ficha;
        using var texto = arquivo!.Abrir($"{sequencia}/sequencia.json");
        ficha = JsonSerializer.Deserialize<Ficha>(texto)!;
        return fichas[sequencia] = ficha;
    }

    void Encaixar(double sobe, double anda, double giro, double[]? eixo)
    {
        var (seno, cosseno) = Math.SinCos(giro);
        int canais = (rosto[2] - rosto[0]) * 4;
        for (var y = 0; y < rosto[3] - rosto[1]; y++)
        {
            if (giro == 0 && ReferenceEquals(rosto, medidas.rosto)) LinhaDaCara(y, sobe, anda);
            else LinhaGirada(y, sobe, anda, seno, cosseno, eixo!);
            var linha = quadro.AsSpan(((y + rosto[1]) * medidas.largura + rosto[0]) * 4, canais);
            var cobre = tapado.AsSpan(y * canais, canais);
            for (var i = 0; i < canais; i++)
            {
                if ((i & 3) == 3) continue; // a opacidade não muda
                linha[i] = (byte)Math.Clamp(cobre[i] + (linha[i] - cobre[i]) * linhaDaCara[i] / Um, 0, 255);
            }
        }
    }

    /// <summary>Copia a linha y da cara, depois de ela subir e andar para a direita.</summary>
    void LinhaDaCara(int y, double sobe, double anda)
    {
        var l = Math.Clamp((y + Folga) * Fatias + (int)Math.Round(sobe * Fatias), 0, (AlturaRosto + 2 * Folga) * Fatias - 1);
        var de = Math.Clamp(Folga - anda, 0, 2 * Folga - 1);
        var inteiro = (int)de;
        var resto = (int)((de - inteiro) * 256);
        var linha = cara.AsSpan((l * LarguraDaCara + inteiro) * 4, LarguraRosto * 4 + 4);
        for (var i = 0; i < linha.Length - 4; i++)
            linhaDaCara[i] = (short)((linha[i] * (256 - resto) + linha[i + 4] * resto) >> 8);
    }

    // Desfaz o deslocamento e depois o giro. Na grade da cara só a altura tem subdivisões.
    void LinhaGirada(int y, double sobe, double anda, double seno, double cosseno, double[] eixo)
    {
        double x0 = eixo[0] - medidas.rosto[0], y0 = eixo[1] - medidas.rosto[1];
        double dx = rosto[0] - medidas.rosto[0] - anda - x0, dy = rosto[1] - medidas.rosto[1] + y + sobe - y0;
        double xCara = x0 + Folga + cosseno * dx + seno * dy;
        double yCara = (y0 + Folga - seno * dx + cosseno * dy) * Fatias;
        int passo = LarguraDaCara * 4, altura = cara.Length / passo;
        for (int i = 0; i < (rosto[2] - rosto[0]) * 4; i += 4, xCara += cosseno, yCara -= seno * Fatias)
        {
            if (xCara < 0 || yCara < 0 || xCara > LarguraDaCara - 1 || yCara > altura - 1)
            {
                linhaDaCara.AsSpan(i, 4).Fill(Um);
                continue;
            }
            int x = Math.Min((int)xCara, LarguraDaCara - 2), l = Math.Min((int)yCara, altura - 2);
            int a = (int)((xCara - x) * 256), b = (int)((yCara - l) * 256);
            int p = l * passo + x * 4;
            for (int canal = 0; canal < 3; canal++, p++)
            {
                int cima = cara[p] * (256 - a) + cara[p + 4] * a;
                int baixo = cara[p + passo] * (256 - a) + cara[p + passo + 4] * a;
                linhaDaCara[i + canal] = (short)((cima * (256 - b) + baixo * b) >> 16);
            }
        }
    }

    public void Dispose() { Animal?.Dispose(); extras?.Dispose(); arquivo?.Dispose(); }
}
