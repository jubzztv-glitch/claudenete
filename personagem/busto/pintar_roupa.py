"""Pinta as roupas do Claudinei, no mesmo desenrolado do pintar_sueter.py: costuras e dobras em vez de tricô.

Vermelho: linhas. Azul: sombras das dobras. Uso: python pintar_roupa.py saida.png <camiseta|social|moletom>
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import roupas_nei as roupas
import sueter as s
from casca import suave

sorte = np.random.default_rng(11)


def pinta(saida, roupa):
    linhas, sombra = Image.new("L", (s.LARG, s.ALT)), Image.new("L", (s.LARG, s.ALT))
    dl, ds = ImageDraw.Draw(linhas), ImageDraw.Draw(sombra)

    def frente(x, y):
        return s.tex_tronco(x, y)

    def braco(g, y):
        return s.tex_manga(g, y)

    def traco(mapa, pontos, grosso=1.6, forca=255, ponta=True):
        p, t = np.array(pontos, float), np.linspace(0, 1, 900)
        e = np.linspace(0, 1, len(p))
        x, y = mapa(suave(e, p[:, 0], t), suave(e, p[:, 1], t))
        r = grosso * s.Z / 2 * (np.clip(np.sin(np.pi * np.linspace(0.01, 0.99, 900)) * 1.6, 0.12, 1) if ponta else np.ones(900))
        for a, c, k in zip(x, y, r):
            dl.ellipse((a - k, c - k, a + k, c + k), fill=int(forca))

    def pesponto(mapa, pontos, forca=190):
        p, n = np.array(pontos, float), 400
        e, t = np.linspace(0, 1, len(p)), np.linspace(0, 1, n)
        x, y = mapa(suave(e, p[:, 0], t), suave(e, p[:, 1], t))
        d = np.r_[0, np.cumsum(np.hypot(np.diff(x), np.diff(y)))]
        for a in np.arange(0, d[-1] - 14, 24):
            q = np.interp([a, a + 14], d, np.arange(n))
            dl.line([(np.interp(k, np.arange(n), x), np.interp(k, np.arange(n), y)) for k in q], fill=forca, width=3)

    def dobra(mapa, pontos):
        n = len(pontos)
        p = s.curva_fechada(range(n), np.array(pontos, float), np.linspace(0, n, 240), n)
        ds.polygon(list(zip(*mapa(p[:, 0], p[:, 1]))), fill=255)

    def espelha(pontos):
        return [(1038 - x, y) for x, y in pontos]
    grosso = roupa == "moletom"
    # Dobras que saem da axila e da cintura: cunhas de sombra com um traço na beira, como no suéter dela.
    for lado in (lambda p: p, espelha):
        torto = 0 if lado is espelha else 9
        dobra(frente, lado([(262, 720), (292, 742 + torto), (332, 790 + torto), (318, 792), (286, 772), (262, 764)]))
        traco(frente, lado([(262, 722), (296, 746 + torto), (338, 798 + torto)]), 2.0)
        dobra(frente, lado([(258, 842), (286, 880), (328, 912 + torto), (372, 930), (322, 938), (282, 920), (258, 904)]))
        traco(frente, lado([(262, 846), (296, 888), (340, 918 + torto), (384, 932)]), 1.8)
        dobra(frente, lado([(258, 962), (300, 968), (346, 956 + torto), (306, 990), (258, 1030)]))
        traco(frente, lado([(306, 662), (322, 690), (330, 724)]), 1.5, 220)
    for mapa in (braco,):
        dobra(mapa, [(-88, 700), (-52, 742), (-30, 770), (-46, 776), (-70, 764), (-88, 764)])
        traco(mapa, [(-80, 706), (-48, 744), (-22, 772)], 1.8)
        dobra(mapa, [(96, 690), (62, 724), (34, 738), (56, 744), (84, 734), (100, 716)])
        traco(mapa, [(84, 690), (62, 720), (30, 738)], 1.7)
        dobra(mapa, [(268, 700), (200, 720), (130, 740), (120, 1085), (268, 1085)])
    if roupa == "camiseta":
        g = np.linspace(-90, 270, 40)
        for y in (roupas.BARRA_CURTA - 17, roupas.BARRA_CURTA - 13):
            pesponto(braco, [(a, y) for a in g], 210)
        # Bolso no peito, do lado esquerdo dele.
        bolso = [(594, 700), (594, 768), (596, 776), (632, 794), (668, 776), (670, 768), (670, 700)]
        for a, c in zip(bolso, bolso[1:]):
            traco(frente, [a, c], 2.2, 255, False)
        traco(frente, [(594, 700), (670, 700)], 2.4, 255, False)
        pesponto(frente, [(595, 711), (669, 711)], 200)
        dobra(frente, [(594, 790), (632, 812), (670, 790), (670, 782), (632, 798), (594, 782)])
        for k in np.linspace(0, 1, 170, endpoint=False):
            a, c = s.tex_gola(np.array([k, k]), np.array([0.34, 0.8]))
            dl.line((a[0], c[0], a[1], c[1]), fill=120, width=3)
    elif roupa == "social":
        for x in (501, 537):
            traco(frente, [(x, 560), (x, 800), (x, 1058)], 2.0, 255, False)
        for x in (507, 531):
            pesponto(frente, [(x, 560), (x, 1058)], 150)
        dobra(frente, [(537, 640), (545, 640), (544, 860), (545, 1066), (537, 1066)])
        for lado in (lambda p: p, espelha):
            traco(frente, lado([(300, 604), (360, 628), (430, 640), (500, 644)]), 1.9, 255)
        for y in roupas.BOTOES:
            traco(frente, [(538, y + 2), (556, y + 8), (578, y + 20)], 1.5, 220)
            traco(frente, [(500, y - 1), (484, y + 7), (468, y + 20)], 1.4, 200)
        bolso = [(600, 712), (600, 776), (634, 794), (668, 776), (668, 712)]
        for a, c in zip(bolso, bolso[1:] + bolso[:1]):
            traco(frente, [a, c], 2.0, 255, False)
        traco(frente, [(600, 726), (668, 726)], 1.3, 200, False)
    else:
        # Bolso canguru, ribana da cintura fica fora da foto.
        for lado in (lambda p: p, espelha):
            traco(frente, lado([(352, 1060), (362, 984), (398, 912)]), 2.4, 255, False)
            pesponto(frente, lado([(361, 1060), (371, 986), (405, 918)]), 190)
            dobra(frente, lado([(352, 1066), (360, 984), (396, 912), (388, 910), (350, 980), (340, 1066)]))
        traco(frente, [(398, 912), (519, 910), (640, 912)], 2.4, 255, False)
        pesponto(frente, [(402, 920), (519, 918), (636, 920)], 190)
        t = np.linspace(0, 1, 200)
        for v0, v1, k in ((0.22, 0.34, 0.4), (0.62, 0.70, 2.0), (0.80, 0.76, 3.2)):
            a, c = s.tex_gola(t, v0 + (v1 - v0) * np.sin(2 * np.pi * t + k) ** 2)
            dl.line(list(zip(a, c)), fill=0, width=1)
    if roupa != "camiseta":                                # costura do punho: o canelado é pintado na faixa da gola
        for k in np.linspace(0, 0.26, 60, endpoint=False):
            if grosso:
                a, c = s.tex_gola(np.array([k, k]), np.array([0.12, 0.67]))
                # no moletom o punho usa o mesmo canto da textura que a nuca do capuz, que não aparece
                dl.line((a[0], c[0], a[1], c[1]), fill=190, width=4)
    suaviza = ImageFilter.GaussianBlur(0.9)
    zero = Image.new("L", linhas.size)
    Image.merge("RGB", (linhas.filter(suaviza), zero, sombra.filter(ImageFilter.GaussianBlur(1.5)))).save(saida)


if __name__ == "__main__":
    pinta(*sys.argv[1:])
