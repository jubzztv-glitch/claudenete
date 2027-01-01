"""Gera os pacotes dos bichos: kyra.bicho, lua.bicho e estrela.bicho, no formato de pacote.py.

Uso: python personagem/bichos/gerar.py [bicho[:pelagem][/cena] ...]
Sem nada, faz os três inteiros. "lua/cafe" refaz só uma cena e monta o pacote de novo. "lua/" só monta.
Precisa do Blender 5.3, do numpy, do pillow e do brotli. As imagens cruas ficam em personagem/pronto/bichos.
"""
import json
import os
import subprocess
import sys
import zlib
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np

AQUI = Path(__file__).resolve().parent
PRONTO = AQUI.parent / "pronto"
OBRA = PRONTO / "bichos"
sys.path[:0] = [str(AQUI), str(AQUI.parent / "busto")]
import cenas
import pacote

BLENDER = os.environ.get("BLENDER_EXE", r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe")
JUNTOS = int(os.environ.get("JUNTOS", "6"))         # quantos Blenders ao mesmo tempo
LARG, ALT = 704, 671
PELAGENS = dict(kyra=[("curto", "", "Pelo curto")], lua=[("longo", "", "Pelo longo")], estrela=[("curto", "", "Pelo curto"), ("persa", "persa", "Persa")])


def cores(bicho, pelagem):
    """As cores ficam no arquivo de cada bicho, que só o Blender importa inteiro: aqui se lê só a lista."""
    import ast
    nome = "PERSA" if pelagem else "CORES"
    for no in ast.parse((AQUI / f"{bicho}.py").read_text(encoding="utf-8")).body:
        if isinstance(no, ast.Assign) and no.targets[0].id == nome:
            return [{k.arg: ast.literal_eval(k.value) for k in c.keywords} for c in no.value.elts]


def fotografa(tarefa):
    bicho, pasta, pelagem, cena = tarefa
    destino = OBRA / bicho / pasta / cena
    destino.mkdir(parents=True, exist_ok=True)
    for velho in destino.iterdir():
        velho.unlink()
    r = subprocess.run([BLENDER, "-b", "--factory-startup", "-P", str(AQUI / "animar.py"), "--", str(OBRA), str(destino), f"{bicho}:{pelagem}" if pelagem else bicho, cena],
                       capture_output=True, text=True, encoding="utf-8", errors="replace")
    if f"PRONTO {bicho} {cena}" not in r.stdout:
        raise SystemExit(f"{bicho} {cena}:\n" + (r.stdout + r.stderr)[-2500:])
    print(bicho, pasta, cena, len(list(destino.iterdir())) // 2, "imagens", flush=True)


def monta(bicho):
    gato = bicho == "estrela"
    lista = cenas.lista(gato)
    ficha = dict(versao=1, id=bicho, largura=LARG, altura=ALT, por_segundo=12,
                 pelagens=[dict(id=pasta, nome=nome, cores=cores(bicho, pelagem)) for pasta, pelagem, nome in PELAGENS[bicho]],
                 sequencias={n: dict(quadros=q, olhos=pisca, fala=fala, entra=entra) for n, (_, q, pisca, fala, entra) in lista.items()}, cenas=cenas.MAPA)

    def imagens():
        for pasta, _, _ in PELAGENS[bicho]:
            for cena, (_, q, pisca, fala, entra) in lista.items():
                arquivos = sorted((OBRA / bicho / pasta / cena).iterdir())
                esperado = 2 * (q * (1 + 2 * pisca + 3 * fala * (1 + pisca)) + entra)
                if len(arquivos) != esperado:
                    raise SystemExit(f"{bicho}/{pasta}/{cena}: {len(arquivos)} imagens, e não {esperado}")
                for a in arquivos:
                    yield f"{pasta}/{cena}/{a.name}", np.frombuffer(zlib.decompress(a.read_bytes()), np.uint8).reshape(ALT, LARG, 4)
    destino = PRONTO / f"{bicho}.bicho"
    pacote.grava(destino, ficha, imagens(), int(os.environ.get("FIOS", "12")))
    print(destino.name, destino.stat().st_size // 10**6, "MB", flush=True)


def miniatura(bicho):
    """O retrato que vai dentro do app, para a lista de personagens antes de baixar."""
    from PIL import Image
    pasta = PELAGENS[bicho][0][0]
    fixo, pelo = (np.frombuffer(zlib.decompress((OBRA / bicho / pasta / "parada" / f"{c}_00").read_bytes()), np.uint8).reshape(ALT, LARG, 4).astype(float) for c in ("fixo", "pelo"))
    tons = np.array(cores(bicho, "")[0]["tons"], float)[:, ::-1]
    cor = np.minimum(fixo[..., :3] + pelo @ tons / 255, fixo[..., 3:])
    im = Image.fromarray(np.dstack([cor[..., ::-1], fixo[..., 3]]).astype(np.uint8), "RGBa").resize((LARG * 2 // 5, ALT * 2 // 5), Image.BOX).convert("RGBA")
    destino = AQUI.parents[1] / "app" / "miniaturas"
    destino.mkdir(exist_ok=True)
    im.save(destino / f"{bicho}.png", optimize=True)


def main():
    tarefas, bichos = [], []
    for pedido in sys.argv[1:] or PELAGENS:
        quem, barra, cena = pedido.partition("/")
        bicho, _, so = quem.partition(":")
        bichos.append(bicho)
        if barra and not cena:
            continue
        tarefas += [(bicho, pasta, pelagem, c) for pasta, pelagem, _ in PELAGENS[bicho] if not so or so == pasta for c in ([cena] if cena else cenas.lista(bicho == "estrela"))]
    subprocess.run([sys.executable, str(AQUI / "mapas.py"), str(OBRA)], check=True)
    # As cenas com fala têm nove imagens por quadro: começam primeiro para ninguém esperar por elas no fim.
    tarefas.sort(key=lambda t: -cenas.lista(t[0] == "estrela")[t[3]][1] * (1 + 2 * cenas.lista(False)[t[3]][2]) * (1 + 3 * cenas.lista(False)[t[3]][3]))
    with ThreadPoolExecutor(JUNTOS) as fila:
        list(fila.map(fotografa, tarefas))
    for bicho in dict.fromkeys(bichos):
        monta(bicho)
        miniatura(bicho)


if __name__ == "__main__":
    main()
