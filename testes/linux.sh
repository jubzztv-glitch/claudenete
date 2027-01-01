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
export CODEX_HOME="$HOME/codex d'água" COPILOT_HOME="$HOME/copilot d'água"
export CLAUDENETE_LISTA=$obra/plugin CLAUDENETE_PACOTE=$obra/pacote.tar.gz
casa=$HOME/.local/share/Claudenete conf=$HOME/.config/Claudenete
mkdir -p "$HOME/.local/bin" "$HOME/falsos" "$HOME/projetos/meu projeto é" "$HOME/projetos/nova"

# Programas de mentira anotam como foram chamados.
for p in code windsurf idea gnome-terminal paplay; do printf '#!/bin/sh\nprintf "%%s|" "$PWD" "$@" >> "%s/falsos/%s.txt"; echo >> "%s/falsos/%s.txt"\n' "$HOME" $p "$HOME" $p > "$HOME/.local/bin/$p"; chmod +x "$HOME/.local/bin/$p"; done
export PATH=$HOME/.local/bin:$PATH

Xvfb :77 -screen 0 1400x900x24 >/dev/null 2>&1 & export DISPLAY=:77; sleep 1
eval "$(dbus-launch --sh-syntax)"
case $gerente in mutter) mutter --x11 --sm-disable >/tmp/gerente.txt 2>&1 & ;; *) $gerente >/tmp/gerente.txt 2>&1 & ;; esac
sleep 3; echo "gerenciador: $(xprop -root _NET_SUPPORTING_WM_CHECK 2>/dev/null | grep -oE '0x[0-9a-f]+' | head -n1 | xargs -I{} xprop -id {} _NET_WM_NAME 2>/dev/null)"
xsetroot -solid '#6a7f94' 2>/dev/null

saida=$(bash "$repo/instalar.sh" 2>&1); [ $? != 0 ] && grep -q 'Não achei o Claude Code' <<<"$saida"; caso "sem Claude Code, explica" $? "$saida"
printf '#!/bin/sh\n' > "$HOME/.local/bin/copilot"; chmod +x "$HOME/.local/bin/copilot"
saida=$(bash "$repo/instalar.sh" 2>&1); [ $? = 0 ] && grep -q 'Copilot: conecte' <<<"$saida" && ! grep -q 'já está conectado' <<<"$saida" && viva; caso "instala só com o Copilot" $? "$saida $(cat "$conf/diario.txt" 2>/dev/null)"
pkill -TERM -f "^$casa/Claudenete"; for i in $(seq 20); do viva || break; sleep 0.25; done
rm -rf "$casa" "$conf" "$HOME/.local/bin/copilot" "$HOME/.local/bin/claudenete" "$HOME/.config/autostart/claudenete.desktop"
curl -fsS "https://downloads.claude.ai/claude-code-releases/$versao_claude/linux-x64/claude" -o "$HOME/.local/bin/claude" && chmod +x "$HOME/.local/bin/claude"
versao_claude=$(claude --version | cut -d' ' -f1); echo "Claude Code $versao_claude"
if [ "$(printf '%s\n2.1.260\n' "$versao_claude" | sort -V | head -n1)" != 2.1.260 ]; then
    saida=$(bash "$repo/instalar.sh" 2>&1); [ $? != 0 ] && grep -q "precisa do 2.1.260" <<<"$saida"; caso "Claude Code antigo, pede para atualizar" $? "$saida"
    exit $falhas
