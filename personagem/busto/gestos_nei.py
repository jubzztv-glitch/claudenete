"""Os gestos que só o Claudinei tem: coçar a cabeça, cruzar os braços e dormir de cabeça caída, com o capuz se for moletom.

Nos dois primeiros o braço é inteiro, do ombro aos dedos: parado, ele desce reto e a mão fica abaixo da foto; no gesto, dobra no cotovelo.
Medidas em pixels do desenho (x, profundidade, y), como em celular.py. Só usa numpy: quem monta é claudinei.py e quem mexe é animar.py.

cocar       a mão direita dele (à esquerda da foto) coça o lado da cabeça;
bracos      cruza os braços, olha para os lados e descruza;
adormecer   a cabeça cai para o lado e o capuz sobe: 12 quadros, que o app também toca ao contrário para acordar;
dormindo    a volta do sono, com a respiração funda e os Zs subindo.
"""
import numpy as np

QUADROS = dict(cocar=48, bracos=48, adormecer=12, dormindo=48)
MEIO = 519
EIXO = (MEIO, 505)                            # a cabeça gira em volta daqui: a base do queixo
# Inclinado, o rosto sai do pedaço da parada (animar.ROSTO): aqui o pedaço acompanha, com a barba inteira.
ROSTO = dict(cocar=(352, 200, 672, 512), adormecer=(372, 192, 760, 536), dormindo=(372, 192, 760, 536))
DEITA, DESLIZA = 13.0, (46.0, 14.0)           # dormindo: graus, e quanto a cabeça vai para a direita e para baixo

# O braço parado, do ombro ao pulso: distância do meio, profundidade e y. É por aqui que a manga já passa.
OMBRO, COTOVELO, PULSO = (300, 586, 640), (346, 586, 930), (352, 584, 1290)
# Os mesmos três pontos em cada gesto, no x da foto.
POSES = dict(
    cocar={-1: ((206, 560, 618), (120, 392, 716), (296, 336, 296))},
    bracos={-1: ((214, 560, 650), (160, 440, 905), (560, 236, 846)), 1: ((824, 560, 650), (880, 440, 915), (470, 262, 902))})

# Mãos já no lugar do gesto: punho e dedos, da junta à ponta, com x, profundidade, y e raio.
MAOS = dict(
    cocar={-1: ((312, 330, 254, 32), dict(
        indicador=[(310, 316, 202, 19), (326, 300, 162, 16.5), (356, 306, 138, 15), (382, 326, 130, 13)],
        medio=[(330, 312, 202, 20), (352, 292, 168, 17), (382, 298, 150, 15.5), (406, 320, 146, 13)],
        anelar=[(348, 312, 212, 19), (374, 292, 186, 16.5), (402, 298, 172, 15), (422, 320, 170, 13)],
        minimo=[(358, 318, 230, 18), (384, 300, 212, 15), (408, 306, 202, 13.5), (424, 322, 200, 12)],
        polegar=[(296, 336, 234, 21), (290, 322, 192, 16), (304, 316, 162, 14), (324, 322, 150, 12.5)]))},
    bracos={-1: ((590, 232, 842, 30), dict(
        indicador=[(648, 226, 812, 19), (694, 232, 792, 16), (728, 262, 788, 14.5), (748, 296, 792, 13)],
        medio=[(654, 224, 832, 20), (702, 228, 820, 17), (738, 260, 818, 15), (758, 296, 822, 13)],
        anelar=[(652, 226, 852, 19), (698, 230, 848, 16.5), (732, 260, 848, 15), (752, 294, 850, 13)],
        minimo=[(644, 230, 872, 18), (686, 234, 874, 15), (716, 260, 876, 13.5), (734, 290, 878, 12)],
        polegar=[(606, 226, 818, 21), (634, 216, 786, 16), (662, 222, 766, 14), (684, 236, 758, 12)])),
        1: ((440, 266, 900, 30), dict(medio=[(390, 280, 896, 28), (350, 300, 894, 24), (316, 316, 892, 18)]))})

Z = [(54, 0), (54, 1 / 3), (54, 2 / 3)]       # tamanho, e em que ponto da subida cada letra começa


