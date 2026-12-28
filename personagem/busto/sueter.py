"""Forma do suéter da Claudenete, medida nos desenhos: tronco, mangas e gola dobrada.

Tudo em pixels dos desenhos (x da frente, profundidade do lado, y de cima para baixo).
Só usa numpy, porque serve ao Blender (montar_busto.py) e ao Python comum (pintar_sueter.py).
"""
import numpy as np
from casca import suave, MEIO

#   y | meia largura (frente) | frente e atrás (lado)
TRONCO = np.array([[608, 205, 440, 700], [630, 232, 420, 718], [660, 248, 403, 738], [700, 254, 390, 756],
                   [730, 255, 378, 764], [780, 255, 344, 770], [820, 255, 317, 773], [850, 255, 302, 775], [900, 254, 291, 778], [1000, 250, 281, 784], [1060, 249, 278, 786]])
#   y | distância do meio até a beira de dentro e de fora (frente) | frente e atrás (lado)
MANGA = np.array([[592, 262, 285, 622, 650], [600, 240, 309, 596, 676], [620, 222, 333, 572, 702], [645, 215, 349, 553, 722], [665, 214, 357, 543, 732], [700, 214, 366, 527, 740],
                  [760, 218, 387, 514, 742], [850, 224, 419, 503, 742], [900, 228, 436, 497, 742], [985, 233, 456, 484, 732], [1024, 234, 456, 480, 726], [1060, 234, 451, 478, 718]])
N_TRONCO, N_MANGA = 2.7, 2.2

# Gola: um corte a cada ângulo em volta do pescoço (0 é a frente, positivo é o lado esquerdo dela, que tem a ponta caída).
# Oito pontos do avesso, junto do pescoço, até a barra: distância do meio, profundidade, y.
_FRENTE = [(0, 458, 640), (0, 442, 612), (0, 425, 592), (0, 408, 597), (0, 396, 612), (0, 388, 636), (0, 388, 656), (0, 416, 650)]
_ATRAS = [(0, 690, 660), (0, 700, 612), (0, 722, 582), (0, 768, 572), (0, 814, 588), (0, 832, 650), (0, 804, 738), (0, 778, 728)]
GOLA = {
    -150: [(-62, 672, 650), (-66, 682, 608), (-74, 700, 576), (-100, 746, 566), (-130, 790, 582), (-150, 806, 642), (-146, 780, 706), (-128, 760, 698)],
    -122: [(-105, 632, 645), (-112, 640, 600), (-125, 652, 560), (-182, 690, 546), (-240, 720, 560), (-278, 734, 606), (-266, 732, 646), (-244, 716, 640)],
    -90: [(-112, 575, 640), (-125, 572, 590), (-140, 570, 548), (-200, 585, 530), (-262, 598, 532), (-307, 606, 566), (-294, 610, 597), (-270, 614, 600)],
    -60: [(-112, 530, 640), (-122, 522, 590), (-133, 512, 552), (-175, 495, 545), (-225, 490, 560), (-259, 494, 588), (-258, 502, 613), (-238, 516, 612)],
    -30: [(-85, 490, 640), (-92, 480, 598), (-100, 467, 563), (-125, 445, 566), (-150, 438, 585), (-167, 425, 616), (-172, 420, 640), (-156, 446, 633)],
    0: _FRENTE,
    14: [(42, 474, 640), (45, 456, 610), (50, 436, 585), (62, 418, 589), (76, 402, 606), (87, 393, 632), (92, 391, 654), (82, 418, 648)],
    30: [(85, 490, 640), (92, 480, 598), (100, 467, 563), (126, 445, 566), (158, 436, 595), (180, 422, 655), (188, 402, 730), (172, 422, 718)],
    42: [(98, 505, 640), (107, 500, 594), (116, 488, 556), (150, 468, 554), (195, 450, 580), (222, 434, 634), (226, 430, 689), (209, 454, 681)],
    60: [(112, 530, 640), (122, 522, 590), (133, 512, 552), (180, 494, 545), (235, 484, 565), (269, 480, 604), (268, 484, 645), (249, 504, 640)],
    90: [(112, 575, 640), (125, 572, 590), (140, 570, 548), (205, 585, 535), (270, 598, 541), (313, 606, 575), (309, 610, 604), (285, 614, 606)],
    122: [(105, 632, 645), (112, 640, 600), (125, 652, 560), (182, 690, 546), (240, 720, 560), (278, 734, 606), (266, 732, 646), (244, 716, 640)],
    150: [(62, 672, 650), (66, 682, 608), (74, 700, 576), (100, 746, 566), (130, 790, 582), (150, 806, 642), (146, 780, 706), (128, 760, 698)],
    180: _ATRAS,
}


