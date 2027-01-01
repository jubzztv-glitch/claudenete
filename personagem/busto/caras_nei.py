"""As caras do Claudenei: as da Claudenete com olhos mais estreitos e sem cílios, sobrancelha grossa e boca mais larga.

Também diz onde crescem a barba e o bigode, que saem numa imagem à parte para o app pintar com a cor do cabelo.
"""
import numpy as np

import caras

PELO = (70, 44, 36)
SOMBRA, TRACO_FINO = (222, 170, 164), (110, 62, 58)
BARBA, BIGODE = (255, 0, 0), (0, 255, 0)


def _olho(p):
    x, y = p
    x = 414 - (414 - x) * 0.25 if x < 414 else x         # a pontinha de fora some
    return 452 + (x - 452) * 0.97, 313 + (y - 313) * 0.87


def _linha(pontos):
    return [_olho(p) for p in pontos]


def olho(o):
    novo = dict(o, cilios=[], cilios_cima=[], iris=(*_olho(o["iris"][:2]), o["iris"][2] * 0.86, o["iris"][3] * 0.90),
                pupila=(*_olho(o["pupila"][:2]), o["pupila"][2], o["pupila"][3] * 0.9),
                brilhos=[(a * 0.86, b * 0.86, c * 0.9, d * 0.9) for a, b, c, d in o["brilhos"]],
                dobras=[(_linha(l), larg, forca) for l, larg, forca in o["dobras"]])
    for k in ("abre_cima", "abre_baixo", "faixa_cima", "faixa_baixo", "sombra_cima", "cantinho", "palpebra"):
        novo[k] = _linha(o[k])
    for k in ("linha_baixo", "olheira", "arco"):
        if o.get(k):
            novo[k] = (_linha(o[k][0]), *o[k][1:])
    if "espiral" in o:
        x, y, raio, giro = o["espiral"]
        novo["espiral"] = (x, y, raio * 0.9, giro)
    return novo


def sobrancelha(s):
    """Mais baixa, reta e grossa. A brava já encosta no olho, então quase não desce; a caída perde a cara de choro."""
    caida = max(0, s["topo"][0][1] - s["topo"][-1][1]) * 0.62

    def desce(pontos, grossa):
        return [(x, y + caida * (x - 412) / 76 + float(np.interp(y, [268, 298], [8, -2])) + grossa * float(np.interp(x, [412, 430, 478, 490], [0, 1, 1, 0.6]))) for x, y in pontos]
    return dict(s, topo=desce(s["topo"], -2.6), base=desce(s["base"], 2.8), sombra=None, cor=PELO)


def _boca(v):
    """Alarga tudo que é ponto. Número solto é largura de traço e fica como está."""
    if isinstance(v, dict):
        return {k: _boca(x) for k, x in v.items() if k not in ("labio", "corado")}
    if isinstance(v, tuple) and len(v) == 2 and all(isinstance(n, (int, float)) for n in v):
        return 519 + (v[0] - 519) * 1.10, v[1] + 1.5
    if isinstance(v, list) and v and isinstance(v[0], (int, float)):
        return v
    if isinstance(v, tuple) and len(v) in (3, 4) and all(isinstance(n, (int, float)) for n in v):
        return v                                         # cor ou oval
    return type(v)(_boca(x) for x in v) if isinstance(v, (list, tuple)) else v


# A boca fechada dele é quase reta, com um canto de nada para cima.
RETA = dict(linhas=[([(478, 428), (492, 428.4), (506, 427.6), (519, 428.4), (533, 427.4), (547, 426), (559, 423.4)], [3.0, 2.2, 2.0, 2.0, 2.0, 2.4, 3.4])], sombra=([(508, 441.6), (519, 442.2), (530, 441.6)], [2.4, 4.2, 2.4]))
SERIA = (caras.NEUTRAL["boca"], caras.FECHADA, caras.CARAS["think"]["boca"])


