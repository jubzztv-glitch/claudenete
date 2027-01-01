using System.IO;
#if LINUX
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
#endif

namespace Claudenete;

public partial class OpcoesAgentes : UserControl
{
    internal event Func<bool>? Alterado;
    /// <summary>De onde vem cada ligação. Os testes trocam por uma pasta de mentira.</summary>
    internal Func<string, Ligacao> Ligar { get; set; } = Ligacao.De;

    public OpcoesAgentes()
    {
        InitializeComponent();
#if LINUX
        AddHandler(Button.ClickEvent, Salvar);
#else
        IsVisibleChanged += (_, _) => { if (IsVisible) MostrarLigacoes(); }; // a pessoa pode ter instalado um agente com a Central aberta
#endif
    }

    void Salvar(object? sender, RoutedEventArgs e)
    {
#if LINUX
        if (e.Source is CheckBox) Erro.IsVisible = Alterado?.Invoke() == false;
#else
        Erro.Visibility = Alterado?.Invoke() == false ? Visibility.Visible : Visibility.Collapsed;
#endif
    }

    internal void MostrarLigacoes()
    {
        Ligacoes.Children.Clear();
        foreach (var agente in Ligacao.Quais)
        {
            var ligacao = Ligar(agente);
            var ligada = ligacao.Ligada;
            var botao = new Button { Content = ligada ? "Desconectar" : "Conectar", MinWidth = 110, IsEnabled = ligacao.Existe };
            AutomationProperties.SetName(botao, $"{botao.Content} {agente}");
            botao.Click += (_, _) => Trocar(agente, ligacao, ligada);
            DockPanel.SetDock(botao, Dock.Right);
            var estado = ligada ? "conectado" : ligacao.Existe ? "não conectado" : "não encontrado neste computador";
            Ligacoes.Children.Add(new DockPanel
            {
                Margin = new(0, 6, 0, 0),
                Children = { botao, new TextBlock { Text = $"{agente} · {estado}", VerticalAlignment = VerticalAlignment.Center } },
            });
        }
    }

    void Trocar(string agente, Ligacao ligacao, bool ligada)
    {
        string titulo, aviso;
        try
        {
            if (ligada) ligacao.Desligar(); else ligacao.Ligar();
            // Eles só leem a ligação ao abrir a conversa: numa que já estava aberta, nada acontece e parece defeito.
            (titulo, aviso) = ligada ? ($"{agente} desconectado", "As conversas já abertas podem continuar avisando até serem reabertas.")
                : agente == Evento.Codex ? ("Falta um passo no Codex", "Abra Configurações > Hooks (ou digite /hooks no terminal), confira os da Claudenete e aprove. Depois, comece uma conversa nova: as que já estão abertas podem não funcionar.")
                : ($"Agora comece uma conversa nova no {agente}", "As que já estão abertas não vão funcionar: o avatar não reage a elas, e elas não sabem registrar na Central.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            (titulo, aviso) = ($"Não consegui mudar a ligação do {agente}", e.Message);
        }
        MostrarLigacoes();
#if LINUX
        (TituloDaLigacao.Text, AvisoDaLigacao.Text, CaixaDoAviso.IsVisible) = (titulo, aviso, true);
#else
        (TituloDaLigacao.Text, AvisoDaLigacao.Text, CaixaDoAviso.Visibility) = (titulo, aviso, Visibility.Visible);
#endif
    }
}
