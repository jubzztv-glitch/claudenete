#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property UseWPF=true
#:property PublishAot=false

// dotnet run testes/figurino.cs — exercita a janela sem iniciar os hooks nem gravar config.
using Claudenete;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.Json;

var linha = new Thread(() =>
{
    var app = new App();
    app.InitializeComponent();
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
    void Cor(string nome, int i) => Clicar((Button)((StackPanel)central.FindName(nome)).Children[i]);
    void Foto(string nome)
    {
        painel.Measure(new Size(1040, 660));
        painel.Arrange(new Rect(0, 0, 1040, 660));
        painel.UpdateLayout();
        var bitmap = new RenderTargetBitmap(1040, 660, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(painel);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var arquivo = File.Create($"personagem/pronto/{nome}.png");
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
    central.Close();
    var segunda = new Central(config, menu, () => aplicou++) { LembrarTamanho = false };
    ((ComboBox)segunda.FindName("Corte")).SelectedIndex = 0;
    segunda.Close();
    if (config.Aparencia.Cabelo != "coques" || aplicou != 1) throw new Exception("Cancelar");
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
    Console.WriteLine($"OK: {total} combinações, 9 sequências, aplicar, cancelar e reabrir.");
});
linha.SetApartmentState(ApartmentState.STA);
linha.Start();
linha.Join();