def cara(c):
    return dict(c, olho=olho(c["olho"]), sobrancelha=sobrancelha(c["sobrancelha"]), boca=RETA if any(c["boca"] is b for b in SERIA) else _boca(c["boca"]),
                blush=(c["blush"][0], c["blush"][1] * 0.3), bochecha=(c["bochecha"][0], c["bochecha"][1] * 0.35), nariz=(c["nariz"][0], c["nariz"][1] * 0.5))


FECHADO = olho(caras.FECHADO)
CARAS = {n: cara(c) for n, c in caras.CARAS.items()}
EXTRAS = {n: cara(c) for n, c in caras.EXTRAS.items()}
# De braços cruzados ou coçando a cabeça, ele olha para os lados.
EXTRAS |= {n: cara(dict(caras.NEUTRAL, olho=dict(caras.OLHO, desvio=d))) for n, d in (("lado_e", 7), ("lado_d", -7))}


def nariz(t):
    """O dele tem osso: a sombra de um lado e o traço que desce até a ponta."""
    t.area([(511, 318), (507, 340), (501, 364), (503, 374), (512, 377), (510, 352)], SOMBRA, forca=0.42, borrao=1.2)
    t.risco([(509, 332), (506, 350), (500.6, 367), (502.6, 374)], TRACO_FINO, [0.3, 1.5, 2.0, 0.6], forca=0.9)
    t.area([(506, 386), (519, 391), (531, 386), (524, 394), (513, 394)], SOMBRA, forca=0.55, borrao=1.0)


def pelos(t):
    """Nada aqui aparece na imagem do rosto: só na dos pelos."""
    def mancha(pontos, qual, lado=-1, tom=0):
        t.area(pontos, None, lado, pelo=(*qual, tom))

    def fio(pontos, qual, largura, lado=-1, tom=255):
        t.risco(pontos, None, largura, lado, pelo=(*qual, tom))
    beira = [(384, 276), (395, 298), (402, 322), (408, 346), (419, 367), (436, 383), (453, 393), (462, 405), (466, 419), (473, 433), (488, 440), (505, 442.5), (512, 441), (519, 437)]
    from pintar_rosto import curva
    c = curva(beira)
    for lado in (-1, 1):
        mancha(np.vstack([c, [(519.5, 520), (340, 520), (340, 276)]]), BARBA, lado)
        # Por baixo do queixo a barba é mais escura, e os fios descem acompanhando a mandíbula.
        mancha(np.vstack([curva([(384, 352), (400, 398), (430, 436), (466, 464), (519.5, 474)]), [(519.5, 520), (340, 520), (340, 352)]]), BARBA, lado, 120)
        fio(beira, BARBA, [0.8, 2.2, 2.6, 2.6, 2.4, 1.6], lado)
        for linha in ([(394, 318), (399, 346), (410, 372)], [(407, 362), (420, 388), (440, 408)], [(430, 392), (446, 412), (462, 434)], [(452, 404), (461, 428), (478, 450)],
                      [(416, 402), (436, 428), (462, 450)], [(486, 450), (496, 462), (510, 470)], [(470, 440), (482, 462), (500, 478)]):
            fio(linha, BARBA, [0.3, 1.9, 0.3], lado)
        bigode = np.vstack([curva([(519.5, 395.5), (508, 391), (491, 393.5), (476, 402), (468, 419)]), curva([(468, 419), (481, 420), (496, 418), (510, 416.5), (519.5, 419)])])
        mancha(bigode, BIGODE, lado)
        fio(np.vstack([bigode[::5], bigode[-1:]]), BIGODE, 1.9, lado)
        for linha in ([(513, 397), (499, 400), (482, 411)], [(512, 403), (499, 406.5), (483, 415)], [(513, 409), (502, 411.5), (490, 416)], [(506, 394), (491, 398.5), (476, 411)]):
            fio(linha, BIGODE, [0.3, 1.4, 0.3], lado)
