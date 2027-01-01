#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property AssemblyName=TesteBichos
#:property UseWPF=true
#:property PublishAot=false

using Claudenete;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

var pasta = Directory.CreateTempSubdirectory("bichos-").FullName;
Environment.SetEnvironmentVariable("CLAUDENETE_PERSONAGENS", pasta);
var caminho = Path.Combine(pasta, "kyra.bicho");
try
{
    Invalidos();
    Gerar();
    await Transferencias();
    var linha = new Thread(() =>
    {
        new App { SomenteRecursos = true, ShutdownMode = ShutdownMode.OnExplicitShutdown }.InitializeComponent();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        // Sem argumento roda tudo. "reais" percorre todos os quadros dos três bichos (uns 80 s) e "janela" faz o resto: dá para rodar os dois juntos.
        if (args is not ["reais"]) { Desenhos(); Janela(); }
        if (args is not ["janela"]) Reais();
    });
    linha.SetApartmentState(ApartmentState.STA);
    linha.Start();
    linha.Join();
}
finally { Directory.Delete(pasta, true); }

static void Exigir(bool ok, string caso)
{
    if (!ok) throw new Exception(caso);
}

static byte[] Comprimir(byte[] dados)
{
    var destino = new byte[BrotliEncoder.GetMaxCompressedLength(dados.Length)];
    Exigir(BrotliEncoder.TryCompress(dados, destino, out int n, 3, 22), "Brotli");
    return destino[..n];
}

void Gerar(string erro = "")
{
    var quadros = new Dictionary<string, int[]>();
    var grupos = new List<int[]>();
    using var corpo = new MemoryStream();
    int Grupo(byte[] dados)
    {
        var curto = Comprimir(dados);
        grupos.Add([curto.Length, dados.Length]);
        corpo.Write(curto);
        return grupos.Count - 1;
    }
    int[][] tons = [[255, 120, 0], [0, 180, 0], [0, 0, 255], [200, 100, 10]];
    var mel = new CorDePelo("mel", "Mel", tons);
    var neve = new CorDePelo("neve", "Neve", [[255,255,255], [190,190,190], [150,150,150], [50,50,50]]);
    var ficha = new {
        versao = 1, id = "kyra", largura = 704, altura = 671, por_segundo = 12,
        pelagens = new Pelagem[] { new("curto", "Curto", [mel, neve]), new("longo", "Longo", [mel]) },
        sequencias = new {
            parada = new { quadros = 2, olhos = true, fala = true },
            feliz = new { quadros = 1, olhos = false, fala = true, entra = 6 },
            mesa = new { quadros = 1 }, toctoc = new { quadros = 9, entra = 4 }
        },
        cenas = new Dictionary<string,string> { ["parada/radiante"] = "feliz", ["notebook"] = "mesa" }
    };
    const int tamanho = 2 + 64*64*4;
    var fixo = new byte[tamanho];
    var pelo = new byte[tamanho * 2];
    var canto = new byte[tamanho];
    canto[0] = pelo[tamanho] = 120;
    canto[5] = 230;
    pelo[tamanho+2] = 217;
    pelo[2] = 70; pelo[3] = 20; pelo[4] = 10; pelo[5] = 40;
    int borda = Grupo(canto), pesos = Grupo(pelo);
    fixo[0] = erro == "posição" ? (byte)121 : (byte)0;
    fixo[2] = 3; fixo[3] = 8; fixo[4] = 20; fixo[5] = 90;
    void Par(string nome, string fim, byte marca, string pelagem = "curto")
    {
        fixo[9] = marca;
        quadros[$"{pelagem}/{nome}/fixo_{fim}"] = [Grupo(fixo), borda];
        quadros[$"{pelagem}/{nome}/pelo_{fim}"] = [pesos];
    }
    Par("parada","00",100);
    Par("parada","00",100,"longo");
    Par("parada","01",101);
    Par("parada","00_meio",102);
    Par("parada","00_fechado",103);
    for (int i = 1; i <= 3; i++)
    {
        Par("parada","00_fala"+i,(byte)(110+i));
        Par("parada","00_fechado_fala"+i,(byte)(120+i));
    }
    Par("mesa","00",130);
    Par("feliz","00_fala1",131);
    for (int i = 0; i < 6; i++) Par("feliz","e"+i,(byte)(140+i));
    for (int i = 0; i < 4; i++) Par("toctoc","e"+i,(byte)(150+i));
    for (int i = 4; i <= 8; i++) Par("toctoc",$"{i:00}",(byte)(160+i));
    if (erro == "grupo") quadros["curto/parada/fixo_00"] = [grupos.Count];
    if (erro == "tamanho") grupos[0][1]++;
    if (erro == "grupo grande") grupos[0][1] = 122 * tamanho;
    var aberto = JsonSerializer.SerializeToUtf8Bytes(new { ficha, lado = 64, grupos, quadros });
    var indice = Comprimir(aberto);
    if (erro == "índice") Array.Fill(indice, (byte)255);
    using var arquivo = new BinaryWriter(File.Create(caminho));
    arquivo.Write(erro == "assinatura" ? "CLB0"u8 : "CLB1"u8);
    arquivo.Write(indice.Length);
    arquivo.Write(erro == "índice grande" ? 32*1024*1024+1 : aberto.Length);
    arquivo.Write(indice);
    arquivo.Write(corpo.ToArray());
    if (erro == "cortado") arquivo.BaseStream.SetLength(arquivo.BaseStream.Length - 1);
}