fi
saida=$(cat "$repo/instalar.sh" | timeout 120 bash 2>&1); caso "instala pelo curl | bash" $? "$saida $(cat "$conf/diario.txt" 2>/dev/null)"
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
case ${LANG:-} in pt_BR*) curl --connect-timeout 0.3 file:///dev/null 2>/dev/null; [ $? = 2 ]; caso "em português, este curl recusa 0.3 (é o que o teste precisa)" $? "$(locale 2>&1 | head -n2; curl --version | head -n1)" ;; esac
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
# Pela lista do sistema: o xdotool também acha a moldura, que tem o mesmo nome, e se perde com acento no título.
chamada() { local id; for id in $(xprop -root _NET_CLIENT_LIST | grep -oE '0x[0-9a-f]+'); do xprop -id "$id" _NET_WM_NAME 2>/dev/null | grep -q "$1" && { echo "$id"; return; }; done; }
# O xdotool soma a barra de título duas vezes. O xwininfo diz onde o conteúdo começa.
onde() { xwininfo -id "$1" | awk -v p="$2" '/Absolute upper-left X/{print p "X=" $NF} /Absolute upper-left Y/{print p "Y=" $NF} /^ *Width:/{print p "WIDTH=" $NF} /^ *Height:/{print p "HEIGHT=" $NF}'; }
clica() { xdotool mousemove "$1" "$2"; sleep 0.4; xdotool click 1; sleep 0.8; }
medir; echo "janela ${JWIDTH}x$JHEIGHT em $JX,$JY"
[ "$JWIDTH" = 340 ] && [ $((JX + JWIDTH)) -gt 1300 ] && [ $((JY + JHEIGHT)) -gt 780 ]; caso "aparece no canto de baixo" $? "$JX,$JY ${JWIDTH}x$JHEIGHT"
xprop -id "$(janela)" _NET_WM_STATE | grep -q ABOVE; caso "fica por cima das outras" $? "$(xprop -id "$(janela)" _NET_WM_STATE)"
(antesx=$JX antesy=$JY; xdotool mousemove $((JX + 100)) $((JY + 120)) mousedown 1; for i in $(seq 1 20); do xdotool mousemove $((JX + 100 - i * 15)) $((JY + 120 - i * 8)); sleep 0.02; done; xdotool mouseup 1)
sleep 1; antes="$JX $JY"; set -- $antes; medir; [ $(($1 - JX)) = 300 ] && [ $(($2 - JY)) = 160 ]; caso "arrasta certinho" $? "de $antes para $JX $JY"
grep -q "\"X\":$JX,\"Y\":$JY" "$conf/config.json"; caso "lembra onde ficou" $? "$(cat "$conf/config.json")"
xterm -T fundo -geometry 200x62+0+0 -e sleep 900 2>/dev/null & fundo=$!; sleep 2
lugar() { xprop -root _NET_CLIENT_LIST_STACKING | grep -oE '0x[0-9a-f]+' | grep -nxF "$(printf '0x%x' "$1")" | cut -d: -f1; } # quanto maior, mais na frente
por_cima() { # clica no programa que está embaixo dela e vê quem ficou na frente
    local dela baixo; baixo=$(xdotool search --onlyvisible --name '^fundo$' | tail -n1); sleep 1; clica 60 400; sleep 0.5; dela=$(lugar "$(janela)"); foto "por-cima-$1"
    [ "$(xdotool getactivewindow)" = "$baixo" ] && [ "${dela:-0}" -gt "$(lugar "$baixo")" ]; caso "clique no programa de baixo não a cobre: $2" $? "ela em ${dela:-?}, ele em $(lugar "$baixo"), $(xprop -id "$(janela)" _NET_WM_STATE)"
}
por_cima 1 "recém-aberta"
botao() { medir; xdotool mousemove $((JX + JWIDTH / 2)) $((JY + JHEIGHT / 2)); sleep 0.6; clica $((JX + JWIDTH / 2 + ($1 - 3) * 38)) $((JY + JHEIGHT - 35)); }
ela=$(janela); botao 4; xprop -id "$ela" _NET_WM_STATE | grep -q HIDDEN; caso "minimiza" $?; claudenete; sleep 1.5; por_cima 2 "depois de minimizar"
botao 5; [ -z "$(janela)" ]; caso "esconde" $?; claudenete; sleep 1.5; por_cima 3 "depois de esconder"
manda PermissionRequest '' s7; sleep 1.5; balao=$(xdotool search --onlyvisible --name '^Aviso da Claudenete$' | head -n1); jeito=$(xprop -id "$balao" _NET_WM_STATE 2>&1); foto por-cima-4
grep -q ABOVE <<<"$jeito" && grep -q SKIP_TASKBAR <<<"$jeito"; caso "o balão de aviso também fica por cima, e fora da barra" $? "$jeito"
manda SessionEnd '' s7; kill $fundo; sleep 1; medir
xdotool mousemove $((JX + 100)) $((JY + 120)) mousedown 1; for i in 1 2 3 4 5 6 7 8; do xdotool mousemove_relative -- $(((i % 2 * 2 - 1) * 90)) 0; sleep 0.06; done; xdotool mouseup 1
espera tonta; caso "fica tonta no chacoalho" $? "$(estado)"; foto 5-tonta; sleep 4; medir
xdotool mousemove $((JX + 150)) $((JY + 150)) click 4 click 4 click 4; sleep 1; largura=$JWIDTH; medir; [ "$JWIDTH" -gt $((largura + 40)) ]; caso "cresce na roda do mouse" $? "$largura para $JWIDTH"
xdotool mousemove $((JX + 3)) $((JY + 3)); sleep 0.5; xdotool mousedown 1; for i in $(seq 1 10); do xdotool mousemove_relative 5 5; sleep 0.03; done; xdotool mouseup 1; sleep 1
largura=$JWIDTH direita=$((JX + JWIDTH)); medir; [ "$JWIDTH" -lt $((largura - 30)) ] && [ $((JX + JWIDTH - direita)) -ge -2 ] && [ $((JX + JWIDTH - direita)) -le 2 ]; caso "encolhe pela moldura, com o outro lado parado" $? "$largura para $JWIDTH, direita $direita para $((JX + JWIDTH))"

