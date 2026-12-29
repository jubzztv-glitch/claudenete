#!/usr/bin/env bash
# Grava o vídeo do README com a Claudenete que está no ar, numa máquina descartável (.github/workflows/filmar.yml), com projetos de exemplo.
#   bash testes/filmar.sh <pasta de saída>
# Sai filme.mp4 e momentos.txt, com o segundo e o lugar de cada clique e o começo de cada cena, para as legendas.
set -u
[ "${CI:-}" = true ] || { echo "Só para máquina descartável."; exit 2; }
mkdir -p "$1"; saida=$(cd "$1" && pwd); repo=$(cd "$(dirname "$0")/.." && pwd)
largura=1100 altura=620 ela_x=30 ela_y=205 ela_l=400

export HOME=/home/demo DISPLAY=:77 CLAUDENETE_SIM=1 DISABLE_AUTOUPDATER=1 CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC=1 GTK_THEME=Adwaita:dark
export ANTHROPIC_BASE_URL=http://127.0.0.1:9999 ANTHROPIC_API_KEY=chave-de-mentira-0123456789012345
mkdir -p "$HOME/.local/bin" "$HOME/.config/Claudenete"; export PATH=$HOME/.local/bin:$PATH; cd "$HOME"
curl -fsS https://downloads.claude.ai/claude-code-releases/2.1.330/linux-x64/claude -o "$HOME/.local/bin/claude"; chmod +x "$HOME/.local/bin/claude"
for p in code idea paplay; do printf '#!/bin/sh\n' > "$HOME/.local/bin/$p"; chmod +x "$HOME/.local/bin/$p"; done
echo "{\"X\":$ela_x,\"Y\":$ela_y,\"Largura\":$ela_l,\"AbrirEm\":\"VS Code\"}" > "$HOME/.config/Claudenete/config.json"

python3 - <<'P'
import json, os, time
casa = os.environ["HOME"]; projetos = {}
for nome, horas in ("loja-de-bolos", 0.02), ("meu-jogo", 0.1), ("tcc", 0.3), ("receitas", 5.1), ("site-da-banda", 73):
    pasta = f"{casa}/projetos/{nome}"; os.makedirs(pasta); projetos[pasta] = {"hasTrustDialogAccepted": True}
    guardada = f"{casa}/.claude/projects/{pasta.replace('/', '-')}"; os.makedirs(guardada)
    with open(guardada + "/a.jsonl", "w") as f: f.write(json.dumps({"type": "user", "cwd": pasta}) + "\n")
    quando = time.time() - horas * 3600; os.utime(guardada + "/a.jsonl", (quando, quando))
json.dump({"hasCompletedOnboarding": True, "theme": "dark", "projects": projetos,
           "customApiKeyResponses": {"approved": [os.environ["ANTHROPIC_API_KEY"][-20:]], "rejected": []}}, open(casa + "/.claude.json", "w"))
P

Xvfb :77 -screen 0 ${largura}x${altura}x24 >/dev/null 2>&1 & sleep 1
eval "$(dbus-launch --sh-syntax)"
mutter --x11 --sm-disable >/dev/null 2>&1 & sleep 3
python3 "$repo/testes/anthropic_de_mentira.py" 9999 &
xdotool mousemove 900 560
curl -fsSL https://raw.githubusercontent.com/jubzztv-glitch/claudenete/main/instalar.sh | timeout 240 bash || exit 1

evento() { # nome, projeto, mais
    curl -s --noproxy '*' -H X-Claudenete:1 http://127.0.0.1:48217/evento \
        --data-binary "{\"hook_event_name\":\"$1\",\"session_id\":\"$2\",\"cwd\":\"$HOME/projetos/$2\"${3:-}}"
}
agora() { python3 -c "import time; print(f'{time.time() - $comeco:.2f}')"; }
cena() { echo "cena $(agora) $*" >> "$saida/momentos.txt"; }
vai() { # leva o mouse até lá como uma mão levaria
    xdotool $(python3 - "$1" "$2" "$(xdotool getmouselocation --shell | tr '\n' ' ')" <<'P'
import re, sys
x, y = int(sys.argv[1]), int(sys.argv[2]); de = dict(re.findall(r"(X|Y)=(\d+)", sys.argv[3])); a, b = int(de["X"]), int(de["Y"])
passos = max(12, int(((x - a) ** 2 + (y - b) ** 2) ** 0.5 / 12))
for i in range(1, passos + 1):
    t = i / passos; t = t * t * (3 - 2 * t)
    print("mousemove", round(a + (x - a) * t), round(b + (y - b) * t), "sleep", 0.016)
P
    )
}
clica() { vai "$1" "$2"; sleep 0.35; echo "clique $(agora) $1 $2" >> "$saida/momentos.txt"; xdotool click 1; }

evento UserPromptSubmit tcc ',"prompt":"Revisar o capítulo 2"'
evento UserPromptSubmit meu-jogo ',"prompt":"Pulo do chefe final"'
evento UserPromptSubmit loja-de-bolos ',"prompt":"Corrigir o carrinho"'
sleep 6

meio=$((ela_x + ela_l / 2)); base=$((ela_y + ela_l * 976 / 1024)); topo=$((base - 64))
ffmpeg -loglevel error -y -f x11grab -draw_mouse 1 -framerate 20 -video_size ${largura}x$altura -i :77 -c:v libx264 -preset ultrafast -crf 6 -pix_fmt yuv444p "$saida/filme.mp4" </dev/null & filme=$!
comeco=$(date +%s.%N); : > "$saida/momentos.txt"
cena trabalhando; sleep 3.2
cena terminou; evento Stop loja-de-bolos; sleep 5
cena conversas; clica $((ela_x + ela_l * 864 / 1024)) $((ela_y + ela_l * 105 / 1024)); sleep 1; vai $((ela_x + ela_l + 150)) $((ela_y + 115)); sleep 2.8
cena projetos; clica $((meio - 38)) $((base - 35)); sleep 1.4; clica $((meio - 50)) $((topo - 118)); sleep 2
cena terminal; clica $((meio - 50)) $((topo - 41))
for i in $(seq 40); do janela=$(xdotool search --onlyvisible --class gnome-terminal | tail -n1); [ -n "$janela" ] && break; sleep 0.05; done
foco() { echo "foco $(agora) terminal=$janela ativa=$(xprop -root _NET_ACTIVE_WINDOW | grep -o '0x.*') $(xdotool getwindowgeometry "$janela" | tr '\n' ' ') $(xprop -id "$janela" _NET_WM_USER_TIME _NET_WM_STATE _GTK_FRAME_EXTENTS | tr '\n' ' ')"; }
foco; sleep 0.3; foco; xdotool windowsize "$janela" 590 440; sleep 0.1; xdotool windowmove "$janela" 465 70 windowactivate "$janela"; vai 900 590; foco; sleep 1.6
xdotool type --delay 55 "Nova receita: bolo de cenoura"; sleep 0.5; xdotool key Return; sleep 3.5
cena fim; kill -INT $filme; wait $filme
cat "$saida/momentos.txt"; ls -la "$saida"
