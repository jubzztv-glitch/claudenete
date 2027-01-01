using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace Claudenete;

internal record Publicacao(string id, string arquivo, string url, long bytes, string sha256)
{
    public bool Disponivel => bytes > 0 && sha256 is { Length: 64 } && sha256.All(Uri.IsHexDigit);
    public string Nome => Disponivel ? $"{id}-{sha256[..12]}.bicho" : arquivo;
}

internal sealed class Personagens(string pasta, bool testeLocal = false, Publicacao? exemplo = null)
{
    static readonly HttpClient cliente = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
    static readonly string raiz = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
        Environment.SpecialFolderOption.DoNotVerify), "Claudenete-personagens");
    static readonly Dictionary<string, Publicacao> lista = Ler();
    internal static readonly Personagens Padrao = new(raiz);

    static Dictionary<string, Publicacao> Ler()
    {
        using var arquivo = typeof(Personagens).Assembly.GetManifestResourceStream("personagens.json")!;
        return JsonSerializer.Deserialize<Publicacao[]>(arquivo)!.ToDictionary(p => p.id);
    }

    public Publicacao De(Avatar avatar) => exemplo?.id == avatar.Id ? exemplo : lista[avatar.Id];

    public string Local(Avatar avatar)
    {
        if (Environment.GetEnvironmentVariable("CLAUDENETE_PERSONAGENS") is { Length: > 0 } local)
        {
            string caminho = Path.Combine(local, avatar.Pacote);
            if (File.Exists(caminho)) return caminho;
        }
        return Path.Combine(pasta, De(avatar).Nome);
    }

    async Task<HttpResponseMessage> Pedir(Uri url, long inicio, CancellationToken cancelar)
    {
        for (int i = 0; i <= 8; i++)
        {
            if (url.Scheme != "https" && !(testeLocal && url.Scheme == "http" && url.Host == "127.0.0.1" && i == 0))
                throw new InvalidDataException();
            using var pedido = new HttpRequestMessage(HttpMethod.Get, url);
            if (inicio > 0) pedido.Headers.Range = new RangeHeaderValue(inicio, null);
            var resposta = await cliente.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancelar).ConfigureAwait(false);
            if ((int)resposta.StatusCode is not (301 or 302 or 303 or 307 or 308)) return resposta;
            using (resposta)
                url = new Uri(url, resposta.Headers.Location ?? throw new InvalidDataException());
        }
        throw new InvalidDataException();
    }

    async Task Receber(Publicacao item, FileStream arquivo, IProgress<int> progresso, CancellationToken cancelar)
    {
        long inicio = arquivo.Length;
        var url = new Uri(item.url);
        using var primeira = await Pedir(url, inicio, cancelar).ConfigureAwait(false);
        using var nova = inicio > 0 && primeira.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable
            ? await Pedir(url, 0, cancelar).ConfigureAwait(false) : null;
        var resposta = nova ?? primeira;
        var cabecalho = resposta.Content.Headers;
        if (resposta.StatusCode == HttpStatusCode.OK)
        {
            inicio = 0;
            arquivo.SetLength(0);
        }
        else if (resposta.StatusCode != HttpStatusCode.PartialContent ||
            cabecalho.ContentRange is not { Unit: "bytes" } faixa || faixa.From != inicio ||
            faixa.To != item.bytes - 1 || faixa.Length != item.bytes) throw new InvalidDataException();
        if (cabecalho.ContentLength > item.bytes - inicio) throw new InvalidDataException();
        arquivo.Position = inicio;
        using var dados = await resposta.Content.ReadAsStreamAsync(cancelar).ConfigureAwait(false);
        var bloco = new byte[81920];
        int ultimo = -1;
        using var espera = CancellationTokenSource.CreateLinkedTokenSource(cancelar);
        while (true)
        {
            espera.CancelAfter(TimeSpan.FromSeconds(45));
            int lidos = await dados.ReadAsync(bloco, espera.Token).ConfigureAwait(false);
            if (lidos == 0) break;
            if (lidos > item.bytes - arquivo.Position) throw new InvalidDataException();
            await arquivo.WriteAsync(bloco.AsMemory(0, lidos), cancelar).ConfigureAwait(false);
            int valor = (int)(100d * arquivo.Position / item.bytes);
            if (valor != ultimo) progresso.Report(ultimo = valor);
        }
        if (arquivo.Length != item.bytes) throw new HttpRequestException();
    }

    public async Task Baixar(Publicacao item, IProgress<int> progresso, CancellationToken cancelar)
    {
        var avatar = Catalogo.Obter(item.id);
        if (!item.Disponivel || !avatar.Bicho || (!testeLocal && item != De(avatar))) throw new InvalidDataException();
        cancelar.ThrowIfCancellationRequested();
        Directory.CreateDirectory(pasta);
        string destino = Path.Combine(pasta, item.Nome), parte = destino + ".parte";
        bool valido;
        using (var arquivo = new FileStream(parte, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 81920, true))
        {
            if (arquivo.Length > item.bytes) arquivo.SetLength(0);
            if (arquivo.Length < item.bytes) await Receber(item, arquivo, progresso, cancelar).ConfigureAwait(false);
            arquivo.Position = 0;
            var soma = await SHA256.HashDataAsync(arquivo, cancelar).ConfigureAwait(false);
            valido = Convert.ToHexString(soma).Equals(item.sha256, StringComparison.OrdinalIgnoreCase);
        }
        if (!valido)
        {
            File.Delete(parte);
            throw new InvalidDataException();
        }
        cancelar.ThrowIfCancellationRequested();
        File.Move(parte, destino, true);
        try
        {
            foreach (var antigo in Directory.EnumerateFiles(pasta, item.id + "-????????????.bicho"))
                if (!antigo.Equals(destino, StringComparison.OrdinalIgnoreCase) &&
                    Path.GetFileNameWithoutExtension(antigo)[(item.id.Length + 1)..] is { Length: 12 } sufixo &&
                    sufixo.All(Uri.IsHexDigit))
                    File.Delete(antigo);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { System.Diagnostics.Trace.WriteLine(e); }
    }
}
