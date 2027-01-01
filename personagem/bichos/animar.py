"""Fotografa as cenas de um bicho, quadro a quadro, com as variantes de olho e de boca.

Uso: blender -b --factory-startup -P animar.py -- <pasta dos mapas> <pasta da saída> <bicho[:pelagem]> <cena> [quadro ...]
Com quadros, grava PNGs para conferir. Sem eles, grava cada imagem crua e comprimida, para o gerar.py montar o pacote.
"""
import importlib
import math
import os
import sys
import zlib

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np

import cenas
import estudio
import pecas
from estudio import no
from estudio2d import faixa, linha
from foto import veste


class Boneco:
    """O bicho montado, com as patas e os objetos de cena, e uma pose por vez."""
    def __init__(self, modulo, pasta, pelagem):
        self.gato = modulo.__name__ == "estrela"
        self.b = b = modulo.monta(pasta, pelagem) if pelagem else modulo.monta(pasta)
        t, pelo, mao, braco = b["t"], b["pelo"], b["palma"], b.get("braco", b["pelo"])
        g = dict(largo=56, alto=46) if self.gato else {}
        self.soltos = s = {}
        s["note"] = pecas.notebook(t)
        for nome, lado in (("pata_e", -1), ("pata_d", 1)):
            s[nome] = pecas.pata(nome, 512 + lado * 150, 806, None, mao, t, **g)[0]
        for nome, lado in (("segura_e", -1), ("segura_d", 1)):
            s[nome] = pecas.pata(nome, 512 + lado * 120, 590, None, mao, t, z=640, mat_braco=braco, braco=[(512 + lado * 190, 760, 590), (512 + lado * 230, 940, 570), (512 + lado * 236, 1120, 560)], **g)[0]
        s["aceno"] = pecas.pata("aceno", 182, 650, None, mao, t, palma=True, z=600, mat_braco=braco, braco=[(206, 790, 560), (262, 950, 500), (300, 1120, 440)], **dict(g, largo=72, alto=62))[0]
        s["faiscas"] = no("faiscas", 182, 650, 600)
        pecas.faiscas(t, 182, 650, s["faiscas"])
        if self.gato:
            s["empurra"] = pecas.pata("empurra", 800, 812, None, mao, t, z=620, mat_braco=braco, braco=[(760, 860, 560), (700, 960, 480), (660, 1120, 400)], **g)[0]
            s["banho"] = pecas.pata("banho", 440, 560, None, mao, t, z=420, mat_braco=braco, dedos=False, braco=[(404, 680, 380), (366, 840, 340), (352, 1120, 300), (346, 1420, 300)], **g)[0]
            s["caneca"] = pecas.caneca(t, "caneca", 884, 946)
        else:
            s["tigela"] = pecas.tigela(t, "tigela", 512, 575)
            s["ossinho"] = pecas.ossinho(t, "ossinho", 512, 590)
            y = dict(kyra=(600, 470), lua=(478, 392))[modulo.__name__]
            self.linguas = []
            for i in range(7):                      # a lambida, de um canto ao outro por cima do nariz
                x = 512 + 62 * (i / 3 - 1)
                c = np.r_[linha([(482, y[0]), (x - 30, (y[0] + y[1]) / 2), (x - 26, y[1] + 8), (x, y[1] - 14)], 16), linha([(x, y[1] - 14), (x + 26, y[1] + 8), (x + 30, (y[0] + y[1]) / 2), (542, y[0])], 16)[1:]]
                self.linguas.append(pecas.desenha(f"lambida{i}", pecas.com_traco(c, t["lingua"], t, 4) + [(faixa([(512, y[0] - 8), ((512 + x) / 2, (y[0] + y[1]) / 2), (x, y[1] + 12)], [3, 5, 2]), t["lingua_s"])], 384, b["cabeca"]))
            if modulo.__name__ == "lua":            # a boca dela é mais alta que a da Kyra
                for n in ("tigela", "ossinho", "segura_e", "segura_d"):
                    s[n].location.z += .50
        self.z = pecas.zes(t, 800, 300)
        self.juntas = {n: o for n, o in {**b, **s}.items() if hasattr(o, "rotation_euler")}
        self.base = {n: tuple(o.location) for n, o in self.juntas.items()}

    def pose(self, p):
        for n, o in self.juntas.items():
            g, x, y = p.get(n, (0, 0, 0))
            bx, by, bz = self.base[n]
            o.location, o.rotation_euler = (bx + x / 100, by, bz - y / 100), (0, math.radians(g), 0)
        e = p.get("estica", 0)
        self.juntas["corpo"].scale = (1 + e * .4, 1, 1 + e)
        self.juntas["aceno"].scale = self.juntas["faiscas"].scale = [p.get("cresce", 1)] * 3
        for n, o in self.soltos.items():
            pecas.mostra(o.children_recursive, n in p.get("mostra", []))
        if not self.gato:
            i = None if p.get("lambe") is None else round((p["lambe"] + 1) * 3)
            for j, l in enumerate(self.linguas):
                pecas.mostra(l, j == i)
        for j, o in enumerate(self.z):
            f = None if p.get("z") is None else (p["z"] + j / 3) % 1
            pecas.mostra(o.children_recursive, f is not None and .06 < f < .94)
            if f is not None:
                o.location = (self.z_base(j)[0] + 1.0 * f + .16 * math.sin(6.28 * f), o.location[1], self.z_base(j)[2] + 2.0 * f)
                o.scale = [min(1, .6 + f, (1 - f) * 5)] * 3

    def z_base(self, j):
        return estudio.P(800, 250, 560)