medir
# Deixa livre o lado direito da Central.
xdotool mousemove $((JX + 90)) $((JY + 100)) mousedown 1
for i in $(seq 10); do xdotool mousemove_relative 29 0; sleep .04; done
xdotool mouseup 1; sleep 1
botao 3; sleep 0.5; foto 6-opcoes
topo=$((JY + JHEIGHT - 56 - 8))
central=$(chamada 'Central da Claudenete')
eval "$(onde "$central" C)"
clica $((CX + 706)) $((CY + 393)); foto 6-sem-paineis # recolhe os painéis de baixo
clica $((CX + 684)) $((CY + 167))
xdotool key Home Down Down Return; sleep 0.5; foto 7-escolheu
clica $((CX + 718)) $((CY + 495)); foto 7-fofinha
grep -q Fofinha "$conf/config.json"; caso "troca para a Fofinha no menu" $? "$(cat "$conf/config.json")"
manda UserPromptSubmit ',"prompt":"oi"' | python3 -c 'import json,sys; d=json.load(sys.stdin)["hookSpecificOutput"]; assert "Fofinha" in d["additionalContext"]'; caso "o Claude recebe o jeito dela" $?
xdotool key alt+F4; sleep 0.5
mkdir -p "$HOME/.claude/projects/x"; printf '{"type":"user","cwd":"%s"}\n' "$HOME/projetos/meu projeto é" > "$HOME/.claude/projects/x/a.jsonl"
meio() { echo $((JX + JWIDTH / 2 + $1)); }
botao 2; sleep 1.5; foto 8-projetos; clica $(meio -60) $((topo - 81)); foto 9-abrir-com; clica $(meio -60) $((topo - 165))
sleep 1; grep -q "|$HOME/projetos/meu projeto é|" "$HOME/falsos/code.txt" 2>/dev/null; caso "abre o projeto no VS Code" $? "$(cat "$HOME/falsos/code.txt" 2>&1)"
botao 2; sleep 1.5; antes="$JX $JY $JWIDTH"; clica $(meio -60) $((topo - 107)); xdotool click 4; sleep 0.5; medir; [ "$antes" = "$JX $JY $JWIDTH" ]; caso "clique e roda no vazio da lista não mexem nela" $? "$antes para $JX $JY $JWIDTH"
clica $(meio -60) $((topo - 81)); foto 10-ultimo-usado; clica $(meio -60) $((topo - 41))
sleep 1; grep -q -- "--working-directory=$HOME/projetos/meu projeto é|--|bash|-ic|exec '$HOME/.local/bin/claude'|" "$HOME/falsos/gnome-terminal.txt" 2>/dev/null; caso "abre o projeto no terminal" $? "$(cat "$HOME/falsos/gnome-terminal.txt" 2>&1)"
botao 2; sleep 1.5; clica $(meio -60) $((topo - 81)); clica $(meio -60) $((topo - 103))
sleep 1; grep -q "|$HOME/projetos/meu projeto é|" "$HOME/falsos/idea.txt" 2>/dev/null; caso "abre o projeto no IntelliJ" $? "$(cat "$HOME/falsos/idea.txt" 2>&1)"
botao 2; sleep 1.5; clica $(meio -60) $((topo - 32)); sleep 3; foto 11-outra-pasta
xdotool search --onlyvisible --name 'Escolha a pasta' >/dev/null; caso "a janela de escolher pasta abre" $? "$(xdotool search --onlyvisible --name . getwindowname %@ 2>/dev/null | tr '\n' ';')"
xdotool key Escape; sleep 1

