using System.IO;
using System.IO.Pipes;
using System.Text.Json;
#if LINUX
using Avalonia.Threading;
#else
using System.Windows.Threading;
#endif

namespace Claudenete;

// O cliente mantém a conexão até receber a decisão. Só ele grava, após rever
// as permissões globais e a pasta em Caderno.Solicitar.
internal sealed class CanalAprovacoes(Dispatcher ui, Func<Pedido, CancellationToken, Task<bool>> perguntar,
    string? canal = null) : IDisposable
{
#if LINUX
    internal static readonly string Nome = Endereco(Config.Pasta);

    // Um nome simples viraria um socket na pasta do TMPDIR, e o Copilot dá outro TMPDIR aos comandos dele.
    internal static string Endereco(string pasta)
    {
        const int cabe = 104; // o Linux aceita 107 bytes, e o .NET recusa o que passar
        if (OperatingSystem.IsWindows()) return "Claudenete.Aprovacoes.v2"; // só os testes
        var caminho = Path.Combine(pasta, "aprovacoes.sock");
        if (System.Text.Encoding.UTF8.GetByteCount(caminho) <= cabe) return caminho;
        var soma = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(pasta));
        return $"/tmp/claudenete-{Convert.ToHexStringLower(soma)[..16]}.sock";
    }
#else
    internal const string Nome = "Claudenete.Aprovacoes.v2";
#endif
    readonly string nome = canal ?? Nome;
    readonly CancellationTokenSource fim = new();

    internal static bool? Consultar(Pedido pedido, string? canal = null)
    {
        using var cliente = new NamedPipeClientStream(".", canal ?? Nome, PipeDirection.InOut, PipeOptions.CurrentUserOnly);
        try { cliente.Connect(400); }
        catch (TimeoutException) { return null; } // avatar fechado: diálogo local
        var dados = JsonSerializer.SerializeToUtf8Bytes(pedido);
        cliente.Write(BitConverter.GetBytes(dados.Length));
        cliente.Write(dados);
        return cliente.ReadByte() == 1;
    }

    internal async Task Escutar()
    {
        while (!fim.IsCancellationRequested)
        {
            NamedPipeServerStream? servidor = null;
            try
            {
                servidor = new(nome, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
#if LINUX
                if (!OperatingSystem.IsWindows() && Path.IsPathRooted(nome))
                    File.SetUnixFileMode(nome, UnixFileMode.UserRead | UnixFileMode.UserWrite);
#endif
                await servidor.WaitForConnectionAsync(fim.Token).ConfigureAwait(false);
                _ = Atender(servidor);
                servidor = null;
            }
            catch (OperationCanceledException) { break; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(500).ConfigureAwait(false);
            }
            finally { servidor?.Dispose(); }
        }
    }

    async Task Atender(NamedPipeServerStream canal)
    {
        using (canal)
        using (var vida = CancellationTokenSource.CreateLinkedTokenSource(fim.Token))
        try
        {
            vida.CancelAfter(TimeSpan.FromSeconds(5));
            var tamanho = new byte[4];
            await canal.ReadExactlyAsync(tamanho, vida.Token).ConfigureAwait(false);
            int n = BitConverter.ToInt32(tamanho);
            if (n is <= 0 or > 512000) return;
            var dados = new byte[n];
            await canal.ReadExactlyAsync(dados, vida.Token).ConfigureAwait(false);
            var pedido = JsonSerializer.Deserialize<Pedido>(dados);
            if (pedido == null || !Caderno.Agentes.Contains(pedido.Agente) || pedido.Pasta == null ||
                pedido.Titulo == null || pedido.Texto == null) return;
            vida.CancelAfter(Timeout.Infinite);
            var saiu = canal.ReadAsync(new byte[1].AsMemory(), vida.Token).AsTask();
#if LINUX
            var resposta = ui.InvokeAsync(() => perguntar(pedido, vida.Token));
#else
            var resposta = ui.InvokeAsync(() => perguntar(pedido, vida.Token)).Task.Unwrap();
#endif
            if (await Task.WhenAny(saiu, resposta).ConfigureAwait(false) == resposta)
                await canal.WriteAsync(new byte[] { await resposta ? (byte)1 : (byte)0 }, vida.Token);
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or JsonException) { }
        finally { vida.Cancel(); }
    }

    public void Dispose() => fim.Cancel();
}
