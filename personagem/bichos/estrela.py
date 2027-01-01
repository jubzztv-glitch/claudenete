"""Monta a Estrela, a gata: preta de peito e dedos brancos, olho amarelo e bigode comprido. Também tem a versão persa."""
import numpy as np

from estudio import almofada, bola, chapa, material, no, torno, tubo
from estudio2d import faixa, linha, oval
from pecas import bocas, com_traco, desenha, olho, tintas, tufos

#              o pelo | o peito e os dedos | as pontas (máscara, orelhas, rabo) | os olhos
CORES = [dict(id="original", nome="Preta e branca", tons=[(68, 64, 80), (252, 248, 246), (68, 64, 80), (232, 212, 84)]),
         dict(id="laranja", nome="Laranja", tons=[(240, 160, 84), (255, 244, 228), (226, 132, 60), (126, 186, 96)]),
         dict(id="cinza", nome="Cinza", tons=[(150, 158, 178), (246, 247, 252), (128, 136, 160), (238, 170, 70)]),
         dict(id="siames", nome="Siamês", tons=[(246, 232, 212), (255, 248, 238), (118, 86, 80), (96, 168, 226)])]
PERSA = [dict(id="branca", nome="Branca", tons=[(252, 248, 246), (255, 253, 252), (246, 234, 230), (102, 170, 226)]),
         dict(id="creme", nome="Creme", tons=[(246, 214, 170), (255, 242, 222), (234, 184, 130), (226, 150, 62)]),
         dict(id="fumaca", nome="Cinza fumaça", tons=[(142, 148, 168), (226, 229, 238), (112, 118, 140), (238, 176, 72)]),
         dict(id="original", nome="Preta e branca", tons=[(80, 75, 92), (252, 248, 246), (80, 75, 92), (226, 208, 84)])]


def vira(p):
    p = np.asarray(p, float)
    return np.stack([1024 - p[:, 0], p[:, 1]], 1)[::-1]


def igual(p):
    return np.asarray(p, float)


