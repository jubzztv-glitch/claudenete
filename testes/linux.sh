#!/usr/bin/env bash
# Instala e usa a versão para Linux de ponta a ponta, numa máquina descartável (.github/workflows/linux.yml): mexe na pasta da pessoa.
#   bash testes/linux.sh <pasta com pacote.tar.gz e plugin/> <versão do Claude Code> <gerenciador de janelas> <pasta das fotos>
set -u
[ "${CI:-}" = true ] || { echo "Só para máquina descartável."; exit 2; }
obra=$(cd "$1" && pwd) versao_claude=$2 gerente=$3; mkdir -p "$4"; fotos=$(cd "$4" && pwd)
repo=$(cd "$(dirname "$0")/.." && pwd)
falhas=0
caso() { if [ "$2" = 0 ]; then echo "ok    $1"; else echo "FALHA $1: ${3:-}"; falhas=$((falhas + 1)); fi; }
foto() { import -window root "$fotos/$1.png" 2>/dev/null; }
estado() { curl -s --noproxy '*' -m 3 -H X-Claudenete:1 http://127.0.0.1:48217/estado; }
espera() { local i; for i in $(seq 40); do estado | grep -q "$1" && return 0; sleep 0.25; done; return 1; }
viva() { pgrep -f "^$casa/Claudenete" >/dev/null; }

export HOME=$(mktemp -d "/home/casa ação.XXXX") DISABLE_AUTOUPDATER=1 CLAUDENETE_SIM=1
export CLAUDENETE_LISTA=$obra/plugin CLAUDENETE_PACOTE=$obra/pacote.tar.gz
casa=$HOME/.local/share/Claudenete conf=$HOME/.config/Claudenete
mkdir -p "$HOME/.local/bin" "$HOME/falsos" "$HOME/projetos/meu projeto é" "$HOME/projetos/nova"

# Programas de mentira anotam como foram chamados.
for p in code gnome-terminal paplay; do printf '#!/bin/sh\nprintf "%%s|" "$PWD" "$@" >> "%s/falsos/%s.txt"; echo >> "%s/falsos/%s.txt"\n' "$HOME" $p "$HOME" $p > "$HOME/.local/bin/$p"; chmod +x "$HOME/.local/bin/$p"; done
export PATH=$HOME/.local/bin:$PATH

Xvfb :77 -screen 0 1400x900x24 >/dev/null 2>&1 & export DISPLAY=:77; sleep 1
eval "$(dbus-launch --sh-syntax)"
case $gerente in mutter) mutter --x11 --sm-disable >/tmp/gerente.txt 2>&1 & ;; *) $gerente >/tmp/gerente.txt 2>&1 & ;; esac
sleep 3; echo "gerenciador: $(xprop -root _NET_SUPPORTING_WM_CHECK 2>/dev/null | grep -oE '0x[0-9a-f]+' | head -n1 | xargs -I{} xprop -id {} _NET_WM_NAME 2>/dev/null)"
xsetroot -solid '#6a7f94' 2>/dev/null

saida=$(bash "$repo/publico/instalar.sh" 2>&1); [ $? != 0 ] && grep -q 'Não achei o Claude Code' <<<"$saida"; caso "sem Claude Code, explica" $? "$saida"
curl -fsS "https://downloads.claude.ai/claude-code-releases/$versao_claude/linux-x64/claude" -o "$HOME/.local/bin/claude" && chmod +x "$HOME/.local/bin/claude"
versao_claude=$(claude --version | cut -d' ' -f1); echo "Claude Code $versao_claude"
if [ "$(printf '%s\n2.1.260\n' "$versao_claude" | sort -V | head -n1)" != 2.1.260 ]; then
    saida=$(bash "$repo/publico/instalar.sh" 2>&1); [ $? != 0 ] && grep -q "precisa do 2.1.260" <<<"$saida"; caso "Claude Code antigo, pede para atualizar" $? "$saida"
    exit $falhas
fi
saida=$(cat "$repo/publico/instalar.sh" | timeout 120 bash 2>&1); caso "instala pelo curl | bash" $? "$saida $(cat "$conf/diario.txt" 2>/dev/null)"
grep -q Pronto <<<"$saida"; caso "diz que está pronto" $? "$saida"
viva; caso "está aberta" $?
claude plugin list --json | tr -d '\n' | grep -q '"errors"'; [ $? != 0 ]; caso "o Claude Code aceita o plugin" $? "$(claude plugin list --json)"
[ -f "$HOME/.local/share/applications/claudenete.desktop" ] && [ -f "$HOME/.config/autostart/claudenete.desktop" ] && [ -x "$conf/abrir" ]; caso "atalho no menu, abre com o sistema e com o Claude" $?
desktop-file-validate "$HOME/.local/share/applications/claudenete.desktop" "$HOME/.config/autostart/claudenete.desktop"; caso "atalhos bem formados" $?

