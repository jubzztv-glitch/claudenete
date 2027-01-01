using System.IO;
#if LINUX
using Avalonia.Controls;
using Avalonia.Platform.Storage;
#else
using System.Windows.Controls;
#endif

namespace Claudenete;

internal record PastaTrabalho(long Id, string Nome, string Caminho, bool Favorita)
{
    public const string SemVinculo = "Sem vínculo com projeto";
    public string Destaque => (Favorita ? "★ " : "") + Nome;
    /// <summary>Quantos registros da página aberta o projeto tem. Só para mostrar no seletor: não vai para o banco.</summary>
    public string Contagem { get; init; } = "";
    public string Local => Caminho == "" ? "" : "  ·  " + Caminho;
    public string Original => new DirectoryInfo(Caminho).Name;
    public override string ToString() => Destaque + Contagem + Local;
}

internal sealed partial class Caderno
{
    /// <summary>Excluir não serviria: a pasta voltaria sozinha na próxima abertura, e os registros ficariam sem dono.</summary>
    public HashSet<long> Ocultos() =>
        Ler("select substr(nome,8) from opcoes where nome like 'oculto/%' and valor=1", r => long.Parse(r.GetString(0))).ToHashSet();
    public void Ocultar(long projeto, bool sim) => Opcao("oculto/" + projeto, sim ? 1 : 0);
}

/// <summary>O projeto na Central: o seletor com o lápis, o apelido, o cadastro e os ocultos.</summary>
public partial class Central
{
    /// <summary>Um registro de projeto oculto precisa do projeto no seletor, senão salvar o mudaria de lugar.</summary>
    void IncluirOculto(List<PastaTrabalho> pastas, long id)
    {
        if (id > 0 && !pastas.Any(p => p.Id == id) && banco.Projetos().Find(p => p.Id == id) is { } oculto) pastas.Add(oculto);
    }

    /// <summary>Quem chama define <c>atualizarLista</c>, usada depois de mudar o apelido, e chama <c>contar</c> a cada atualização
    /// com os registros que já leu. <c>conta</c> diz quais deles entram no número de cada projeto.</summary>
    (ComboBox escolha, Action<List<Registro>> contar) CabecalhoProjeto(List<PastaTrabalho> pastas, bool bug, Action<long> escolher,
        (string um, string varios) unidade, Func<Registro, bool> conta)
    {
        var cabecalho = new DockPanel();
        var painel = new StackPanel();
        var acoes = new StackPanel();
        pagina.Children.Add(cabecalho);
        pagina.Children.Add(painel);
        Visivel(painel, false);
        DockPanel.SetDock(acoes, Dock.Right);
        cabecalho.Children.Add(acoes);
        var escolha = Seletor(cabecalho, pastas, projeto);
        bool renomeando = false;
        escolha.SelectionChanged += (_, _) =>
        {
            if (!renomeando && escolha.SelectedItem is PastaTrabalho selecionada) Tentar(() => escolher(selecionada.Id));
        };
        void Contar(List<Registro> itens)
        {
            var totais = itens.Where(conta).GroupBy(r => r.Projeto).ToDictionary(g => g.Key, g => g.Count());
            var contadas = pastas.Select(p => p with { Contagem = Quantos(p.Id < 0 ? totais.Values.Sum() : totais.GetValueOrDefault(p.Id)) }).ToArray();
            if (contadas.SequenceEqual(escolha.ItemsSource!.Cast<PastaTrabalho>())) return;
            // Trocar os itens avisa de uma seleção nova, e ninguém escolheu nada.
            bool antes = renomeando;
            renomeando = true;
            int indice = escolha.SelectedIndex;
            escolha.ItemsSource = contadas;
            escolha.SelectedIndex = indice;
            renomeando = antes;
        }
        string Quantos(int n) => n == 0 ? "" : $"  ·  {n} {(n == 1 ? unidade.um : unidade.varios)}";
        if (projeto <= 0) return (escolha, Contar);
        void Travar(bool sim)
        {
            renomeando = sim;
            foreach (var controle in pagina.Children.OfType<Panel>()) controle.IsEnabled = !sim || controle == painel;
            foreach (var campo in pagina.Children.OfType<TextBox>()) campo.IsEnabled = !sim;
        }
        Icone(acoes, false, () =>
        {
            Travar(true);
            EditorApelido(painel, pastas.Single(p => p.Id == projeto), Avisar, salvou =>
            {
                if (salvou)
                {
                    pastas.Clear();
                    pastas.AddRange(Escopos(true, bug));
                    IncluirOculto(pastas, projeto);
                    escolha.ItemsSource = pastas.ToArray();
                    escolha.SelectedIndex = pastas.FindIndex(p => p.Id == projeto);
                }
                Travar(false);
                if (salvou) atualizarLista?.Invoke();
            });
        }, "Editar apelido do projeto");
        return (escolha, Contar);
    }