void Invalidos()
{
    foreach (string erro in new[] { "cortado", "índice", "grupo", "tamanho", "posição", "assinatura", "índice grande", "grupo grande" })
    {
        Gerar(erro);
        try
        {
            using var bicho = new Bicho(caminho, "kyra", 704, 671);
            throw new Exception("Aceitou " + erro);
        }
        catch (InvalidDataException) { Console.WriteLine("OK recusou " + erro); }
    }
}

void Desenhos()
{
    using var b = new Busto(Path.Combine(AppContext.BaseDirectory, "busto.zip"));
    var neutra = new Cena("parada",0,"neutral");
    byte[] pontos = new byte[704*671*4];
    void Ler() => b.Tela.CopyPixels(pontos,704*4,0);
    b.Desenhar(neutra);
    Ler();
    var antes = pontos.ToArray();
    b.Personagem = Catalogo.Nei;
    b.Desenhar(neutra);
    Ler();
    Exigir(b.Personagem == Catalogo.Nei && !antes.SequenceEqual(pontos), "Claudenei");
    b.Personagem = "kyra";
    b.Aparencia = new("ausente", CorCabelo:"ausente");
    Exigir(b.Personagem == "kyra", "Kyra");
    void Ver(int marca, string cara = "neutral", int? boca = null, string cena = "parada", int k = 0)
    {
        b.Desenhar(new(cena,k,cara), boca);
        Ler();
        Exigir(pontos[7] == marca, $"Esperava {marca}, veio {pontos[7]}");
    }
    Ver(100);
    Exigir(pontos.Take(4).SequenceEqual(new byte[] {15,71,90,90}), "RGB, pesos, arredondamento e alfa");
    int canto = (640*704+640)*4;
    Exigir(pontos.AsSpan(canto,4).SequenceEqual(new byte[] {0,102,217,230}) && pontos[400] == 0, "Canto e transparência");
    Ver(101,k:3);
    Ver(102,"sad_meio");
    Ver(100,"sad_meio",0);
    Ver(103,"sad_fechado",0);
    for (int i = 1; i <= 3; i++)
    {
        Ver(110+i,"neutral_meio",i);
        Ver(120+i,"neutral_fechado",i);
    }
    Ver(130,"sad_fechado",2,"notebook");
    Ver(100,cena:"ausente");
    void Entrar()
    {
        for (int i = 0; i < 6; i++) Ver(140+i,"radiante_meio",1,k:i);
        Ver(131,"radiante_fechado",1);
    }
    Entrar();
    for (int i = 5; i >= 0; i--) Ver(140+i);
    Ver(100);
    Entrar();
    for (int i = 0; i <= 8; i++) Ver(i < 4 ? 143-i : i < 8 ? 146+i : 168,cena:"toctoc",k:i);
    for (int i = 0; i < 30; i++) b.Desenhar(neutra);
    long isolado = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 50; i++) b.Animal!.Desenhar(neutra with { Quadro = i }, null, pontos);
    long motor = GC.GetAllocatedBytesForCurrentThread() - isolado;
    Console.WriteLine($"Motor {motor/50d} B/quadro");
    Exigir(motor == 0, "Alocação no desenho");
    var tempo = Stopwatch.StartNew();
    long memoria = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 120; i++) b.Desenhar(neutra with { Quadro = i });
    long alocacao = (GC.GetAllocatedBytesForCurrentThread()-memoria)/120;
    tempo.Stop();
    Console.WriteLine($"Quadro completo {tempo.Elapsed.TotalMilliseconds/120:F2} ms, {alocacao} B/quadro");
    string ruim = Path.Combine(pasta,"lua.bicho");
    File.WriteAllText(ruim,"ruim");
    b.Personagem = "lua";
    Exigir(b.Personagem == "kyra", "Recusa");
    Ver(100);
    File.Delete(ruim);
    b.IniciarTroca();
    b.Personagem = Catalogo.Original;
    b.Aparencia = new();
    for (int i = 0; i < 8; i++) b.Desenhar(neutra);
    Ler();
    Exigir(antes.SequenceEqual(pontos), "Volta idêntica");
    using (File.Open(caminho,FileMode.Open,FileAccess.Read,FileShare.None)) { }
    b.Personagem = "kyra";
    Ver(100);
    Console.WriteLine("OK desenho, variantes, cenas, entradas, saída, batida e troca");
}

