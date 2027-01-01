#!/usr/bin/env bash
# Instala no Linux pelos arquivos publicados, sem o Claude Code, numa máquina descartável (.github/workflows/instalar.yml).
#   xvfb-run -a bash testes/instalar.sh
[ "${CI:-}" = true ] || { echo "Só para máquina descartável."; exit 2; }
aqui=$(cd "$(dirname "$0")/.." && pwd) falhas=0
caso() { if [ "$2" = 0 ]; then echo "ok    $1"; else echo "FALHA $1: $3"; falhas=$((falhas + 1)); fi; }
casa_nova() { HOME=$(mktemp -d); [ -z "${1:-}" ] || mkdir -p "$HOME/$1"; }
export HOME PATH=/usr/bin:/bin CLAUDENETE_SIM=1
unset COPILOT_HOME CODEX_HOME XDG_CONFIG_HOME XDG_DATA_HOME XDG_CACHE_HOME
echo "no PATH: $(command -v claude copilot codex)"
casa_nova
saida=$(bash "$aqui/instalar.sh" 2>&1); [ $? != 0 ] && grep -q 'o Copilot nem o Codex neste computador' <<<"$saida"; caso "sem nenhum agente, explica" $? "$saida"
for jeito in .vscode/extensions/github.copilot-chat-0.99.0 .vscode-insiders/extensions/github.copilot-1.2 .copilot .vscode/extensions/openai.chatgpt-26.5 .codex; do
    casa_nova "$jeito"
    # Sem terminal, ele para na pergunta, antes de baixar.
    saida=$(CLAUDENETE_SIM= setsid bash "$aqui/instalar.sh" 2>&1 </dev/null); grep -q 'Este instalador vai' <<<"$saida"; caso "aceita $jeito" $? "$saida"
done
casa_nova .vscode/extensions/github.copilot-chat-0.99.0
saida=$(cat "$aqui/instalar.sh" | bash 2>&1); [ $? = 0 ] && grep -q -- '- Copilot: conecte' <<<"$saida" && ! grep -q 'já está conectado' <<<"$saida"; caso "instala só com o Copilot do VS Code" $? "$saida $(cat "$HOME/.config/Claudenete/diario.txt" 2>/dev/null)"
[ "$(cat "$HOME/.local/share/Claudenete/versao.txt")" = 1.5.0 ]; caso "é a versão publicada" $?
curl -s -m 3 -H X-Claudenete:1 http://127.0.0.1:48217/estado | grep -q Ociosa; caso "ela abriu e responde" $?
echo "$falhas falhas"; exit $falhas
