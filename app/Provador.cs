#if LINUX
using Avalonia;
using Alinhamento = Avalonia.Layout.HorizontalAlignment;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
#else
using System.Windows;
using Alinhamento = System.Windows.HorizontalAlignment;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
#endif

namespace Claudenete;

public partial class Central
{
    bool Selecionar(Avatar avatar)
    {
        previa.Personagem = avatar.Id;
        if (previa.Personagem != avatar.Id)
        {
            Status.Text = "Arquivo recusado. Confira o pacote do personagem.";
            return false;
        }
        carregando = true;
        candidato = avatar;
        NomeAvatar.Text = avatar.Nome + "  ▾";
        var (visual, jeito) = Ler(avatar);
        escolha = visual;
        Jeito.ItemsSource = Personalidade.Para(avatar.Id).Select(p => p.Nome).ToArray();
        Jeito.SelectedItem = jeito;
        if (Jeito.SelectedIndex < 0) Jeito.SelectedIndex = 0;
        Visivel(Jeito, !avatar.Bicho);
        Visivel(RotuloJeito, !avatar.Bicho);
        Visivel(CoresRoupa, !avatar.Bicho);
        Visivel(RotuloCor, !avatar.Bicho);
        Visivel(RotuloPelo, avatar.Bicho);
        bool mostrar = previa.Animal?.Pelagens.Length != 1;
        Visivel(RotuloCorte, mostrar);
        Visivel(Corte, mostrar);
        RotuloCorte.Text = avatar.Bicho ? "Pelagem" : "Cabelo";
        AutomationProperties.SetName(Corte, RotuloCorte.Text);
        paletaAtual = null;
        LimparCores();
        if (previa.Animal is { } bicho)
        {
            Corte.ItemsSource = bicho.Pelagens.Select(p => p.nome).ToArray();
            Corte.SelectedIndex = Array.IndexOf(bicho.Pelagens, bicho.Pelo(visual.Cabelo));
        }
        else
        {
            Paleta(CoresCabelo, Figurino.Fios, true);
            Corte.ItemsSource = Cortes.Values.ToArray();
            Corte.SelectedItem = Cortes[visual.Cabelo];
        }
        Visivel(Detalhes, Nei);
        RotuloCor.Text = Nei ? "Cor da roupa" : "Cor do suéter";
        Roupa.SelectedItem = Nei ? Figurino.RoupasNei[visual.Roupa] : null;
        Barba.IsChecked = visual.Barba;
        Bigode.IsChecked = visual.Bigode;
        if (listaAberta) Trocar.Focus();
        Visivel(SeletorAvatar, listaAberta = false);
        carregando = false;
        Atualizar();
        return true;
    }

    void AlternarLista(object? sender, RoutedEventArgs e)
    {
        Visivel(SeletorAvatar, listaAberta = !listaAberta);
        Miniaturas.Children.Clear();
        if (!listaAberta) return;
        foreach (var avatar in Catalogo.Todos.Where(a => a.Bicho || previa.Tem(a)))
        {
            var bloco = new StackPanel { HorizontalAlignment = Alinhamento.Center };
            var item = avatar.Bicho && !previa.Tem(avatar) ? Pacotes.De(avatar) : null;
            string detalhe = item == null ? "" : item.Disponivel ?
                $"Baixar · {Math.Max(1, Math.Round(item.bytes / 1048576d))} MB" : "Em breve";
            Miniatura(avatar, bloco, item == null);
            bloco.Children.Add(new TextBlock { Text = avatar.Nome, HorizontalAlignment = Alinhamento.Center });
            if (item != null) bloco.Children.Add(new TextBlock { Text = detalhe, FontSize = 12, HorizontalAlignment = Alinhamento.Center });
            var moldura = new Border { Child = bloco, CornerRadius = new CornerRadius(9), Padding = new Thickness(5),
                BorderThickness = new Thickness(2), BorderBrush = candidato == avatar ?
                    Tinta(255,136,75) : Brushes.Transparent };
            var botao = new Button { Content = moldura, Padding = new Thickness(0), Margin = new Thickness(4) };
            AutomationProperties.SetName(botao, avatar.Nome + " " + detalhe);
            botao.Click += (_, _) =>
            {
                if (baixando != null) return;
                if (item == null || previa.Tem(avatar)) Selecionar(avatar);
                else if (item.Disponivel) Baixar(avatar, item);
                else Status.Text = avatar.Nome + " estará disponível em breve.";
            };
            Miniaturas.Children.Add(botao);
            if (candidato == avatar) botao.Focus();
        }
    }