def macio(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def quanto(nome, k):
    """0 parado, 1 no meio do gesto."""
    if nome == "adormecer":
        return float(macio((k + 1) / 12.5))
    if nome == "dormindo":
        return 1.0
    return float(macio(np.interp(k, [3, 10, 37, 44], [0, 1, 1, 0])))


def gira_cabeca(nome, k):
    """Graus (positivo cai para a direita da foto) e quanto a cabeça anda, em pixels: direita e para baixo."""
    q = quanto(nome, k)
    if nome in ("adormecer", "dormindo"):
        return DEITA * q, DESLIZA[0] * q, DESLIZA[1] * q
    if nome == "cocar":
        return -5.0 * q + 0.8 * q * np.sin(k * np.pi / 2), -4 * q, 3 * q
    return 0.0, 0.0, 0.0


def capuz_em(nome, k):
    """0 arriado, 1 vestido."""
    return float(macio((k - 2) / 9)) if nome == "adormecer" else 1.0


def _unit(v):
    return v / np.linalg.norm(v, axis=-1, keepdims=True)


def _gira_de(a, b):
    """Matrizes que levam a direção a para cada b, pelo caminho mais curto."""
    a, b = _unit(np.asarray(a, float)), _unit(np.atleast_2d(np.asarray(b, float)))
    v, c = np.cross(a, b), (b @ a)[:, None, None]
    z = np.zeros(len(b))
    s = np.stack([np.stack([z, -v[:, 2], v[:, 1]], 1), np.stack([v[:, 2], z, -v[:, 0]], 1), np.stack([-v[:, 1], v[:, 0], z], 1)], 1)
    return np.eye(3) + s + s @ s / (1 + c)


def _slerp(a, b, t):
    a, b = _unit(np.asarray(a, float)), _unit(np.asarray(b, float))
    w = np.arccos(np.clip(a @ b, -1, 1))
    return a if w < 1e-6 else (np.sin((1 - t) * w) * a + np.sin(t * w) * b) / np.sin(w)


class Braco:
    """O braço num instante: leva cada ponto do braço parado para o gesto, dobrando macio no ombro e no cotovelo."""
    PASSO = 4.0

    def __init__(self, nome, lado, t):
        r = [np.array([MEIO + lado * x, p, y], float) for x, p, y in (OMBRO, COTOVELO, PULSO)]
        g = [np.array(q, float) for q in POSES[nome][lado]]
        self.r = r
        longo = [np.linalg.norm(r[i + 1] - r[i]) for i in (0, 1)]
        largo = [np.linalg.norm(g[i + 1] - g[i]) for i in (0, 1)]
        # O antebraço sai um pouco na frente do cotovelo, como num braço de verdade.
        cima, baixo = _slerp(r[1] - r[0], g[1] - g[0], t), _slerp(r[2] - r[1], g[2] - g[1], t)
        s = np.arange(-130, longo[0] + longo[1] + 160, self.PASSO)
        peso = macio((s - longo[0] + 80) / 160)[:, None]
        solta = macio((s + 50) / 110)[:, None]                     # acima do ombro a manga fica onde está
        reto0, reto1 = _unit(r[1] - r[0]), _unit(r[2] - r[1])
        parado = reto0 * (1 - peso) + reto1 * peso
        d = _unit(cima * (1 - peso) + baixo * peso)
        d = _unit(parado * (1 - solta) + d * solta)
        estica = (1 + (largo[0] / longo[0] - 1) * t) * (1 - peso[:, 0]) + (1 + (largo[1] / longo[1] - 1) * t) * peso[:, 0]
        estica = 1 + (estica - 1) * solta[:, 0]
        i0 = int(np.argmin(np.abs(s)))

        def soma(dir_, e):
            c = np.cumsum(dir_ * (e * self.PASSO)[:, None], 0)
            return c - c[i0]
        self.s, self.parado, self.novo = s, r[0] + soma(parado, np.ones(len(s))), r[0] + (g[0] - r[0]) * t * solta + soma(d, estica)
        self.fim = longo[0] + longo[1]
        # A dobra macia corta caminho: o resto some ao longo do antebraço, e o pulso chega onde deve.
        alvo = r[0] + (g[0] - r[0]) * t + cima * longo[0] * (1 + (largo[0] / longo[0] - 1) * t) + baixo * longo[1] * (1 + (largo[1] / longo[1] - 1) * t)
        erro = alvo - self._em(self.novo, np.array([self.fim]))[0]
        self.novo += erro * macio(s / self.fim)[:, None]
        self.r0 = _gira_de((0, 0, 1), parado)
        # De um passo ao outro o giro é pequeno: assim a manga não torce nem quando o braço aponta para cima.
        rumo = _unit(np.gradient(self.novo, axis=0))
        giros = [self.r0[0]]
        for a, c in zip(rumo, rumo[1:]):
            giros.append(_gira_de(a, c)[0] @ giros[-1])
        # Com o braço para cima, o antebraço dá meia-volta: senão ficaria à mostra o lado de trás da manga, pintado de sombra.
        a = np.pi * t * (g[2][2] < g[1][2] - 200) * macio((s - 150) / 300)
        z, c, e = np.zeros(len(a)), np.cos(a), np.sin(a)
        volta = np.stack([np.stack([c, -e, z], 1), np.stack([e, c, z], 1), np.stack([z, z, z + 1], 1)], 1)
        self.r1 = np.array(giros) @ volta

    def _em(self, q, s):
        return np.stack([np.interp(s, self.s, q[:, k]) for k in range(3)], 1)

    def _mat(self, m, s):
        i = np.clip((s - self.s[0]) / self.PASSO, 0, len(self.s) - 1.001)
        a = i.astype(int)
        f = (i - a)[:, None, None]
        return m[a] * (1 - f) + m[a + 1] * f

    def leva(self, q):
        """Pontos da manga e do antebraço. O braço parado desce quase reto: a altura diz em que ponto dele cada um está."""
        s = np.interp(q[:, 2], self.parado[:, 2], self.s)
        r = np.einsum("nji,nj->ni", self._mat(self.r0, s), q - self._em(self.parado, s))
        return self._em(self.novo, s) + np.einsum("nij,nj->ni", self._mat(self.r1, s), r)

    def pulso(self):
        s = np.array([self.fim])
        return self._em(self.novo, s)[0], self._mat(self.r1, s)[0]


_pronto = {}


def braco(nome, lado, t):
    chave = (nome, lado, round(t, 4))
    if chave not in _pronto:
        if len(_pronto) > 8:
            _pronto.clear()
        _pronto[chave] = Braco(nome, lado, t)
    return _pronto[chave]


def mexe_braco(nome, k, q, peca, lado):
    """q em pixels. A mão foi montada já no gesto: volta com o pulso e vem com ele."""
    t = quanto(nome, k)
    b = braco(nome, lado, t)
    if peca.startswith(("mao_", "unha_")):
        (c1, r1), (c0, r0) = b.pulso(), braco(nome, lado, 1.0).pulso()
        q = c1 + (q - c0) @ r0 @ r1.T
    else:
        q = b.leva(q)
    if nome == "cocar":                       # três coçadas de cada vez; a manga segue de leve
        vai = np.sin((k - 11) * np.pi / 1.5) * t * (11 <= k <= 20 or 25 <= k <= 35)
        longe = 1 if peca.startswith("mao_") else macio((700 - q[:, 2]) / 380)[:, None]
        q = q + np.array([9.0, 0, 7.0]) * vai * longe
    return q


def zes(k, q, i):
    """q: a letra i, desenhada em volta do zero. Sobe, cresce e some encolhendo."""
    t = (k / 48 + Z[i][1]) % 1
    cresce = np.sin(np.pi * t) ** 0.6 * (0.45 + 0.75 * t)
    return q * [cresce, 1, cresce] + [818 + 96 * t + 12 * np.sin(2 * np.pi * t), 150, 262 - 196 * t]


def aperta_cabelo(q, g):
    """Dentro do capuz o cabelo não cabe todo para fora: o que passaria do pano volta."""
    c = np.array([MEIO, 556, 300.0])
    r = np.where((q[:, 1] < c[1])[:, None], [176.0, 330.0, 258.0], [176.0, 190.0, 258.0])      # a franja fica
    d = (q - c) / r
    n = np.linalg.norm(d, axis=1)
    alto = 1 - macio((q[:, 2] - 420) / 120)
    fora = np.clip(n - 0.90, 0, None)
    novo = np.where(n > 0.90, 0.90 + 0.10 * np.tanh(fora / 0.10), n)
    return q + (c + d / np.maximum(n, 1e-6)[:, None] * novo[:, None] * r - q) * (macio(g * 1.6) * alto)[:, None]


def assenta_cabelo(q, t, capuz):
    """De capuz, o cabelo comprido passa para trás dos ombros. Sem ele, a mecha do lado em que a cabeça cai vem para a frente do ombro."""
    x = q[:, 0] - MEIO
    fundo = 260 * macio((np.abs(x) - 50) / 50) if capuz else -130 * macio((x - 50) / 50)
    return np.stack([np.zeros(len(q)), fundo * t * macio((q[:, 2] - 430) / 110), np.zeros(len(q))], 1)


def caras(nome):
    def tempos(*partes):
        return [c for c, n in partes for _ in range(n)]
    return dict(
        cocar=tempos(("neutral", 5), ("neutral_meio", 1), ("olha_cima", 16), ("neutral_fechado", 2), ("neutral_meio", 1), ("lado_d", 11), ("neutral_meio", 1), ("neutral", 11)),
        bracos=tempos(("neutral", 7), ("neutral_meio", 1), ("neutral_fechado", 1), ("neutral_meio", 1), ("lado_e", 10), ("neutral_meio", 1), ("neutral_fechado", 1), ("neutral_meio", 1), ("lado_d", 11), ("neutral_meio", 1), ("neutral", 13)),
        adormecer=tempos(("neutral_meio", 4), ("neutral_fechado", 2), ("cochilando", 6))).get(nome)