# O Claude Code de verdade, num terminal de verdade, falando com uma API de mentira. Quem conta tudo a ela são os hooks do plugin.
manda SessionEnd; manda SessionEnd '' s2
python3 "$repo/testes/anthropic_de_mentira.py" 9999 & api=$!
export ANTHROPIC_BASE_URL=http://127.0.0.1:9999 ANTHROPIC_API_KEY=chave-de-mentira-0123456789012345 CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC=1
python3 - <<'P'
import json, os
casa = os.environ["HOME"]; arquivo = casa + "/.claude.json"
d = json.load(open(arquivo)) if os.path.exists(arquivo) else {}
d.update({"hasCompletedOnboarding": True, "theme": "dark", "customApiKeyResponses": {"approved": [os.environ["ANTHROPIC_API_KEY"][-20:]], "rejected": []}})
d.setdefault("projects", {}).update({f"{casa}/projetos/{p}": {"hasTrustDialogAccepted": True} for p in ("nova", "meu projeto é")})
json.dump(d, open(arquivo, "w"))
P
terminal() { if [ "$gerente" = mutter ]; then /usr/bin/gnome-terminal --window --working-directory="$1" -- bash -ic "exec claude" 2>/dev/null; else (cd "$1" && exec xterm -fa Monospace -e claude) >/dev/null 2>&1 & fi; sleep 6; xdotool getactivewindow; }
janela_a=$(terminal "$HOME/projetos/nova"); janela_b=$(terminal "$HOME/projetos/meu projeto é"); foto 12-claude
[ -n "$janela_a" ] && [ "$janela_a" != "$janela_b" ]; caso "dois terminais com o Claude" $? "$janela_a $janela_b"
pede() { xdotool type --delay 30 "$1"; sleep 0.5; xdotool key Return; }
pede "conte uma historia"; espera Trabalhando; caso "o Claude de verdade a põe para trabalhar" $? "$(estado)"
sleep 3; foto 13-digitando; xdotool key Escape; espera Ociosa; caso "percebe a interrupção" $? "$(estado)"; foto 14-interrompido
xdotool key ctrl+c; sleep 1; pede "conte outra"; espera Pedido; sleep 1; xdotool key Escape; espera Ociosa; caso "percebe a interrupção antes da resposta" $? "$(estado)"; foto 15-interrompido-cedo
xdotool key ctrl+c; sleep 1; pede "conte mais uma"; espera Trabalhando
if [ "$gerente" = mutter ]; then xdotool key ctrl+shift+t; sleep 2; fi # outra aba na frente da conversa
xdotool windowactivate --sync "$janela_a"; sleep 1; medir
clica $((JX + JWIDTH / 2)) $((JY + JHEIGHT / 3)); sleep 1.5; foto 16-foi-ao-terminal
[ "$(xdotool getactivewindow)" = "$janela_b" ]; caso "clique nela vai ao terminal da conversa" $? "$(xdotool getactivewindow), e não $janela_b"
xdotool getwindowname "$janela_b" | grep -q Claude; caso "e à aba certa" $? "$(xdotool getwindowname "$janela_b")"
pkill -x claude; sleep 2; kill $api; manda SessionEnd

