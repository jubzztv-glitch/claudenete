using Avalonia;
using Avalonia.Controls;

namespace Claudenete;

static class Programa
{
    /// <summary>O recado que a segunda cópia manda para a primeira aparecer.</summary>
    public const string Aparecer = "Claudenete.Mostrar";

    [STAThread]
    static int Main(string[] args)
    {
        if (args.FirstOrDefault() is "--registrar" or "--editar") return PedidoLocal.Executar(args);
        Directory.CreateDirectory(Config.Pasta);
        FileStream unica;
        try { unica = new FileStream(Path.Combine(Config.Pasta, "aberta"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException)
        {
            if (!args.Contains(Abertura.Discreta)) Chamar();
            return 0;
        }
        using (unica)
        {
            Destino.EsquecerConversa();
            Environment.CurrentDirectory = Programas.Casa; // o que ela abre herda a pasta atual
            return Montar().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
        }
    }

    public static AppBuilder Montar() => AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont()
        .With(new X11PlatformOptions { WmClass = "Claudenete" });

    static void Chamar()
    {
        try
        {
            using var cliente = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(3) };
            cliente.DefaultRequestHeaders.Add("X-Claudenete", "1");
            cliente.PostAsync($"http://127.0.0.1:{Escuta.Porta}/evento", new StringContent($$"""{"hook_event_name":"{{Aparecer}}"}""")).Wait();
        }
        catch (AggregateException) { } // a outra está fechando
    }
}
