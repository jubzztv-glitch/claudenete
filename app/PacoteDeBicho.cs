using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace Claudenete;

internal sealed class PacoteDeBicho : IDisposable
{
    const int Lado = 64, Ladrilho = 2 + Lado * Lado * 4;
    record Indice(Bicho.Ficha ficha, int lado, int[][] grupos, Dictionary<string, int[]> quadros);
    readonly record struct Grupo(long Inicio, int Curto, int Aberto);
    readonly FileStream arquivo;
    readonly Grupo[] grupos;
    readonly Dictionary<string, int[]> quadros;
    readonly byte[] curto, aberto;
    public Bicho.Ficha Ficha { get; }

    public PacoteDeBicho(string caminho)
    {
        arquivo = File.OpenRead(caminho);
        try
        {
            var indice = LerIndice();
            Ficha = indice.ficha;
            quadros = indice.quadros;
            grupos = new Grupo[indice.grupos.Length];
            long inicio = arquivo.Position;
            int maiorCurto = 0, maiorAberto = 0;
            for (int i = 0; i < grupos.Length; i++)
            {
                if (indice.grupos[i] is not [int c, int a] || a % Ladrilho != 0)
                    throw new InvalidDataException("Grupo inválido.");
                Conferir(c, a, 121 * Ladrilho);
                grupos[i] = new(inicio, c, a);
                inicio += c;
                maiorCurto = Math.Max(maiorCurto, c);
                maiorAberto = Math.Max(maiorAberto, a);
            }
            if (inicio != arquivo.Length) throw new InvalidDataException("Tamanho do arquivo incompatível.");
            foreach (var ids in quadros.Values)
            {
                if (ids == null) throw new InvalidDataException();
                int tamanho = 0;
                foreach (int id in ids)
                {
                    if ((uint)id >= grupos.Length) throw new InvalidDataException("Grupo inexistente.");
                    tamanho += grupos[id].Aberto;
                    if (tamanho > 121 * Ladrilho) throw new InvalidDataException("Quadro grande demais.");
                }
            }
            curto = new byte[maiorCurto];
            aberto = new byte[maiorAberto];
        }
        catch { arquivo.Dispose(); throw; }
    }

    static void Conferir(int c, int a, int limite)
    {
        if (a <= 0 || a > limite || c <= 0 || c > BrotliEncoder.GetMaxCompressedLength(a))
            throw new InvalidDataException("Tamanho inválido.");
    }

    Indice LerIndice()
    {
        Span<byte> cabecalho = stackalloc byte[12];
        if (arquivo.Length < 12) throw new InvalidDataException();
        arquivo.ReadExactly(cabecalho);
        if (!cabecalho[..4].SequenceEqual("CLB1"u8)) throw new InvalidDataException();
        int c = BinaryPrimitives.ReadInt32LittleEndian(cabecalho[4..]);
        int a = BinaryPrimitives.ReadInt32LittleEndian(cabecalho[8..]);
        Conferir(c, a, 32 * 1024 * 1024);
        if (c > arquivo.Length - 12) throw new InvalidDataException();
        var dados = new byte[a];
        Descomprimir(new byte[c], dados);
        try
        {
            return JsonSerializer.Deserialize<Indice>(dados) is
                { lado: Lado, ficha: not null, grupos: not null, quadros: not null } indice
                ? indice : throw new InvalidDataException("Índice incompatível.");
        }
        catch (JsonException erro) { throw new InvalidDataException("Índice ilegível.", erro); }
    }

    void Descomprimir(Span<byte> origem, Span<byte> destino)
    {
        try { arquivo.ReadExactly(origem); }
        catch (EndOfStreamException erro) { throw new InvalidDataException("Arquivo cortado.", erro); }
        if (!BrotliDecoder.TryDecompress(origem, destino, out int n) || n != destino.Length)
            throw new InvalidDataException("Dados Brotli inválidos.");
    }

    public void Ler(string nome, Span<byte> destino)
    {
        int largura = Ficha.largura, altura = Ficha.altura;
        if (largura <= 0 || altura <= 0 || (long)largura * altura * 4 != destino.Length ||
            !quadros.TryGetValue(nome, out var ids)) throw new InvalidDataException(nome);
        int colunas = (largura + Lado - 1) / Lado;
        destino.Clear();
        foreach (int id in ids)
        {
            var grupo = grupos[id];
            arquivo.Position = grupo.Inicio;
            var dados = aberto.AsSpan(0, grupo.Aberto);
            Descomprimir(curto.AsSpan(0, grupo.Curto), dados);
            for (; !dados.IsEmpty; dados = dados[Ladrilho..])
            {
                int pos = BinaryPrimitives.ReadUInt16LittleEndian(dados);
                int x = pos % colunas * Lado, y = pos / colunas * Lado;
                if (y >= altura) throw new InvalidDataException(nome);
                int bytes = Math.Min(Lado, largura - x) * 4, linhas = Math.Min(Lado, altura - y);
                for (int i = 0; i < linhas; i++)
                    dados.Slice(2 + i * Lado * 4, bytes).CopyTo(destino.Slice(((y + i) * largura + x) * 4, bytes));
            }
        }
    }

    public void Dispose() => arquivo.Dispose();
}
