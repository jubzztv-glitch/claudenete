# Claudenete · diagnóstico e plano de evolução

## Andamento da beta 1.5.0 no Windows

- [x] Central com barra de título integrada, controles de janela, redimensionamento, maximização e recuperação do último tamanho dentro da área útil. O recorte e a linha iluminada compartilham a mesma curva. Visual validado pelo usuário.
- [x] Aba Personagem com prévia proporcional, campos limitados e conjunto centralizado. Testes locais em 790 × 520, 1040 × 660 e maximizada. Ainda conferir outras escalas e monitores.
- [x] Correção de desligamento do Linux incorporada do PR #4 em `93d1da7`. Falta validar em uma sessão Linux real.
- [x] Catálogo interno com a Claudenete e perfis por ID. Som e volume podem variar por pasta de projeto. A fila conserva a pasta de origem do aviso.
- [x] Preferências no Windows com prévia animada do visual aplicado, sons do personagem, volume e controles gerais. A prévia do Toc-toc acompanha a batida. Inicialização e modo jogo continuam globais.

### Preferências por projeto

**Todos os projetos** define o som e o volume padrão do personagem. Selecionar uma pasta mostra o ajuste daquela pasta ou, na ausência dele, o padrão. Alterar som ou volume personaliza o par para aquele projeto. **Usar padrão** remove a personalização. A lista reúne as pastas do histórico do Claude, as lembradas e as configuradas. O botão de pasta permite escolher outro diretório local.

O app usa a pasta da conversa, mesmo quando outra pasta está selecionada na Central. A aparência e a personalidade pertencem ao personagem ativo. A configuração v2 preserva os valores anteriores da Claudenete e guarda uma cópia da gravação anterior em `config.json.bak`. Os testes `testes/perfis.cs` e `testes/figurino.cs` cobrem a migração, a fila e os controles.

### Bugs e Anotações na beta local

- [x] Cadastro de projetos independente do histórico, favoritos e troca da pasta sem mudar o ID. A Central usa a lista do Claude e as pastas lembradas como sugestões iniciais.
- [x] Bugs por projeto, notas globais ou por projeto, busca, filtros, comentários nos bugs, revisões, vínculos, edição rápida e exportação. A exclusão exige confirmação e remove o registro, o histórico e os vínculos do banco ativo. A lixeira antiga aparece somente para tipos com itens anteriormente descartados, sem expiração. Backups e exportações anteriores permanecem intactos. A prévia Markdown básica reconhece títulos, listas com hífen e blocos de código.
- [x] SQLite em `Config.Pasta/dados/claudenete.db`, cópias locais em `backups`. O backup diário guarda a primeira captura disponível do dia com registros. Há sete cópias diárias, além das manuais e anteriores à restauração. O banco, as exportações e as cópias contêm texto legível.
- [x] No Windows, a aba **Agentes** controla todos os projetos cadastrados, inclusive os futuros. A chave geral exige nova ativação após a prévia. Permissões por pasta antigas não concedem acesso. Renomear ou trocar a pasta mantém o ID do projeto. A restauração pela Central desliga a integração.
- [x] A CLI aceita criação e edição de título e texto por Claude, Codex e Copilot. A pasta de trabalho precisa corresponder à raiz cadastrada. A autoria é declarada pelo cliente, sem autenticação. Nenhuma permissão impede processos com acesso direto aos arquivos da conta. A exclusão é manual. Consulte a [sintaxe dos comandos](plugin/claudenete/skills/registrar/SKILL.md).
- [x] Execute `dotnet run --project testes/Trabalho` no Windows. Usa dados temporários, janelas WPF e um canal de teste.
- [ ] Validar em sessão real do Claude Code e testar os clientes Codex e Copilot. A interface Linux continua sem as novas abas e sem CLI de registro.

### Revisão de 01/01/2027

