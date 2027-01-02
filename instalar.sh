#!/usr/bin/env bash
# Instala ou atualiza a Claudenete no Linux: o app e, para quem usa o Claude Code, o plugin. Não precisa de administrador. No terminal:
#   curl -fsSL https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/instalar.sh | bash
# Tudo dentro de uma função: se o download deste arquivo parar no meio, nada roda pela metade.
principal() {
    set -u
    local lista=${CLAUDENETE_LISTA:-https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/claudenete.json}
    local plugin=claudenete-linux@claudenete minima=2.1.260 claude= versao= outros= avulso= texto pasta saida resposta
    erro() { printf '\n\033[33m%s\033[0m\n' "$*" >&2; exit 1; }
    antes() { [ "$1" != "$2" ] && [ "$(printf '%s\n%s\n' "$1" "$2" | sort -V | head -n1)" = "$1" ]; }

    # O instalado pela pessoa, o da extensão do VS Code e parecidos, e o do app do Claude. Vale o mais novo.
    achar_claude() {
        local c v
        for c in "$(command -v claude)" "$HOME/.local/bin/claude" /usr/local/bin/claude /usr/bin/claude "$HOME"/.nvm/versions/node/*/bin/claude \
            "$HOME"/.vscode/extensions/anthropic.claude-code-*/resources/native-binary/claude \
            "$HOME"/.vscode-insiders/extensions/anthropic.claude-code-*/resources/native-binary/claude \
            "$HOME"/.cursor/extensions/anthropic.claude-code-*/resources/native-binary/claude \
            "$HOME"/.windsurf/extensions/anthropic.claude-code-*/resources/native-binary/claude \
            "${XDG_CONFIG_HOME:-$HOME/.config}"/Claude/claude-code/*/claude; do
            [ -x "$c" ] || continue
            v=$("$c" --version 2>/dev/null </dev/null | grep -oE '^[0-9]+\.[0-9]+\.[0-9]+') || continue
            if [ -z "$versao" ] || antes "$versao" "$v"; then claude=$c versao=$v; fi
        done
    }
    # No terminal, com a pasta que ele cria na primeira conversa, ou como extensão do VS Code e parecidos.
    usa() {
        local editor
        command -v "$1" >/dev/null || [ -d "$2" ] && return
        for editor in .vscode .vscode-insiders .vscode-oss .cursor .windsurf; do compgen -G "$HOME/$editor/extensions/$3*" >/dev/null && return; done
        return 1
    }
    # Vale o código de saída. O que o Claude Code disser só aparece se der errado.
    no_claude() { texto=$("$claude" plugin "$@" 2>&1 </dev/null); }
    exige() { no_claude "$@" || erro "O Claude Code não conseguiu instalar o plugin. Ele disse:"$'\n'"$texto"; }

    # Sem o Claude Code, a pasta do plugin, que sabe instalar o app, vem direto da lista.
    baixar_plugin() {
        if [ -d "$lista" ]; then pasta=$lista/claudenete-linux; return; fi
        local ficha soma url
        ficha=$(curl -fsSL "$lista" | tr -d '\n' | sed 's/"name"/\n"name"/g' | grep '^"name": *"claudenete-linux"')
        soma=$(sed -n 's/.*"sha256": *"\([0-9a-f]\{64\}\)".*/\1/p' <<<"$ficha") url=$(sed -n 's/.*"url": *"\(https:[^"]*\)".*/\1/p' <<<"$ficha")
        [ -n "$soma" ] && [ -n "$url" ] || erro "Não consegui ler a lista da Claudenete. Confira a internet e rode este comando de novo."
        avulso=$(mktemp -d) && trap 'rm -rf "$avulso"' EXIT
        curl -fsSL --proto-redir =https -o "$avulso/plugin.zip" "$url" || erro "O download parou no meio. Rode o mesmo comando de novo."
        [ "$(sha256sum "$avulso/plugin.zip" | cut -d' ' -f1)" = "$soma" ] || erro "O arquivo baixado não é o esperado e foi recusado. Rode o mesmo comando de novo."
        if command -v unzip >/dev/null; then unzip -q "$avulso/plugin.zip" -d "$avulso"; else python3 -m zipfile -e "$avulso/plugin.zip" "$avulso"; fi ||
            erro "Não consegui abrir o arquivo baixado. No Ubuntu: sudo apt install unzip"
        pasta=$avulso/claudenete-linux
    }

    printf '\n\033[36mClaudenete, um rosto para o Claude Code, o Codex e o Copilot\033[0m\n\n'
    [ "$(uname -s)" = Linux ] && [ "$(uname -m)" = x86_64 ] || erro "Ela precisa de um Linux de 64 bits (x86_64). Este é $(uname -s) $(uname -m)."
    for programa in curl tar sha256sum setsid pgrep; do
        command -v $programa >/dev/null || erro "Falta o programa $programa. No Ubuntu: sudo apt install curl tar coreutils util-linux procps"
    done
    [ -n "${DISPLAY:-}" ] || erro "Rode num terminal dentro da área de trabalho: aqui não há tela gráfica para ela aparecer."
    achar_claude
    if [ -z "$claude" ]; then
        usa copilot "${COPILOT_HOME:-$HOME/.copilot}" github.copilot && outros=Copilot
        usa codex "${CODEX_HOME:-$HOME/.codex}" openai.chatgpt && outros=${outros:+$outros e }Codex
        [ -n "$outros" ] || erro "Não achei o Claude Code, o Copilot nem o Codex neste computador. Instale um deles, abra uma conversa nele uma vez e rode este comando de novo."
    elif antes "$versao" "$minima"; then
        erro "O seu Claude Code é o $versao, e ela precisa do $minima ou mais novo. Atualize e rode este comando de novo:
  - no terminal: claude update
  - no VS Code: aba Extensões, Claude Code, Atualizar