    /// <summary>Um agente grava no projeto da pasta dele. Com outro projeto escolhido aqui, a lista vazia parecia registro perdido.</summary>
    void SemResultado(StackPanel lista, string vazio, List<Registro> outros, Action? verTodos)
    {
        if (outros.Count == 0)
        {
            lista.Children.Add(Rotulo(vazio));
            return;
        }
        var projetos = banco.Projetos();
        string Nome(long id) => id == 0 ? PastaTrabalho.SemVinculo : projetos.Find(p => p.Id == id)?.Nome ?? "outro projeto";
        var donos = outros.Select(r => r.Projeto).Distinct().ToList();
        lista.Children.Add(Rotulo($"Nenhum resultado em {Nome(projeto)}, mas há {outros.Count} em {(donos.Count == 1 ? Nome(donos[0]) : "outros projetos")}."));
        if (verTodos != null) Botao(Linha(lista), "Ver todos os projetos", verTodos);
    }

    void SemResultado(StackPanel lista, bool lixo, List<Registro> outros) =>
        SemResultado(lista, lixo ? "Lixeira vazia" : "Nenhum resultado. Crie um registro ou ajuste os filtros.", outros, lixo ? null : () =>
        {
            var busca = pagina.Children.OfType<TextBox>().First().Text;
            Selecionar(-1);
            pagina.Children.OfType<TextBox>().First().Text = busca;
        });

    void EditorApelido(StackPanel painel, PastaTrabalho alvo, Action<string> avisar, Action<bool> terminar)
    {
        painel.Children.Clear();
        Visivel(painel, true);
        var apelido = Campo(painel, "Apelido do projeto", Limites.Apelido, alvo.Nome);
        painel.Children.Add(Rotulo("Deixe em branco para usar o nome da pasta. A pasta não será renomeada.", 13));
        var comandos = Linha(painel);
        void Fechar(bool salvou)
        {
            concluir = null;
            painel.Children.Clear();
            Visivel(painel, false);
            terminar(salvou);
        }
        concluir = () =>
        {
            if (apelido.Text == alvo.Nome) return true;
            avisar("Salve ou cancele o apelido antes de sair.");
            return false;
        };
        Botao(comandos, "Salvar apelido", () =>
        {
            try { banco.Alterar(alvo with { Nome = string.IsNullOrWhiteSpace(apelido.Text) ? alvo.Original : apelido.Text.Trim() }); }
            catch (Exception e) { avisar("Não foi possível concluir. " + e.Message); return; }
            Fechar(true);
        }, true);
        Botao(comandos, "Cancelar", () => Fechar(false));
        apelido.Focus();
        apelido.SelectAll();
    }

    void ListarOcultos()
    {
        var ids = banco.Ocultos();
        var ocultos = banco.Projetos().Where(p => ids.Contains(p.Id)).ToList();
        if (ocultos.Count == 0) return;
        pagina.Children.Add(Rotulo("Projetos ocultos", 16, true));
        foreach (var p in ocultos)
        {
            var linha = new DockPanel();
            pagina.Children.Add(linha);
            var acoes = new StackPanel();
            DockPanel.SetDock(acoes, Dock.Right);
            linha.Children.Add(acoes);
            Botao(acoes, "Mostrar na lista", () => { banco.Ocultar(p.Id, false); Selecionar(p.Id); });
            var nome = Rotulo(p.ToString());
            nome.Margin = new(0, 10, 12, 0);
            linha.Children.Add(nome);
        }
    }

    void Configurar(PastaTrabalho? p)
    {
        Limpar();
        Botao(Linha(pagina), "‹ Voltar", Lista);
        var nome = p == null ? null : Campo(pagina, "Apelido do projeto", Limites.Apelido, p.Nome);
        var pasta = Campo(pagina, "Pasta do projeto", 0, p?.Caminho ?? "");
        pasta.MaxLength = OperatingSystem.IsWindows() ? 32767 : 4095;
        var linha = Linha(pagina);
        Botao(linha, "Escolher pasta", async () =>
        {
            try
            {
#if LINUX
                var pastas = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple=false });
                var caminho = pastas.FirstOrDefault()?.TryGetLocalPath();
#else
                await System.Threading.Tasks.Task.Yield();
                var dialogo = new Microsoft.Win32.OpenFolderDialog();
                var caminho = dialogo.ShowDialog(this) == true ? dialogo.FolderName : null;
#endif
                if (caminho == null) return;
                pasta.Text = caminho;
            }
            catch (Exception e) { avisoDados.Text = e.Message; }
        });
        var fav = ChaveUI(linha, "Favorito", p?.Favorita ?? false);
        Botao(linha, "Salvar projeto", () =>
        {
            var caminho = (pasta.Text ?? "").Trim();
            if (!Path.IsPathFullyQualified(caminho)) throw new ArgumentException("Escolha uma pasta local.");
            long id = p?.Id ?? banco.Adicionar(caminho);
            if (p != null)
                banco.Alterar(new(id, string.IsNullOrWhiteSpace(nome?.Text) ? new DirectoryInfo(caminho).Name : nome.Text, caminho, fav.IsChecked == true));
            else if (fav.IsChecked == true)
                banco.Alterar(banco.Projetos().Single(x => x.Id == id) with { Favorita = true });
            banco.Ocultar(id, false);
            Configurar(banco.Projetos().Single(x => x.Id == id));
            projeto = id;
            banco.Opcao("ultimo/" + bugs, id);
            avisoDados.Text = "Projeto salvo.";
        }, true);
        if (p == null) ListarOcultos();
        else
        {
            Botao(linha, "Ocultar da lista", () =>
            {
                banco.Ocultar(p.Id, true);
                Selecionar(-1);
                avisoDados.Text = $"{p.Nome} saiu da lista. Para trazer de volta, clique em + Projeto.";
            });
            pagina.Children.Add(Rotulo("Ocultar não apaga nada: os registros continuam em Todos os projetos, e os lembretes continuam avisando.", 13));
        }
