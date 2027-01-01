"""O que cada bicho faz, quadro a quadro. Só contas: o animar.py aplica no Blender.

Cada cena recebe o quadro e devolve um dicionário: o que não estiver nele fica na pose de descanso.
  corpo, cabeca, orelha_e, orelha_d, rabo, pingente, pata_e, pata_d, aceno, tigela, ossinho, caneca: (giro, x, y)
  estica: quanto o peito enche     face: a cara     mostra: objetos à vista     z: fase das letras do sono
Giro positivo é no sentido do relógio; x e y em pontos do desenho. Os tempos das cenas longas são os de app/Atuacao.cs.
"""
import math

VOLTA = 48


def onda(k, volta=VOLTA, fase=0.0):
    return math.sin(2 * math.pi * (k / volta + fase))


def liga(k, *marcos):
    """Curva suave que passa por (quadro, valor)."""
    for (a, va), (b, vb) in zip(marcos, marcos[1:]):
        if k < a:
            return va
        if k < b:
            t = (k - a) / (b - a)
            return va + (vb - va) * t * t * (3 - 2 * t)
    return marcos[-1][1]


def enche(k, forca=1.0):
    return .010 * forca * (0.5 - 0.5 * math.cos(2 * math.pi * k / VOLTA))


def tremida(k, em):
    """Uma orelha espanta uma mosca."""
    return {0: 7, 1: -4, 2: 6, 3: -2}.get(k - em, 0)


def soma(*poses):
    saida = {}
    for p in poses:
        for n, v in p.items():
            saida[n] = tuple(a + b for a, b in zip(saida.get(n, (0, 0, 0)), v)) if isinstance(v, tuple) else v
    return saida


def quanto(pose, f):
    return {n: tuple(a * f for a in v) for n, v in pose.items()}


def descanso(k, gato=False):
    o = 1.6 * onda(k, fase=-.12)
    return dict(estica=enche(k), cabeca=(.5 * onda(k, fase=-.1), 0, 0), orelha_e=(o + tremida(k, 31), 0, 0), orelha_d=(-o + (tremida(k, 12) if gato else 0), 0, 0),
                rabo=((9 if gato else 5) * onda(k), 0, 0), pingente=(5 * onda(k, fase=-.2), 0, 0), face=dict(olhos="aberto", boca="fechada"))


# ---------------------------------------------------------------- jeitos que valem para todos
def parada(k, gato):
    return descanso(k, gato)


def jeito(k, gato, base, **face):
    """Um jeito segurado, respirando por cima."""
    return soma(descanso(k, gato), base, dict(face=face))


CURIOSA = dict(cabeca=(-7, -6, -4), orelha_e=(7, 0, 0), orelha_d=(-7, 0, 0))
PERGUNTA = dict(cabeca=(13, 14, 4), orelha_e=(9, 0, 0), orelha_d=(3, 0, 0))
TRISTE = dict(cabeca=(-7, -6, 26), orelha_e=(-13, 0, 4), orelha_d=(13, 0, 4), rabo=(24, 0, 46))
TRISTE_GATO = dict(cabeca=(-6, -6, 24), orelha_e=(-26, -6, 12), orelha_d=(26, 6, 12), rabo=(20, 0, 60))
DORME = dict(cabeca=(-9, -12, 54), orelha_e=(-9, 0, 4), orelha_d=(9, 0, 4), rabo=(16, 0, 30))
DORME_GATO = dict(cabeca=(-8, -12, 60), orelha_e=(-12, -3, 6), orelha_d=(12, 3, 6), rabo=(16, 0, 40))
FELIZ = dict(cabeca=(0, 0, -6), orelha_e=(9, 0, 0), orelha_d=(-9, 0, 0))


def curiosa(k, gato):
    return soma(jeito(k, gato, CURIOSA, olhos="aberto", sob="alta", boca="fechada"), dict(rabo=(0 if gato else 9 * onda(k, 12), 0, 0)))