ganchos=$(find "$HOME/.claude/plugins/cache" -name hooks.json | head -n1)
gancho() { # evento, json: roda os comandos como o Claude Code, que chama o sh
    python3 - "$ganchos" "$1" "$2" <<'P'
import json, subprocess, sys, time
saida = ""
for grupo in json.load(open(sys.argv[1]))["hooks"][sys.argv[2]]:
    for h in grupo["hooks"]:
        antes = time.time(); r = subprocess.run(["sh", "-c", h["command"]], input=sys.argv[3], capture_output=True, text=True)
        saida += r.stdout + r.stderr
        if r.returncode or time.time() - antes > 2.5: saida += f"[código {r.returncode}, {time.time() - antes:.1f}s]"
print(saida, end="")
P
}
manda() { gancho "$1" "{\"hook_event_name\":\"$1\",\"session_id\":\"${3:-s1}\",\"cwd\":\"$HOME/projetos/meu projeto é\"${2:-}}"; }
sleep 1; foto 1-parada
saida=$(manda UserPromptSubmit ',"prompt":"arruma o \"menu\" & cia"'); [ -z "$saida" ]; caso "pedido: o hook não diz nada" $? "$saida"
espera Pedido; caso "reage ao pedido" $? "$(estado)"
manda PreToolUse ',"tool_name":"Bash"'; espera Trabalhando; caso "trabalha" $? "$(estado)"
manda UserPromptSubmit ',"prompt":"outra"' s2; sleep 5; foto 2-trabalhando
manda PermissionRequest '' s2; espera Esperando; caso "espera resposta" $? "$(estado)"; sleep 1; foto 3-esperando
manda SessionEnd '' s2; espera Trabalhando; caso "conversa encerrada sai da conta" $? "$(estado)"
manda Stop; espera Terminou; caso "termina" $? "$(estado)"; sleep 1; foto 4-terminou
sleep 4; grep -q aviso.wav "$HOME/falsos/paplay.txt" && head -c 4 "$conf/aviso.wav" | grep -q RIFF; caso "toca o som" $?

janela() { xdotool search --onlyvisible --name '^Claudenete$' | head -n1; }
medir() { eval "$(xdotool getwindowgeometry --shell "$(janela)" | sed 's/^/J/')"; }
clica() { xdotool mousemove "$1" "$2"; sleep 0.4; xdotool click 1; sleep 0.8; }
medir; echo "janela ${JWIDTH}x$JHEIGHT em $JX,$JY"
[ "$JWIDTH" = 340 ] && [ $((JX + JWIDTH)) -gt 1300 ] && [ $((JY + JHEIGHT)) -gt 780 ]; caso "aparece no canto de baixo" $? "$JX,$JY ${JWIDTH}x$JHEIGHT"
xprop -id "$(janela)" _NET_WM_STATE | grep -q ABOVE; caso "fica por cima das outras" $? "$(xprop -id "$(janela)" _NET_WM_STATE)"
(antesx=$JX antesy=$JY; xdotool mousemove $((JX + 100)) $((JY + 120)) mousedown 1; for i in $(seq 1 20); do xdotool mousemove $((JX + 100 - i * 15)) $((JY + 120 - i * 8)); sleep 0.02; done; xdotool mouseup 1)
sleep 1; antes="$JX $JY"; set -- $antes; medir; [ $(($1 - JX)) = 300 ] && [ $(($2 - JY)) = 160 ]; caso "arrasta certinho" $? "de $antes para $JX $JY"
grep -q "\"X\":$JX,\"Y\":$JY" "$conf/config.json"; caso "lembra onde ficou" $? "$(cat "$conf/config.json")"
xdotool mousemove $((JX + 100)) $((JY + 120)) mousedown 1; for i in 1 2 3 4 5 6 7 8; do xdotool mousemove_relative -- $(((i % 2 * 2 - 1) * 90)) 0; sleep 0.06; done; xdotool mouseup 1
espera tonta; caso "fica tonta no chacoalho" $? "$(estado)"; foto 5-tonta; sleep 4; medir
xdotool mousemove $((JX + 150)) $((JY + 150)) click 4 click 4 click 4; sleep 1; largura=$JWIDTH; medir; [ "$JWIDTH" -gt $((largura + 40)) ]; caso "cresce na roda do mouse" $? "$largura para $JWIDTH"
xdotool mousemove $((JX + 3)) $((JY + 3)); sleep 0.5; xdotool mousedown 1; for i in $(seq 1 10); do xdotool mousemove_relative 5 5; sleep 0.03; done; xdotool mouseup 1; sleep 1
largura=$JWIDTH direita=$((JX + JWIDTH)); medir; [ "$JWIDTH" -lt $((largura - 30)) ] && [ $((JX + JWIDTH - direita)) -ge -2 ] && [ $((JX + JWIDTH - direita)) -le 2 ]; caso "encolhe pela moldura, com o outro lado parado" $? "$largura para $JWIDTH, direita $direita para $((JX + JWIDTH))"