Achei esse em $claude"
    fi

    echo "Este instalador vai:"
    [ -z "$claude" ] || echo "  - colocar o plugin da Claudenete no seu Claude Code ($versao);"
    echo "  - baixar o app, cerca de 410 MB, para ${XDG_DATA_HOME:-$HOME/.local/share}/Claudenete;"
    echo "  - criar um atalho no menu de programas e o comando claudenete no terminal."
    echo
    echo "Ela passa a abrir junto com o sistema${claude:+ e com o Claude Code}. Dá para desligar na engrenagem dela, em Preferências."
    echo
    if [ "${CLAUDENETE_SIM:-}" != 1 ]; then
        # Pelo curl | bash a entrada é este arquivo, então a resposta vem direto do terminal.
        { read -r -p 'Continuar? (S/N): ' resposta </dev/tty; } 2>/dev/tty || erro "Não consegui perguntar. Rode num terminal."
        case $resposta in [sSyY]*) ;; *) echo "Nada foi instalado."; return ;; esac
    fi

    if [ -n "$claude" ]; then
        printf '\n1 de 2: plugin...\n'
        # Se já conhece o endereço, atualiza; se não der, começa de novo por ele.
        no_claude marketplace update claudenete || { no_claude marketplace remove claudenete; exige marketplace add "$lista"; }
        exige install "$plugin"
        exige update "$plugin"
        pasta=$("$claude" plugin list --json 2>/dev/null </dev/null | tr -d '\n' | sed 's/}/}\n/g' | grep "\"$plugin\"" | sed -n 's/.*"installPath": *"\([^"]*\)".*/\1/p' | head -n1)
        [ -f "$pasta/scripts/abrir.sh" ] || erro "O plugin foi instalado, mas não achei a pasta dele. Rode este comando de novo."
        echo '2 de 2: app...'
    else
        printf '\nApp...\n'
        baixar_plugin
        [ -f "$pasta/scripts/abrir.sh" ] || erro "O arquivo baixado veio incompleto. Rode este comando de novo."
    fi
    while :; do
        saida=$(bash "$pasta/scripts/abrir.sh" --instalar --progresso ${CLAUDENETE_PACOTE:+--pacote "$CLAUDENETE_PACOTE"} | tail -n1)
        case $saida in FECHE_ANTES*) ;; *) break ;; esac
        [ "${CLAUDENETE_SIM:-}" != 1 ] || erro "A Claudenete está aberta."
        read -r -p 'A Claudenete está aberta. Saia dela pelo ícone na barra do sistema (Sair) e aperte Enter' _ </dev/tty
    done
    case $saida in
        ABRIU*)
            printf '\n\033[32mPronto! Ela já está na sua tela.\033[0m\n'
            printf '\nPara ela acompanhar o seu trabalho:\n'
            [ -z "$claude" ] || echo '  - Claude Code: já está conectado. Comece uma conversa nova.'
            echo "  - ${outros:-Codex e Copilot}: conecte na Central dela, em Agentes > Conexões, e depois comece uma conversa nova."
            echo '    Se o botão Conectar estiver apagado, converse uma vez com o agente e abra a Central de novo.'
            [ -n "$claude" ] || echo '  - Claude Code: se instalar depois, rode este comando de novo.'
            printf '\nPara abrir de novo: procure Claudenete no menu de programas, ou digite claudenete no terminal.\n'
            case :$PATH: in *":$HOME/.local/bin:"*) ;; *) echo "O comando só vale depois de sair da sua conta do sistema e entrar de novo." ;; esac ;;
        DOWNLOAD_FALHOU*) erro "O download parou no meio. Rode o mesmo comando de novo: ele continua de onde parou." ;;
        ARQUIVO_ERRADO*) erro "O arquivo baixado não é o esperado e foi recusado. Rode o mesmo comando de novo." ;;
        *) erro "Não consegui instalar o app: $saida" ;;
    esac
}
principal "$@"