def pergunta(k, gato):
    return soma(jeito(k, gato, PERGUNTA, olhos="cima", sob=("alta", "normal"), boca="fechada"), dict(rabo=((6 * onda(k, 24)) if gato else 12 * onda(k, 12), 0, 0)))


def feliz(k, gato):
    pulo = abs(onda(k, 16))
    p = soma(descanso(k, gato), FELIZ, dict(face=dict(olhos="feliz", sob="alta", boca="aberta"), cabeca=(3 * onda(k, 48), 0, -9 * pulo),
                                           orelha_e=(6 * onda(k, 8 if not gato else 16), 0, 0), orelha_d=(-6 * onda(k, 8 if not gato else 16), 0, 0),
                                           rabo=((13 * onda(k, 16)) if gato else 26 * onda(k, 6), 0, 0), pingente=(9 * onda(k, 8), 0, 0)))
    return p


def triste(k, gato):
    return jeito(k, gato, TRISTE_GATO if gato else TRISTE, olhos="triste", sob="triste", boca="triste", lagrima=True)


def dormindo(k, gato):
    p = jeito(k, gato, DORME_GATO if gato else DORME, olhos="fechado", boca="fechada")
    p["estica"] = enche(k, 2.0)
    p["cabeca"] = (p["cabeca"][0], p["cabeca"][1], p["cabeca"][2] + 5 * onda(k, fase=.25))
    p["rabo"] = (16, 0, 40)
    p["z"] = k / VOLTA
    return p


def tonta(k, gato):
    a = 2 * math.pi * k / 24
    o = (22 if gato else 12) * math.cos(a)
    return dict(cabeca=(10 * math.sin(a), 4 * math.sin(a), 4 * math.cos(2 * a)), corpo=(1.5 * math.sin(a), 0, 0), orelha_e=(o, 0, 0), orelha_d=(o, 0, 0), rabo=(14 * math.cos(a), 0, 0),
                pingente=(18 * math.sin(a - .6), 0, 0), face=dict(olhos=f"tonto{k // 2 % 6}", sob="triste", boca="aberta" if not gato else "fala3"))


def bocejar(k, gato):
    f = liga(k, (4, 0), (13, 1), (25, 1), (33, 0))
    boca = "fechada" if k < 5 or k > 31 else "bocejo1" if k < 7 or k > 28 else "bocejo2" if k < 10 or k > 25 else "bocejo3"
    olhos = "aberto" if k < 3 or k > 41 else "meio" if k < 6 or 31 < k < 37 or k > 39 else "fechado"
    o = -24 if gato else -9
    return soma(descanso(k, gato), dict(cabeca=(-5 * f, 0, -12 * f), orelha_e=(o * f, 0, 0), orelha_d=(-o * f, 0, 0)), dict(face=dict(olhos=olhos, sob="alta" if f > .5 else "normal", boca=boca)))


def toctoc(k, gato):
    """Bate nos quadros 8 e 11, os mesmos do som."""
    sobe = liga(k, (0, 560), (6, 0), (24, 0), (34, 560))
    perto = {7: .5, 8: 1, 9: .7, 10: .3, 11: 1, 12: .7, 13: .3}.get(k, 0)
    f = liga(k, (0, 0), (6, 1), (28, 1), (38, 0))
    p = soma(descanso(k, gato), dict(cabeca=(6 * f, 10 * f, 0), orelha_e=(8 * f, 0, 0), orelha_d=(-8 * f, 0, 0), rabo=(0 if gato else 14 * f * onda(k, 8), 0, 0)),
             dict(face=dict(olhos="aberto", sob="alta" if f > .4 else "normal", boca="fala2" if 7 <= k < 15 else "fechada"), aceno=(0, 0, sobe), cresce=1 + .14 * perto))
    p["mostra"] = (["aceno"] if sobe < 555 else []) + (["faiscas"] if k in (8, 9, 11, 12, 13) else [])
    return p