void Reais()
{
    foreach (var avatar in Catalogo.Todos.Where(a => a.Bicho))
    {
        string local = Path.Combine("personagem/pronto", avatar.Pacote);
        if (!File.Exists(local))
        {
            Console.WriteLine("Pulou " + avatar.Pacote);
            continue;
        }
        using var bicho = new Bicho(local, avatar.Id, 704, 671);
        var ficha = bicho.Dados;
        var pontos = new byte[704*671*4];
        var parada = new Cena("parada", 0, "neutral");
        long total = 0, pior = 0;
        int quantidade = 0;
        void Medir(Cena cena, int? boca = null)
        {
            long inicio = Stopwatch.GetTimestamp();
            bicho.Desenhar(cena, boca, pontos);
            long tempo = Stopwatch.GetTimestamp() - inicio;
            total += tempo;
            pior = Math.Max(pior, tempo);
            quantidade++;
        }
        foreach (var pelo in bicho.Pelagens)
        {
            foreach (var cor in pelo.cores)
            {
                bicho.Vestir(new(pelo.id, CorCabelo: cor.id));
                bicho.Desenhar(parada, null, pontos);
            }
            foreach (var (chave, nome) in ficha.cenas ?? [])
            {
                var partes = chave.Split('/', 2);
                var cena = new Cena(partes[0], 0, partes.Length == 2 ? partes[1] : "neutral");
                for (int i = 0; i <= ficha.sequencias[nome].entra; i++) Medir(cena);
                for (int i = 0; i <= ficha.sequencias[nome].entra; i++) Medir(parada);
            }
            foreach (var (nome, seq) in ficha.sequencias)
            {
                for (int i = 0; i < seq.entra; i++) Medir(new(nome, i, "neutral"));
                for (int k = 0; k < seq.quadros; k++)
                {
                    for (int m = 0; m <= (seq.fala ? 3 : 0); m++)
                    {
                        Medir(new(nome, k, "neutral"), m);
                        if (seq.olhos) Medir(new(nome, k, "neutral_fechado"), m);
                    }
                    if (seq.olhos) Medir(new(nome, k, "neutral_meio"));
                }
                for (int i = 0; i <= seq.entra; i++) Medir(parada);
            }
        }
        double ms = 1000d / Stopwatch.Frequency;
        Console.WriteLine($"OK {avatar.Id}, {quantidade} quadros, média {total*ms/quantidade:F2} ms, pior {pior*ms:F2} ms");
    }
}

