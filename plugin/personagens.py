"""Confere os três pacotes locais e, com --gravar, atualiza a lista do app."""
import argparse
import hashlib
import json
from pathlib import Path

raiz = Path(__file__).resolve().parents[1]
lista = raiz / "app" / "personagens.json"
opcoes = argparse.ArgumentParser(description=__doc__)
opcoes.add_argument("--gravar", action="store_true")
args = opcoes.parse_args()
itens = json.loads(lista.read_text(encoding="utf-8"))
faltam = False
for item in itens:
    item["arquivo"] = item["id"] + ".bicho"
    item["url"] = "https://github.com/jubzztv-glitch/claudenete/releases/download/personagens-1/" + item["arquivo"]
    arquivo = raiz / "personagem" / "pronto" / item["arquivo"]
    if not arquivo.is_file():
        print(f"Falta {arquivo.name}")
        faltam = True
        continue
    with arquivo.open("rb") as dados:
        item["sha256"] = hashlib.file_digest(dados, "sha256").hexdigest()
    item["bytes"] = arquivo.stat().st_size
    print(arquivo.name, item["bytes"], item["sha256"])
if faltam:
    raise SystemExit(1)
if args.gravar:
    lista.write_text(json.dumps(itens, indent=2) + "\n", encoding="utf-8", newline="\n")
