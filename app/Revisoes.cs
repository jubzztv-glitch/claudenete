using System.Text.Json;
#if LINUX
using Avalonia.Controls;
#else
using System.Windows.Controls;
#endif

namespace Claudenete;

internal sealed partial class Caderno
{
    public const string Automatica = "Gravação automática";
    static readonly TimeSpan Janela = TimeSpan.FromMinutes(10);

    /// <summary>Guarda a revisão. Cada pausa na digitação grava, então de gravações automáticas seguidas fica só a última de cada 10 minutos.</summary>
    void Anotar(Registro item, string acao)
    {
        Executar("insert into historico values($0,$1,$2,$3)", item.Id, item.Revisao, JsonSerializer.Serialize(item), acao);
        if (acao != Automatica) return;
        var anterior = Ler("select dados from historico where id=$0 and revisao=$1 and acao=$2",
            r => JsonSerializer.Deserialize<Registro>(r.GetString(0))!, item.Id, item.Revisao - 1, Automatica).SingleOrDefault();
        if (anterior != null && anterior.Alterado.Ticks / Janela.Ticks == item.Alterado.Ticks / Janela.Ticks)
            Executar("delete from historico where id=$0 and revisao=$1", anterior.Id, anterior.Revisao);
    }
}

public partial class Central
{
    void Historico(Registro r)
    {
        Limpar();
        Botao(Linha(pagina), "‹ Voltar", () => Editar(r));
        pagina.Children.Add(Rotulo("Registros relacionados", 18, true));
        var ids = banco.Relacionados(r.Id);
        var opcoes = banco.Itens().Where(i => !i.Excluido && i.Bug != r.Bug).ToArray();
        foreach (var item in opcoes.Where(i => ids.Contains(i.Id)))
            Botao(Linha(pagina), $"#{item.Id}  {item.Titulo}", () => Editar(item));
#if !LINUX
        foreach (var lembrete in ids.Select(banco.Atual).OfType<Registro>().Where(i => i.Agenda?.Categoria == Categoria.Lembrete))
            Botao(Linha(pagina), "Lembrete · " + lembrete.Titulo, () =>
            {
                Abrir(false, Lembretes, lembrete.Projeto);
                EditarLembrete(lembrete);
            });
#endif
        var outros = opcoes.Where(i => !ids.Contains(i.Id)).ToArray();
        if (outros.Length > 0)
        {
            var c = Caixa(pagina, outros.Select(i => $"#{i.Id}   {i.Titulo}").ToArray());
            Botao(Linha(pagina), "Vincular", () => { banco.Vincular(r.Id, outros[c.SelectedIndex].Id); Historico(r); });
        }
        pagina.Children.Add(Rotulo("Histórico de alterações", 18, true));
        foreach (var v in banco.Historico(r.Id))
        {
            var item = v.Item;
            pagina.Children.Add(Rotulo($"{item.Alterado.ToLocalTime():g}  ·  {v.Acao}  ·  Revisão {item.Revisao}", 14, true));
            pagina.Children.Add(Rotulo(item.Markdown.Trim()));
            if (item.Revisao != r.Revisao) Botao(Linha(pagina), "Recuperar esta revisão", () =>
                Editar(banco.Salvar(item with { Revisao = r.Revisao, Excluido = false }, "Recuperação da revisão " + item.Revisao)));
        }
    }
}