    void Paleta(Panel painel, Cor[] opcoes, bool cabelo, Pelagem? pelo = null)
    {
        foreach (var cor in opcoes)
        {
            var circulo = new Ellipse
            {
                Width = 25, Height = 25, Fill = Tinta(cor.R, cor.G, cor.B),
                StrokeThickness = 2
            };
            if (pelo != null)
            {
                var anel = pelo.Cor(cor.Id).tons[1];
                circulo.Stroke = Tinta((byte)anel[0], (byte)anel[1], (byte)anel[2]);
                circulo.StrokeThickness = 5;
            }
            var botao = new Button
            {
                Content = pelo == null ? circulo : new Border { Child = circulo, CornerRadius = new CornerRadius(18),
                    Padding = new Thickness(2), BorderThickness = new Thickness(2) }, Background = Brushes.Transparent, Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 8, 0)
            };
#if LINUX
            ToolTip.SetTip(botao, cor.Nome);
#else
            botao.ToolTip = cor.Nome;
#endif
            botao.Click += (_, _) =>
            {
                escolha = cabelo ? escolha with { CorCabelo = cor.Id } : escolha with { CorRoupa = cor.Id };
                Atualizar();
            };
            cores.Add(botao, (cor, cabelo));
            painel.Children.Add(botao);
        }
    }

    void Atualizar()
    {
        if (carregando || Corte.SelectedIndex < 0 || Jeito.SelectedIndex < 0 || (Nei && Roupa.SelectedIndex < 0)) return;
        previa.Personagem = candidato.Id;
        if (previa.Personagem != candidato.Id) return;
        if (previa.Animal != null) AtualizarPelo(previa.Animal.Pelagens[Corte.SelectedIndex]);
        else escolha = escolha with { Cabelo = Cortes.Keys.ElementAt(Corte.SelectedIndex),
            Roupa = Nei ? Figurino.RoupasNei.Keys.ElementAt(Roupa.SelectedIndex) : "trico",
            Barba = Nei && Barba.IsChecked == true, Bigode = Nei && Bigode.IsChecked == true };
        foreach (var (botao, opcao) in cores)
        {
            bool ativo = opcao.cor.Id == (opcao.cabelo ? escolha.CorCabelo : escolha.CorRoupa);
            if (candidato.Bicho && opcao.cabelo)
            {
                ((Border)botao.Content!).BorderBrush = ativo ? Brushes.White : Brushes.Transparent;
            }
            else ((Ellipse)botao.Content!).Stroke = ativo ? Brushes.White : Brushes.Transparent;
            AutomationProperties.SetName(botao, opcao.cor.Nome + (ativo ? ", selecionado" : ""));
        }
        previa.Aparencia = escolha;
        var estilo = Personalidade.Para(candidato.Id)[Jeito.SelectedIndex];
        rascunhos[candidato.Id] = (escolha, estilo.Nome);
        previa.Desenhar(new Cena("parada", 0, estilo.Jeito == null ? "neutral" : estilo.CaraDoPedido));
        Foto.InvalidateVisual();
        Corte.IsEnabled = candidato.Bicho || Nei || previa.TemFigurino;
        Status.Text = Corte.IsEnabled ? "" : "Figurino indisponível. Usando o corte original.";
    }

    Pelagem? paletaAtual;
    CancellationTokenSource? baixando;
    internal Personagens Pacotes { get => previa.Pacotes; set => previa.Pacotes = value; }

    void LimparCores()
    {
        foreach (var botao in CoresCabelo.Children.Cast<Button>()) cores.Remove(botao);
        CoresCabelo.Children.Clear();
    }

    void AtualizarPelo(Pelagem pelo)
    {
        if (paletaAtual == pelo) return;
        paletaAtual = pelo;
        escolha = escolha with { Cabelo = pelo.id, CorCabelo = pelo.Cor(escolha.CorCabelo).id };
        LimparCores();
        Paleta(CoresCabelo, pelo.cores.Select(c =>
        {
            var t = c.tons[0];
            return new Cor(c.id, c.nome, (byte)t[0], (byte)t[1], (byte)t[2]);
        }).ToArray(), true, pelo);
    }

    void Miniatura(Avatar avatar, StackPanel bloco, bool local)
    {
        var imagem = new Image { Width = 86, Height = 72 };
        if (local)
        {
            using var retrato = new Busto(previa.Caminho) { Pacotes = Pacotes, Personagem = avatar.Id, Aparencia = Ler(avatar).visual };
            if (retrato.Personagem != avatar.Id) return;
            retrato.Desenhar(new Cena("parada", 0, "neutral"));
            imagem.Source = retrato.Tela;
            if (!avatar.Bicho)
            {
                imagem.Width = 138;
                imagem.Height = 132;
                imagem.Margin = new Thickness(-26, -2, -26, -58);
            }
        }
        else
        {
            using var fluxo = typeof(Central).Assembly.GetManifestResourceStream($"miniaturas/{avatar.Id}.png");
            if (fluxo == null) return;
#if LINUX
            imagem.Source = new Avalonia.Media.Imaging.Bitmap(fluxo);
#else
            imagem.Source = System.Windows.Media.Imaging.BitmapFrame.Create(fluxo,
                System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
#endif
        }
        var recorte = new Border { Width = 86, Height = 72, ClipToBounds = true, Child = imagem };
#if !LINUX
        RenderOptions.SetBitmapScalingMode(recorte, BitmapScalingMode.HighQuality);
#endif
        bloco.Children.Add(recorte);
    }

    async void Baixar(Avatar avatar, Publicacao item)
    {
        using var controle = baixando = new CancellationTokenSource();
        void Mostrar(int valor)
        {
            if (controle != baixando) return;
            Barra.Value = valor;
            Porcentagem.Text = $"Baixando {avatar.Nome} · {valor}%";
            AutomationProperties.SetName(Barra, Porcentagem.Text);
        }
        void Ocupar(bool sim)
        {
            Trocar.IsEnabled = Confirmar.IsEnabled = Ajustes.IsEnabled = !sim;
            Visivel(Andamento, sim);
            Visivel(Instrucao, !sim);
            Visivel(ListaAvatares, !sim);
        }
        Ocupar(true);
        Status.Text = "";
        Mostrar(0);
        Interromper.Focus();
        try
        {
            await Pacotes.Baixar(item, new Progress<int>(Mostrar), controle.Token);
            if (!controle.IsCancellationRequested) Selecionar(avatar);
        }
        catch (OperationCanceledException) when (controle.IsCancellationRequested) { Status.Text = "Download cancelado."; }
        catch (Exception erro)
        {
            Status.Text = erro switch
            {
                System.Net.Http.HttpRequestException or OperationCanceledException or System.Net.Http.HttpIOException =>
                    "Sem conexão. Confira a internet e tente de novo.",
                System.IO.IOException e when (e.HResult & 65535) is 28 or 39 or 112 => "Sem espaço em disco.",
                System.IO.IOException or UnauthorizedAccessException => "Não consegui gravar o arquivo. Confira o espaço e as permissões.",
                _ => "Arquivo recusado. Tente baixar de novo."
            };
        }
        finally
        {
            baixando = null;
            Ocupar(false);
            Trocar.Focus();
        }
    }
}
