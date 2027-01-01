#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property UseWPF=true
#:property PublishAot=false

// dotnet run testes/figurino.cs — exercita a janela sem iniciar os hooks nem gravar config.
using Claudenete;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.Json;

var linha = new Thread(() =>
{
    var fotosTeste = Directory.CreateDirectory("testes/Trabalho/bin/Release/figurino").FullName;
    var app = new App();
    app.InitializeComponent();
    TestarGiro();
    var aviso = new Aviso();
    foreach (var nome in new[] { "Latido", "Latidinho", "Miado" })
        if (aviso.Escolher(nome, 50) != nome) throw new Exception(nome);
    var config = JsonSerializer.Deserialize<Config>("{}")!;
    if (config.Aparencia != new AparenciaAvatar()) throw new Exception("Configuração anterior");
    const string pasta = @"C:\exemplo\projeto";
    config.Perfil.Definir(pasta, new("Gota", 25));
    var menu = new Opcoes();
    menu.Ligar(config);
    int aplicou = 0;
    var central = new Central(config, menu, () => aplicou++) { LembrarTamanho = false };
    var painel = (FrameworkElement)central.Content;
    var corte = (ComboBox)central.FindName("Corte");
    if (central.FindName("Peca") != null) throw new Exception("Seletor de roupa inesperado");
    if (Figurino.Conferir(new("curto", "cardiga")).Roupa != "trico") throw new Exception("Migração do suéter");
    var jeito = (ComboBox)central.FindName("Jeito");
    if (!corte.IsEnabled) throw new Exception("Gere o figurino.zip antes do teste.");
    void Clicar(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    void Cor(string nome, int i) => Clicar((Button)((Panel)central.FindName(nome)).Children[i]);
    void Foto(string nome)
    {
        painel.Measure(new Size(1040, 660));
        painel.Arrange(new Rect(0, 0, 1040, 660));
        painel.UpdateLayout();
        var bitmap = new RenderTargetBitmap(1040, 660, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(painel);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var arquivo = File.Create(Path.Combine(fotosTeste, nome + ".png"));
        png.Save(arquivo);
    }
    Foto("central");
    corte.SelectedIndex = jeito.SelectedIndex = 1;
    Cor("CoresCabelo", 1);
    Cor("CoresRoupa", 2);
    Foto("curto");
    corte.SelectedIndex = jeito.SelectedIndex = 2;
    Cor("CoresCabelo", 3);
    Cor("CoresRoupa", 1);
    Foto("coques");
    if (config.Aparencia != new AparenciaAvatar() || aplicou != 0) throw new Exception("Prévia alterou a configuração");
    Clicar((Button)central.FindName("Confirmar"));
    if (config.Aparencia != new AparenciaAvatar("coques", "trico", "ameixa", "vinho") ||
        config.Personalidade != "Fofinha" || aplicou != 1) throw new Exception("Aplicar");
    Clicar((Button)central.FindName("Ajustes"));
    Foto("preferencias");
    if (menu.FindName("Sons") is not Panel sons || sons.Children.Count != config.Atual.Sons.Length)
        throw new Exception("Sons do personagem");
    if (((Image)menu.FindName("Retrato")).Source == null) throw new Exception("Prévia ausente");
    var escopo = (ComboBox)menu.FindName("Escopo");
    var volume = (Slider)menu.FindName("Volume");
    escopo.SelectedItem = pasta;
    if (volume.Value != 25) throw new Exception("Volume do projeto");
    volume.Value = 12;
    escopo.SelectedIndex = 0;
    if (config.Perfil.AvisoPara(pasta).Volume != 12 || volume.Value != 50) throw new Exception("Misturou volumes");
    escopo.SelectedItem = pasta;
    Clicar((Button)menu.FindName("Padrao"));
    if (volume.Value != 50 || config.Perfil.Projetos.ContainsKey(pasta)) throw new Exception("Usar padrão");
    Clicar((Button)central.FindName("Avatar"));
    if (((Image)menu.FindName("Retrato")).Source != null) throw new Exception("Prévia ainda ligada");
    void Trocar(int indice)
    {
        Clicar((Button)central.FindName("Trocar"));
        var lista = (WrapPanel)central.FindName("Miniaturas");
        if (lista.Children.Count != Catalogo.Todos.Length) throw new Exception("Catálogo");
        Foto("seletor" + indice);
        Clicar((Button)lista.Children[indice]);
    }
    Trocar(1);
    Foto("claudinei");
    corte.SelectedIndex = 1;
    jeito.SelectedIndex = 2;
    ((CheckBox)central.FindName("Barba")).IsChecked = true;
    ((CheckBox)central.FindName("Bigode")).IsChecked = true;
    ((ComboBox)central.FindName("Roupa")).SelectedIndex = 2;
    Foto("barba");
    if (config.Atual.Id != Catalogo.Original) throw new Exception("Troca antes de aplicar");
    Clicar((Button)central.FindName("Confirmar"));
    Clicar((Button)central.FindName("Ajustes"));
    if (((TextBlock)menu.FindName("Nome")).Text != "Claudenei") throw new Exception("Preferências");
    volume.Value = 33;
    var salvo = Config.Converter(JsonSerializer.Serialize(config));
    if (salvo.Aparencia != new AparenciaAvatar("careca","moletom","cacau","petroleo",true,true)
        || salvo.Personalidade != "Putasso" || salvo.Volume != 33) throw new Exception("Perfil do Claudenei");
    Clicar((Button)central.FindName("Avatar"));
    Trocar(0);
    Clicar((Button)central.FindName("Confirmar"));
    if (config.Volume != 50 || config.Personalidade != "Fofinha") throw new Exception("Misturou personagens");
    central.Close();
    var segunda = new Central(config, menu, () => aplicou++) { LembrarTamanho = false };
    ((ComboBox)segunda.FindName("Corte")).SelectedIndex = 0;
    segunda.Close();
    if (config.Aparencia.Cabelo != "coques" || aplicou != 3) throw new Exception("Cancelar");
    using var busto = new Busto("personagem/pronto/busto.zip");
    int total = 0;
    foreach (var cabelo in Figurino.Cabelos.Keys)
    foreach (var fio in Figurino.Fios)
    foreach (var tecido in Figurino.Tecidos)
    {
        busto.Aparencia = new(cabelo, "trico", fio.Id, tecido.Id);
        busto.Desenhar(new Cena("parada", 0, "neutral"));
        total++;
    }
    foreach (string nome in new[] { "parada", "notebook", "soprar", "bocejar", "tonta", "celular", "esforco", "cafe", "toctoc" })
    foreach (var cabelo in Figurino.Cabelos.Keys)
    {
        busto.Aparencia = new(cabelo, "trico", "mel", "lavanda");
        busto.Desenhar(new Cena(nome, 32, "curious"), 2);
        if (!busto.TemFigurino) throw new Exception(nome);
    }
    busto.Personagem = Catalogo.Nei;
    if (busto.Personagem != Catalogo.Nei) throw new Exception("Gere o claudinei.zip antes do teste.");
    byte[] Quadro(AparenciaAvatar visual, Cena cena, int? boca = null)
    {
        busto.Aparencia = visual;
        busto.Desenhar(cena, boca);
        var pontos = new byte[busto.Tela.PixelWidth * busto.Tela.PixelHeight * 4];
        busto.Tela.CopyPixels(pontos, busto.Tela.PixelWidth * 4, 0);
        return pontos;
    }
    // Barba, bigode e sobrancelha são pintados por cima da cara: cada um muda a foto, e todos pegam a cor do cabelo.
    var parado = new Cena("parada", 0, "neutral");
    var limpo = new AparenciaAvatar("careca", "camiseta", "cacau");
    var fotos = new[] { limpo, limpo with { Barba = true }, limpo with { Bigode = true }, limpo with { Barba = true, Bigode = true }, limpo with { CorCabelo = "mel" } }
        .Select(v => Convert.ToHexString(Quadro(v, parado))).ToList();
    if (fotos.Distinct().Count() != fotos.Count) throw new Exception("Barba, bigode ou sobrancelha não mudou");
    if (Quadro(limpo with { Barba = true }, parado, 3).SequenceEqual(Quadro(limpo, parado, 3))) throw new Exception("A barba sumiu ao falar");
    busto.Personagem = Catalogo.Original;
    var dela = Quadro(new(), parado);
    busto.Personagem = Catalogo.Nei;
    if (dela.SequenceEqual(Quadro(limpo, parado))) throw new Exception("Trocar de personagem não trocou a foto");
    busto.Personagem = Catalogo.Original;
    if (!dela.SequenceEqual(Quadro(new(), parado))) throw new Exception("A Claudenete voltou diferente");
    busto.Personagem = Catalogo.Nei;
    int combinacoesNei = 0;
    foreach (var corteNei in Figurino.CortesNei.Keys)
    foreach (var roupa in Figurino.RoupasNei.Keys)
    foreach (var estilo in Personalidade.Para(Catalogo.Nei))
    for (int pelos = 0; pelos < 4; pelos++)
    {
        var visual = new AparenciaAvatar(corteNei, roupa, "cacau", "vinho", (pelos & 1) != 0, (pelos & 2) != 0);
        if (Figurino.Conferir(visual, Catalogo.Nei) != visual) throw new Exception("Visual inválido");
        busto.Aparencia = visual;
        busto.Desenhar(new Cena("parada", 0, estilo.CaraDoPedido));
        combinacoesNei++;
    }
    string[] sequencias = ["parada", "notebook", "bocejar", "tonta", "celular", "esforco", "cafe", "toctoc",
        "cocar", "bracos", "adormecer", "dormindo"];
    foreach (var corteNei in Figurino.CortesNei.Keys)
    foreach (var roupa in Figurino.RoupasNei.Keys)
    foreach (var nome in sequencias)
    {
        busto.Aparencia = new(corteNei, roupa, "cacau", "vinho", true, true);
        busto.Desenhar(new Cena(nome, 20, nome is "adormecer" or "dormindo" ? "cochilando" : "curious"), 2);
    }
    var folha = new DrawingVisual();
    using (var tela = folha.RenderOpen())
    {
        tela.DrawRectangle(new SolidColorBrush(Color.FromRgb(32,74,80)), null, new Rect(0,0,1120,801));
        int i = 0;
        foreach (var cena in new Cena[] {
            new("parada", 0, "neutral"), new("cocar", 24, "neutral"), new("celular", 44, "celular"), new("parada", 10, "cochilando"),
            new("notebook", 18, "think"), new("cafe", 35, "think"), new("bracos", 24, "neutral"), new("bocejar", 20, "neutral"),
            new("parada", 0, "happy"), new("tonta", 8, "tonta"), new("toctoc", 8, "neutral"), new("dormindo", 3, "cochilando") })
        {
            busto.Aparencia = new(Figurino.CortesNei.Keys.ElementAt(i%4), Figurino.RoupasNei.Keys.ElementAt(i%3),
                Figurino.Fios[(i+1)%4].Id, Figurino.Tecidos[i/4].Id, i%3==1, i%3==2);
            busto.Desenhar(cena);
            tela.DrawImage(busto.Tela.Clone(), new Rect(i%4*280,i/4*267,280,267));
            i++;
        }
    }
    var amostras = new RenderTargetBitmap(1120,801,96,96,PixelFormats.Pbgra32);
    amostras.Render(folha);
    var galeria = new PngBitmapEncoder();
    galeria.Frames.Add(BitmapFrame.Create(amostras));
    using var destino = File.Create(Path.Combine(fotosTeste, "gestos.png"));
    galeria.Save(destino);
    Console.WriteLine($"OK: {total} combinações da Claudenete, {combinacoesNei} do Claudenei, {sequencias.Length} sequências dele, aplicar, cancelar e reabrir.");
});
linha.SetApartmentState(ApartmentState.STA);
linha.Start();
linha.Join();

static void TestarGiro()
{
    var pasta = Directory.CreateTempSubdirectory("giro-");
    string caminho = Path.Combine(pasta.FullName, "busto.zip");
    try
    {
        using (var zip = ZipFile.Open(caminho, ZipArchiveMode.Create))
        {
            void Gravar(string nome, ReadOnlySpan<byte> dados)
            {
                using var f = zip.CreateEntry(nome).Open();
                f.Write(dados);
            }
            var pele = new byte[704 * 671 * 4];
            Array.Fill(pele, (byte)255);
            var cara = new short[236 * 235 * 4 * 4];
            Array.Fill(cara, (short)4096);
            // Ponto (395,240), a 65 do eixo. O giro o leva a (393,256), depois anda 3 e sobe 5.
            cara[((240 - 149 + 20) * 4 * 236 + 395 - 259 + 20) * 4] = 0;
            Gravar("caras/cochilando", MemoryMarshal.AsBytes(cara.AsSpan()));
            foreach (var nome in new[] { "parada", "zero", "dormindo", "larga" })
            {
                // A "larga" é o mesmo giro com a área do rosto maior, que o ponto não pode sentir.
                int[] area = nome == "larga" ? [200,120,600,420] : [259,149,455,344];
                Gravar(nome + "/sequencia.json", JsonSerializer.SerializeToUtf8Bytes(new {
                    largura = 704, altura = 671, por_segundo = 12, rosto = area,
                    sobe = new[] {5}, anda = new[] {3}, eixo = new[] {330,240},
                    gira = nome == "parada" ? null : new[] { nome == "zero" ? 0 : Math.Atan2(16,63) }
                }, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull }));
                Gravar(nome + "/liso_00", pele);
                Gravar(nome + "/tapado_00", new byte[(area[2] - area[0]) * (area[3] - area[1]) * 4]);
            }
        }
        using var busto = new Busto(caminho);
        byte[] Foto(string nome)
        {
            busto.Desenhar(new(nome, 0, "cochilando"));
            var pontos = new byte[704 * 671 * 4];
            busto.Tela.CopyPixels(pontos, 704 * 4, 0);
            return pontos;
        }
        var antes = Foto("parada");
        if (antes[(235 * 704 + 398) * 4] != 0 || !antes.SequenceEqual(Foto("zero"))) throw new Exception("Giro zero");
        var depois = Foto("dormindo");
        if (depois[(251 * 704 + 396) * 4] > 2 || depois[(235 * 704 + 398) * 4] != 255)
            throw new Exception("Posição do ponto girado");
        if (!depois.SequenceEqual(Foto("larga")) || !antes.SequenceEqual(Foto("parada"))) throw new Exception("Área própria do rosto");
        var cena = new Cena("dormindo", 0, "cochilando");
        for (int i = 0; i < 30; i++) busto.Desenhar(cena);
        // Tanto o ZIP quanto o WPF alocam. Só o giro não deve acrescentar alocações.
        var reta = new Cena("zero", 0, "cochilando");
        for (int i = 0; i < 30; i++) busto.Desenhar(reta);
        long semGiro = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 120; i++) busto.Desenhar(reta);
        semGiro = GC.GetAllocatedBytesForCurrentThread() - semGiro;
        var tempo = Stopwatch.StartNew();
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 120; i++) busto.Desenhar(cena);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
        tempo.Stop();
        Console.WriteLine($"OK giro zero e ponto girado. Quadro completo {tempo.Elapsed.TotalMilliseconds/120:F2} ms, {bytes/120} B/quadro, sem giro {semGiro/120} B/quadro.");
        if (bytes > semGiro) throw new Exception("Alocação no desenho com giro");
    }
    finally { File.Delete(caminho); pasta.Delete(); }
}