- [x] Este repositório passou a ser a origem do app. Para lançar, rode `plugin/empacotar.py` e depois `plugin/lancar.py`.
- [x] Dez correções com teste em `testes/Trabalho/Revisao.cs`: mensagens que sumiam, conta de ritos por projeto, autoria das edições, apelido na lateral, título da página, calendário e dias de trabalho.
- [x] Sair pela bandeja com um bug pela metade abre a Central com o aviso. Repetir em até 30 segundos descarta o rascunho.
- [x] A skill `saude` traz as regras do código e a trava de tamanho e de dados gravados. As skills de Blender ficam em `.claude/skills`.
- [x] Segunda rodada: nove correções, com teste em `testes/Trabalho/SegundaRevisao.cs` para as sete do código do Windows. O som de fim e de erro volta a tocar em silêncio, o aviso atrasado abre a data dele, mudar o texto de um rito preserva o adiamento e uma gravação que falha não prende mais a página.
- [x] As gravações automáticas seguidas viram uma revisão a cada 10 minutos. Atividades novas entram sozinhas no rascunho da Daily e do Fechamento, e as removidas não voltam. Abrir só para olhar não cria rascunho.
- [ ] Conferir no Linux: desligar o computador e usar Sair com um bug pela metade na Central. Só foi compilado.
- [x] Versão 1.5.0 do Windows empacotada com `plugin/empacotar.py`. A 1.5.0 do Linux saiu no mesmo dia, com `plugin/empacotar_linux.py`.

### Próximas sessões

- [x] Lápis **Editar apelido do projeto** ao lado do seletor em Bugs, Anotações, Lembretes, Ritos e Preferências. Aparece com um projeto específico selecionado, e o apelido salvo vale em todas as abas sem renomear a pasta.
- [x] Painéis de baixo da Central recolhíveis por **Recolher painéis**. A escolha fica salva. Nas laterais, com a janela larga, eles continuam sempre à vista.
- [x] Salvar um lembrete de uma vez só com data passada avisa antes, e o segundo clique salva assim mesmo.
- [x] **Ocultar da lista**, em Projeto e agentes, tira o projeto dos seletores e dos atalhos sem apagar registros. **+ Projeto** lista os ocultos e traz de volta.
- [x] Interruptores no lugar das caixinhas brancas em toda a Central do Windows. Falta conferir a do Linux.

- [x] No Windows, a pasta de projetos e a Central aberta pela engrenagem priorizam a direita do avatar. Quando falta espaço, tentam a esquerda. Se nenhum lado comporta a janela, usam o lado mais livre dentro da área útil.
- [x] Central no Windows com contorno azul ao passar o mouse. Com pelo menos 1360 unidades do WPF após a navegação, os painéis ficam nas laterais. Abaixo disso, ficam lado a lado no rodapé. O tamanho mínimo de 1009 × 777 respeita a área útil do monitor. O redimensionamento mantém a aba, busca e edição rápida.
  - À esquerda ficam o resumo, os bugs por status e os atalhos para favoritos, projetos com registros recentes e anotações fixadas.
  - À direita aparece a mesma animação do personagem ativo, com nome e visual aplicados, resumo e atividade recente. A escolha acompanha o avatar do usuário, hoje disponível apenas como Claudenete.
- [x] Usuário validou as laterais e o posicionamento em dois monitores.
- [x] Atalhos nas laterais para Lembretes e Ritos. Ambos filtram por projeto. A origem fica só em Lembretes.
- [ ] Reservar a criação da Kyra, do Claudenei e dos dois personagens a definir para a sessão de Blender. Manter o rabo de cavalo e o suéter padrão no plano da Claudenete.
- [ ] Avaliar em etapas posteriores os avisos do PR #3. Manter Bugs e Anotações com seleção de projeto dentro da aba.

### Lembretes e Ritos na beta local do Windows

