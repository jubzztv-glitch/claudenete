using Avalonia.Controls;

namespace Claudenete;

public partial class App
{
    record Recado(string Sessao, Momento Momento, string Texto, string Conversa);
    readonly List<Recado> recados = [];
    Action? voltar;
    DateTime ultimoUso = DateTime.UtcNow;

    void Aparecer()
    {
        if (personagem.AVista || !config.AparecerNoAviso || config.SilenciarEmJogo && Janelas.JogoNaFrente()) return;
        voltar = personagem.IsVisible ? () => personagem.WindowState = WindowState.Minimized : personagem.Hide;
        // Restaurar diretamente a janela minimizada pode tomar o teclado do terminal.
        personagem.Hide();
        personagem.WindowState = WindowState.Normal;
        Janelas.SemTomarFoco(personagem, personagem.Show);
    }

    void DarRecado(Momento momento, string conversa)
    {
        var sessao = humor.UltimaQueChamou;
        recados.RemoveAll(r => r.Sessao == sessao);
        var texto = jeito.Frase(momento);
        if (!personagem.AVista || voltar == null && !config.MinimizarSozinha && recados.Count == 0)
        {
            balao.Dizer(texto, personagem, conversa);
            return;
        }
        recados.Add(new(sessao, momento, texto, conversa));
        MostrarRecado();
    }

    void MostrarRecado()
    {
        if (recados.Count == 0) { balao.Desfixar(); return; }
        var r = recados[^1];
        var nome = recados.Count == 1 ? r.Conversa : $"{r.Conversa} (mais {recados.Count - 1})";
        balao.Dizer(r.Texto, personagem, nome, () => personagem.IrParaConversa(r.Sessao), () => Visto(r.Sessao));
    }

    void Visto(string sessao)
    {
        if (recados.RemoveAll(r => r.Sessao == sessao) > 0) MostrarRecado();
    }

    void ConferirPresenca(DateTime agora)
    {
        if (!personagem.AVista) voltar = null;
        if (recados.Count > 0)
        {
            var abertas = humor.Abertas();
            bool Respondido(Recado r) => abertas.Find(a => a.Sessao == r.Sessao)?.Momento is { } m &&
                (m is Momento.Pedido or Momento.Trabalhando || r.Momento == Momento.Esperando && m == Momento.Ociosa);
            if (recados.RemoveAll(r => !personagem.AVista || Respondido(r)) > 0 || !balao.IsVisible) MostrarRecado();
        }
        if (!personagem.AVista || personagem.EmUso || balao.IsVisible || convite != null)
        {
            ultimoUso = agora;
            return;
        }
        if (voltar is { } recolher)
        {
            voltar = null;
            recolher();
        }
        else if (!config.MinimizarSozinha) ultimoUso = agora;
        else if (agora - ultimoUso >= TimeSpan.FromSeconds(15)) personagem.WindowState = WindowState.Minimized;
    }
}
