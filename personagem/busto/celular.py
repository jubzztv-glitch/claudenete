"""Forma das mãos, do celular e das mangas dobradas da pose do celular.

Medida em docs/referencias/garota/celular/frente.png, em pixels do desenho. A profundidade vem de lado.png, da mesma pasta.
Só usa numpy: quem monta no Blender é montar_busto.py.
"""
import numpy as np
from casca import suave

# Celular visto de trás: beiras, raio do canto, grossura.
APARELHO = dict(x0=446, x1=588, y0=481, y1=757, canto=24, grosso=12)
CAMERA = dict(x0=457, x1=514, y0=493, y1=543, canto=17)
LENTES = [(472.5, 506, 10.5), (472.5, 531, 10.5)]
LUZES = [(498, 503.5, 3.6), (498, 517.5, 5.2)]


def costas(y):
    """Profundidade das costas do celular: em cima ele inclina para longe do rosto."""
    return 225 + 0.2 * (np.asarray(y, float) - 481)


# Cada dedo, da junta da mão até a ponta: x, y, altura à frente das costas do celular (negativa: atrás dele), raio.
# "d" é a mão direita dela, à esquerda no desenho. Onde os dedos se cruzam, um passa por cima do outro.
DEDOS = {
    "d": dict(
        indicador=[(413, 662, 12, 20), (447, 622, 24, 14.5), (479, 606, 19, 13), (499, 597, 13, 11.5)],
        medio=[(420, 690, 14, 19), (469, 650, 24, 15), (499, 638, 16, 13), (521, 632, 11, 11)],
        anelar=[(428, 714, 14, 18), (486, 688, 27, 14.5), (522, 675, 32, 13), (546, 667, 33, 11.5)],
        minimo=[(440, 741, 12, 17), (489, 735, 25, 13), (517, 728, 30, 12), (537, 721, 31, 10.5)],
        polegar=[(414, 672, -14, 20), (424, 630, -30, 14), (446, 603, -34, 12), (474, 584, -32, 10)]),
    "e": dict(
        indicador=[(628, 672, 4, 19), (612, 630, -8, 14), (601, 592, -15, 11.5), (595, 566, -18, 9.5)],
        medio=[(625, 690, 14, 19), (573, 646, 27, 15), (546, 633, 32, 13.5), (525, 622, 33, 11.5)],
        anelar=[(615, 714, 14, 18), (570, 696, 22, 14.5), (543, 688, 14, 12.5), (524, 681, 11, 11)],
        minimo=[(603, 742, 12, 17), (566, 742, 20, 13), (543, 736, 13, 11.5), (526, 731, 10, 10)],
        polegar=[(630, 672, -16, 20), (632, 640, -32, 14), (612, 606, -36, 12), (570, 584, -32, 10)]),
}
PUNHO = {"d": (430, 750, 0, 27), "e": (611, 750, 0, 27)}

# Unhas que aparecem: centro, direção do dedo em graus, meio comprimento e meia largura.
UNHAS = {"d": [(499.5, 592.5, 20, 10, 6.2), (548, 663, 18, 9.5, 6), (536, 718, 18, 7.5, 5.2)], "e": [(523.5, 617.5, 153, 10, 6.4)]}

# Antebraço, do cotovelo até o começo do punho: distância do meio, profundidade, y, meia largura na frente, meia grossura.
# O braço de cima é o da pose parada e fica por trás: assim a animação começa e termina igual a ela.
ANTEBRACO = np.array([[402, 550, 1002, 4, 4], [394, 542, 998, 46, 46], [376, 520, 985, 80, 82], [342, 488, 962, 97, 96], [272, 420, 934, 104, 94],
                      [212, 372, 906, 103, 86], [176, 330, 864, 97, 74], [158, 318, 838, 82, 62]])
# Punho canelado, até a boca da manga, que vira um pouco para a frente e deixa ver a palma.
BARRA = np.array([[168, 326, 852, 76, 56], [154, 320, 832, 83, 61], [118, 300, 780, 84, 60], [77, 270, 735, 81, 58]])


def funde(a, b, k):
    """União de duas formas com a emenda arredondada."""
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def osso(p, a, b):
    """Distância até um pedaço de dedo de raio variável. a e b: x, profundidade, y, raio."""
    a, b = np.array(a, float), np.array(b, float)
    eixo = b[:3] - a[:3]
    t = np.clip((p - a[:3]) @ eixo / (eixo @ eixo), 0, 1)
    return np.linalg.norm(p - (a[:3] + t[..., None] * eixo), axis=-1) - (a[3] + (b[3] - a[3]) * t)


def pontos(lado, dedo):
    return [(x, float(costas(y)) - alto, y, r) for x, y, alto, r in (DEDOS[lado][dedo] if dedo else [PUNHO[lado]])]


def curva(q, n=16):
    """O dedo dobra macio: muitos pedaços curtos numa curva pelas juntas."""
    q = np.array(q, float)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q[:, :3], axis=0), axis=1))]
    c = np.stack([suave(s, q[:, k], np.linspace(0, s[-1], n)) for k in range(4)], 1)
    for _ in range(3):
        c[1:-1] = (c[:-2] + 2 * c[1:-1] + c[2:]) / 4
    return c


def mao(lado):
    return campo_da_mao(pontos(lado, None)[0], {d: pontos(lado, d) for d in DEDOS[lado]})


def campo_da_mao(punho, dedos_, passo=1.25):
    """Campo de distância da mão inteira: valores, canto e passo da grade, em pixels (x, profundidade, y)."""
    todos = np.array([punho] + [p for q in dedos_.values() for p in q])
    menor, maior = (todos[:, :3] - todos[:, 3:]).min(0) - 5, (todos[:, :3] + todos[:, 3:]).max(0) + 5
    n = np.ceil((maior - menor) / passo).astype(int) + 1
    p = np.stack(np.meshgrid(*[menor[k] + passo * np.arange(n[k]) for k in range(3)], indexing="ij"), -1)
    palma, dedos = None, np.full(p.shape[:3], 99.0)
    for q in dedos_.values():
        m = osso(p, punho, q[0])
        palma = m if palma is None else funde(palma, m, 24)
        c = curva(q)
        # Só a caixa em volta do dedo: longe dele a distância não importa.
        i = np.maximum(((c[:, :3] - c[:, 3:]).min(0) - 14 - menor) // passo, 0).astype(int)
        j = (((c[:, :3] + c[:, 3:]).max(0) + 14 - menor) // passo + 2).astype(int)
        caixa = tuple(map(slice, i, j))
        for a, b in zip(c, c[1:]):
            dedos[caixa] = np.minimum(dedos[caixa], osso(p[caixa], a, b))     # sem fundir um dedo no outro
    return funde(palma, dedos, 9), menor, passo


def retangulo(m, n=12, folga=0.0):
    """Contorno de cantos redondos, em (x, y)."""
    r = m["canto"] - folga
    cantos = [(m["x1"], m["y0"], 1, -1, -90), (m["x1"], m["y1"], 1, 1, 0), (m["x0"], m["y1"], -1, 1, 90), (m["x0"], m["y0"], -1, -1, 180)]
    saida = []
    for x, y, sx, sy, ang in cantos:
        a = np.radians(np.linspace(ang, ang + 90, n))
        cx, cy = x - sx * m["canto"], y - sy * m["canto"]
        saida += list(zip(cx + r * np.cos(a), cy + r * np.sin(a)))
    return np.array(saida)
