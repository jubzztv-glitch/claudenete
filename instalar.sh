#!/usr/bin/env bash
# Instala ou atualiza a Claudenete no Linux: o plugin no Claude Code e o app. Não precisa de administrador. No terminal:
#   curl -fsSL https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/instalar.sh | bash
# Tudo dentro de uma função: se o download deste arquivo parar no meio, nada roda pela metade.
principal() {
    set -u
    local lista=${CLAUDENETE_LISTA:-https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/claudenete.json}
    local plugin=claudenete-linux@claudenete minima=2.1.260 claude= versao= texto pasta saida resposta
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
    # Vale o código de saída. O que o Claude Code disser só aparece se der errado.
    no_claude() { texto=$("$claude" plugin "$@" 2>&1 </dev/null); }
    exige() { no_claude "$@" || erro "O Claude Code não conseguiu instalar o plugin. Ele disse:"$'\n'"$texto"; }

    printf '\n\033[36mClaudenete, um rosto para o Claude Code, o Codex e o Copilot\033[0m\n\n'
    [ "$(uname -s)" = Linux ] && [ "$(uname -m)" = x86_64 ] || erro "Ela precisa de um Linux de 64 bits (x86_64). Este é $(uname -s) $(uname -m)."
    for programa in curl tar sha256sum setsid pgrep; do
        command -v $programa >/dev/null || erro "Falta o programa $programa. No Ubuntu: sudo apt install curl tar coreutils util-linux procps"
    done
    [ -n "${DISPLAY:-}" ] || erro "Rode num terminal dentro da área de trabalho: aqui não há tela gráfica para ela aparecer."
    achar_claude
    [ -n "$claude" ] || erro "Não achei o Claude Code neste computador. Instale, abra uma conversa nele uma vez e rode este comando de novo."
    if antes "$versao" "$minima"; then
        erro "O seu Claude Code é o $versao, e ela precisa do $minima ou mais novo. Atualize e rode este comando de novo:
  - no terminal: claude update
  - no VS Code: aba Extensões, Claude Code, Atualizar
Achei esse em $claude"
    fi

    echo "Este instalador vai:"
    echo "  - colocar o plugin da Claudenete no seu Claude Code ($versao);"
    echo "  - baixar o app, cerca de 240 MB, para ${XDG_DATA_HOME:-$HOME/.local/share}/Claudenete;"
    echo "  - criar um atalho no menu de programas e o comando claudenete no terminal."
    echo
    echo "Ela passa a abrir junto com o sistema e com o Claude Code. Dá para desligar no menu de 3 pontinhos dela."
    echo
    if [ "${CLAUDENETE_SIM:-}" != 1 ]; then
        # Pelo curl | bash a entrada é este arquivo, então a resposta vem direto do terminal.
        { read -r -p 'Continuar? (S/N): ' resposta </dev/tty; } 2>/dev/tty || erro "Não consegui perguntar. Rode num terminal."
        case $resposta in [sSyY]*) ;; *) echo "Nada foi instalado."; return ;; esac
    fi

    printf '\n1 de 2: plugin...\n'
    # Se já conhece o endereço, atualiza; se não der, começa de novo por ele.
    no_claude marketplace update claudenete || { no_claude marketplace remove claudenete; exige marketplace add "$lista"; }
    exige install "$plugin"
    exige update "$plugin"
    pasta=$("$claude" plugin list --json 2>/dev/null </dev/null | tr -d '\n' | sed 's/}/}\n/g' | grep "\"$plugin\"" | sed -n 's/.*"installPath": *"\([^"]*\)".*/\1/p' | head -n1)
    [ -f "$pasta/scripts/abrir.sh" ] || erro "O plugin foi instalado, mas não achei a pasta dele. Rode este comando de novo."

    echo '2 de 2: app...'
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
            echo '  - Claude Code: já está conectado. Comece uma conversa nova.'
            echo '  - Codex e Copilot: conecte na Central dela, em Agentes > Conexões, e depois comece uma conversa nova.'
            printf '\nPara abrir de novo: procure Claudenete no menu de programas, ou digite claudenete no terminal.\n'
            case :$PATH: in *":$HOME/.local/bin:"*) ;; *) echo "O comando só vale depois de sair da sua conta do sistema e entrar de novo." ;; esac ;;
        DOWNLOAD_FALHOU*) erro "O download parou no meio. Rode o mesmo comando de novo: ele continua de onde parou." ;;
        ARQUIVO_ERRADO*) erro "O arquivo baixado não é o esperado e foi recusado. Rode o mesmo comando de novo." ;;
        *) erro "Não consegui instalar o app: $saida" ;;
    esac
}
principal "$@"