- [x] A versão 3 do banco impede dois registros novos do mesmo rito e data. Na primeira abertura, a atualização guarda uma cópia em backups (antes-dos-ritos para v2 e antes-da-agenda para v1). A Central restaura v1, v2 ou v3. Builds anteriores precisam de uma cópia compatível. Resumos antigos continuam no histórico.
- [x] **Lembretes** permite criar, editar, concluir, adiar e excluir. Há ocorrência única ou repetição diária, semanal e mensal no horário local. Em meses curtos, o dia se ajusta ao fim do mês e retorna ao original no próximo mês possível. Concluir pula ocorrências já vencidas.
- [x] A Claudenete aberta verifica a fila ao iniciar e a cada 10 segundos. Silêncio, modo jogo configurado e conversas aguardando resposta deixam o aviso pendente. O próximo aviso mostra a contagem. A reserva no banco expira em dois minutos caso o app seja interrompido.
- [x] **Ritos** traz Daily, almoço e fechamento com avisos inicialmente desligados. Cada card permite configurar ou ocultar. Os compromissos de apenas aviso dispensam histórico. Para os demais, cada seta avança ou volta uma ocorrência daquele rito. O calendário destaca registros salvos. A Daily traz as atividades do último dia de trabalho até a véspera, com o que foi feito nos dias de folga, e o fechamento traz as do próprio dia.
- [x] **Novo rito** permite escolher apenas aviso, Daily, fechamento, reunião ou perguntas personalizadas (uma por linha). Lembretes e ritos têm intervalo em dias, semanas ou meses, data inicial e fim opcional. A cada duas semanas mantém a sequência da semana inicial. A cada 15 dias conta dias corridos. Dias de trabalho segue a preferência global, inicialmente de segunda a sexta, sem calendário de feriados. Agendamentos já existentes conservam a frequência anterior.
- [x] A Daily global agrupa atividades dos projetos, guarda cópias dos textos e salva o rascunho automaticamente. O filtro por projeto seleciona atividades para visualizar e copiar. Respostas gerais são compartilhadas. Após concluir, use **Reabrir** para alterar. No histórico, proteja registros, consulte por mês, pesquise, copie ou exclua. **Exportar** oferece PDF, Markdown, CSV e JSON por rito, pasta e período inclusivo.
- [x] Em **Preferências → Dias de trabalho · Dados e armazenamento**, configure a semana e a retenção. Por padrão, tudo fica guardado. Os prazos opcionais são 30, 60 e 90 dias, 6 meses e 1 ano. Com a Claudenete aberta, a manutenção semanal remove apenas atividades e registros de ritos vencidos e desprotegidos. A limpeza manual exibe uma estimativa de conteúdo e requer confirmação. A cópia JSON opcional fica em exportacoes. Backups e exportações anteriores continuam no disco.
- [x] Lembretes e ritos personalizados aceitam 25 caracteres no título e 100 na descrição. Registros antigos maiores continuam legíveis. Lembretes têm toque próprio, Ritos usa o som da Daily e o sino permanece nas aprovações. Os cards acompanham o avatar. O X dispensa a ocorrência sem excluir o registro. Os botões − e + ajustam o adiamento em passos de cinco minutos.
- [x] **Agentes → Ritos → Criar** permite registro de atividades por agentes habilitados. Com o app aberto e o Claude autorizado, o hook do plugin pede uma atividade por tarefa relevante concluída. Esse fluxo depende do agente e pode consumir tokens. O app não envia o histórico a uma API de IA. Codex e Copilot podem usar a CLI, sem hook automático nesta versão.
- [x] Todas as permissões ficam na aba Agentes. A criação e a edição dos lembretes e a edição rápida de anotações oferecem **Criar bug**. Ao salvar o bug, ele fica vinculado ao registro original. Por padrão, edição só de itens próprios. A opção de outros autores inclui itens manuais do projeto atual. A CLI pode editar atividades e agendar ritos personalizados na pasta atual. Ritos personalizados exigem a permissão correspondente em Ritos e Lembretes. Os três horários globais são manuais.
- [x] **Agentes → Testar sino** simula solicitações. **Projeto e agentes** testa criações reais. A aprovação vale para uma operação e o app revalida as permissões antes de salvar. Com o avatar fechado, a CLI usa um diálogo local.
- [ ] Validar avisos em suspensão e modo jogo reais, conferir o som e acompanhar uma tarefa do início ao fim com o plugin atualizado.

As seções abaixo registram o diagnóstico original e propostas futuras. O andamento acima prevalece.

## Diagnóstico original

**Primeira decisão recomendada** — Manter o Blender na produção das animações e o reprodutor atual no aplicativo. O primeiro resultado útil é alternar entre Claudenete e Kyra sem substituir arquivos, perder uma conversa ou reiniciar o app. A Kyra vetorial serve para provar essa troca enquanto a versão 3D é preparada.

Este documento propõe **um avatar ativo por vez**, com preferências individuais. Vários avatares simultâneos exigiriam definir quem representa cada sessão, recebe avisos e influencia o chat. Uso **Claudenei** como nome provisório e um identificador independente da grafia exibida.

### Base da análise

