"""Os cortes do Claudenei, feitos com as mechas do cabelo da Claudenete sobre uma casca curta. Executado pelo Blender.

Cada mecha é dada pelas duas beiras, da raiz à ponta, no desenho de frente, como a franja dela em casca.py.
"""
import contextlib
import math
import bpy
import numpy as np

import casca
import montar_busto as b
from casca import suave
from montar_busto import MEIO, P

NOMES = ("normal", "careca", "comprido", "baguncado")

#   y | meia largura | frente, atrás e ponto mais largo: cabelo curto, rente do lado e com volume em cima
CURTA = np.array([[44, 4, 536, 544, 540], [47, 34, 498, 572, 540], [53, 58, 474, 594, 538], [63, 84, 444, 616, 536], [80, 108, 410, 636, 535], [102, 127, 378, 658, 534],
                  [130, 142, 346, 680, 534], [165, 150, 326, 696, 536], [205, 152, 318, 704, 538], [250, 149, 318, 706, 540], [300, 144, 326, 702, 545], [345, 139, 336, 690, 550],
                  [400, 130, 346, 664, 555], [800, 120, 350, 650, 560]])
#   abertura da touca em volta do rosto: y, profundidade. Desce a costeleta, contorna a orelha e some atrás dela
BORDA = np.array([[120, 330], [150, 346], [180, 362], [210, 384], [240, 412], [268, 436], [296, 452], [322, 466], [334, 500], [340, 590], [400, 612]])


@contextlib.contextmanager
def sobre(tabela):
    """As funções do cabelo dela medem pela casca.CASCA; aqui ela vale a do corte."""
    guarda, casca.CASCA = casca.CASCA, tabela
    yield
    casca.CASCA = guarda


def touca(nome, mat, fim=398, borda=BORDA, solta=0.0):
    col, v = 140, []
    topo = casca.CASCA[0, 0]
    ys = np.r_[topo + 60 * np.linspace(0, 1, 26) ** 1.6, np.arange(topo + 62, fim, 4)]
    for y in ys:
        w, f, t, c = casca.corte(y)
        abre = 0.0
        if y > borda[0, 0]:
            d = min(float(suave(borda[:, 0], borda[:, 1], y)), t - 1)
            abre = math.acos(np.clip((c - d) / (c - f) if d < c else -(d - c) / (t - c), -1, 1)) * min(1, (y - borda[0, 0]) / 12)
        g = np.linspace(abre, 2 * math.pi - abre, col)
        s, k, e = np.sin(g), np.cos(g), 2 / casca.N
        dx = w * np.sign(s) * np.abs(s) ** e
        prof = np.where(k > 0, c - (c - f) * np.abs(k) ** e, c + (t - c) * np.abs(k) ** e)
        dx, prof, yy = b.para_fora(dx, prof, np.full(col, y), -3.0)
        v += [P(MEIO + a, p, q) for a, p, q in zip(dx, prof, yy)]
    o = b.objeto("cabelo_touca", v, b.grade(len(ys), col) + [tuple(range(col))], [mat], contorno=3.2)
    b.uv_cabelo(o)


def folhas(mechas, mat, lado):
    for nome, (e, d, sobe) in mechas.items():
        b.folha(nome, e, d, sobe, mat)
    for nome, (frente, tras, sobe) in lado.items():
        b.folha(nome + "_d", frente, tras, sobe, mat, projeta=lambda p, y: casca.do_lado(p, y, 1), enfia=16)
        b.folha(nome + "_e", tras, frente, sobe, mat, projeta=lambda p, y: casca.do_lado(p, y, -1), enfia=16)


