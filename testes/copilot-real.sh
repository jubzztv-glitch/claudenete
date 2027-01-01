#!/usr/bin/env bash
# O Copilot de verdade, sem conta, com um modelo de mentira: ela acorda enquanto ele pensa, e os registros chegam?
#   xvfb-run -a bash testes/copilot-real.sh <programa> <copilot>
programa=$1 copilot=$2 falhas=0
aqui=$(cd "$(dirname "$0")" && pwd); obra=$(mktemp -d); projeto=$HOME/projeto-copilot; mkdir -p "$projeto"; git -C "$projeto" init -q
caso() { if [ "$2" = 0 ]; then echo "ok    $1"; else echo "FALHA $1: $3"; falhas=$((falhas + 1)); fi; }
mkdir -p "$HOME/.copilot"
dotnet run "$aqui/ligar-copilot.cs" -- "$programa" "$projeto" || exit 1
cat "$HOME/.copilot/hooks/claudenete.json"
cat > "$obra/comando" <<FIM
env | grep -E '^(TMPDIR|HOME|DISPLAY|XDG_|COPILOT_[A-Z]+=)' | cut -c1-120; pwd
'$programa' --registrar Copilot nota n1 'Anotação' 'sem confirmação'; echo "nota=\$?"
timeout 6 '$programa' --registrar Copilot bug b1 'Bug' 'com confirmação' & sleep 4
xwininfo -root -tree | grep -q 'Aprovar registro' && echo avulsa=sim || echo avulsa=nao
wait \$!; echo "bug=\$?"
FIM
python3 "$aqui/modelo-falso.py" "$obra/comando" "$obra/modelo.txt" & modelo=$!
"$programa" > "$obra/ela.txt" 2>&1 & ela=$!
for _ in $(seq 40); do curl -s -H X-Claudenete:1 http://127.0.0.1:48217/estado >/dev/null && break; sleep 0.5; done
export COPILOT_PROVIDER_BASE_URL=http://127.0.0.1:48300/v1 COPILOT_MODEL=falso COPILOT_OFFLINE=true COPILOT_AUTO_UPDATE=false
"$copilot" --version
tmux new-session -d -s c -x 150 -y 45 -c "$projeto" "$copilot --allow-all --log-level debug --log-dir $obra/logs 2>$obra/erro.txt"
sleep 8; tmux capture-pane -pt c | grep -v '^ *$'
if tmux capture-pane -pt c | grep -qi trust; then tmux send-keys -t c Enter; sleep 4; fi
tmux send-keys -t c -l 'registre um bug'; sleep 1; tmux send-keys -t c Enter
for _ in $(seq 60); do echo "$(date +%T) $(curl -s -m 2 -H X-Claudenete:1 http://127.0.0.1:48217/estado)"; sleep 0.5; done | tee "$obra/estados.txt" | awk '{h=$1; $1=""; if ($0 != a) print h $0; a=$0}'
tmux capture-pane -pt c | grep -v '^ *$'
grep -q Trabalhando "$obra/estados.txt"; caso "trabalha enquanto o Copilot pensa" $? "$(tail -n1 "$obra/estados.txt")"
grep -q Terminou "$obra/estados.txt"; caso "percebe que o Copilot terminou" $? "$(tail -n1 "$obra/estados.txt")"
grep -q 'nota=0' "$obra/modelo.txt"; caso "anotação sem confirmação" $? "$(cat "$obra/modelo.txt")"
grep -q 'bug=124' "$obra/modelo.txt"; caso "bug espera a aprovação no sininho" $? "$(cat "$obra/modelo.txt")"
grep -q 'avulsa=nao' "$obra/modelo.txt"; caso "sem janela avulsa" $? "$(cat "$obra/modelo.txt")"
echo "TMPDIR do Copilot: $(grep -ohE 'TMPDIR=[^ ]*' "$obra/modelo.txt" | head -n1)"
if [ $falhas != 0 ]; then cat "$obra/modelo.txt" "$obra/erro.txt" "$obra/ela.txt"; grep -rhi 'hook' "$obra/logs" | cut -c1-400 | tail -n 60; fi
tmux kill-server; kill $modelo $ela; exit $falhas