# ---------------------------------------------------------------- no computador
def toques(k, passo=6):
    """Altura das duas patas digitando; param um instante a cada meia volta."""
    if k % 24 >= 18:
        return 0, 0
    return tuple(max(0, math.sin(2 * math.pi * (k % passo + f) / passo)) for f in (0, passo / 2))


def notebook(k, gato):
    a, b = toques(k)
    return soma(descanso(k, gato), dict(cabeca=(-2, 2, 6 + 2 * (a + b)), pata_e=(0, 0, -20 * a), pata_d=(0, 0, -20 * b)),
                dict(face=dict(olhos="baixo", sob="foco", boca="fechada"), mostra=["note", "pata_e", "pata_d"]))


def esforco_cachorro(k, gato):
    f = liga(k, (4, 0), (12, 1), (78, 1), (90, 0))
    a, b = toques(k, 4 if 12 <= k < 78 else 6)
    return soma(descanso(k), dict(cabeca=(-2 + 4 * f, 2, 6 + 22 * f + 3 * (a + b)), orelha_e=(-7 * f, 0, 0), orelha_d=(7 * f, 0, 0), pata_e=(0, 0, -24 * a), pata_d=(0, 0, -24 * b), rabo=(8 * f * onda(k, 12), 0, 0)),
                dict(face=dict(olhos="foco" if f > .5 else "baixo", sob="foco", boca="linguinha" if f > .6 else "fechada"), mostra=["note", "pata_e", "pata_d"]))


def esforco_gato(k, gato):
    """Amassa pãozinho no teclado, de olho quase fechado."""
    f = liga(k, (4, 0), (12, 1), (78, 1), (90, 0))
    a, b = toques(k)
    m = onda(k, 24)
    ap, bp = max(0, m), max(0, -m)
    return soma(descanso(k, True), dict(cabeca=((1 - f) * -2 + 5 * f * m, 2 + 6 * f * m, 6 + 14 * f), orelha_e=(-8 * f, 0, 0), orelha_d=(8 * f, 0, 0), rabo=(10 * f * onda(k, 24), 0, 0),
                                       pata_e=(0, 0, -20 * a * (1 - f) - 46 * ap * f), pata_d=(0, 0, -20 * b * (1 - f) - 46 * bp * f)),
                dict(face=dict(olhos="sono" if f > .5 else "baixo", sob="normal" if f > .5 else "foco", boca="linguinha" if f > .6 else "fechada"), mostra=["note", "pata_e", "pata_d"]))


def cafe_cachorro(k, gato):
    """Bebe água: o pote sobe do 10 ao 19, tapa a boca até o 46, descansa e desce."""
    if k < 10 or k >= 84:
        return notebook(k, gato)
    y = liga(k, (10, 560), (19, 0), (46, 0), (54, 110), (71, 110), (82, 560)) + (5 * math.sin(k * math.pi / 3) if 20 <= k < 46 else 0)
    bebe = 19 <= k < 47
    face = dict(olhos="fechado" if bebe else "feliz" if 50 <= k < 74 else "aberto", sob="alta" if 48 < k < 76 else "normal", boca="linguinha" if 50 <= k < 62 else "fechada")
    return soma(descanso(k), dict(cabeca=(0, 0, -4 if not bebe else 4), rabo=(14 * onda(k, 8) if 48 <= k < 76 else 0, 0, 0)), dict(face=face, tigela=(0, 0, y), segura_e=(8, 0, y), segura_d=(-8, 0, y), mostra=["note", "tigela", "segura_e", "segura_d"]))