def tufos(mechas, mat, alto=7):
    """Lâminas que nascem deitadas no cabelo, engordam e acabam em ponta fora da silhueta, sempre de cara para a foto.
    Cada uma: pontos (x, y) da raiz à ponta e meia largura."""
    for i, (pontos, larg) in enumerate(mechas):
        q = b.linha(pontos, 60)
        prof = np.array([float(casca.da_frente(x, max(y, casca.CASCA[1, 0]))[1]) for x, y in q])
        for _ in range(30):
            prof[1:-1] = (prof[:-2] + 2 * prof[1:-1] + prof[2:]) / 4
        s = np.linspace(0, 1, 60)
        l = np.maximum(larg * np.interp(s, [0, 0.12, 0.30, 0.45, 0.72, 1], [0, 0.62, 0.97, 1, 0.56, 0]), 0.1)
        sobe = alto + 1.5 * (i % 3) - 14 * np.clip(1 - s / 0.25, 0, 1)
        v, f = b.tubo([P(x, p - a, y) for (x, y), p, a in zip(q, prof, sobe)], l / 100, np.maximum(l * 0.28, 0.1) / 100, (0, -1, 0.01), 16)
        fino = np.repeat(1 - 0.75 * np.clip((s - 0.86) / 0.14, 0, 1), 16)
        b.uv_cabelo(b.objeto(f"cabelo_tufo_{i}", v, f, [mat], contorno=3.0, fino=fino))


def riscos(linhas, mat="cabelo_tinta", raio=0.010):
    """Fios soltos desenhados por cima das mechas da frente."""
    pele = b.Apoio([o for o in bpy.data.objects if o.name.startswith("cabelo_") and "corte" not in o and o.type == "MESH"])
    for i, pontos in enumerate(linhas):
        q = b.linha(pontos, 40)
        fundos = np.array([pele.fundo(x, y, 1) or 400 for x, y in q])
        for _ in range(8):
            fundos[1:-1] = np.minimum(fundos[1:-1], (fundos[:-2] + 2 * fundos[1:-1] + fundos[2:]) / 4)
        r = np.maximum(raio * np.sin(np.pi * np.linspace(0.03, 0.97, 40)), 0.0008)
        v, f = b.tubo([P(x, d - 2, y) for (x, y), d in zip(q, fundos)], r, r, (0, 1, 0.01), 6)
        b.objeto(f"cabelo_risco_{i}", v, f, [bpy.data.materials[mat]])


# ---------------------------------------------------------------- normal: curto, repartido de lado, com a testa à mostra
NORMAL = {
    "onda_1": ([(566, 58), (486, 62), (424, 96), (386, 142), (370, 190), (384, 240)], [(580, 62), (512, 86), (456, 122), (420, 166), (398, 206), (384, 240)], 5),
    "onda_2": ([(570, 58), (506, 78), (450, 116), (412, 160), (396, 200), (414, 246)], [(586, 64), (544, 96), (498, 134), (460, 174), (432, 210), (414, 246)], 7),
    "onda_3": ([(576, 58), (530, 82), (484, 120), (454, 160), (442, 194), (452, 228)], [(594, 64), (574, 98), (538, 138), (504, 172), (474, 202), (452, 228)], 10),
    "onda_4": ([(582, 58), (556, 86), (528, 120), (506, 154), (494, 184), (494, 210)], [(600, 66), (598, 102), (576, 138), (550, 168), (522, 192), (494, 210)], 8),
    "lado_d1": ([(588, 58), (594, 92), (604, 126), (620, 160), (640, 190), (668, 216)], [(606, 62), (632, 90), (654, 124), (668, 158), (674, 190), (668, 216)], 6),
    "lado_d2": ([(598, 60), (630, 88), (650, 124), (660, 164), (664, 204), (664, 250)], [(612, 64), (654, 92), (678, 132), (685, 176), (680, 216), (664, 250)], 3),
}
LADO = {k: ([(p, 112 + (y - 118) * 0.66) for p, y in f], [(p, 112 + (y - 118) * 0.66) for p, y in t], s) for k, (f, t, s) in casca.FRANJA_LADO.items()}


