using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Claudenete;

/// <summary>Recebe os hooks do Claude Code, e os do Codex e do Copilot se a pessoa os conectou. Só atende este computador.</summary>
public sealed class Escuta : IDisposable
{
    public const int Porta = 48217;

    // Uma página aberta no navegador não consegue mandar este cabeçalho, então não finge ser o Claude.
    const string Cabecalho = "X-Claudenete";

    readonly HttpListener ouvido = new();
    readonly Action<Evento> aoReceber;
    readonly Func<string> estado;

    public Escuta(Action<Evento> aoReceber, Func<string> estado)
    {
        this.aoReceber = aoReceber;
        this.estado = estado;
        ouvido.Prefixes.Add($"http://127.0.0.1:{Porta}/");
        ouvido.Start();
        _ = Task.Run(Atender);
    }

    async Task Atender()
    {
        while (ouvido.IsListening)
        {
            HttpListenerContext pedido;
            try { pedido = await ouvido.GetContextAsync(); }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException) { return; }
            try
            {
                pedido.Response.StatusCode = await Responder(pedido);
                pedido.Response.Close();
            }
            catch (Exception e) when (e is HttpListenerException or IOException or InvalidOperationException) { } // quem chamou desistiu
        }
    }

    async Task<int> Responder(HttpListenerContext pedido)
    {
        if (pedido.Request.Headers[Cabecalho] is null) return 403;
        // Os do Claude chegam em /evento; os outros dizem quem são: /evento/Codex/Stop.
        var caminho = pedido.Request.Url?.AbsolutePath.Split('/') ?? [];
        switch (pedido.Request.HttpMethod, "/" + caminho.ElementAtOrDefault(1))
        {
            case ("GET", "/estado"):
                await pedido.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(estado()));
                return 200;
            case ("POST", "/evento"):
                try
                {
                    using var json = await JsonDocument.ParseAsync(pedido.Request.InputStream);
                    var evento = caminho.Length == 4 ? Evento.Ler(json.RootElement, caminho[2], caminho[3]) : Evento.Ler(json.RootElement);
                    if (evento is null) return 400;
#if LINUX
                    if (evento.Agente != Evento.Claude)
                    {
                        int.TryParse(pedido.Request.Headers["X-Claudenete-Pid"], out int pid);
                        evento = evento with { Sessao = $"{evento.Agente}/{evento.Sessao}", Linhagem = Processos.Linhagem(pid) };
                    }
#endif
                    aoReceber(evento);
                    return 204;
                }
                catch (JsonException) { return 400; }
            default:
                return 404;
        }
    }

    public void Dispose() => ouvido.Close();
}
