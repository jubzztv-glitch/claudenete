"""Após gerar.py, rode python personagem/busto/guardarroupa.py [pasta]."""
import json
import sys
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor

from gerar import AQUI, BLENDER, BUSTO, PRONTO, SEQUENCIAS, quadro, roda
from blocos import compactar


def render(pasta, estilo, nome):
    cena = pasta / "obra" / ("busto" + BUSTO.get(nome, "") + ".blend")
    roda(BLENDER, "-b", "--factory-startup", cena, "-P", AQUI / "animar.py", "--", pasta / estilo / nome,
         "0/1", SEQUENCIAS[nome], estilo)


def main(pasta):
    estilos = ("curto", "coques")
    with ThreadPoolExecutor(3) as fila:
        tarefas = [fila.submit(render, pasta, e, n) for n in SEQUENCIAS for e in estilos]
        for tarefa in tarefas:
            tarefa.result()
    empacotar(pasta, estilos)


def empacotar(pasta, estilos):
    fichas = {n: json.loads((pasta / n / "sequencia.json").read_text()) for n in SEQUENCIAS}
    def entradas():
        for nome, base in fichas.items():
            for estilo in estilos:
                origem = pasta / estilo / nome
                if json.loads((origem / "sequencia.json").read_text()) != base:
                    raise ValueError(f"Sequência incompatível: {origem}")
                for k in range(len(base["sobe"])):
                    for camada in ("liso", "tapado"):
                        arq = origem / f"{camada}_{k:02}.png"
                        yield f"{estilo}/{nome}/{arq.stem}", quadro(arq)
    compactar(pasta / "figurino.zip", entradas(), fichas)


if __name__ == "__main__":
    main(Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else PRONTO)
