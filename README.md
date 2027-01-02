# Claudenete

> **Novo na 1.5.0, no Windows e no Linux:** a [Central](#novidades-da-150), quatro personagens novos e a companhia dela também no Codex e no Copilot.

**Um rosto para o Claude Code, o Codex e o Copilot.** Ela fica no canto da sua tela, mostra o que o agente está fazendo e chama você quando ele termina ou precisa de uma resposta. Windows e Linux.

![A Claudenete trabalhando no notebook, mexendo no celular, tomando café e batendo na tela](capa.png)

*An animated desktop companion for Claude Code, Codex and Copilot on Windows and Linux. The app and this page are in Brazilian Portuguese.*

## A ideia

O Claude Code trabalha sozinho por minutos, e a gente vai fazer outra coisa: joga, lê, abre outra janela. Aí ele termina, ou para no meio esperando um "sim", e ninguém percebe.

A Claudenete resolve isso com uma pessoa em vez de uma notificação. Uma olhada no segundo monitor já conta como está o trabalho.

![Vídeo: três tarefas do Claude rodando, a Claudenete avisa que uma terminou, o balãozinho mostra como está cada conversa e um projeto é aberto no terminal por ela](demo.webp)

## Para que serve

- **Ver o que o Claude está fazendo:** ela recebe o pedido, digita no notebook enquanto ele trabalha, estranha quando ele espera você, comemora quando termina e fica triste quando dá erro.
- **Saber a hora de voltar:** um som e um balão avisam que acabou ou que falta uma resposta sua. No toc-toc, ela bate na sua tela.
- **Acompanhar várias conversas:** o balãozinho ao lado da cabeça mostra quantas estão em andamento, e vira um **?** quando alguma espera você. Clique nele para ver o que cada uma está fazendo e ir direto para a janela dela.
- **Jogar em paz:** com um jogo em tela cheia, ela se silencia sozinha e só avisa quando o Claude termina ou para por causa de um erro. Dá para silenciar na mão também.
- **Abrir seus projetos:** ela lista as pastas em que você já usou o Claude Code. Clique numa e escolha onde abrir: VS Code, IntelliJ, terminal ou app do Claude. Só aparecem os que você tem. Para começar numa pasta nova, use **Outra pasta...**.
- **Escolher o jeito dela:** padrão (sem palavrão), fofinha ou putassa (boca suja, para adultos). As duas últimas também mudam como o Claude fala no chat.
- **Trocar de companhia:** além dela, há o Claudenei e três bichos: a Kyra e a Lua, cachorras, e a Estrela, gata. Cada bicho tem as próprias cores, cenas e som, e só é baixado quando você o escolhe.
- **Anotar o trabalho:** a Central guarda bugs, anotações e lembretes de cada projeto e prepara a sua Daily com o que foi feito desde o último dia de trabalho. Se você deixar, o próprio agente registra o que concluiu.
- **Acompanhar o Codex e o Copilot:** ela reage a eles como ao Claude e diz qual dos três está chamando. Conecte em **Engrenagem → Agentes → Conexões** e comece uma conversa nova. No Codex, aprove também os hooks, em **Configurações → Hooks** ou com `/hooks`.
- **Fazer companhia:** ela pisca, toma café, mexe no celular, boceja, cochila e fica tonta se você a chacoalhar. No Windows, a boca também acompanha a fala do Claude na chamada de voz.

![O balãozinho com três conversas em andamento, a lista de conversas, a lista de projetos e a escolha do programa para abrir um deles](conversas.png)

## Como instalar

- [No Windows](#no-windows)
- [No Linux](#no-linux)

O que ela lê, guarda e gasta do seu limite está em [Privacidade](#privacidade).

### No Windows

Você precisa do **Windows 10 ou 11 de 64 bits** e de pelo menos um destes já funcionando: o **Claude Code**, na versão 2.1.260 ou mais nova (no terminal, no VS Code ou no app do Claude), o **Copilot** ou o **Codex** (no terminal ou no VS Code). Não precisa do Git, de outro login nem de chave.

1. Abra o menu Iniciar, digite `PowerShell` e abra o **Windows PowerShell**.
2. Cole esta linha e aperte Enter:

   ```powershell
   irm https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/instalar.ps1 | iex
   ```

3. Ele diz o que vai fazer e pergunta se pode. Digite `S` e aperte Enter.
4. Quando ela aparecer na tela, comece uma conversa nova no Claude Code. Para o Copilot e o Codex, conecte antes em **Engrenagem → Agentes → Conexões**; no Codex, aprove também os hooks, em **Configurações → Hooks** ou com `/hooks`.

[O instalador](instalar.ps1) coloca o plugin no Claude Code, se você o tiver, e baixa o app (cerca de 440 MB) para a sua pasta de usuário, sem pedir administrador. Depois, abra pelo atalho no menu Iniciar ou na área de trabalho, ou digite `/claudenete:abrir` no Claude Code.

Ela também passa a abrir sozinha junto com o Windows e quando você começa uma conversa no Claude Code. Para desligar um ou os dois, abra **Engrenagem → Preferências → Abrir junto com**.

<details>
<summary>Prefere instalar por dentro do Claude Code?</summary>

No terminal:

```
/plugin marketplace add https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/claudenete.json
/plugin install claudenete@claudenete
```

No VS Code, digite `/plugins`, adicione esse mesmo endereço na aba **Marketplaces** e instale a **claudenete** na aba **Plugins**.

Depois, numa conversa nova, digite `/claudenete:abrir`. O Claude pergunta se pode baixar o app.

</details>

> O app não tem assinatura digital, então o Windows ou o antivírus pode desconfiar. O instalador confere se o arquivo baixado é exatamente o publicado aqui e recusa se não for. Se preferir, o código está todo aqui para você compilar.

### No Linux

Você precisa de um **Linux de 64 bits (x86_64)** com área de trabalho e de pelo menos um destes já funcionando: o **Claude Code**, na versão 2.1.260 ou mais nova, o **Copilot** ou o **Codex** (no terminal ou no VS Code). Testada no Ubuntu 20.04, 22.04, 24.04 e 26.04 e no Debian 12.

No Wayland, padrão nos Ubuntu mais novos, algumas coisas funcionam diferente: veja [o que muda em relação ao Windows](#o-que-muda-no-linux).

1. Abra o terminal, cole esta linha e aperte Enter:

   ```bash
   curl -fsSL https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/instalar.sh | bash
   ```

2. Ele diz o que vai fazer e pergunta se pode. Digite `S` e aperte Enter.
3. Quando ela aparecer na tela, comece uma conversa nova no Claude Code. Para o Copilot e o Codex, conecte antes em **Engrenagem → Agentes → Conexões**; no Codex, aprove também os hooks, em **Configurações → Hooks** ou com `/hooks`.

[O instalador](instalar.sh) coloca o plugin no Claude Code, se você o tiver, e baixa o app (cerca de 410 MB) para `~/.local/share/Claudenete`, sem pedir `sudo`. Ela também passa a abrir com o sistema e com o Claude Code, e dá para desligar em **Engrenagem → Preferências**.

**Para abrir de novo**, se você saiu dela ou a fechou: procure `Claudenete` no menu de programas, digite `claudenete` no terminal ou `/claudenete-linux:abrir` no Claude Code. Se ela só estiver escondida, reaparece.

#### O que muda no Linux

Em relação ao Windows:

- Ela ainda não percebe a chamada de voz, então a boca não acompanha a fala do Claude.
- No Wayland, padrão nos Ubuntu mais novos, ela pode aparecer em outro lugar da tela, se comportar diferente ao arrastar e não conseguir ir até a janela de alguns programas nem perceber um jogo.

### Se a instalação parar

- **"O seu Claude Code é o ..., e ela precisa do ... ou mais novo":** atualize o Claude Code e rode a mesma linha de novo. No terminal, é `claude update`. No VS Code, atualize a extensão. No app do Claude, atualize o app e abra uma conversa do Claude Code nele.
- **"Não achei o Claude Code, o Copilot nem o Codex":** abra uma conversa em um deles uma vez e rode a linha de novo.
- **O botão Conectar está apagado:** converse uma vez com o Copilot ou o Codex e abra a Central de novo.
- **O download parou no meio:** rode a linha de novo. Ele continua de onde parou.
- **Outro erro:** [conte o que apareceu](https://github.com/jubzztv-glitch/claudenete/issues), com a mensagem inteira.

### Como atualizar

Rode a mesma linha da instalação. Se ela estiver aberta e houver versão nova, o instalador pede para você fechá-la. Suas preferências continuam.

## Novidades da 1.5.0

Clique na engrenagem dela para abrir a **Central**:

![Vídeo: os personagens da Central, as abas de bugs, anotações, lembretes e ritos já preenchidas, um pedido de permissão do Copilot e o aviso da Daily](central.webp)

- **Personagens novos:** o Claudenei, a Kyra, a Lua e a Estrela. A Claudenete ganhou cortes de cabelo e cores.
- **Bugs, anotações e lembretes:** separados por projeto, com histórico e cópias de segurança. Tudo fica no seu computador.
- **Ritos:** na hora da Daily, ela chama você e já traz o que foi feito desde o último dia de trabalho. O Fechamento encerra o dia, e você pode criar os seus.
- **Codex e Copilot:** ela reage ao trabalho deles e diz qual agente está chamando.
- **Registro pelos agentes:** se você permitir, o Claude, o Codex e o Copilot anotam na Central. Ela pode pedir a sua aprovação antes de cada registro.

## Como usar

| Para | Faça |
|---|---|
| Ver as conversas em andamento | Clique no balãozinho ao lado da cabeça; ele aparece enquanto o Claude trabalha. Clique numa conversa para ir à janela dela |
| Ir para a conversa que chamou por último | Clique nela |
| Abrir um projeto | Passe o mouse nela, clique na pastinha, no projeto e no programa em que quer abrir |
| Começar numa pasta nova | Na mesma lista, clique em **Outra pasta...**, escolha a pasta e o programa |
| Mudar de lugar | Arraste |
| Mudar de tamanho | Roda do mouse, ou puxe a moldura azul |
| Trocar de personagem, personalidade, cabelo, roupa, pelagem e cores | Engrenagem → Personagem → Aplicar. Clique no nome para ver os outros |
| Ajustar som, volume, inicialização e silêncio em jogo | Engrenagem → Preferências |
| Silenciar, esconder ou sair | Ícone na bandeja do sistema, botão direito |
| Deixá-la tonta | Segure e chacoalhe |

Para usar o Claude **no IntelliJ**, instale nele o [plugin oficial do Claude Code](https://plugins.jetbrains.com/plugin/27310-claude-code-beta-). Com o projeto aberto, `Ctrl+Esc` começa a conversa, e a Claudenete a acompanha como as outras. O plugin usa o Claude Code instalado no computador.

Fechar a janela só a esconde na bandeja. No Linux, a bandeja é a barra do sistema; se a sua não mostrar o ícone, abra a Claudenete de novo pelo menu de programas para ela reaparecer. Com ela fechada de vez, o Claude Code segue normal.

## Privacidade

- O plugin conta ao app o que acontece no Claude Code, incluindo o texto dos seus pedidos. Isso vai só para `127.0.0.1`, ou seja, **não sai do seu computador**.
- O app só acessa a internet quando você escolhe um bicho que ainda não baixou: ele busca o arquivo nas Releases deste repositório, no GitHub, e confere se chegou inteiro. Não manda nada seu. Ele não pede conta e não guarda suas conversas. Ele grava as suas preferências, os caminhos das pastas da lista de projetos e o que você ou um agente autorizado registrar na Central, com cópias de segurança, em `%APPDATA%\Claudenete` (no Linux, `~/.config/Claudenete`), e, se você deixar ligado, o registro para abrir com o sistema.
- A lista de projetos vem do histórico que o próprio Claude Code guarda no seu computador (`~/.claude/projects`). Dali ela lê de qual pasta é cada conversa, e lembra as pastas para elas não sumirem quando o Claude Code apaga conversas antigas. Enquanto o Claude trabalha, ela também lê o fim da conversa em andamento, só para saber se você o interrompeu; o texto não é guardado. O título e a janela de cada uma vêm do registro de sessões abertas, na mesma pasta do Claude Code.
- Fora isso, a internet só é usada para baixar o plugin e o app, também daqui do GitHub.
- Para saber se há um jogo em tela cheia, ele olha só o tamanho da janela da frente e o nome do programa. Não toca no jogo.
- No Windows, durante a chamada de voz, ele lê o volume do som do Claude para mexer a boca. Não grava áudio.
- Se você conectar o Codex ou o Copilot, o app acrescenta os avisos dele e uma habilidade de registro na pasta desse agente (`~/.codex` ou `~/.copilot`). **Desconectar** tira os dois. O que eles contam também fica só no seu computador.
- Os agentes só registram na Central se você ativar isso na aba **Agentes**, e esse registro gasta um pouco do seu limite.
- As personalidades fofinha e putassa acrescentam uma instrução curta a cada mensagem, o que gasta um pouco do seu limite. A padrão não gasta nada.

## Como remover

> **Quer guardar bugs, anotações e lembretes?** Antes de apagar, copie a pasta `%APPDATA%\Claudenete` (no Linux, `~/.config/Claudenete`) para outro lugar. As cópias de segurança ficam dentro dela. Para uma versão em um arquivo só, use **Dados → Exportar JSON**, na aba de bugs ou de anotações da Central.

No Windows:

1. Se conectou o Codex ou o Copilot, clique em **Desconectar** em **Engrenagem → Agentes**. Em **Engrenagem → Preferências**, desligue **Windows** e **Claude** em **Abrir junto com**. Depois, saia dela pelo ícone da bandeja.
2. No terminal, dentro do Claude Code: `/plugin uninstall claudenete@claudenete`. No VS Code, use a tela do `/plugins`.
3. Apague as pastas `%LOCALAPPDATA%\Programs\Claudenete`, `%LOCALAPPDATA%\Claudenete-personagens` (se existir) e `%APPDATA%\Claudenete` (esta tem os seus registros da Central), e os atalhos do menu Iniciar e da área de trabalho.

No Linux, se conectou o Codex ou o Copilot, clique em **Desconectar** em **Engrenagem → Agentes**. Depois, saia dela pelo ícone na barra do sistema e rode no terminal (a pasta `~/.config/Claudenete` tem os seus registros da Central):

```bash
claude plugin uninstall claudenete-linux@claudenete
rm -rf ~/.local/share/Claudenete ~/.local/share/Claudenete-personagens ~/.config/Claudenete
rm -f ~/.local/bin/claudenete ~/.config/autostart/claudenete.desktop ~/.local/share/applications/claudenete.desktop ~/.local/share/icons/hicolor/256x256/apps/claudenete.png
```

## Para quem programa

| Pasta | O que tem |
|---|---|
| `app/` | O app do Windows, em C# com WPF |
| `linux/` | O app do Linux, em C# com Avalonia. Usa boa parte do código de `app/` |
| `plugin/` | Os plugins, um para cada sistema: hooks, comando de abrir e instalador |
| `personagem/busto/` | A Claudenete e o Claudenei em 3D, feitos inteiros por script no Blender |
| `personagem/bichos/` | A Kyra, a Lua e a Estrela, também por script |
| `sons/` | Os sons, feitos por script. Os latidos partem de uma gravação CC0 e o miado foi gerado no ElevenLabs |
| `testes/` | Os testes. Os `.cs` rodam com `dotnet run testes/<nome>.cs`; o `linux.sh` instala e usa a versão do Linux |

Para compilar, você precisa do .NET 10 SDK, do Blender 5.3 e do Python 3.11 ou mais novo com `numpy` e `pillow` (e `brotli`, para os bichos):

```
python personagem/busto/gerar.py
python personagem/busto/guardarroupa.py
python personagem/busto/gerar_claudinei.py
dotnet build app -c Release
```

Para o Linux, a última linha é `dotnet build linux -c Release`, e dá para compilar de qualquer sistema.

O primeiro comando gera o busto (cerca de 89 MB). O segundo aproveita os mesmos modelos e gera os cortes opcionais (cerca de 108 MB). Sem esse pacote, o menu de corte fica desativado e as cores continuam disponíveis. O terceiro gera o Claudenei (cerca de 172 MB); sem ele, só a Claudenete aparece na Central. Gere os três pacotes novamente se alterar os modelos ou a animação.

Os bichos ficam fora do app e não são necessários para compilar. Para gerar os três, rode `python personagem/bichos/gerar.py`; para usá-los sem baixar, aponte a variável `CLAUDENETE_PERSONAGENS` para a pasta `personagem/pronto`.

Os novos pacotes compartilham blocos idênticos de 64 × 64 pixels sem alterar a resolução, transparência ou cadência. O leitor também aceita o formato antigo. Versões antigas do app precisam dos ZIPs antigos. Veja [como gerar e verificar os pacotes](personagem/busto/PACOTES.md).

No Windows, `dotnet run --project app -- --provador` abre somente a central para experimentar as combinações sem salvar preferências ou iniciar integrações. Para verificar as combinações e a interface, use `dotnet run testes/figurino.cs`.

O primeiro comando gera as animações e leva alguns minutos. Se o Blender não estiver na pasta padrão, aponte para ele com a variável `BLENDER_EXE`. Os comentários dos scripts citam desenhos de `docs/referencias/` e `personagem/expressoes/`, que não estão aqui e não são necessários para compilar.

## Licença

- **Código:** [MIT](LICENSE). Pode usar, mudar e distribuir.
- **Personagens:** [direitos reservados](PERSONAGEM.md). Pode usá-los no app, mas não vender nem reaproveitar a imagem deles em outra coisa.
- **Latidos:** recorte de [Dog barking mono](https://opengameart.org/content/dog-barking-mono), de Brandon Morris (CC0), feito por [renansantos88](https://github.com/renansantos88).

A Kyra é a cachorra do [renansantos88](https://github.com/renansantos88), e a versão 3D parte do desenho dele.

Projeto de fã, independente. Não é feito, apoiado nem revisado pela Anthropic. Claude é marca da Anthropic.