def curva_fechada(ts, vs, t, volta):
    """Curva cúbica suave que passa pelos pontos e emenda o fim no começo."""
    ts, vs = np.asarray(ts, float), np.asarray(vs, float)
    n, h = len(ts), np.diff(np.r_[ts, ts[0] + volta])
    d = (np.roll(vs, -1, 0) - vs) / h[:, None]
    m, b = np.zeros((n, n)), np.zeros_like(vs)
    for i in range(n):
        a = i - 1
        m[i, a], m[i, i], m[i, (i + 1) % n] = 1 / h[a], 2 / h[a] + 2 / h[i], 1 / h[i]
        b[i] = 3 * (d[a] / h[a] + d[i] / h[i])
    g = np.linalg.solve(m, b)
    t = (np.asarray(t, float) - ts[0]) % volta + ts[0]
    i = np.clip(np.searchsorted(ts, t, "right") - 1, 0, n - 1)
    k, hi = ((t - ts[i]) / h[i])[:, None], h[i][:, None]
    j = (i + 1) % n
    return (2 * k**3 - 3 * k**2 + 1) * vs[i] + (k**3 - 2 * k**2 + k) * hi * g[i] + (3 * k**2 - 2 * k**3) * vs[j] + (k**3 - k**2) * hi * g[j]


def gola(volta, atraves):
    """Grade de pontos da gola: volta x atraves x (distância do meio, profundidade, y)."""
    angs = sorted(GOLA)
    cortes = curva_fechada(angs, np.array([np.ravel(GOLA[a]) for a in angs]), np.linspace(-180, 180, volta, endpoint=False), 360).reshape(volta, 8, 3)
    t = np.linspace(0, 7, atraves)
    return np.stack([np.stack([suave(range(8), c[:, k], t) for k in range(3)], 1) for c in cortes])


def tronco(y, volta):
    """Corte do tronco. Entre a frente e as costas a lateral afunda, onde fica o braço: sem isso não sai o traço entre os dois."""
    w, f, b = [suave(TRONCO[:, 0], TRONCO[:, k], y) for k in (1, 2, 3)]
    cf, cb = f + 0.40 * (b - f), b - 50
    c, s = [np.sign(k) * np.abs(k) ** (2 / N_TRONCO) for k in (np.cos(volta), np.sin(volta))]
    prof = np.where(s > 0, cb + (b - cb) * s, cf + (cf - f) * s)
    # A parte reta da lateral é percorrida bem perto de volta = 0 e volta = pi.
    lado = np.clip(1 - np.abs(np.sin(volta)) / 0.10, 0, 1)
    meio = (cf + cb) / 2
    prof = np.where(lado > 0, prof + (meio - prof) * lado, prof)
    fundo = np.clip(np.minimum(prof - cf, cb - prof) / 45, 0, 1)
    return w * c - np.sign(c) * 24 * fundo * fundo * (3 - 2 * fundo), prof


def manga(y):
    return [suave(MANGA[:, 0], MANGA[:, k], y) for k in range(1, 5)]


def costura(graus):
    """Altura da costura da manga. graus: 0 é a frente do braço, 90 é o lado de fora."""
    a = np.radians(graus)
    return 728 + 66 * (1 - np.sin(a)) + 10 * np.abs(np.cos(a))


# ---------------------------------------------------------------- onde cada parte fica na textura
LARG, ALT, Z = 4900, 3700, 3
Y0, X0 = 570, 112


def tex_tronco(x, y, tras=False):
    """x de 112 a 926: na frente é o x do desenho; passando da lateral, continua pela volta do corpo."""
    return (np.asarray(x, float) - X0) * Z + (2450 if tras else 0), (np.asarray(y, float) - Y0) * Z


def tex_manga(graus, y):
    """graus de -90 (junto do corpo) até 270."""
    return (np.asarray(graus, float) + 90) / 360 * 2100, 1500 + (np.asarray(y, float) - Y0) * Z


def tex_gola(volta, atraves):
    """volta e atraves de 0 a 1."""
    return np.asarray(volta, float) * LARG, 3004 + np.asarray(atraves, float) * 690
