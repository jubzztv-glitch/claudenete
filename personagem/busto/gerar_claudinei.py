"""Faz tudo o que o app toca do Claudinei: as caras, as cenas e as sequências, com cada roupa e cada corte (uns dez minutos).

Uso: python gerar_claudinei.py [roupa/sequência ...]     (dizendo quais, só refaz elas, e as caras; o resto vem da última vez)
Com "caras", refaz só as caras.
Rode antes o gerar.py: o brilho do cabelo é a mesma pintura. A obra fica em personagem/pronto/claudinei, fora do git,
e o pacote em personagem/pronto/claudinei.zip, com nomes <corte>-<roupa>/<sequência>/liso_00. É o formato do PACOTES.md, com
uma entrada a mais por cara: pelos/<cara>, com barba, bigode, sobrancelha e quanto o pelo é escuro.
"""
import json
import os
import shutil
import sys

import numpy as np
from PIL import Image

import caras_nei
from blocos import compactar, poupa
from concurrent.futures import ThreadPoolExecutor
import gestos_nei
from gerar import AQUI, BLENDER, BUSTO, PRONTO, SEQUENCIAS, amostra, cara, juntos, quadro, roda

PASTA = PRONTO / "claudinei"
ROUPAS, CORTES = ("camiseta", "social", "moletom"), ("normal", "careca", "comprido", "baguncado")      # iguais em app/Figurino.cs
PARTES = 2
# Ele não sopra a franja, e tem os gestos dele.
SEQUENCIAS = {n: t for n, t in SEQUENCIAS.items() if n != "soprar"} | {n: n for n in gestos_nei.QUADROS}
BUSTO = BUSTO | dict(cocar="_cocar", bracos="_bracos", adormecer="_sono", dormindo="_sono")


def pelos(arquivo, escala, rosto):
    """Os quatro canais na mesma grade da cara: barba, bigode, sobrancelha e escuro."""
    return amostra(np.asarray(Image.open(arquivo)), np.zeros(4, np.int64), 255, escala, rosto)


def leve(arquivo):
    """O quadro com as beiras arredondadas: são doze roupas e cortes, e o pacote cai um terço."""
    a = quadro(arquivo)
    largo, alto = Image.open(arquivo).size
    return poupa(np.frombuffer(a, np.uint8).reshape(alto, largo, 4)).tobytes()


def empacotar():
    fichas = {n: json.loads((PASTA / ROUPAS[0] / n / "sequencia.json").read_text()) for n in SEQUENCIAS}
    f = fichas["parada"]
    for roupa in ROUPAS:
        for n in SEQUENCIAS:
            if json.loads((PASTA / roupa / n / "sequencia.json").read_text()) != fichas[n]:
                raise ValueError(f"Sequência incompatível: {roupa}/{n}")
    nomes = [f"{a.stem}" for a in sorted((PASTA / "caras").glob("*.png")) if not a.stem.endswith("_pelos")]
    tarefas = [(f"{corte}-{roupa}/{n}/{q}_{k:02}", leve, (PASTA / roupa / n / corte / f"{q}_{k:02}.png",))
               for n, g in fichas.items() for k in range(len(g["sobe"])) for roupa in ROUPAS for corte in CORTES for q in ("liso", "tapado")]
    medida = (f["largura"] / 1024, f["rosto"])
    tarefas += [t for n in nomes for t in ((f"caras/{n}", cara, (PASTA / "caras" / f"{n}.png", *medida)), (f"pelos/{n}", pelos, (PASTA / "caras" / f"{n}_pelos.png", *medida)))]

    def entradas():
        for n, g in fichas.items():
            yield f"{n}/sequencia.json", json.dumps(g)
        with ThreadPoolExecutor(8) as fila:
            for i in range(0, len(tarefas), 48):
                lote = tarefas[i:i + 48]
                for (nome, _, _), pontos in zip(lote, fila.map(lambda t: t[1](*t[2]), lote)):
                    yield nome, pontos
    compactar(PRONTO / "claudinei.zip", entradas(), fichas)


def main(so):
    caras, obra = PASTA / "caras", PASTA / "obra"
    for p in (caras, obra):
        p.mkdir(parents=True, exist_ok=True)
    os.environ["CARAS"] = "caras_nei"
    piscadas = [(n, *p) for n in caras_nei.CARAS for p in ((), ("meio",), ("fechado",)) if not (p and n == "cochilando")] + [(n,) for n in caras_nei.EXTRAS]
    juntos([(sys.executable, AQUI / "pintar_rosto.py", caras / ("_".join(t) + ".png"), *t) for t in piscadas]
           + [(sys.executable, AQUI / "pintar_roupa.py", obra / f"{r}.png", r) for r in ROUPAS], 8)
    shutil.copy(caras / "neutral.png", obra / "rosto.png")
    shutil.copy(PRONTO / "obra" / "cabelo.png", obra / "cabelo.png")
    base = (BLENDER, "-b", "--factory-startup")
    faz = [(r, n) for r in ROUPAS for n in SEQUENCIAS if not so or f"{r}/{n}" in so]
    cenas = sorted({(r, BUSTO.get(n, "").strip("_")) for r, n in faz})
    juntos([(*base, "-P", AQUI / "claudinei.py", "--", obra, r, *([p] if p else [])) for r, p in cenas], 4)
    print("cenas prontas", flush=True)

    def sequencia(t):
        r, n, k = t
        roda(*base, obra / f"nei_{r}{BUSTO.get(n, '')}.blend", "-P", AQUI / "animar.py", "--", PASTA / r / n, f"{k}/{PARTES}", SEQUENCIAS[n])
        print(r, n, f"{k + 1}/{PARTES}", flush=True)
    with ThreadPoolExecutor(5) as fila:
        list(fila.map(sequencia, [(r, n, k) for r, n in faz for k in range(PARTES)]))
    empacotar()
    print("claudinei.zip", (PRONTO / "claudinei.zip").stat().st_size, flush=True)


if __name__ == "__main__":
    main(sys.argv[1:])