def cafe_gato(k, gato):
    """Empurra a caneca até ela cair, e faz cara de quem não viu nada."""
    f = liga(k, (4, 0), (10, 1), (52, 1), (60, 0))
    p = dict(cabeca=(7 * f, 16 * f, 4 * f))
    empurra = {16: .5, 17: 1, 18: .6, 24: .5, 25: 1, 26: .6, 33: .4, 34: .8, 35: 1, 36: 1, 37: .6}.get(k, 0)
    anda = liga(k, (16, 0), (18, 18), (24, 18), (26, 36), (33, 36), (36, 54))
    cai = max(0, k - 37)
    queda = (min(90, 7 * cai), anda + 4 * min(cai, 8), 5.2 * cai ** 2)
    braco = liga(k, (8, 300), (14, 0), (40, 0), (47, 300))
    a, b = toques(k) if k < 8 or k >= 80 else (0, 0)
    if 8 <= k < 80:
        p["pata_e"] = (0, 0, 0)
    olhos = "baixo" if k < 5 or k >= 80 else "lado_d" if k < 46 else "aberto" if k < 58 else "lado_e" if k < 66 else "feliz" if k < 78 else "aberto"
    face = dict(olhos=olhos, sob="alta" if 38 <= k < 66 else "normal", boca="fechada")
    if k < 5 or k >= 80:
        face["sob"] = "foco"
    mostra = ["note", "pata_e"] + (["pata_d"] if braco > 290 else ["empurra"]) + (["caneca"] if 4 <= k and queda[2] < 420 else [])
    entra = liga(k, (4, 230), (9, 0))
    return soma(descanso(k, True), p, dict(pata_e=(0, 0, -20 * a), pata_d=(0, 0, -20 * b), empurra=(0, 44 * empurra + anda * .9, braco), caneca=(queda[0], queda[1], queda[2] + entra),
                                          rabo=(12 * onda(k, 16) * f, 0, 0), orelha_e=(6 * f - (18 if 40 <= k < 46 else 0), 0, 0), orelha_d=(-6 * f + (18 if 40 <= k < 46 else 0), 0, 0)), dict(face=face, mostra=mostra))


# ---------------------------------------------------------------- à toa
def celular_cachorro(k, gato):
    """Rói o ossinho. Do 24 ao 71 é uma volta fechada."""
    y = liga(k, (3, 560), (14, 90), (20, 0), (73, 0), (77, 90), (87, 560))
    m = onda(k, 8) if 20 <= k < 73 else 0
    roi = 16 <= k < 76
    olhos = "aberto" if k < 5 or k >= 85 else "fechado" if k in (41, 42) else "meio" if k in (40, 43, 84) else "baixo"
    boca = ("bocejo1" if m > 0 or not 20 <= k < 73 else "fala1") if roi else "fechada"
    return soma(descanso(k), dict(cabeca=(3.5 * m, 0, 6 * m + (8 if roi else 0)), orelha_e=(4 * m, 0, 0), orelha_d=(4 * m, 0, 0), rabo=(12 * onda(k, 12) if roi else 0, 0, 0)),
                dict(face=dict(olhos=olhos, sob="normal", boca=boca), ossinho=(-7 + 5 * m, 0, y + 5 * m), segura_e=(9, 30, y + 60 + 4 * m), segura_d=(-9, -30, y + 52 + 4 * m),
                     mostra=["ossinho", "segura_e", "segura_d"] if y < 550 else []))


def celular_gato(k, gato):
    """Toma banho: três lambidas na pata e uma passada atrás da orelha. Do 24 ao 71 é uma volta fechada."""
    sobe = liga(k, (3, 560), (16, 0), (74, 0), (87, 560))
    n = k - 24 if 24 <= k < 72 else None
    lambe, passa = 0, 0
    if n is not None:
        lambe = max(0, onda(n, 8)) if n < 24 else 0
        passa = liga(n, (24, 0), (29, 1), (34, .55), (39, 1), (47, 0)) if n >= 24 else 0
    lambendo = 18 <= k < 50 or 70 <= k < 74
    olhos = "aberto" if k < 6 or k >= 86 else "meio" if k in (6, 7, 84, 85) else "fechado"
    return soma(descanso(k, True), dict(cabeca=(-5 * (sobe < 300) - 3 * lambe + 10 * passa, -8 * (sobe < 300) + 10 * passa, 10 - 9 * lambe if lambendo else 6 * (sobe < 300)),
                                       orelha_e=(-26 * passa, 0, 0), rabo=(8 * onda(k, 24), 0, 0)),
                dict(face=dict(olhos=olhos, sob="normal", boca="linguinha" if lambendo and lambe > .15 else "fechada"), banho=(-14 * passa, -58 * passa, sobe - 250 * passa + 5 * lambe), mostra=["banho"] if sobe < 550 else []))


