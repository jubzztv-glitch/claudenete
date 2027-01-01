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
    record Ficha(int largura, int altura, double por_segundo, int[] rosto, double[] sobe, double[] anda, string?[]? caras);

    // Iguais em gerar.py: quanto a cara muda a cor da pele, em 4096 avos, com linhas de quarto em quarto de ponto.
    const int Um = 4096, Fatias = 4, Folga = 20;
    /// <summary>Altura, no desenho de 1024, em que a boca começa: embaixo do nariz e acima de todas as bocas.</summary>
    const double AlturaDaBoca = 402;

    Pacote arquivo;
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

    string Onde(Avatar avatar) => avatar.Id == Catalogo.Original ? Caminho : Path.Combine(Path.GetDirectoryName(Caminho)!, avatar.Pacote);
    public bool Tem(Avatar avatar) => File.Exists(Onde(avatar));

    /// <summary>Sem o pacote do outro, continua quem estava.</summary>
    public string Personagem
    {
        get => personagem;
        set
        {
            var novo = Catalogo.Obter(value);
            if (novo.Id == personagem) return;
            Pacote pacote;
            try { pacote = new Pacote(Onde(novo)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException) { return; }
            fichas.Clear();
            (var antigo, arquivo) = (arquivo, pacote);
            var f = Abrir("parada");
            if ((f.largura, f.altura) != (medidas.largura, medidas.altura) || !f.rosto.SequenceEqual(medidas.rosto))
            {
                // Pacote de outra versão: o rosto cairia fora do lugar.
                fichas.Clear();
                arquivo = antigo;
                pacote.Dispose();
                return;
            }
            antigo.Dispose();
            personagem = novo.Id;
            Aparencia = aparencia;
        }
    }

    public AparenciaAvatar Aparencia
    {
        get => aparencia;
        set
        {
            aparencia = Nei ? Figurino.Conferir(value, personagem) : value;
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
        tapado = new byte[LarguraRosto * AlturaRosto * 4];
        cara = new short[(AlturaRosto + 2 * Folga) * Fatias * LarguraDaCara * 4];
        linhaDaCara = new short[LarguraRosto * 4];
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

    void Mostrar() => Tela.WritePixels(new Int32Rect(0, 0, medidas.largura, medidas.altura), quadro, medidas.largura * 4, 0);
#endif

    int LarguraRosto => medidas.rosto[2] - medidas.rosto[0];
    int AlturaRosto => medidas.rosto[3] - medidas.rosto[1];
    int LarguraDaCara => LarguraRosto + 2 * Folga;
    int InicioDaBoca => (int)((AlturaDaBoca * medidas.largura / 1024 - medidas.rosto[1] + Folga) * Fatias) * LarguraDaCara * 4;

    /// <summary>Desenha um quadro e devolve a cara que ficou: soprar, bocejar, tonta e celular trazem as delas.
    /// Falando, a boca é a da fala, em qualquer cara.</summary>
    public string Desenhar(Cena cena, int? boca = null)
    {
        var ficha = Abrir(cena.Sequencia);
        var k = cena.Quadro % ficha.sobe.Length;
        var nome = ficha.caras?[k] ?? cena.Cara;
        Vestir(cena.Sequencia, k);
        var inteira = caraPronta != nome || (boca is null && bocaPronta is not null);
        if (inteira) LerCara(nome, cara);
        if (boca is { } qual && (inteira || bocaPronta != boca)) Boca(qual).CopyTo(cara.AsSpan(InicioDaBoca));
        (caraPronta, bocaPronta) = (nome, boca);
        Encaixar(ficha.sobe[k], ficha.anda[k]);
        Exibir();
        return boca is null ? nome : $"{nome} fala_{boca}";
    }

    void Vestir(string sequencia, int k)
    {
        string liso = $"{sequencia}/liso_{k:00}", frente = $"{sequencia}/tapado_{k:00}";
        var v = Aparencia;
        void Base()
        {
            arquivo.Ler(liso, quadro, medidas.largura);
            arquivo.Ler(frente, tapado, LarguraRosto);
        }
        if (Nei)
        {
            arquivo.Ler($"{v.Cabelo}-{v.Roupa}/{liso}", quadro, medidas.largura);
            arquivo.Ler($"{v.Cabelo}-{v.Roupa}/{frente}", tapado, LarguraRosto);
        }
        else if (v.Cabelo != "longo" && TemFigurino && extras != null)
        {
            try
            {
                extras.Ler($"{v.Cabelo}/{liso}", quadro, medidas.largura);
                extras.Ler($"{v.Cabelo}/{frente}", tapado, LarguraRosto);
            }
            catch (Exception e) when (e is IOException or InvalidDataException)
            {
                extras.Dispose();
                extras = null;
                Base();
            }
        }
        else Base();
        if (v.CorCabelo != "cobre" || v.CorRoupa != "petroleo")
        {
            Figurino.Pintar(quadro, v, sequencia == "cafe", Nei);
            Figurino.Pintar(tapado, v, sequencia == "cafe", Nei);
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
        arquivo.Ler($"caras/{nome}", MemoryMarshal.AsBytes(destino.AsSpan()), LarguraDaCara);
        if (!Nei) return;
        pelos ??= new short[destino.Length];
        arquivo.Ler($"pelos/{nome}", MemoryMarshal.AsBytes(pelos.AsSpan()), LarguraDaCara);
        Figurino.Pentear(destino, pelos, aparencia);
    }

    Ficha Abrir(string sequencia)
    {
        if (fichas.TryGetValue(sequencia, out var ficha)) return ficha;
        using var texto = arquivo.Abrir($"{sequencia}/sequencia.json");
        return fichas[sequencia] = JsonSerializer.Deserialize<Ficha>(texto)!;
    }

    void Encaixar(double sobe, double anda)
    {
        for (var y = 0; y < AlturaRosto; y++)
        {
            LinhaDaCara(y, sobe, anda);
            var linha = quadro.AsSpan(((y + medidas.rosto[1]) * medidas.largura + medidas.rosto[0]) * 4, linhaDaCara.Length);
            var cobre = tapado.AsSpan(y * linhaDaCara.Length, linhaDaCara.Length);
            for (var i = 0; i < linhaDaCara.Length; i++)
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
        var linha = cara.AsSpan((l * LarguraDaCara + inteiro) * 4, linhaDaCara.Length + 4);
        for (var i = 0; i < linhaDaCara.Length; i++)
            linhaDaCara[i] = (short)((linha[i] * (256 - resto) + linha[i + 4] * resto) >> 8);
    }

    public void Dispose() { extras?.Dispose(); arquivo.Dispose(); }
}