# Uma conversa dentro de um editor parente do VS Code: o clique vai a ele, e não ao VS Code.
cp /bin/bash /tmp/windsurf; /tmp/windsurf -c '(exec -a claude sleep 40) & echo $! > /tmp/dentro; wait' & editor=$!; sleep 1
mkdir -p "$HOME/.claude/sessions"; printf '{"sessionId":"s9","pid":%s,"cwd":"%s","entrypoint":"claude-vscode","status":"busy","statusUpdatedAt":1}' "$(cat /tmp/dentro)" "$HOME/projetos/meu projeto é" > "$HOME/.claude/sessions/s9.json"
sleep 5; manda PermissionRequest '' s9; sleep 1; medir; clica $((JX + JWIDTH / 2)) $((JY + JHEIGHT / 3)); sleep 1
grep -q "|$HOME/projetos/meu projeto é|" "$HOME/falsos/windsurf.txt" 2>/dev/null; caso "clique nela vai ao editor certo" $? "$(cat "$HOME/falsos/windsurf.txt" 2>&1), linhagem $(ps -o comm= -p "$editor")"
manda SessionEnd '' s9; rm -f "$HOME/.claude/sessions/s9.json"; kill "$(cat /tmp/dentro)"

cp /usr/bin/xterm /tmp/joguinho; tocou() { wc -l < "$HOME/falsos/paplay.txt"; }
/tmp/joguinho -T jogo -fullscreen -e sleep 60 2>/dev/null & jogo=$!; sleep 2; xdotool search --onlyvisible --name '^jogo$' windowactivate; sleep 1
cheia() { xprop -id "$(xdotool getactivewindow)" _NET_WM_STATE | grep -q FULLSCREEN; }
cheia || { wmctrl -r jogo -b add,fullscreen; sleep 1; } # nem todo xterm pede tela cheia de um jeito que o gerenciador atenda
cheia; caso "o jogo de mentira ocupa a tela" $?; foto 17-jogo; antes=$(tocou)
manda PermissionRequest '' s8; sleep 1; [ "$(tocou)" = "$antes" ]; caso "com jogo em tela cheia, não chama" $? "$antes para $(tocou)"
manda Stop '' s8; sleep 1; [ "$(tocou)" -gt "$antes" ]; caso "mas avisa quando termina" $?
kill $jogo; sleep 1.5; antes=$(tocou); manda PermissionRequest '' s8; sleep 1; [ "$(tocou)" -gt "$antes" ]; caso "sem o jogo, volta a chamar" $?
manda SessionEnd '' s8; xdotool mousemove 5 5; sleep 1

# Os outros dois só aparecem depois de instalados. Cada terminal executa o comando que recebeu.
for p in codex copilot; do
    cat > "$HOME/.local/bin/$p" <<'FIM'
#!/usr/bin/env bash
nome=$(basename "$0")
echo "$PWD" > "$HOME/falsos/$nome.txt"
python3 - "$nome" <<'P'
import json, os, subprocess, sys, time
nome = sys.argv[1]
codex = nome == "codex"
casa = os.environ[nome.upper() + "_HOME"]
hooks = json.load(open(casa + ("/hooks.json" if codex else "/hooks/claudenete.json")))["hooks"]
for evento in ("UserPromptSubmit", "Stop", "SessionEnd"):
    if evento != "UserPromptSubmit":
        for _ in range(900):
            if os.path.exists(casa + "/" + evento): break
            time.sleep(.1)
        else: break
    hook = hooks[evento][0]
    comando = hook["hooks"][0]["command"] if codex else hook["bash"]
    dados = json.dumps(dict(session_id=nome, cwd=os.getcwd(), prompt="ação"))
    subprocess.run(["sh" if codex else "bash", "-c", comando], input=dados, text=True, check=True, timeout=4)
P
FIM
    chmod +x "$HOME/.local/bin/$p"
