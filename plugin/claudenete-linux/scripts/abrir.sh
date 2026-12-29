#!/usr/bin/env bash
# Abre a Claudenete. Com --instalar, baixa e instala antes. A primeira palavra da última linha diz ao Claude o que houve
# (ver skills/abrir/SKILL.md). Com --progresso, mostra o andamento do download. --pacote <arquivo> usa um deste computador.
set -u
aqui=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
instalar= progresso= pacote=
while [ $# -gt 0 ]; do
    case $1 in
        --instalar) instalar=1 ;;
        --progresso) progresso=1 ;;
        --pacote) pacote=$2; shift ;;
    esac
    shift
done

ler() { sed -n "s/^ *\"$1\": *\"\{0,1\}\([^\",]*\).*/\1/p" "$aqui/pacote.json"; }
versao=$(ler versao) mb=$(ler mb) soma=$(ler sha256) url=$(ler url)
dados=${XDG_DATA_HOME:-$HOME/.local/share}
casa=$dados/Claudenete
marca=$casa/versao.txt  # escrita por último: sem ela, a instalação parou no meio
instalada=
[ -x "$casa/Claudenete" ] && instalada=$(cat "$marca" 2>/dev/null)

fim() { echo "$*"; exit 0; }
confere() { [ "$(sha256sum "$1" 2>/dev/null | cut -d' ' -f1)" = "$soma" ]; }
responde() { curl -s -o /dev/null --noproxy '*' --connect-timeout 1 -m 2 -H X-Claudenete:1 http://127.0.0.1:48217/estado; }

instala() {
    [ "$(uname -s)" = Linux ] && [ "$(uname -m)" = x86_64 ] || fim "ERRO ela precisa de um Linux de 64 bits (x86_64), e este é $(uname -s) $(uname -m)"
    [ -n "$soma" ] || fim NAO_PUBLICADA
    pgrep -u "$(id -u)" -f "^$casa/Claudenete( |\$)" >/dev/null && fim FECHE_ANTES
    local arquivo=$pacote
    if [ -z "$arquivo" ]; then
        case $url in https://*) ;; *) fim NAO_PUBLICADA ;; esac
        arquivo=${XDG_CACHE_HOME:-$HOME/.cache}/Claudenete-${soma:0:12}.tar.gz
        mkdir -p "$(dirname "$arquivo")"
        # Se cair no meio, a próxima tentativa continua de onde parou.
        if ! confere "$arquivo"; then
            curl $([ -n "$progresso" ] && echo --progress-bar || echo -sS) -L --fail --proto-redir =https -C - -o "$arquivo" "$url" || fim "DOWNLOAD_FALHOU código $?"
        fi
    fi
    if ! confere "$arquivo"; then
        [ -n "$pacote" ] || rm -f "$arquivo"
        fim ARQUIVO_ERRADO
    fi
    rm -rf "$casa.nova" && mkdir -p "$casa.nova" && tar -xzf "$arquivo" -C "$casa.nova" || fim "ERRO não consegui abrir o pacote em $casa.nova"
    rm -rf "$casa" && mv "$casa.nova" "$casa" || fim "ERRO não consegui escrever em $casa"
    echo "$versao" > "$marca"
    [ -n "$pacote" ] || rm -f "$arquivo"
    instalada=$versao

    # O atalho no menu de programas.
    mkdir -p "$dados/applications" "$dados/icons/hicolor/256x256/apps"
    cp "$casa/claudenete.png" "$dados/icons/hicolor/256x256/apps/claudenete.png"
    cat > "$dados/applications/claudenete.desktop" <<FIM
[Desktop Entry]
Type=Application
Name=Claudenete
Comment=Um rosto para o Claude Code
Exec="$casa/Claudenete"
Icon=claudenete
Categories=Utility;
StartupWMClass=Claudenete
FIM

    # O comando do terminal. Aberta ou escondida, ela só reaparece.
    mkdir -p "$HOME/.local/bin"
    cat > "$HOME/.local/bin/claudenete" <<FIM
#!/bin/sh
# Abre a Claudenete.
if [ ! -x "$casa/Claudenete" ]; then echo "A Claudenete não está mais em $casa." >&2; exit 1; fi
cd "\$HOME" && setsid "$casa/Claudenete" </dev/null >/dev/null 2>&1 &
FIM
    chmod +x "$HOME/.local/bin/claudenete"
    command -v update-desktop-database >/dev/null && update-desktop-database "$dados/applications" 2>/dev/null
    return 0
}

[ -n "$instalar" ] && { [ -n "$pacote" ] || [ "$instalada" != "$versao" ]; } && instala
[ -n "$instalada" ] || fim "FALTA_INSTALAR $mb MB em $casa"
[ -n "${DISPLAY:-}" ] || fim "ERRO não há tela gráfica aqui (a variável DISPLAY está vazia)"
diario=${XDG_CONFIG_HOME:-$HOME/.config}/Claudenete/diario.txt
mkdir -p "$(dirname "$diario")"
# O redirecionamento vale para o grupo todo: se sobrar alguém com a saída deste script, quem o chamou espera até ela fechar.
(cd "$HOME" && exec setsid "$casa/Claudenete") </dev/null >"$diario" 2>&1 &
for _ in $(seq 30); do responde && break; sleep 0.5; done
responde || fim "ERRO ela não abriu. O que ela disse: $(tail -c 600 "$diario" | tr '\n' ' ')"
if [ "$instalada" != "$versao" ]; then fim "ABRIU_ANTIGA $instalada, existe a $versao, $mb MB"; fi
fim "ABRIU $instalada"