def soprar_cachorro(k, gato):
    """Lambe o focinho, olhando para cima."""
    f = liga(k, (5, 0), (10, 1), (33, 1), (39, 0))
    fase = next((k - i for i in (12, 20) if i <= k < i + 7), None)
    olhos = "meio" if k in (5, 36, 38) else "fechado" if k == 37 else "cima" if 6 <= k < 36 else "aberto"
    return soma(descanso(k), dict(cabeca=(0, 0, -6 * f), orelha_e=(7 * f, 0, 0), orelha_d=(-7 * f, 0, 0)),
                dict(face=dict(olhos=olhos, sob="alta" if f > .5 else "normal", boca="fala1" if fase is not None else "fechada"), lambe=None if fase is None else -1 + fase / 3))


def soprar_gato(k, gato):
    """Segue uma mosquinha com os olhos."""
    x = liga(k, (4, 0), (9, -1), (18, -1), (25, 1), (35, 1), (42, 0))
    olhos = "meio" if k in (20, 22, 41) else "fechado" if k == 21 else "lado_e" if x < -.5 else "lado_d" if x > .5 else "cima" if 9 < k < 38 else "aberto"
    return soma(descanso(k, True), dict(cabeca=(6 * x, 14 * x, -4 * abs(x)), orelha_e=(6 * abs(x) + tremida(k, 13), 0, 0), orelha_d=(-6 * abs(x) - tremida(k, 29), 0, 0), rabo=(8 * onda(k, 24), 0, 0)),
                dict(face=dict(olhos=olhos, sob="alta" if abs(x) > .4 else "normal", boca="fechada")))


#               cena, quadros, pisca, fala, quadros de passagem, o que desfaz na passagem
def lista(gato):
    return dict(
        parada=(parada, 48, True, True, 0), curiosa=(curiosa, 48, True, True, 4), pergunta=(pergunta, 48, True, True, 4), feliz=(feliz, 48, False, True, 4),
        triste=(triste, 48, True, True, 4), dormindo=(dormindo, 48, False, False, 4), notebook=(notebook, 48, True, True, 0),
        esforco=(esforco_gato if gato else esforco_cachorro, 96, False, False, 0), cafe=(cafe_gato if gato else cafe_cachorro, 96, False, False, 0),
        celular=(celular_gato if gato else celular_cachorro, 96, False, False, 0), soprar=(soprar_gato if gato else soprar_cachorro, 48, False, False, 0),
        bocejar=(bocejar, 48, False, False, 0), tonta=(tonta, 24, False, False, 0), toctoc=(toctoc, 48, False, False, 0))


# Qual cena o app toca para cada sequência e cara da Claudenete.
MAPA = {"parada/curious": "curiosa", "parada/question": "pergunta", "parada/radiante": "feliz", "parada/happy": "feliz", "parada/sad": "triste", "parada/awkward": "triste",
        "parada/cochilando": "dormindo", "parada/surprised": "curiosa"}


def passagem(cena, i, de, gato):
    """O quadro i da passagem entre o descanso e a cena: a pose vem aos poucos, a cara muda no meio do caminho."""
    f = (i + 1) / (de + 1)
    f = f * f * (3 - 2 * f)
    a, b = descanso(0, gato), cena(0, gato)
    p = {n: tuple(x + (y - x) * f for x, y in zip(a.get(n, (0, 0, 0)), b.get(n, (0, 0, 0)))) for n in set(a) | set(b) if isinstance(a.get(n, b.get(n)), tuple)}
    p["estica"] = 0
    p["face"] = dict(a["face"], olhos="meio") if i == de // 2 - 1 else (b if i >= de // 2 else a)["face"]
    return p