done
cat > "$HOME/.local/bin/gnome-terminal" <<'FIM'
#!/usr/bin/env bash
cd "${1#--working-directory=}" || exit 1
printf '%s\n' "$PWD" > "$HOME/falsos/pasta-terminal.txt"
shift 2
exec xterm -T "teste-${*: -1}" -e "$@"
FIM
chmod +x "$HOME/.local/bin/gnome-terminal"
mkdir -p "$CODEX_HOME" "$COPILOT_HOME"
echo '{"hooks":{"outra":[{"hooks":[{"type":"command","command":"echo meu"}]}]}}' > "$CODEX_HOME/hooks.json"
botao 3
central=$(chamada 'Central da Claudenete')
eval "$(onde "$central" C)"
na_central() { clica $((CX + $1)) $((CY + $2)); }
na_central 83 180 # Bugs cadastra a pasta da lista de projetos
na_central 83 344 # Agentes
na_central 726 104 # chave geral
na_central 532 450; na_central 711 450 # Codex e Copilot
na_central 410 546 # criar bugs, mantendo a confirmação
foto 18-permissoes
na_central 686 346; foto 19-conectar-copilot
[ -f "$COPILOT_HOME/skills/claudenete-registrar/SKILL.md" ] && [ -f "$COPILOT_HOME/hooks/claudenete.json" ] && ! grep -qi pretooluse "$COPILOT_HOME/hooks/claudenete.json"; caso "conecta Copilot sem PreToolUse" $?
na_central 686 310; foto 20-conectar-codex
[ -f "$CODEX_HOME/skills/claudenete-registrar/SKILL.md" ] && grep -q 'evento/Codex' "$CODEX_HOME/hooks.json" && grep -q 'echo meu' "$CODEX_HOME/hooks.json"; caso "conecta Codex sem perder hook" $?
xdotool key alt+F4; sleep 1

abrir_agente() {
    botao 2; sleep 1
    topo=$((JY + JHEIGHT - 64))
    clica "$(meio -60)" $((topo - 81))
    clica "$(meio "$2")" $((topo - 230)); foto "abrir-$1"
    clica "$(meio -60)" $((topo - 41))
    espera Pedido; caso "evento de pedido do $1" $? "$(estado)"
    # As conversas reais do Claude podem ter mudado a ordem dos dois projetos.
    local pasta
    pasta=$(cat "$HOME/falsos/pasta-terminal.txt" 2>/dev/null)
    [[ "$pasta" == "$HOME/projetos/meu projeto é" || "$pasta" == "$HOME/projetos/nova" ]] &&
        grep -Fxq "$pasta" "$HOME/falsos/$1.txt" 2>/dev/null; caso "abre o projeto com $1" $? "$pasta"
    espera Trabalhando; caso "$1 trabalhando" $? "$(estado)"
}
abrir_agente copilot 90
abrir_agente codex 0
foto 21-dois-agentes
touch "$COPILOT_HOME/Stop"; espera Terminou; caso "fim do Copilot" $? "$(estado)"
sleep 1; foto 22-copilot
medir; clica $((JX + JWIDTH / 2)) $((JY + JHEIGHT / 3))
xdotool getactivewindow getwindowname | grep -q copilot; caso "clique vai ao terminal do Copilot com o Codex aberto" $?
touch "$COPILOT_HOME/SessionEnd"; espera Trabalhando; caso "Codex continua trabalhando" $? "$(estado)"
touch "$CODEX_HOME/Stop"; espera Terminou; caso "fim do Codex" $? "$(estado)"
touch "$CODEX_HOME/SessionEnd"; espera Ociosa; caso "os dois encerraram" $? "$(estado)"