def variantes(face, pisca, fala):
    """As caras de um quadro: {sufixo: cara}, com os nomes que app/Bicho.cs monta."""
    saida = {"": face}
    olhos = {"": face["olhos"]}
    if pisca:
        meio = face["olhos"] + "_meio" if face["olhos"] in ("cima", "baixo") else "meio"
        saida["_meio"] = dict(face, olhos=meio)
        olhos["_fechado"] = "fechado"
        saida["_fechado"] = dict(face, olhos="fechado")
    if fala:
        for so, o in olhos.items():
            for n in (1, 2, 3):
                saida[f"{so}_fala{n}"] = dict(face, olhos=o, boca=f"fala{n}")
    return saida


if __name__ == "__main__":
    mapas, destino, nome, cena, *quadros = sys.argv[sys.argv.index("--") + 1:]
    nome, _, pelagem = nome.partition(":")
    estudio.estudio()
    modulo = importlib.import_module(nome)
    boneco = Boneco(modulo, mapas, pelagem)
    faz, n, pisca, fala, entra = cenas.lista(boneco.gato)[cena]
    os.makedirs(destino, exist_ok=True)
    if quadros:
        cores = modulo.PERSA if pelagem == "persa" else modulo.CORES
        for q in quadros:
            p = cenas.passagem(faz, int(q[1:]), entra, boneco.gato) if q[0] == "e" else faz(int(q), boneco.gato)
            boneco.pose(p)
            veste(boneco.b, **p["face"])
            estudio.grava_png(os.path.join(destino, f"{nome}{pelagem}_{cena}_{q}.png"), estudio.pinta(*estudio.foto(destino), cores[0]["tons"]))
        sys.exit()

    def grava(k, p, caras):
        boneco.pose(p)
        for sufixo, face in caras.items():
            veste(boneco.b, **face)
            for camada, imagem in zip(("fixo", "pelo"), estudio.foto(destino)):
                with open(os.path.join(destino, f"{camada}_{k}{sufixo}"), "wb") as f:
                    f.write(zlib.compress(imagem.tobytes(), 1))
    for k in range(n):
        p = faz(k, boneco.gato)
        grava(f"{k:02}", p, variantes(p["face"], pisca, fala))
    for i in range(entra):
        p = cenas.passagem(faz, i, entra, boneco.gato)
        grava(f"e{i}", p, {"": p["face"]})
    print("PRONTO", nome, cena)