Leitura estática da cópia local `440a399` (1.4.0), comparação da lista de mudanças com a [main consultada no GitHub, 1.4.3](https://github.com/jubzztv-glitch/claudenete/commit/80a4d17774b0f5f95fce12429c325bf86043a5dc) e leitura do [diff do PR #1, Kyra](https://github.com/jubzztv-glitch/claudenete/pull/1/files) em `7709c1b`. A referência local `origin/main` estava em `b5fb4b8`. Antes de implementar, reconciliar o histórico local com a versão publicada e revisar especialmente as mudanças em sessões, humor e janelas Linux. Nenhuma branch foi atualizada.

O ZIP gerado não estava na cópia local. Não houve compilação, renderização, execução dos scripts do PR ou testes de interface. Os critérios abaixo são verificações para as próximas sessões. Caminhos e símbolos se referem à cópia analisada, salvo indicação de PR.

## 1. Onde o código já ajuda e onde precisa mudar

| Área | O que existe | Consequência prática |
|---|---|---|
| Windows e Linux | WPF em `app/` e Avalonia em `linux/`. [O projeto Linux](linux/Claudenete.csproj) inclui arquivos de `app/` explicitamente. | Manter as duas interfaces. Compartilhar catálogo, regras e validação. Ao criar um arquivo comum, incluí-lo nos dois builds. |
| Estado | [Humor](app/Humor.cs) e [Sessao](app/Sessao.cs) tratam o trabalho. As janelas `Personagem` traduzem o momento em uma cara. | Trocar o visual deve preservar o momento, as sessões, o balão e o destino de cada clique. |
| Movimento | [Atuacao](app/Atuacao.cs) recebe tempo e aceita sorteio controlado. Decide ações a partir de nomes como `think` e `concentrada`. | Renomear uma expressão pode fazer o personagem parar de digitar. Separar intenção e expressão antes de criar comportamentos próprios. |
| Desenho | [Palco](app/Palco.cs) já aceita caminho. [Busto](app/Busto.cs) lê quadros do ZIP e combina rosto, objetos à frente e boca. | A base suporta desenhos diferentes. Falta validar o pacote, selecionar e substituí-lo em execução. |
| Preferências | [Config](app/Config.cs) salva um nome de personalidade global, som, posição e pastas em JSON. Falhas de gravação são silenciosas. | Versionar preferências e informar falhas. Dados de trabalho precisam de persistência separada. |
| Entrega | [Windows](app/Claudenete.csproj), Linux e os dois scripts `plugin/empacotar*.py` exigem um único `busto.zip`. | Mudar só o menu deixaria as outras opções fora da instalação. Testar também a atualização do app. |

**Fronteira sugerida** — O estado da conversa fornece “trabalhando”. A personalidade escolhe o tom e a expressão. A atuação decide quando digitar ou fazer uma pausa. O avatar resolve qual sequência desenhar. Assim a mesma pausa pode mostrar uma caneca ou um potinho. Preservar a API atual por meio de um mapeamento inicial e migrar os testes antes de remover nomes antigos.

## 2. Catálogo e troca segura

Começar com uma pasta por personagem, contendo `avatar.json` e `busto.zip`. O JSON descreve o pacote. As fichas `sequencia.json` continuam sendo a fonte das medidas e deslocamentos. Exemplo proposto para a primeira versão da Kyra, ainda sem personalidade selecionável ou fala habilitada.

```json
{
  "formato": 1,
  "id": "kyra",
  "nome": "Kyra",
  "busto": "busto.zip",
  "perfilAnimacao": "classico-v1",
  "personalidades": [],
  "fala": false,
  "aparencia": { "acessorio": ["coleira-original"] }
}
```

- **Compatibilidade.** Se só existir o ZIP ao lado do executável, registrá-lo como Claudenete. Manter uma Claudenete funcional na instalação base. Pacotes opcionais ficam em dados locais do usuário, fora da pasta substituída pelo instalador. Rejeitar IDs duplicados e caminhos que saiam da pasta. Aceitar apenas dados, sem executar scripts fornecidos pelo pacote.
- **Validação.** Conferir formato, dimensões máximas, retângulo facial, taxa e contagens do perfil, tamanhos descompactados e limites antes de alocar memória. Conferir comprimentos de `sobe`, `anda` e `caras`, entradas `liso_XX`, `tapado_XX`, caras referenciadas, piscadas e bocas habilitadas. Hoje o gerador compara medidas, mas o leitor abre sequências sob demanda. Um defeito pode aparecer só no primeiro café.
- **Troca.** Validar arquivos fora da interface. Criar o bitmap na thread gráfica e desenhar um quadro de prova antes de confirmar. Preferir manter o mesmo `Palco`, trocar seu `Busto` hoje imutável e atualizar `Cara.Source` nas duas janelas. Preservar relógio, visibilidade, volume, `Bateu` e `Desenhou` do Avalonia. Descartar o ZIP anterior após a troca. Se a troca falhar, manter o anterior e explicar o motivo. Se houver batida pendente, concluir ou entregar o aviso uma única vez.
- **Recuperação.** Se o pacote salvo sumir, iniciar com Claudenete e preservar as escolhas do ausente. Se a base também falhar, oferecer reparo e manter o acesso às opções. Tratar corrupção durante reprodução sem derrubar a interface.
- **Distribuição.** O comentário do projeto Windows estima cerca de 195 MB para um busto. Medir o pacote real antes de incluir todos no download. Adaptar verificações dos empacotadores, manifestos de versão e scripts de abertura. Para extras baixáveis, validar integridade com hash publicado em catálogo confiável e instalar primeiro em pasta temporária.

## 3. Kyra e produção em Blender

### Parecer sobre o PR #1

**Aproveitar os dois commits separadamente.** O som pode evoluir sozinho. O desenho é uma referência funcional para o catálogo e para a direção de arte. O PR exige substituir o ZIP original e mantém as personalidades globais do app. Ele não inclui modelo 3D, seletor ou personalidade canina.

| Parte do PR | Achado e ação proposta |
|---|---|
| `linux/Aviso.cs`, `linux/App.axaml.cs` | `Aviso.Bate` permite sincronizar Latido e Toc-toc. Levar a regra equivalente ao Windows, hoje preso à comparação com `Aviso.TocToc`. Disponibilizar apenas os sons declarados para cada avatar. |
| `sons/latido.wav`, `latido.py` | O autor informa origem CC0. Registrar fonte e recorte com o pacote. Testar prévia, aviso real, personagem oculto, silêncio e interrupção da batida. |
| `desenho.py`, `gerar.py` | SVG, Chrome e Pillow geram 704 × 671 a 12 quadros/s. O gerador recebe um arquivo de saída, enquanto o da Claudenete recebe uma pasta. Padronizar a saída por avatar e impedir mistura de quadros em regenerações parciais. |
| Rosto e fala | Existem `fala_0` a `fala_3`. Em `soprar`, `bocejar`, `tonta` e `celular`, o PR grava desenho completo com `liso` igual a `tapado`. Pela fórmula de `Busto.Encaixar`, trocar a boca nessas cenas não altera a imagem. Definir quando interromper a cena ou bloquear a boca e testar no Windows. |

O autor relata testes pontuais em Linux e informa que não rodou `testes/linux.sh`. Antes da integração, validar o ZIP completo nos dois sistemas, inclusive o alinhamento do focinho. [PERSONAGEM.md](PERSONAGEM.md) distingue a licença do código e a da Claudenete. Registrar com o autor da Kyra a permissão para adaptação 3D e distribuição e manter créditos por personagem.

### Contrato de animação para os quatro personagens

Conservar inicialmente o ritmo de [Atuacao](app/Atuacao.cs) e as nove chaves de [gerar.py](personagem/busto/gerar.py). A tabela usa as durações do PR como referência de compatibilidade. Os gestos do gato ainda são propostas.

| Sequência | Quadros | Humanos | Kyra | Gato |
|---|---:|---|---|---|
| `parada` | 48 | Respirar | Mover orelhas e plaquinha | Mexer bigodes |
| `notebook` | 48 | Digitar | Digitar com patas | Patas no teclado |
| `esforco` | 96 | Concentrar e tensionar | Intensificar digitação | Inclinar o corpo |
| `cafe` | 96 | Tomar café | Beber água | Beber água |
| `soprar` | 48 | Soprar | Lamber focinho | Lavar a pata |
| `celular` | 96 | Olhar celular | Roer osso | Brincar com novelo |
| `bocejar` | 48 | Bocejar | Bocejar | Bocejar |
| `tonta` | 24 | Reagir ao chacoalho | Idem | Idem |
| `toctoc` | 48 | Bater na tela | Bater com a pata | Idem |

Os tempos têm efeito funcional. A volta de 48 quadros dura 4 segundos. O trecho 24–71 de `celular` repete até ocorrer um pedido. O gesto precisa guardar o objeto rapidamente. O primeiro impacto ocorre no quadro 8 e o segundo no 11, ambos no mesmo áudio. Testar a passagem entre ciclos, o gole que esconde a boca e o retorno ao trabalho. Só flexibilizar durações quando esses marcos forem dados do perfil interpretados pela atuação.

### Da referência vetorial ao 3D

1. Gerar uma folha de poses da Kyra do PR e aprovar silhueta, cores, focinho, olhos, orelhas e coleira. Usar as poses como referência para modelagem. O ZIP só contém pixels e metadados.
2. Separar de [montar_busto.py](personagem/busto/montar_busto.py) câmera, luz, escala e renderização comuns. Criar geometria e controles próprios para cabeça, mandíbula, língua, orelhas e patas. Para Claudenei, reaproveitar a base humana e testar proporções, cabelo e roupa.
3. Provar primeiro `parada`, piscada, boca e `toctoc`. Conferir alinhamento e objetos que passam à frente do rosto. O corte da boca hoje é 402 na referência de 1024 e a conversão de cor do gerador humano usa uma pele de referência. Parametrizar o corte e testar máscaras próprias para focinho e pelagem.
4. Completar as demais ações em módulos por espécie, reaproveitando tempos de [animar.py](personagem/busto/animar.py). Exportar o mesmo formato, comparar quadros-chave lado a lado com o PR e revisar movimentos em velocidade normal. Liberar o gato depois que um segundo animal puder reutilizar essa base.

## 4. Personalidades e aparência

[Personalidade.cs](app/Personalidade.cs) reúne frases, expressões, instruções do chat e escrita de `jeito.json`. As telas listam `Personalidade.Todas` e o app resolve pelo nome. Parte do texto descreve explicitamente uma garota. Trocar só o nome exibido deixaria o estilo anterior no chat.

| Avatar | Opções iniciais | Personalização sugerida |
|---|---|---|
| Claudenete | Padrão, Fofinha, Putassa | Cabelo, roupa e respectivas cores |
| Claudenei | Padrão, Fofinho, Putasso | Mesmas categorias, peças compatíveis |
| Kyra | Comportamento neutro até decidir com o autor | Coleira e cor |
| Gato | Neutro inicialmente | Acessórios a definir |

Usar IDs estáveis como `padrao`, `fofo` e `irritado`, com rótulos, frases e instruções ajustáveis por personagem. Lista vazia usa comportamento neutro e oculta o seletor. Separar a reação local do adaptador do Claude. Ao passar de Putassa para Kyra, remover o contexto antigo de `jeito.json` e verificar o próximo pedido. Preservar as regras atuais que mantêm código, commits e textos para terceiros neutros. Não carregar instruções de chat arbitrárias de um pacote visual.

**Migração de preferências.** Adicionar versão, avatar ativo e mapa de escolhas por ID. Converter o nome antigo para a preferência da Claudenete, preservando som, posição, tamanho, pastas e inicialização. Validar cada escolha incompatível isoladamente. Gravar por arquivo temporário com recuperação e testar a migração duas vezes. Alternar personagens deve restaurar o último visual e estilo de cada um.

**Cabelo e roupa.** Hoje [pintar_cabelo.py](personagem/busto/pintar_cabelo.py) e [pintar_sueter.py](personagem/busto/pintar_sueter.py) produzem texturas antes da renderização. O reprodutor recebe a imagem composta. Um seletor de cor sozinho não consegue distinguir uma mecha de uma sombra no rosto.

1. Separar modelos de cabelo e roupa em peças com encaixes, materiais e compatibilidades por corpo. Começar com duas opções de cada e visuais completos pré-renderizados para referência.
2. Para cores, exportar máscaras de material e informação de iluminação por quadro. Testar recoloração preservando sombras, transparência, franja sobre os olhos e mãos sobre a roupa. Conferir também a camada `tapado` para evitar bordas da cor antiga.
3. Para troca de geometria, comparar variantes prontas com camadas separadas por profundidade. Duas peças de cabelo × duas roupas × cinco cores de cada já dariam 100 combinações completas. Medir disco, memória e tempo por quadro antes de escolher. Manter o visual anterior até o usuário aplicar a prévia.

## 5. Menu e central

Nas duas janelas [WPF](app/Personagem.xaml) e [Avalonia](linux/Personagem.axaml), opções e projetos abrem acima dos botões. O painel de conversas abre à direita. Mover, redimensionar ou perder foco pode fechar os pop-ups. Isso explica o problema de sobreposição e torna arriscado editar notas ali.

**Proposta de navegação** — Deixar nos três pontos apenas silenciar, trocar avatar, abrir central e sair. Preservar os atalhos de projetos e conversas. Abrir uma janela independente e reutilizável, ao lado com mais espaço, limitada à área útil do monitor e redimensionável. Lembrar posição e aba, recuperar janelas fora da tela e manter rascunhos ao perder foco.

| Seção | Conteúdo |
|---|---|
| Personagem | Galeria, prévia, personalidade, aparência e restaurar padrão |
| Preferências | Som, volume, jogo, inicialização e voz quando disponível |
| Projetos e conversas | Reusar a lista e as ações atuais de abertura |
| Bugs | Seletor de pasta dentro da aba, filtros por estado e edição |
| Anotações | Importantes fixadas, busca e escopo global ou por projeto |
| Lembretes | Próximos, atrasados, concluídos e adiar |

Implementar primeiro Personagem e Preferências. Compartilhar estado e comandos de edição entre plataformas, deixando foco e posicionamento nas janelas nativas. Testar teclado, escala de tela, dois monitores, bordas e clique no balão com a central aberta.

## 6. Dados, agentes e lembretes

### Uma base local por usuário

[Projetos.cs](app/Projetos.cs) combina histórico do Claude e pastas lembradas. Usar isso como sugestão de pastas e permitir cadastrar qualquer diretório. Proponho SQLite fora da instalação para dados editáveis, com migrações, transações, backup antes de migrar e exportação legível. O histórico de conversa pode desaparecer sem apagar os registros.

| Entidade | Campos mínimos e comportamento |
|---|---|
| Projeto | ID persistente, nome e caminho absoluto normalizado conforme o sistema. Mostrar caminho para distinguir homônimos. Permitir religar pasta movida sem perder dados. |
| Bug | ID, projeto obrigatório, título, descrição, estado, prioridade, origem, datas e revisão. Começar com aberto, em andamento e resolvido. |
| Nota | ID, projeto opcional, título, conteúdo, importante, origem, datas e revisão. |
| Lembrete | ID, projeto opcional, texto, instante UTC, fuso original, situação e próxima tentativa. Começar com ocorrência única. |

### Como Claude, Codex e Copilot poderiam escrever

[Escuta.cs](app/Escuta.cs) atende `POST /evento` e `GET /estado` em loopback na porta 48217. Verifica a presença de `X-Claudenete`. Esse cabeçalho não identifica o projeto ou concede permissão de escrita. Manter os hooks de atividade independentes das ações persistentes.

- Criar operações comuns à interface e a uma CLI local, como `bug criar`, `bug listar`, `nota adicionar` e `lembrete criar`. Depois expor as mesmas operações por MCP via entrada e saída padrão nos clientes compatíveis. Validar cada integração na versão usada e documentar permissões. A compatibilidade com os três clientes ainda precisa ser demonstrada.
- Exemplo de fluxo proposto — o usuário habilita escrita para uma pasta. O agente chama `claudenete bug criar --projeto . --titulo "Popup cobre avatar" --chave tarefa-42`. A operação resolve a pasta autorizada, devolve ID e revisão em JSON e atualiza a aba. Repetir a mesma chave com os mesmos dados devolve o registro existente. Conteúdo divergente com a mesma chave gera conflito.
- Restringir operações por projeto e origem, separar acesso global, registrar alterações e exigir confirmação para exclusão em massa. Validar caminhos e tamanhos. Tratar conteúdo como texto. A origem declarada pelo cliente é informativa. Uma CLI executada com acesso pleno aos arquivos do usuário não oferece isolamento contra esse próprio processo.
- Usar revisão esperada para evitar sobrescrever edição manual. Testar dois agentes simultâneos, projeto não autorizado, pasta ausente, banco ocupado, aplicativo fechado e retomada da interface. Evitar duplicar regras de escrita em cada cliente.

### Entrega de lembretes

Um agendador compartilhado consulta os vencidos ao iniciar, ao retomar da suspensão e no próximo vencimento. Persistir a ocorrência e reservar a entrega de forma transacional. O balão oferece concluir, adiar e abrir o projeto. Priorizar pedidos de resposta da conversa e enfileirar o lembrete sem alterar o humor da sessão. Em silêncio ou jogo, manter pendente e resumir atrasados ao voltar.

Na primeira versão, o app fechado entrega ao reabrir. Alertar com ele encerrado exige integração posterior com o agendador do sistema. Testar troca de fuso, horário de verão, reinício entre aviso e confirmação e duas instâncias. O [PR #2 sobre daily](https://github.com/jubzztv-glitch/claudenete/pull/2) descreve convite persistente e adiamento no Linux. Se avançar, avaliar o reaproveitamento dessa fila antes de criar outra.

## 7. Voz própria em tempo real

Hoje [Voz.cs](app/Voz.cs) observa o volume do processo Claude no Windows. [Fala.cs](app/Fala.cs) converte amplitude em quatro aberturas de boca, e `Palco.Voz` já recebe uma função de volume. O projeto Linux inclui a animação da fala, mas não essa captura. O app ainda precisa de uma fonte própria de áudio para falar sozinho.

1. Preservar a captura atual como uma opção. Separar texto autorizado para fala, síntese, reprodução e volume enviado ao palco. Começar pelas frases locais dos avisos, com cancelar, silêncio e escolha de voz por avatar.
2. Experimentar síntese em fluxo com um motor existente. Medir tempo até o primeiro áudio, interrupção, uso de CPU e sincronismo nos dois sistemas. Para diálogo por microfone, planejar captura, transcrição e interrupção da resposta separadamente.
3. Só decidir sobre treinamento depois de avaliar qualidade em português e custo. Usar gravações autorizadas, definir retenção, processamento local ou remoto e controle explícito de envio. A voz deve poder ser desligada sem afetar os avisos visuais.

## 8. Roteiro por sessões

Cada linha pode virar uma sessão independente de planejamento e implementação. A ordem indica dependências, sem estimativa de prazo.

| Sessão | Entrega | Como saber que terminou |
|---|---|---|
| 1 | Alinhar a base e documentar o perfil clássico | Gerar a Claudenete e a Kyra em pastas separadas. Validar as nove sequências, detectar uma cara ausente e registrar desempenho de referência. |
| 2 | Catálogo, migração e troca com Kyra vetorial | Instalação antiga abre igual. Alternar durante trabalho, aviso e ocultação preserva sessões, sem ZIP preso ou som duplicado. |
| 3 | Personalidade por personagem | Trocar entre três estilos e um animal neutro sem deixar instrução antiga no Claude. Reiniciar e recuperar preferências. |
| 4 | Central independente | Configurar nas duas plataformas sem cobrir o avatar ou perder edição ao mudar o foco. |
| 5 | Claudenei e base humana modular | Validar as nove ações e os três estilos com textos próprios. |
| 6 | Kyra 3D e Latido | Comparar com as poses do PR, conferir boca, pata e áudio nos dois sistemas. O som pode ser tratado antes em sessão separada. |
| 7 | Cabelo, roupa e cores | Aprovar prévia e persistência, medir custo e verificar sobreposições em movimento. |
| 8 | Gato | Registrar um novo pacote sem adicionar condições por espécie ao palco. |
| 9 | Projetos, Bugs e Anotações | Distinguir pastas homônimas, religar uma pasta movida e restaurar backup. Pode começar após a central. |
| 10 | Escrita por agentes | Demonstrar em cada cliente criação, leitura autorizada, repetição sem duplicata e conflito de edição. |
| 11 | Lembretes | Validar suspensão, silêncio, adiamento e retomada sem perder lembretes. Depende dos dados, pode preceder os agentes. |
| 12 | Voz experimental | Ouvir e interromper uma frase local com boca sincronizada, sem chamada do Claude. |

**Verificação contínua.** Preservar os testes de [atuação](testes/atuacao.cs), [piscada](testes/piscada.cs), [fala](testes/fala.cs), [humor](testes/humor.cs) e [projetos](testes/projetos.cs). Estender [peso](testes/peso.cs) para comparar memória e tempo de quadro antes e depois de trocas repetidas. A 12 quadros/s há cerca de 83 ms por quadro para o ciclo inteiro. Comparar também com a referência atual para detectar regressões menores. Executar [linux.sh](testes/linux.sh) em ambiente descartável e conferir os pacotes instalados em ambos os sistemas.

**Para começar** — Usar a sessão 1 para produzir uma verificação reproduzível do formato e uma referência visual dos dois avatares. Isso permite descobrir diferenças no rosto, nos tempos e nos sons antes de investir na modelagem completa.