avulsa() { chamada 'Claudenete · Aprovar registro'; }
pedir_registro() {
    # Com o 3º argumento, o agente usa outra pasta temporária, como faz o Copilot no terminal.
    local agente=$1 aceitar=$2 chave=pedido-$1${3:-} cliente fila codigo
    (cd "$HOME/projetos/meu projeto é" && { [ -z "${3:-}" ] || export TMPDIR=$(mktemp -d); } && exec timeout 18 "$casa/Claudenete" --registrar "$agente" bug "$chave" "Erro de importação" $'Primeira linha\n$valor e aspas') &
    cliente=$!
    sleep 2; medir; foto "sino-$agente${3:-}"
    [ -z "$(avulsa)" ]; caso "$chave não abre a janela avulsa" $?
    clica $((JX + JWIDTH * 16 / 100)) $((JY + JHEIGHT * 13 / 100))
    fila=$(chamada 'Claudenete.*Aprova'); foto "fila-$agente${3:-}"
    if [ -n "$fila" ]; then
        eval "$(onde "$fila" F)"
        foto "$chave"
        clica $((FX + (aceitar ? 370 : 290))) $((FY + FHEIGHT - 37))
    else caso "mostrou aprovação do $agente" 1; fi
    wait "$cliente"; codigo=$?
    [ "$codigo" = "$((aceitar ? 0 : 4))" ]; caso "registro $chave, aprovar=$aceitar" $? "código $codigo"
}
pedir_registro Copilot 1
pedir_registro Codex 0
pedir_registro Copilot 1 -tmpdir
pedir_registro Copilot 0 -tmpdir-recusado
[ "$(stat -c '%a %F' "$conf/aprovacoes.sock")" = '600 socket' ]; caso "canal de aprovação só da pessoa" $? "$(ls -la "$conf")"
python3 - "$conf/dados/claudenete.db" <<'P'
import sqlite3, sys
with sqlite3.connect(sys.argv[1]) as db:
    assert db.execute("select agente from pedidos where chave like 'pedido-%'").fetchall() == [("Copilot",), ("Copilot",)]
P
caso "só os pedidos aprovados ficaram no banco" $?

# A rotina: um lembrete de verdade, com ela minimizada e a pessoa num terminal.
banco() { python3 - "$conf/dados/claudenete.db" "$1" <<'P'
import json, sqlite3, sys, time
with sqlite3.connect(sys.argv[1], timeout=10) as db:
    id, dados = db.execute("select id,dados from itens join historico using(id,revisao) order by id desc limit 1").fetchone()
    r = json.loads(dados)
    if sys.argv[2] == "vencer":
        # Os ticks do .NET, na hora local.
        agora = int((time.time() - time.timezone + (3600 if time.localtime().tm_isdst > 0 else 0)) * 10**7) + 621355968000000000
        assert db.execute("update agenda set vencimento=?, reserva=0 where id=?", (agora, id)).rowcount == 1
    elif sys.argv[2] == "criado": assert r["Titulo"] == "Revisar" and r["Agenda"], r
    else: assert r["Agenda"]["Concluido"], r
P
}
botao 3; central=$(chamada 'Central da Claudenete'); eval "$(onde "$central" C)"
na_central 83 262; na_central 260 145; na_central 480 166; xdotool type --delay 40 Revisar; sleep 0.3; foto 23-lembrete
na_central 225 427; foto 24-lembretes
saida=$(banco criado 2>&1); caso "cadastra um lembrete" $? "$saida"
xdotool key alt+F4; sleep 1
xterm -T trabalho -geometry 80x20+0+0 -e sleep 300 2>/dev/null & fundo=$!; sleep 1.5
ela=$(janela); botao 4; clica 200 150; trabalho=$(xdotool getactivewindow)
escondida() { xprop -id "$ela" _NET_WM_STATE | grep -q HIDDEN; }
escondida && xdotool getwindowname "$trabalho" | grep -q trabalho; caso "minimizada, com a pessoa no terminal" $? "$(xdotool getwindowname "$trabalho")"
manda UserPromptSubmit ',"prompt":"oi"' s6 >/dev/null; manda Stop '' s6; sleep 2; foto 25-apareceu
! escondida && [ "$(xdotool getactivewindow)" = "$trabalho" ]; caso "aparece para avisar sem tirar o foco" $? "ativa: $(xdotool getactivewindow getwindowname)"
saida=$(banco vencer 2>&1); caso "o lembrete vence" $? "$saida"
for i in $(seq 32); do convite=$(xdotool search --onlyvisible --name 'Agenda$' | head -n1); [ -n "$convite" ] && break; sleep 0.5; done
sleep 1; foto 26-convite
[ -n "$convite" ] && [ "$(xdotool getactivewindow)" = "$trabalho" ]; caso "o lembrete aparece na hora, sem tirar o foco" $? "ativa: $(xdotool getactivewindow getwindowname)"
sleep 1; grep -q lembrete.wav "$HOME/falsos/paplay.txt"; caso "o lembrete toca" $? "$(tail -n 3 "$HOME/falsos/paplay.txt")"
balao=$(xdotool search --onlyvisible --name '^Aviso da Claudenete$' | head -n1); [ -n "$balao" ]; caso "o recado fica até a pessoa ver" $?
if [ -n "$convite" ]; then eval "$(onde "$convite" V)"; clica $((VX + 90)) $((VY + VHEIGHT - 46)); fi
saida=$(banco concluido 2>&1); caso "conclui pelo aviso" $? "$saida"
if [ -n "$balao" ]; then eval "$(onde "$balao" B)"; clica $((BX + BWIDTH - 24)) $((BY + 24)); fi
xdotool mousemove 5 5; sleep 2; foto 27-voltou
escondida; caso "depois do recado, volta a ficar minimizada" $? "$(xprop -id "$ela" _NET_WM_STATE)"
manda SessionEnd '' s6; kill $fundo; claudenete; sleep 1.5
! escondida && [ -n "$(janela)" ]; caso "volta quando a pessoa chama, mesmo depois de se minimizar" $? "$(xprop -id "$ela" _NET_WM_STATE)"