#if !LINUX
        if (p == null) return;
        Botao(Linha(pagina), "Permissões globais", () => Abrir(false, Agentes));
        pagina.Children.Add(Rotulo("Teste de registro real neste projeto", 16, true));
        var agente = Caixa(pagina, Caderno.Agentes);
        var painel = new StackPanel();
        pagina.Children.Add(painel);
        void Permissoes()
        {
            painel.Children.Clear();
            var origem = (string)agente.SelectedItem!;
            foreach (var bug in new[] { true, false })
            {
                Botao(Linha(painel), bug ? "Testar criação de bug" : "Testar criação de anotação", async () =>
                {
                    var pedido = new Pedido(origem, p.Caminho, bug, "Teste de " + origem, "Exemplo criado pelo teste da Central. Pode ser excluído após o teste.", Guid.NewGuid().ToString());
                    using var vida = new CancellationTokenSource();
                    void CancelarTeste(object? remetente, EventArgs e) => vida.Cancel();
                    Closed += CancelarTeste;
                    try
                    {
                        var fila = FilaAprovacoes;
                        bool aprovado = false;
                        if (fila != null && banco.Acesso(pedido) == Permissao.Perguntar)
                        {
                            aprovado = await fila.Pedir(pedido.ComProjeto(p), vida.Token);
                            if (vida.IsCancellationRequested) return;
                            if (!aprovado) throw new OperationCanceledException();
                        }
                        long id = banco.Solicitar(pedido, (projetoAtual, dados) => fila == null
                            ? PedidoLocal.Confirmar(projetoAtual, dados)
                            : aprovado && projetoAtual.Id == p.Id);
                        Avisar($"Teste salvo como #{id}.");
                    }
                    catch (OperationCanceledException) { Avisar("Você recusou. Nada foi salvo."); }
                    catch (UnauthorizedAccessException) { Avisar("Gravação bloqueada. Nada foi salvo."); }
                    catch (Exception erro) { Avisar("Não foi possível concluir. " + erro.Message); }
                    finally { Closed -= CancelarTeste; }
                });
            }
        }
        Permissoes();
        agente.SelectionChanged += (_, _) => Tentar(Permissoes);
#else
        if (p == null) { pagina.Children.Add(Rotulo("Salve a pasta para liberar a configuração dos agentes.")); return; }
        pagina.Children.Add(Rotulo("Permissões dos agentes", 19, true));
        pagina.Children.Add(Rotulo("Valem para a pasta salva. Mudar a pasta desativa as permissões. As chaves são salvas imediatamente.", 13));
        var agente = Caixa(pagina, Caderno.Agentes);
        var painel = new StackPanel();
        pagina.Children.Add(painel);
        void Permissoes()
        {
            painel.Children.Clear();
            var origem = (string)agente.SelectedItem!;
            foreach (var bug in new[] { true, false })
            {
                var modo = banco.Acesso(p.Id, bug, origem);
                var botoes = Linha(painel);
                var permitir = ChaveUI(botoes, bug ? "Permitir criar bugs" : "Permitir criar anotações", modo != Permissao.Bloquear);
                var perguntar = ChaveUI(botoes, "Sempre perguntar antes de salvar", modo != Permissao.Permitir);
                perguntar.IsEnabled = permitir.IsChecked == true;
                var resumo = Rotulo("", 13, true);
                painel.Children.Add(resumo);
                void Explicar(Permissao valor) => resumo.Text = valor switch
                {
                    Permissao.Bloquear => "Bloqueado. Nenhum pedido será salvo.",
                    Permissao.Perguntar => "A Claudenete vai pedir sua confirmação a cada novo registro.",
                    _ => "Automático. O agente pode salvar sem perguntar."
                };
                Explicar(modo);
                void Salvar()
                {
                    if (permitir.IsChecked != true) perguntar.IsChecked = true;
                    perguntar.IsEnabled = permitir.IsChecked == true;
                    var valor = permitir.IsChecked != true ? Permissao.Bloquear : perguntar.IsChecked == true ? Permissao.Perguntar : Permissao.Permitir;
                    if (!Tentar(() => banco.Acesso(p.Id, bug, origem, valor))) { Permissoes(); return; }
                    Explicar(valor);
                }
                permitir.Click += (_, _) => Salvar();
                perguntar.Click += (_, _) => Salvar();
            }
        }
        Permissoes();
        agente.SelectionChanged += (_, _) => Tentar(Permissoes);
#endif
    }
}