def normal(mat, apoio):
    with sobre(CURTA):
        touca("normal", mat)
        folhas(NORMAL, mat, LADO)
        tufos([([(552, 104), (590, 66), (636, 46), (684, 52)], 24), ([(600, 118), (640, 84), (672, 70), (708, 72)], 21), ([(536, 96), (490, 58), (448, 40), (404, 42)], 24),
               ([(470, 120), (426, 84), (396, 72), (360, 76)], 20), ([(560, 84), (566, 56), (590, 36), (622, 30)], 20)], mat)
        riscos([[(548, 76), (482, 104), (436, 150)], [(560, 92), (516, 122), (482, 164)], [(566, 104), (546, 130), (524, 160)], [(612, 84), (636, 112), (652, 150)], [(470, 84), (430, 112), (402, 150)]])


# ---------------------------------------------------------------- careca
def careca(mat, apoio):
    """Só o brilho da cabeça lisa."""
    luz = b.chapado("careca_luz", (255, 252, 246))
    for i, (x, y, rx, ry, g) in enumerate(((464, 124, 24, 8, -34), (432, 152, 6, 5, 0))):
        a, g, v = np.linspace(0, 2 * np.pi, 40, endpoint=False), math.radians(g), []
        for r in (1, 0.66, 0.33, 0.02):
            for k in a:
                dx, dy = r * rx * math.cos(k), r * ry * math.sin(k)
                px, py = x + dx * math.cos(g) - dy * math.sin(g), y + dx * math.sin(g) + dy * math.cos(g)
                v.append(P(px, float(b.fundo_rosto(px - MEIO, py)) - 3, py))
        b.objeto(f"cabelo_brilho_{i}", v, b.grade(4, 40, True), [luz])


# ---------------------------------------------------------------- comprido: repartido no meio, reto, até os ombros
LONGA = CURTA.copy()
LONGA[7:, 1] = [158, 166, 172, 176, 180, 182, 184]
LONGA[10:, 3] = [708, 716, 724, 730]
BORDA_LONGA = np.array([[120, 330], [150, 350], [180, 376], [210, 404], [240, 440], [268, 486], [300, 540], [345, 566], [400, 556], [520, 530], [660, 520]])
REPARTIDO = {
    "cortina_e1": ([(512, 62), (456, 72), (408, 108), (378, 160), (366, 220), (372, 300)], [(520, 66), (482, 96), (444, 138), (412, 188), (388, 240), (372, 300)], 4),
    "cortina_e2": ([(514, 64), (474, 88), (436, 126), (410, 170), (396, 214), (398, 262)], [(522, 68), (502, 104), (474, 146), (444, 188), (416, 226), (398, 262)], 8),
    "cortina_d1": ([(518, 66), (556, 96), (594, 138), (626, 188), (650, 240), (666, 300)], [(526, 62), (582, 72), (630, 108), (660, 160), (672, 220), (666, 300)], 4),
    "cortina_d2": ([(516, 68), (536, 104), (564, 146), (594, 188), (622, 226), (640, 262)], [(524, 64), (564, 88), (602, 126), (628, 170), (642, 214), (640, 262)], 8),
}
FIOS = [  # x e profundidade e y do lado direito da foto, e meia largura; o outro lado é o espelho, um pouco diferente
    ([(652, 480, 170), (672, 500, 270), (678, 506, 370), (672, 490, 450), (664, 462, 530), (660, 436, 600), (654, 428, 640)], [14, 20, 23, 24, 22, 14, 0.8]),
    ([(664, 540, 170), (688, 556, 290), (698, 556, 410), (698, 530, 500), (696, 496, 570), (700, 474, 628)], [16, 22, 26, 26, 18, 0.8]),
    ([(668, 600, 180), (698, 610, 310), (712, 606, 430), (716, 580, 520), (722, 556, 584), (734, 540, 622)], [16, 22, 24, 22, 14, 0.8]),
    ([(646, 540, 380), (640, 520, 460), (634, 496, 530), (632, 466, 584), (638, 450, 620)], [14, 18, 18, 12, 0.8]),
]