medir; foto 28-antes-de-fechar; botao 5; sleep 1; foto 29-fechou
[ -z "$(janela)" ] && viva; caso "fechar só esconde" $? "$JX,$JY ${JWIDTH}x$JHEIGHT, $(xprop -id "$(janela)" _NET_WM_STATE WM_STATE 2>&1 | tr '\n' ' '), mouse $(xdotool getmouselocation)"
"$casa/Claudenete" --discreta; [ -z "$(janela)" ]; caso "aberta de novo sozinha, continua escondida" $?
(cd / && claudenete); sleep 1.5; [ -n "$(janela)" ]; caso "o comando claudenete a traz de volta" $?
saida=$(bash "$repo/instalar.sh" 2>&1); grep -q 'está aberta' <<<"$saida"; caso "não troca o app com ela aberta" $? "$saida"

ps -o rss=,pcpu= -C Claudenete | awk '{printf "peso: %d MB, %s%% de um núcleo (sem placa de vídeo)\n", $1/1024, $2}'
pkill -TERM -f "^$casa/Claudenete"; for i in $(seq 20); do viva || break; sleep 0.25; done
! viva && [ ! -e "$conf/jeito.json" ]; caso "sai limpa" $?
saida=$(for e in UserPromptSubmit PreToolUse Stop Interrupt SessionEnd; do manda $e; done); [ -z "$saida" ]; caso "com ela fechada, os hooks terminam rápido e em silêncio" $? "$saida"
manda SessionStart; espera Ociosa; caso "abre junto com o Claude" $? "$(estado)"
pkill -TERM -f "^$casa/Claudenete"; sleep 2; inicio=$HOME/.config/autostart/claudenete.desktop; echo X-GNOME-Autostart-enabled=false >> "$inicio"
claudenete; espera Ociosa; caso "o comando claudenete a abre do zero" $? "$(estado)"
# Derrubada à força, o socket velho fica: fechada, abre a janela avulsa; reaberta, volta o sininho.
pkill -KILL -f "^$casa/Claudenete"; sleep 1; [ -S "$conf/aprovacoes.sock" ]; caso "a queda deixa o socket para trás" $?
(cd "$HOME/projetos/meu projeto é" && exec timeout 8 "$casa/Claudenete" --registrar Copilot bug fechada Título Texto) & cliente=$!
sleep 4; foto 30-avulsa; [ -n "$(avulsa)" ]; caso "com ela fechada, a janela avulsa pergunta" $?
wait "$cliente"; claudenete; espera Ociosa; sleep 1.5
pedir_registro Copilot 1 -depois-da-queda
grep -q '^X-GNOME-Autostart-enabled=false' "$inicio"; caso "desligada pelo sistema, continua desligada" $? "$(cat "$inicio" 2>&1)"
pkill -TERM -f "^$casa/Claudenete"; sleep 2
saida=$(timeout 120 bash "$repo/instalar.sh" 2>&1); caso "reinstala por cima" $? "$saida"
grep -q Fofinha "$conf/config.json"; caso "as preferências ficam" $?
echo "diário: $(head -c 1500 "$conf/diario.txt")"
pkill -TERM -f "^$casa/Claudenete"
echo "$falhas falhas"; exit $falhas