botao() { medir; xdotool mousemove $((JX + JWIDTH / 2)) $((JY + JHEIGHT / 2)); sleep 0.6; clica $((JX + JWIDTH / 2 + ($1 - 3) * 38)) $((JY + JHEIGHT - 35)); }
botao 3; sleep 0.5; foto 6-opcoes
topo=$((JY + JHEIGHT - 56 - 8)); clica $((JX + JWIDTH / 2 + 95)) $((topo - 326)); foto 7-fofinha
grep -q Fofinha "$conf/config.json"; caso "troca para a Fofinha no menu" $? "$(cat "$conf/config.json")"
manda UserPromptSubmit ',"prompt":"oi"' | python3 -c 'import json,sys; d=json.load(sys.stdin)["hookSpecificOutput"]; assert "Fofinha" in d["additionalContext"]'; caso "o Claude recebe o jeito dela" $?
botao 3; sleep 0.5
mkdir -p "$HOME/.claude/projects/x"; printf '{"type":"user","cwd":"%s"}\n' "$HOME/projetos/meu projeto é" > "$HOME/.claude/projects/x/a.jsonl"
botao 2; sleep 1.5; foto 8-projetos; clica $((JX + JWIDTH / 2 - 60)) $((topo - 81))
sleep 1; grep -q "|$HOME/projetos/meu projeto é|" "$HOME/falsos/code.txt" 2>/dev/null; caso "abre o projeto no VS Code" $? "$(cat "$HOME/falsos/code.txt" 2>&1)"
botao 2; sleep 1.5; antes="$JX $JY $JWIDTH"; clica $((JX + JWIDTH / 2 - 60)) $((topo - 107)); xdotool click 4; sleep 0.5; medir; [ "$antes" = "$JX $JY $JWIDTH" ]; caso "clique e roda no vazio da lista não mexem nela" $? "$antes para $JX $JY $JWIDTH"
clica $((JX + JWIDTH / 2 + 67)) $((topo - 145)); foto 9-terminal; clica $((JX + JWIDTH / 2 - 60)) $((topo - 81))
sleep 1; grep -q -- "--working-directory=$HOME/projetos/meu projeto é|--|bash|-ic|exec '$HOME/.local/bin/claude'|" "$HOME/falsos/gnome-terminal.txt" 2>/dev/null; caso "abre o projeto no terminal" $? "$(cat "$HOME/falsos/gnome-terminal.txt" 2>&1)"
botao 2; sleep 1.5; clica $((JX + JWIDTH / 2 - 60)) $((topo - 32)); sleep 3; foto 10-outra-pasta
xdotool search --onlyvisible --name 'Escolha a pasta' >/dev/null; caso "a janela de escolher pasta abre" $? "$(xdotool search --onlyvisible --name . getwindowname %@ 2>/dev/null | tr '\n' ';')"
xdotool key Escape; sleep 1

botao 5; sleep 1; [ -z "$(janela)" ] && viva; caso "fechar só esconde" $?
"$casa/Claudenete" --discreta; [ -z "$(janela)" ]; caso "aberta de novo sozinha, continua escondida" $?
"$casa/Claudenete"; sleep 1; [ -n "$(janela)" ]; caso "aberta de novo pela pessoa, aparece" $?
saida=$(bash "$repo/publico/instalar.sh" 2>&1); grep -q 'está aberta' <<<"$saida"; caso "não troca o app com ela aberta" $? "$saida"

ps -o rss=,pcpu= -C Claudenete | awk '{printf "peso: %d MB, %s%% de um núcleo (sem placa de vídeo)\n", $1/1024, $2}'
pkill -TERM -f "^$casa/Claudenete"; for i in $(seq 20); do viva || break; sleep 0.25; done
! viva && [ ! -e "$conf/jeito.json" ]; caso "sai limpa" $?
saida=$(for e in UserPromptSubmit PreToolUse Stop Interrupt SessionEnd; do manda $e; done); [ -z "$saida" ]; caso "com ela fechada, os hooks terminam rápido e em silêncio" $? "$saida"
manda SessionStart; espera Ociosa; caso "abre junto com o Claude" $? "$(estado)"
pkill -TERM -f "^$casa/Claudenete"; sleep 2
saida=$(timeout 120 bash "$repo/publico/instalar.sh" 2>&1); caso "reinstala por cima" $? "$saida"
grep -q Fofinha "$conf/config.json"; caso "as preferências ficam" $?
echo "diário: $(head -c 1500 "$conf/diario.txt")"
pkill -TERM -f "^$casa/Claudenete"
echo "$falhas falhas"; exit $falhas
