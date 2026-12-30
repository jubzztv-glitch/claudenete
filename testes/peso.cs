#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property UseWPF=true
#:property OutputType=WinExe
#:property PublishAot=false

// Mostra ela viva numa janela igual à do app, no maior tamanho, e mede o peso. Rodar na pasta do projeto:
//   dotnet run testes/peso.cs -- [segundos, 0 = até fechar] [cara] [programa] [figurino] [pasta=...]
// Clique duplo troca de cara; arrastar com o botão esquerdo; fechar com o direito. programa: desenha sem a placa de vídeo.
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Claudenete;

string[] caras = ["neutral", "cochilando", "angry", "curious", "think", "concentrada", "question", "radiante", "happy", "sad", "awkward", "surprised", "tonta"];
var segundos = args.Length > 0 ? int.Parse(args[0]) : 0;
var qual = Math.Max(0, Array.FindIndex(caras, c => args.Contains(c)));
if (args.Contains("programa")) RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

var linha = new Thread(() =>
{
    var abrindo = Stopwatch.GetTimestamp();
    var pasta = args.FirstOrDefault(a => a.StartsWith("pasta="))?[6..] ?? "personagem/pronto";
    using var palco = new Palco(System.IO.Path.Combine(pasta, "busto.zip"));
    if (args.Contains("figurino")) palco.Aparencia = new("coques", "trico", "ameixa", "vinho");
    palco.Pedir(caras[qual], false);
    palco.Tocar(true);
    Console.WriteLine($"abriu em {Stopwatch.GetElapsedTime(abrindo).TotalMilliseconds:0} ms");
    var imagem = new Image { Stretch = Stretch.Uniform, Source = palco.Tela };
    RenderOptions.SetBitmapScalingMode(imagem, BitmapScalingMode.HighQuality);
    var janela = new Window
    {
        Title = "Teste de peso", WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
        Topmost = true, ShowActivated = false, ShowInTaskbar = segundos == 0, Content = imagem,
        Width = 700, Height = 700 * 976.0 / 1024, Left = 0, Top = 0,
        IsHitTestVisible = segundos == 0,
    };
    janela.MouseRightButtonDown += (_, _) => janela.Close();
    janela.MouseLeftButtonDown += (_, e) =>
    {
        if (e.ClickCount < 2) { janela.DragMove(); return; }
        qual = (qual + 1) % caras.Length;
        palco.Pedir(caras[qual], false);
    };

    if (segundos > 0)
    {
        var eu = Process.GetCurrentProcess();
        var (antes, inicio) = (TimeSpan.Zero, 0L);
        var espera = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };   // a abertura não conta
        espera.Tick += (_, _) =>
        {
            eu.Refresh();
            if (inicio == 0)
            {
                (antes, inicio) = (eu.TotalProcessorTime, Stopwatch.GetTimestamp());
                (palco.Quadros, palco.Demora) = (0, TimeSpan.Zero);
                espera.Interval = TimeSpan.FromSeconds(segundos);
                return;
            }
            var passou = Stopwatch.GetElapsedTime(inicio);
            var nucleo = (eu.TotalProcessorTime - antes) / passou * 100;
            Console.WriteLine($"{string.Join(' ', args.Skip(1))}: {nucleo:0.0}% de um núcleo ({nucleo / Environment.ProcessorCount:0.00}% do processador), " +
                $"{eu.PrivateMemorySize64 / 1048576} MiB privados, {eu.WorkingSet64 / 1048576} MiB residentes, {palco.Quadros / passou.TotalSeconds:0.0} quadros/s, quadro mais demorado {palco.Demora.TotalMilliseconds:0.0} ms");
            janela.Close();
        };
        espera.Start();
    }
    new Application().Run(janela);
});
linha.SetApartmentState(ApartmentState.STA);
linha.Start();
linha.Join();