void Janela()
{
    Exigir(Catalogo.Todos.Select(a => a.Id).SequenceEqual(["claudenete","claudinei","kyra","lua","estrela"]), "Catálogo");
    foreach (var a in Catalogo.Todos.Where(a => a.Bicho))
    {
        var itemPublicado = Personagens.Padrao.De(a);
        Exigir(a.Pacote == a.Id + ".bicho" && itemPublicado.arquivo == a.Pacote &&
            itemPublicado.url == "https://github.com/jubzztv-glitch/claudenete/releases/download/personagens-1/" + a.Pacote, "Publicação");
        var nova = new Config { AvatarAtivo = a.Id };
        Exigir(nova.Personalidade == "Padrão" && nova.Som == a.SomDaBatida && a.Sons.Contains(nova.Som) &&
            nova.Aparencia is { Cabelo: "", CorCabelo: "" } && Personalidade.Para(a.Id).Length == 1,"Perfil");
    }
    Config c = new();
    int aplicou = 0;
    Central Abrir()
    {
        var menu = new Opcoes();
        menu.Ligar(c);
        return new Central(c,menu,()=>aplicou++) { LembrarTamanho = false, RaizTeste = pasta };
    }
    var janela = Abrir();
    var semSha = Personagens.Padrao.De(Catalogo.Obter("lua")) with { bytes = 0, sha256 = "" };
    janela.Pacotes = new Personagens(pasta, true, semSha);
    void Foto(string nome)
    {
        var painel = (FrameworkElement)janela.Content;
        painel.Measure(new Size(920,660));
        painel.Arrange(new Rect(0,0,920,660));
        painel.UpdateLayout();
        var bitmap = new RenderTargetBitmap(920,660,96,96,PixelFormats.Pbgra32);
        bitmap.Render(painel);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        string fotos = Directory.CreateDirectory("testes/Trabalho/bin/Release/bichos").FullName;
        using var arquivo = File.Create(Path.Combine(fotos,nome+".png"));
        png.Save(arquivo);
    }
    void Clicar(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Clicar(janela.Trocar);
    Exigir(janela.Miniaturas.Children.Count == 5,"Lista");
    var lua = (Button)janela.Miniaturas.Children[3];
    Exigir(AutomationProperties.GetName(lua).Contains("Em breve"),"Sem sha");
    Foto("em-breve");
    Clicar((Button)janela.Miniaturas.Children[2]);
    Exigir(janela.Jeito.Visibility == Visibility.Collapsed && janela.CoresRoupa.Visibility == Visibility.Collapsed &&
        janela.Corte.Items.Count == 2 && janela.CoresCabelo.Children.Count == 2,"Seletores");
    Clicar((Button)janela.CoresCabelo.Children[1]);
    Foto("baixado");
    janela.Corte.SelectedIndex = 1;
    Exigir(janela.CoresCabelo.Children.Count == 1 && c.AvatarAtivo == Catalogo.Original,"Rascunho");
    Clicar(janela.Confirmar);
    Exigir(c.Aparencia is { Cabelo:"longo", CorCabelo:"mel" } && c.Som == "Latido" && c.SalvarEm(pasta),"Aplicar");
    janela.Corte.SelectedIndex = 0;
    janela.Close();
    Exigir(aplicou == 1 && c.Aparencia.Cabelo == "longo","Cancelar");
    c = Config.Converter(File.ReadAllText(Path.Combine(pasta,"config.json")));
    janela = Abrir();
    Exigir(janela.Corte.SelectedIndex == 1,"Reabrir");
    janela.Close();
    var pacote = File.ReadAllBytes(caminho);
    File.Delete(caminho);
    // Só a pasta do teste: na máquina de quem já baixou a Kyra, ela existe de verdade na pasta do sistema.
    using var palco = new Palco { Pacotes = new(pasta, true) };
    palco.Configurar(c);
    palco.Tocar(true);
    palco.Tocar(false);
    Exigir(c.Atual.Id == Catalogo.Original && c.AvatarAtivo == "kyra" &&
        Config.Converter(JsonSerializer.Serialize(c)).AvatarAtivo == "kyra","Ausente");
    using var servidor = new TcpListener(IPAddress.Loopback,0);
    servidor.Start();
    janela = Abrir();
    var item = new Publicacao("kyra","kyra.bicho",$"http://{servidor.LocalEndpoint}/",67108864,new string('a',64));
    janela.Pacotes = new Personagens(pasta,true,item);
    Clicar(janela.Trocar);
    var baixar = (Button)janela.Miniaturas.Children[2];
    Exigir(AutomationProperties.GetName(baixar).Contains("64 MB"),"Tamanho");
    janela.ListaAvatares.ScrollToEnd();
    Foto("sem-pacote");
    Clicar(baixar);
    Clicar(baixar);
    using var pedido = servidor.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
    Exigir(!servidor.Pending() && janela.Andamento.Visibility == Visibility.Visible,"Clique duplo");
    void Aguardar(Func<bool> pronto)
    {
        var espera = Stopwatch.StartNew();
        while (!pronto() && espera.Elapsed.TotalSeconds < 5)
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.Background,new Action(()=>{}));
        Exigir(pronto(),"Central não respondeu");
    }
    void Responder(TcpClient cliente, int total, byte[] corpo)
    {
        var fluxo = cliente.GetStream();
        fluxo.Write(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Length: {total}\r\nConnection: close\r\n\r\n"));
        fluxo.Write(corpo);
    }
    Responder(pedido,67108864,new byte[16777216]);
    Aguardar(()=>janela.Barra.Value == 25);
    Foto("baixando");
    janela.Close();
    Aguardar(()=>janela.Andamento.Visibility == Visibility.Collapsed);
    janela = Abrir();
    janela.Pacotes = new Personagens(pasta,true,item with { bytes = pacote.Length, sha256 = Convert.ToHexStringLower(SHA256.HashData(pacote)) });
    Clicar(janela.Trocar);
    Clicar((Button)janela.Miniaturas.Children[2]);
    using var completo = servidor.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
    Responder(completo,pacote.Length,pacote);
    Aguardar(()=>janela.Andamento.Visibility == Visibility.Collapsed);
    Exigir(janela.NomeAvatar.Text.StartsWith("Kyra") && c.Atual.Id == Catalogo.Original && aplicou == 1,"Prévia após baixar");
    janela.Close();
    Console.WriteLine("OK Central, fotos, perfis, ausência e cancelamento");
}

async Task Transferencias()
{
    var dados = File.ReadAllBytes(caminho);
    string soma = Convert.ToHexStringLower(SHA256.HashData(dados));
    foreach (string caso in new[] { "inteiro","retomar","sem Range","sha","maior","cancelar" })
    {
        using var servidor = new TcpListener(IPAddress.Loopback,0);
        servidor.Start();
        using var fim = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var item = new Publicacao("kyra","kyra.bicho",$"http://{servidor.LocalEndpoint}/kyra.bicho",
            dados.Length - (caso == "maior" ? 1 : 0),caso == "sha" ? new string('a',64) : soma);
        Exigir(item.Nome == $"kyra-{item.sha256[..12]}.bicho", "Nome local");
        string raiz = Directory.CreateDirectory(Path.Combine(pasta,caso)).FullName;
        string destino = Path.Combine(raiz,item.Nome), parte = destino+".parte";
        string antigo = Path.Combine(raiz,"kyra-123456789abc.bicho");
        File.WriteAllText(antigo,"antigo");
        bool retomar = caso is "retomar" or "sem Range";
        if (retomar) File.WriteAllBytes(parte,dados[..137]);
        async Task Servir()
        {
            using var cliente = await servidor.AcceptTcpClientAsync(fim.Token);
            var fluxo = cliente.GetStream();
            using var leitor = new StreamReader(fluxo);
            bool pediu = false;
            while (await leitor.ReadLineAsync(fim.Token) is { Length: > 0 } linha)
                pediu |= linha.Equals("Range: bytes=137-",StringComparison.OrdinalIgnoreCase);
            Exigir(pediu == retomar,caso+" Range");
            int inicio = caso == "retomar" ? 137 : 0;
            string codigo = inicio == 0 ? "200 OK" :
                $"206 Partial Content\r\nContent-Range: bytes 137-{dados.Length-1}/{dados.Length}";
            string tamanho = caso == "maior" ? "" : $"Content-Length: {dados.Length-inicio}\r\n";
            await fluxo.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {codigo}\r\n{tamanho}Connection: close\r\n\r\n"));
            if (caso == "cancelar")
            {
                await fluxo.WriteAsync(dados.AsMemory(0,137));
                await Task.Delay(150);
                fim.Cancel();
            }
            else await fluxo.WriteAsync(dados.AsMemory(inicio));
        }
        var servindo = Servir();
        try
        {
            await new Personagens(raiz,true).Baixar(item,new Progress<int>(),fim.Token);
            Exigir(caso is "inteiro" or "retomar" or "sem Range" && File.ReadAllBytes(destino).SequenceEqual(dados)
                && !File.Exists(antigo) && !File.Exists(parte),caso);
        }
        catch (InvalidDataException) when (caso is "sha" or "maior")
        {
            Exigir(!File.Exists(destino) && (!File.Exists(parte) ||
                (caso == "maior" && new FileInfo(parte).Length <= item.bytes)),caso);
        }
        catch (OperationCanceledException) when (caso == "cancelar")
        {
            Exigir(!File.Exists(destino) && new FileInfo(parte).Length == 137,caso);
        }
        await servindo;
        Console.WriteLine("OK download "+caso);
    }
}
