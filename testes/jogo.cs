#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property UseWPF=true
#:property PublishAot=false

// Diz se há um jogo em tela cheia na frente: dotnet run testes/jogo.cs
// Com um jogo aberto: dotnet run testes/jogo.cs -- 30   (olha por 30 segundos, uma vez por segundo)
// Com "janela", ele mesmo vira uma janela de tela cheia por 4 segundos, para outra cópia dele olhar.
using System.Windows;
using System.Windows.Threading;
using Claudenete;

if (args is ["janela", var tipo])
{
    var fio = new Thread(() =>
    {
        var janela = new Window { Title = "Teste de tela cheia", Topmost = true, WindowStartupLocation = WindowStartupLocation.Manual };
        if (tipo == "cheia") (janela.WindowStyle, janela.ResizeMode) = (WindowStyle.None, ResizeMode.NoResize);
        janela.Loaded += (_, _) => { janela.WindowState = WindowState.Maximized; janela.Activate(); };
        var fim = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        fim.Tick += (_, _) => janela.Close();
        fim.Start();
        new Application().Run(janela);
    });
    fio.SetApartmentState(ApartmentState.STA);
    fio.Start();
    fio.Join();
    return;
}

for (var i = args is [var s] ? int.Parse(s) : 1; i > 0; i--)
{
    Console.WriteLine($"{DateTime.Now:HH:mm:ss} {(Jogo.NaFrente() ? "jogo em tela cheia" : "sem jogo")}");
    if (i > 1) Thread.Sleep(1000);
}
