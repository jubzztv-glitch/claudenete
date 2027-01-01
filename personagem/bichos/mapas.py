"""Pinta os mapas das pelagens: onde entra cada um dos quatro tons e onde passa o traço.

Nos três primeiros canais, a parte de cada tom; o que faltar para completar é o quarto tom. O alfa é o traço.
Uso: python mapas.py <pasta>      (precisa do numpy e do pillow)
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ESCALA = 2                          # pontos da textura por ponto do desenho
FINO = 2                            # e o desenho é feito no dobro disso


class Mapa:
    """Um pedaço do desenho, de (x0, y0) até (x1, y1), onde se pinta por cima em ordem."""
    def __init__(self, x0, y0, x1, y1, tom=0):
        self.caixa, k = (x0, y0), ESCALA * FINO
        self.tam = (int((x1 - x0) * k), int((y1 - y0) * k))
        self.tons = [Image.new("L", self.tam, 255 if i == tom else 0) for i in range(4)]
        self.traco = Image.new("L", self.tam, 0)

    def _pts(self, pontos):
        k = ESCALA * FINO
        return [((x - self.caixa[0]) * k, (y - self.caixa[1]) * k) for x, y in pontos]

    def mascara(self, pontos, borrao=0):
        m = Image.new("L", self.tam, 0)
        ImageDraw.Draw(m).polygon(self._pts(pontos), fill=255)
        return m.filter(ImageFilter.GaussianBlur(borrao * ESCALA * FINO)) if borrao else m

    def area(self, tom, pontos, forca=1.0, borrao=0):
        m = self.mascara(pontos, borrao)
        if forca < 1:
            m = m.point(lambda v: int(v * forca))
        for i in range(4):
            self.tons[i].paste(255 if i == tom else 0, (0, 0), m)

    def risco(self, pontos, larguras, forca=1.0):
        from estudio2d import faixa
        ImageDraw.Draw(self.traco).polygon(self._pts(faixa(pontos, larguras)), fill=int(255 * forca))

    def grava(self, arquivo):
        fim = (self.tam[0] // FINO, self.tam[1] // FINO)
        canais = [np.asarray(c.resize(fim, Image.BOX)) for c in (*self.tons[:3], self.traco)]
        Image.fromarray(np.dstack(canais), "RGBA").save(arquivo)


def espelha(pontos, meio=512):
    return [(2 * meio - x, y) for x, y in pontos]


def oval(cx, cy, rx, ry, n=60):
    return [(cx + rx * math.cos(a), cy + ry * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n, endpoint=False)]


def dentes(pontos, tamanho, passo, semente=1, para=(0, 1)):
    """Troca uma beira lisa por pontinhas de pelo."""
    from estudio2d import linha
    sorte = np.random.default_rng(semente)
    p = np.array(pontos, float)
    total = np.linalg.norm(np.diff(p, axis=0), axis=1).sum()
    n = max(2, int(total / passo))
    c = linha(p, n * 2 + 1)
    saida = []
    for i, q in enumerate(c):
        k = tamanho * sorte.uniform(.6, 1.2) if i % 2 else 0
        saida.append(tuple(q + np.array(para) * k))
    return saida


def kyra(pasta):
    m = Mapa(250, 40, 774, 660)
    m.area(3, oval(512, 590, 205, 82), .9, 22)                                   # o focinho acinzentado
    m.area(1, oval(512, 395, 105, 95), .34, 30)                                  # e o caramelo em cima do nariz
    for lado in (lambda p: p, espelha):
        m.risco(lado([(359, 440), (351, 510), (366, 570), (388, 592)]), [2, 5, 4, 1])      # bochecha
        m.risco(lado([(347, 444), (357, 430), (370, 438)]), [2, 5, 2])
        m.risco(lado([(431, 478), (446, 491), (466, 497)]), [1, 3, 1], .55)
        for x, y in ((398, 540), (412, 562), (388, 516)):
            m.area(3, oval(*lado([(x, y)])[0], 4, 4))
    for a, b in (((510, 84), (510, 120)), ((498, 92), (502, 114)), ((523, 92), (519, 114))):
        m.risco([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), b], [1, 3, 1], .45)
    m.grava(pasta / "kyra_cabeca.png")
    c = Mapa(250, 480, 774, 1020)
    c.risco([(436, 905), (470, 926), (510, 968)], [1, 4, 2], .6)
    c.risco([(588, 905), (554, 926), (514, 968)], [1, 4, 2], .6)
    c.risco([(494, 842), (512, 866), (534, 838)], [1, 4, 1], .6)
    for lado in (lambda p: p, espelha):
        c.risco(lado([(338, 742), (326, 768), (322, 782)]), [1, 4, 1], .6)
        c.risco(lado([(478, 894), (488, 906), (494, 916)]), [1, 3, 1], .6)
    c.grava(pasta / "kyra_corpo.png")


def lua(pasta):
    m = Mapa(232, 70, 792, 660)
    # As manchas em volta dos olhos; no meio da testa desce a faixa branca.
    for k, lado in enumerate((lambda p: p, espelha)):
        beira = dentes([(424, 60), (432, 130), (452, 210), (476, 290), (484, 340)], 13, 38, 3 + k, (1, .9))
        baixo = dentes([(470, 356), (420, 392), (366, 424), (316, 470), (270, 530)], 15, 34, 5 + k, (-.2, 1))
        m.area(1, lado(beira + baixo + [(200, 540), (200, 40), (424, 40)]))
        for a in ([(340, 150), (322, 190), (316, 230)], [(396, 128), (380, 160), (376, 190)], [(340, 410), (360, 418), (382, 412)]):
            m.risco(lado(a), [1, 3, 1], .45)
    for a in ([(506, 120), (509, 150), (507, 180)], [(520, 132), (518, 160), (521, 186)], [(498, 150), (502, 176), (501, 200)]):
        m.risco(a, [1, 3, 1], .35)
    m.grava(pasta / "lua_cabeca.png")


def estrela(pasta):
    m = Mapa(212, 120, 812, 640)
    m.area(2, oval(512, 430, 190, 165), 1, 34)                                    # a máscara do siamês; na preta é da mesma cor
    for a in ([(470, 214), (474, 236), (470, 262)], [(512, 206), (512, 232), (512, 262)], [(554, 214), (550, 236), (554, 262)]):
        m.risco(a, [1, 4, 1], .35)
    m.grava(pasta / "estrela_cabeca.png")


TODOS = dict(kyra=kyra, lua=lua, estrela=estrela)

if __name__ == "__main__":
    pasta = Path(sys.argv[1])
    pasta.mkdir(parents=True, exist_ok=True)
    for nome in sys.argv[2:] or TODOS:
        TODOS[nome](pasta)
