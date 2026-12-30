using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace Claudenete;

/// <summary>Um ZIP por recurso do personagem. Lê também os ZIPs originais, sem índice.</summary>
public sealed class Pacote : IDisposable
{
    record Indice(int versao, int lado, Dictionary<string, int[]> quadros);
    readonly ZipArchive arquivo;
    readonly Dictionary<string, int[]>? quadros;
    readonly ZipArchiveEntry[] grupos = [];
    const int Lado = 64;
    readonly byte[] bloco = new byte[Lado * Lado * 4 + 2];

    public Pacote(string caminho)
    {
        arquivo = ZipFile.OpenRead(caminho);
        try
        {
            if (arquivo.GetEntry("blocos.json") is not { } entrada) return;
            using var fluxo = entrada.Open();
            if (entrada.Length > 4_000_000 ||
                JsonSerializer.Deserialize<Indice>(fluxo) is not { versao: 1, lado: Lado, quadros: not null } indice)
                throw new InvalidDataException("Índice de animação incompatível.");
            quadros = indice.quadros;
            grupos = new ZipArchiveEntry[arquivo.Entries.Count(e => e.FullName.StartsWith("b/", StringComparison.Ordinal))];
            for (int i = 0; i < grupos.Length; i++) grupos[i] = Achar($"b/{i}");
            foreach (var ids in quadros.Values)
                if (ids == null || ids.Length > 4096 || ids.Any(id => (uint)id >= grupos.Length))
                    throw new InvalidDataException("Grupo de animação ausente.");
        }
        catch
        {
            arquivo.Dispose();
            throw;
        }
    }

    public bool Contem(string nome) => quadros?.ContainsKey(nome) == true || arquivo.GetEntry(nome) != null;
    ZipArchiveEntry Achar(string nome) => arquivo.GetEntry(nome) ?? throw new InvalidDataException($"Falta {nome} no pacote.");
    public Stream Abrir(string nome) => Achar(nome).Open();

    /// <summary>O destino pertence ao chamador. Apenas um bloco de trabalho por pacote, sem cache de quadros.</summary>
    public void Ler(string nome, Span<byte> destino, int largura, int canais = 4)
    {
        if (quadros == null || !quadros.TryGetValue(nome, out var ids))
        {
            var entrada = Achar(nome);
            if (entrada.Length != destino.Length) throw new InvalidDataException(nome);
            using var dados = entrada.Open();
            dados.ReadExactly(destino);
            return;
        }
        if (largura <= 0 || canais is not (2 or 4) || largura > destino.Length / canais ||
            destino.Length % (largura * canais) != 0)
            throw new InvalidDataException($"Dimensões inválidas em {nome}.");
        int passo = largura * canais;
        int altura = destino.Length / passo, colunas = (largura + Lado - 1) / Lado;
        int tamanho = Lado * Lado * canais + 2;
        destino.Clear(); // áreas totalmente transparentes não ocupam espaço no ZIP
        foreach (int id in ids)
        {
            var grupo = grupos[id];
            if (grupo.Length % tamanho != 0 || grupo.Length / tamanho > colunas * ((altura + Lado - 1) / Lado))
                throw new InvalidDataException(nome);
            using var dados = grupo.Open();
            for (long restante = grupo.Length; restante > 0; restante -= tamanho)
            {
                dados.ReadExactly(bloco.AsSpan(0, tamanho));
                int pos = BinaryPrimitives.ReadUInt16LittleEndian(bloco);
                int x = pos % colunas * Lado, y = pos / colunas * Lado;
                if (y >= altura) throw new InvalidDataException(nome);
                int bytes = Math.Min(Lado, largura - x) * canais, linhas = Math.Min(Lado, altura - y);
                int inicio = y * passo + x * canais;
                for (int i = 0; i < linhas; i++)
                    bloco.AsSpan(2 + i * Lado * canais, bytes).CopyTo(destino.Slice(inicio + i * passo, bytes));
            }
        }
    }

    public void Dispose() => arquivo.Dispose();
}