def monta(pasta, pelagem="curto"):
    persa = pelagem == "persa"
    t = tintas()
    pelo, peito, ponta = (material(n, pesos=p) for n, p in (("pelo", (1, 0, 0, 0)), ("peito", (0, 1, 0, 0)), ("ponta", (0, 0, 1, 0))))
    cabeca_m = material("cabeca", mapa=f"{pasta}/estrela_cabeca.png")
    iris = [material("iris0", pesos=(0, 0, 0, .55), chapado=True), material("iris1", pesos=(0, 0, 0, .92), chapado=True), material("iris2", pesos=(0, 0, 0, 1), chapado=True)]
    risco, risco_b = material("risco", pesos=(.72, 0, 0, 0), chapado=True), material("risco_b", pesos=(0, .82, 0, 0), chapado=True)
    bigode = material("bigode", (252, 250, 250), chapado=True)

    corpo = no("corpo", 512, 980)
    b = {"corpo": corpo}
    g = 1.16 if persa else 1.0
    torno("tronco", [(500, 512, 100 * g, 60, -90, 2), (590, 512, 138 * g, 84, -110, 2), (680, 512, 176 * g, 108, -140, 2.1), (790, 512, 208 * g, 132, -160, 2.1),
                     (900, 512, 224 * g, 146, -170, 2.2), (1060, 512, 226 * g, 146, -170, 2.2)], pelo, 4.6, corpo)
    if persa:
        for f, meio in ((igual, 380), (vira, 644)):
            c = tufos([(350, 600), (296, 680), (262, 770), (246, 860), (246, 950), (256, 1020)], [(262, 672), (222, 772), (202, 872), (200, 966), (214, 1034)])
            almofada("juba", f(np.r_[c, [(430, 1020), (430, 600)]]), -6, 70, pelo, 4.6, corpo, meio=(meio, 830))
    # O peito branco, em mechas.
    a = 1.35 if persa else 1.0
    e = [(512 - 96 * a, 560), (512 - 112 * a, 660), (512 - 92 * a, 730), (512 - 62 * a, 786), (512 - 26 * a, 826)]
    pe = [(512 - 140 * a, 652), (512 - 130 * a, 744), (512 - 96 * a, 808), (512 - 56 * a, 862)]
    metade = np.r_[tufos(e, pe), [(512, 894 if not persa else 930)]]
    babador = np.r_[linha([(512, 540), (460, 544), (512 - 96 * a, 560)], 12)[:-1], metade, vira(metade)[1:], vira(linha([(512, 540), (460, 544), (512 - 96 * a, 560)], 12))[1:-1]]
    almofada("babador", babador, 104, 40, peito, 3.0 if not persa else 4.0, corpo, meio=(512, 700), curva=lambda x, y: np.maximum(0, y - 640) * .26)
    desenha("babador_r", [(faixa(p, [1, 5, 1]), risco_b) for p in ([(470, 700), (482, 734), (486, 766)], [(540, 704), (534, 736), (538, 770)], [(508, 760), (512, 790), (508, 818)])], 210, corpo)

    cabeca = b["cabeca"] = no("cabeca", 512, 560, -20, corpo)
    q = 1.10 if persa else 1.0
    torno("cabeca_m", [(162, 512, 4, 30, -40, 2), (174, 512, 96, 74, -84, 2), (196, 512, 150, 106, -116, 2.1), (240, 512, 198, 142, -150, 2.2), (310, 512, 232 * q, 172, -180, 2.2),
                       (390, 512, 246 * q, 184, -186, 2.2), (460, 512, 234 * q, 180, -170, 2.2), (520, 512, 192 * q, 166, -140, 2.1), (566, 512, 128, 140, -90, 2), (594, 512, 66, 110, -40, 2), (604, 512, 4, 90, 0, 2)],
          cabeca_m, 4.8, cabeca, uv=(212, 120, 600, 520))
    for f, meio in ((igual, 330), (vira, 694)):                  # as bochechas peludas
        if persa:
            c = tufos([(300, 330), (262, 400), (262, 470), (290, 536), (344, 584), (410, 606)], [(214, 392), (194, 474), (220, 556), (280, 620), (360, 648)])
            almofada("bochecha", f(np.r_[c, [(440, 540), (400, 330)]]), 60, 60, pelo, 4.6, cabeca, meio=(meio + 20, 470))
        else:
            c = tufos([(274, 400), (276, 456), (302, 510), (344, 550)], [(240, 448), (252, 512), (294, 562)])
            almofada("bochecha", f(np.r_[c, [(400, 520), (370, 410)]]), 40, 50, pelo, 4.6, cabeca, meio=(meio, 478))

    # Orelhas em pé.
    if persa:
        fora = np.r_[linha([(330, 290), (300, 226), (292, 160), (306, 124)], 18), linha([(306, 124), (360, 140), (416, 176), (452, 214)], 18)[1:]]
        dentro = np.r_[linha([(344, 260), (322, 210), (316, 158)], 12), linha([(316, 158), (362, 176), (412, 210)], 12)[1:]]
    else:
        fora = np.r_[linha([(318, 322), (296, 230), (286, 130), (292, 62)], 20), linha([(292, 62), (348, 104), (410, 164), (456, 218)], 20)[1:]]
        dentro = np.r_[linha([(334, 290), (314, 210), (308, 118)], 14), linha([(308, 118), (356, 162), (412, 224)], 14)[1:]]
    for nome, f, s in (("orelha_e", igual, 1), ("orelha_d", vira, -1)):
        j = b[nome] = no(nome, 512 - s * 128, 250, 0, cabeca)
        almofada(nome + "_m", f(fora), 30, 30, ponta, 4.8, j, meio=(512 - s * 150, 212))
        almofada(nome + "_d", f(dentro), 52, 14, t["rosa"], 0, j, meio=(512 - s * 160, 210))
        fios = tufos([(340, 282), (366, 262), (392, 244), (412, 226)], [(338, 206), (372, 188), (398, 196)])
        if persa:
            fios = tufos([(336, 272), (362, 262), (392, 246), (414, 226)], [(322, 188), (362, 184), (400, 190)])
        desenha(nome + "_f", [(f(np.r_[fios, [(400, 300), (340, 300)]]), peito if persa else pelo)], 74, j)

    bx, by, rx, ry = (118, 384, 64, 64) if persa else (112, 376, 60, 56)
    ze = 206
    modos = dict(aberto=("aberto", 0, 0), meio=("meio", 0, 0), fechado=("fechado", 0, 0), feliz=("feliz", 0, 0), cima=("aberto", 0, -9), cima_meio=("meio", 0, 0),
                 baixo=("aberto", 0, 12), baixo_meio=("meio", 0, 10), foco=("foco", 0, 8), triste=("molhado", 0, 4), espanto=("espanto", 0, 0), sono=("sono", 0, 4),
                 lado_e=("aberto", -14, 4), lado_d=("aberto", 14, 4), lado_d_sono=("sono", 14, 6), **{f"tonto{k}": ("tonto", k * 60, 0) for k in range(6)})
    o = {s: olho(f"olho_{s}", s, 512 + s * bx, by, rx, ry, ze, t, iris, pelo, cabeca, modos, raio=1.22, fenda=.34, giro=-s * (0 if persa else 10)) for s in (-1, 1)}
    b["olhos"] = {m: o[-1][m] + o[1][m] for m in modos}
    sob = dict(normal=[(376, 292), (402, 282), (430, 286)], alta=[(372, 274), (402, 260), (434, 268)], triste=[(372, 300), (404, 284), (438, 264)], foco=[(374, 284), (406, 288), (442, 308)])
    for lado, f in (("sob_e", igual), ("sob_d", vira)):
        b[lado] = {n: desenha(f"{lado}_{n}", [(f(faixa(p, [2, 8, 3])), t["traco"])], ze, cabeca) for n, p in sob.items()}

    yn = 440 if persa else 452                                      # o nariz da persa é mais alto e achatado
    for s in (-1, 1):
        bola("focinho", 512 + s * 36, yn + 44, 176, 54, 40, 52, ponta, 0, cabeca)
    bola("queixo", 512, yn + 74, 168, 40, 30, 40, ponta, 0, cabeca)
    nariz = linha([(512, yn - 14), (486, yn - 13), (480, yn - 2), (498, yn + 16), (512, yn + 20), (526, yn + 16), (544, yn - 2), (538, yn - 13), (512, yn - 14)], 40)[:-1]
    almofada("nariz", nariz, 232, 20, material("nariz_g", (196, 112, 118), (156, 82, 94)), 3.6, cabeca, meio=(512, yn))
    desenha("nariz_b", [(oval(505, yn - 6, 10, 3), t["brilho"])], 256, cabeca)
    b["boca"] = bocas(t, 512, yn + 44, 52, 244, cabeca, presas=True, abre=.86)
    for s, f in ((1, igual), (-1, vira)):
        for k, p in enumerate(([(448, yn + 34), (360, yn + 14), (250, yn + 6), (176, yn + 20)], [(446, yn + 46), (356, yn + 44), (252, yn + 52), (184, yn + 76)], [(450, yn + 58), (370, yn + 74), (280, yn + 102), (222, yn + 138)])):
            desenha(f"bigode{s}{k}", [(f(faixa(p, [5, 5, 4, 1], 40)), bigode)], 262 + k * 2, cabeca)
        desenha("furinho", [(oval(512 - s * x, yn + y, 2.6, 2.6, 12), t["traco"]) for x, y in ((44, 36), (54, 46), (42, 52))], 240, cabeca)
    b["lagrima"] = desenha("lagrima", com_traco(linha([(352, 428), (338, 454), (345, 472), (358, 472), (366, 454), (352, 428)], 30)[:-1], t["lagrima"], t, 3), 250, cabeca)

    b["coleira"] = b["pingente"] = None
    rabo = b["rabo"] = no("rabo", 716, 940, -240, corpo)
    if persa:
        c = np.r_[linha([(700, 980), (790, 920), (822, 820), (812, 730)], 24), tufos([(812, 730), (826, 660), (868, 620), (908, 650), (924, 730), (908, 830), (864, 910), (800, 980)], [(786, 660), (834, 588), (906, 586), (950, 680), (956, 790), (924, 890), (862, 976)])]
        almofada("rabo_m", c, -240, 44, ponta, 4.8, rabo, meio=(850, 800))
    else:
        tubo("rabo_m", [(700, 960, -240), (790, 920, -240), (842, 840, -240), (838, 750, -240), (808, 680, -240), (820, 620, -240), (858, 598, -240)], [30, 31, 31, 30, 28, 25, 20], 26, ponta, 4.8, rabo, redondo=True, passos=60)
    b.update(t=t, pelo=pelo, palma=peito, braco=ponta)
    return b
