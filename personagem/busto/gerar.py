"""Faz tudo o que o app toca, do zero: as caras, os cinco bustos e as sequências (uns três minutos).

Uso: python gerar.py [pasta] [sequências]     (sem dizer quais, faz todas e o resto; dizendo, só elas e as caras)
(BLENDER_EXE aponta para o Blender, se ele não estiver no lugar de sempre)
Sem pasta, sai em personagem/pronto, que fica fora do git: é de lá que o app pega o busto.zip ao compilar.
As outras pastas são a obra: caras/<nome>.png, com _meio e _fechado para piscar, e uma por sequência.
No busto.zip, os quadros e as caras já vão do jeito que app/Busto.cs usa, para abrir sem demora.
"""
import json
import os
import shutil
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

from caras import CARAS, EXTRAS
from blocos import compactar

AQUI = Path(__file__).resolve().parent
PRONTO = AQUI.parent / "pronto"
SEQUENCIAS = dict(parada="parada", notebook="digitar", soprar="soprar", bocejar="bocejar", tonta="tonta", celular="celular", esforco="esforco", cafe="cafe", toctoc="toctoc")
POSES = ("notebook", "celular", "cafe", "toctoc")        # têm busto próprio
BUSTO = dict(notebook="_notebook", esforco="_notebook", celular="_celular", cafe="_cafe", toctoc="_toctoc")      # as outras sequências usam o normal
BLENDER = os.environ.get("BLENDER_EXE", r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe")


def roda(*comando):
    r = subprocess.run([str(c) for c in comando], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode or "Traceback" in r.stdout + r.stderr:
        sys.exit(f"Falhou: {comando}\n{(r.stdout + r.stderr)[-3000:]}")


def juntos(tarefas, quantos):
    with ThreadPoolExecutor(quantos) as fila:
        list(fila.map(lambda t: roda(*t), tarefas))


def quadro(arquivo):
    """Os pontos como o WPF guarda: azul, verde, vermelho e opacidade, com a cor já multiplicada por ela."""
    p = np.asarray(Image.open(arquivo).convert("RGBA")).astype(np.uint16)
    p[..., :3] = (p[..., :3] * p[..., 3:] + 127) // 255
    return p[..., [2, 1, 0, 3]].astype(np.uint8).tobytes()


# Iguais em app/Busto.cs.
UM, FATIAS, FOLGA = 4096, 4, 20       # sobe e desce em quartos de ponto; anda até 20 pontos para cada lado
X0, Y0, LADO = 369, 200, 300          # o pedaço do desenho que a textura cobre: igual ao pintar_rosto.py
PELE = np.array([220, 238, 254])


def cara(arquivo, escala, rosto):
    """Quanto cada ponto da cara muda a cor lisa da pele, no tamanho da sequência e com folga para andar."""
    return amostra(np.asarray(Image.open(arquivo).convert("RGB"))[..., ::-1], PELE, PELE, escala, rosto)


def amostra(t, fundo, divisor, escala, rosto):
    """A textura na grade do app. fundo: o que há fora dela; divisor: o valor que conta como inteiro."""
    t = t.astype(np.int64)
    lado = len(t)

    def faixas(inicio, passos, passo, zero):
        def ponto(v):
            return round((v / escala - zero) * lado / LADO)
        return np.array([(ponto(inicio + k * passo), ponto(inicio + k * passo + 1)) for k in range(passos)])
    x0, y0, x1, y1 = rosto
    ls = faixas(y0 - FOLGA, (y1 - y0 + 2 * FOLGA) * FATIAS, 1 / FATIAS, Y0)
    cs = faixas(x0 - FOLGA, x1 - x0 + 2 * FOLGA, 1, X0)
    borda = max(0, -ls.min(), -cs.min(), ls.max() - lado, cs.max() - lado)
    cheia = np.tile(fundo, (lado + 2 * borda, lado + 2 * borda, 1))
    cheia[borda:borda + lado, borda:borda + lado] = t
    soma = np.pad(cheia.cumsum(0).cumsum(1), ((1, 0), (1, 0), (0, 0)))
    (a, b), (c, d) = (ls + borda).T, (cs + borda).T
    total = soma[b][:, d] - soma[a][:, d] - soma[b][:, c] + soma[a][:, c]
    area = ((b - a)[:, None] * (d - c))[..., None]
    pontos = np.zeros((len(ls), len(cs), 4), "<i2")
    pontos[..., :t.shape[2]] = total * UM // area // divisor
    return pontos.tobytes()


def empacotar(pasta):
    fichas = {n: json.loads((pasta / n / "sequencia.json").read_text()) for n in SEQUENCIAS}
    f = fichas["parada"]
    assert all((g["largura"], g["altura"], g["por_segundo"], g["rosto"]) == (f["largura"], f["altura"], f["por_segundo"], f["rosto"]) for g in fichas.values())
    tarefas = [(f"{n}/{q}_{k:02}", quadro, (pasta / n / f"{q}_{k:02}.png",)) for n, g in fichas.items() for k in range(len(g["sobe"])) for q in ("liso", "tapado")]
    tarefas += [(f"caras/{a.stem}", cara, (a, f["largura"] / 1024, f["rosto"])) for a in sorted((pasta / "caras").glob("*.png"))]
    def entradas():
        for n, g in fichas.items():
            yield f"{n}/sequencia.json", json.dumps(g)
        with ThreadPoolExecutor(6) as fila:
            for i in range(0, len(tarefas), 18):
                lote = tarefas[i:i + 18]
                for (nome, _, _), pontos in zip(lote, fila.map(lambda t: t[1](*t[2]), lote)):
                    yield nome, pontos
    compactar(pasta / "busto.zip", entradas(), fichas)


def main():
    pasta, so = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else PRONTO, sys.argv[2:]
    caras, obra = pasta / "caras", pasta / "obra"
    for p in (caras, obra):
        p.mkdir(parents=True, exist_ok=True)
    piscadas = [(n, *p) for n in CARAS for p in ((), ("meio",), ("fechado",)) if not (p and n == "cochilando")] + [(n,) for n in EXTRAS]
    juntos([(sys.executable, AQUI / "pintar_rosto.py", caras / ("_".join(t) + ".png"), *t) for t in piscadas]
           + [(sys.executable, AQUI / f"pintar_{p}.py", obra / f"{p}.png") for p in ("cabelo", "sueter") if not so], 8)
    shutil.copy(caras / "neutral.png", obra / "rosto.png")
    base = (BLENDER, "-b", "--factory-startup")
    if not so:
        juntos([(*base, "-P", AQUI / "montar_busto.py", "--", obra, "0", "64", *extra) for extra in ((), *((p,) for p in POSES))], 3)
    juntos([(*base, obra / f"busto{BUSTO.get(nome, '')}.blend", "-P", AQUI / "animar.py", "--", pasta / nome, f"{k}/{partes}", tipo)
            for nome, tipo in SEQUENCIAS.items() if not so or nome in so for partes in (4 if nome in ("celular", "esforco", "cafe") else 2,) for k in range(partes)], 3)
    empacotar(pasta)


if __name__ == "__main__":
    main()