def comprido(mat, apoio):
    with sobre(LONGA):
        touca("comprido", mat, 606, BORDA_LONGA)
        folhas(REPARTIDO, mat, {k: v for k, v in casca.FRANJA_LADO.items() if k != "lado_1"})
        for lado in (-1, 1):
            for i, (pontos, larguras) in enumerate(FIOS):
                q = [(x if lado > 0 else 2 * MEIO - x + 3 * (i % 2), p, y + (0 if lado > 0 else 9 - 7 * i)) for x, p, y in pontos]
                b.mecha(f"fio_longo_{i}_{'ed'[lado > 0]}", q, larguras, mat, 0.45, 2.8, pousa=apoio, enfia=14, medida=True, detalhe=dict(riscos=[(0.15, 0.8, 0.3, 0.05, -0.2), (0.35, 0.92, -0.4, -0.1, 0)]))
        riscos([[(500, 78), (458, 112), (424, 168)], [(540, 78), (582, 112), (616, 168)]])


# ---------------------------------------------------------------- bagunçado: pontas para todo lado
ARREPIADO = {
    "farpa_1": ([(500, 66), (430, 92), (388, 138), (368, 188), (362, 234)], [(516, 76), (466, 116), (430, 160), (402, 200), (362, 234)], 4),
    "farpa_2": ([(508, 68), (452, 104), (416, 150), (400, 196), (396, 262)], [(524, 76), (494, 122), (466, 168), (436, 212), (396, 262)], 7),
    "farpa_3": ([(514, 68), (482, 108), (462, 152), (456, 198), (466, 250)], [(534, 76), (526, 122), (514, 168), (496, 210), (466, 250)], 10),
    "farpa_4": ([(524, 68), (516, 112), (514, 152), (522, 196), (548, 236)], [(548, 74), (560, 116), (566, 158), (564, 200), (548, 236)], 12),
    "farpa_5": ([(536, 68), (556, 108), (574, 148), (594, 194), (626, 252)], [(558, 72), (594, 106), (618, 150), (630, 200), (626, 252)], 8),
    "farpa_6": ([(548, 66), (596, 98), (626, 142), (646, 190), (682, 232)], [(566, 66), (624, 88), (662, 132), (682, 182), (682, 232)], 4),
}
ESPETOS = [([(512, 128), (488, 74), (458, 38), (416, 14)], 31), ([(528, 124), (540, 70), (568, 32), (610, 8)], 32), ([(570, 130), (612, 82), (654, 52), (706, 38)], 31), ([(470, 140), (428, 90), (386, 62), (334, 54)], 30),
           ([(600, 160), (654, 122), (696, 104), (744, 110)], 29), ([(438, 168), (388, 128), (348, 116), (300, 126)], 28),
           ([(520, 116), (510, 62), (508, 30), (520, -4)], 24)]


def baguncado(mat, apoio):
    with sobre(CURTA):
        touca("baguncado", mat)
        folhas(ARREPIADO, mat, LADO)
        tufos([([(x, 24 + 0.84 * y) for x, y in p], larg) for p, larg in ESPETOS], mat)      # a respiração ainda sobe uns 16 pontos
        riscos([[(498, 86), (452, 126), (424, 176)], [(516, 88), (496, 132), (484, 184)], [(540, 88), (542, 134), (540, 184)], [(560, 84), (592, 124), (608, 176)], [(580, 82), (630, 120), (654, 172)]])


def faz(mat, apoio):
    b.chapado("cabelo_tinta", b.COR["cabelo_t"])
    b.chapado("cabelo_sombra", b.COR["cabelo_s"])
    b.chapado("cabelo_brilho", b.COR["cabelo_b"])
    for nome in NOMES:
        antes = set(bpy.data.objects)
        globals()[nome](mat, apoio)
        for o in set(bpy.data.objects) - antes:
            o.name = f"cabelo_{nome}_" + o.name.removeprefix("cabelo_")
            o["corte"] = nome


def mostra(corte):
    for o in bpy.data.objects:
        if "corte" in o:
            o.hide_render = o["corte"] != corte
