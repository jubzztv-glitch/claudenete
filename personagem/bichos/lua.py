"""Monta a Lua, a shih tzu: branca com manchas caramelo, orelhas compridas, bigodão e bandana."""
import numpy as np

from estudio import almofada, bola, chapa, material, no, torno
from estudio2d import faixa, linha, oval
from pecas import bocas, com_traco, desenha, olho, simetrico, tintas, tufos

#              o branco | as manchas | as orelhas | os fios das orelhas
CORES = [dict(id="original", nome="Branca e caramelo", tons=[(253, 248, 240), (238, 200, 152), (212, 146, 86), (150, 92, 52)]),
         dict(id="preta", nome="Preta e branca", tons=[(250, 247, 246), (96, 88, 100), (74, 67, 80), (44, 38, 50)]),
         dict(id="prata", nome="Prata", tons=[(244, 245, 250), (190, 194, 208), (150, 154, 172), (104, 108, 130)]),
         dict(id="chocolate", nome="Chocolate", tons=[(252, 238, 220), (178, 122, 90), (136, 82, 60), (88, 50, 40)])]


def vira(p):
    p = np.asarray(p, float)
    return np.stack([1024 - p[:, 0], p[:, 1]], 1)[::-1]


def monta(pasta):
    t = tintas()
    branco, mancha, ponta = (material(n, pesos=p) for n, p in (("pelo", (1, 0, 0, 0)), ("mancha", (0, 1, 0, 0)), ("ponta", (0, 0, 1, 0))))
    risco_b, risco_m = material("risco_b", pesos=(.80, 0, 0, 0), chapado=True), material("risco_m", pesos=(0, 0, .45, .5), chapado=True)
    cabeca_m = material("cabeca", mapa=f"{pasta}/lua_cabeca.png")
    iris = [material("iris0", (36, 18, 16), chapado=True), material("iris1", (74, 40, 30), chapado=True), material("iris2", (142, 86, 58), chapado=True)]
    pano, barra = material("pano", (150, 66, 92), (112, 46, 76)), material("barra", (246, 206, 92), (208, 162, 74))

    corpo = no("corpo", 512, 980)
    b = {"corpo": corpo}
    torno("tronco", [(500, 512, 130, 60, -90, 2), (600, 512, 176, 92, -120, 2.1), (700, 512, 214, 124, -150, 2.2), (810, 512, 236, 146, -160, 2.2),
                     (920, 512, 238, 150, -160, 2.2), (1060, 512, 226, 140, -160, 2.2)], branco, 4.6, corpo)
    for lado in (lambda p: p, vira):                            # o pelo do peito, que passa do contorno
        desenha("fiapo", [(lado(faixa(p, [1, 5, 1])), risco_b) for p in ([(352, 850), (372, 880), (380, 918)], [(330, 780), (338, 812), (336, 850)], [(430, 890), (446, 916), (450, 950)], [(486, 850), (494, 880), (492, 912)])], 160, corpo)
        c = tufos([(330, 690), (292, 770), (274, 850), (270, 930), (276, 1010)], [(268, 772), (246, 856), (240, 938), (246, 1016)])
        almofada("flanco", lado(np.r_[c, [(420, 1010), (420, 690)]]), -10, 60, branco, 4.6, corpo, meio=(400 if lado is not vira else 624, 850))

    cabeca = b["cabeca"] = no("cabeca", 512, 560, -20, corpo)
    torno("cabeca_m", [(98, 512, 4, 30, -40, 2), (112, 512, 102, 80, -90, 2), (134, 512, 154, 112, -120, 2.1), (176, 512, 206, 150, -160, 2.2), (240, 512, 240, 178, -186, 2.2),
                       (330, 512, 254, 190, -190, 2.2), (420, 512, 248, 190, -180, 2.2), (500, 512, 220, 176, -150, 2.2), (560, 512, 170, 150, -110, 2.1), (606, 512, 96, 120, -60, 2), (622, 512, 4, 90, -10, 2)],
          cabeca_m, 4.8, cabeca, uv=(232, 70, 560, 590))

    # Barba atrás, bigode na frente: dois tufos que saem do nariz e caem para os lados.
    barba = np.r_[tufos([(400, 540), (434, 588), (474, 610), (512, 618), (550, 610), (590, 588), (624, 540)], [(412, 596), (454, 626), (494, 640), (532, 640), (572, 626), (612, 596)]), [(580, 480), (444, 480)]]
    b["barba"] = no("barba", 512, 520, 180, cabeca)
    almofada("barba_m", barba, 206, 34, branco, 4.4, b["barba"], meio=(512, 530))
    desenha("barba_r", [(faixa(p, [1, 4, 1]), risco_b) for p in ([(482, 560), (486, 582), (494, 604)], [(540, 560), (538, 584), (532, 606)])], 246, b["barba"])
    metade = np.r_[linha([(512, 392), (462, 364), (400, 376), (348, 420), (318, 482)], 30),
                   tufos([(318, 484), (344, 534), (386, 560), (432, 566), (474, 550), (500, 516)], [(310, 548), (352, 580), (404, 592), (456, 582), (494, 548)]), [(512, 486)]]
    for nome, f, meio in (("bigode_e", lambda p: np.asarray(p, float), 420), ("bigode_d", vira, 604)):
        almofada(nome, f(metade), 226, 58, branco, 4.2, cabeca, meio=(meio, 468))
        desenha(nome + "_r", [(f(faixa(p, [1, 4, 1])), risco_b) for p in ([(430, 420), (386, 444), (358, 488)], [(428, 470), (396, 502), (382, 540)], [(462, 494), (442, 522), (436, 552)])], 290, cabeca)

    # Orelhas de pelo comprido, caindo ao lado do rosto.
    aba = np.r_[linha([(356, 148), (306, 158), (254, 202), (214, 280), (188, 370), (178, 450), (186, 500)], 40),
                tufos([(186, 500), (206, 536), (238, 552), (272, 546), (298, 510)], [(190, 546), (224, 566), (264, 566), (296, 540)]),
                linha([(298, 510), (312, 440), (312, 360), (316, 280), (336, 214), (366, 170), (356, 148)], 40)[1:-1]]
    for nome, f, s in (("orelha_e", lambda p: np.asarray(p, float), 1), ("orelha_d", vira, -1)):
        j = b[nome] = no(nome, 512 - s * 168, 176, 60, cabeca)
        almofada(nome + "_m", f(aba), 150, 42, ponta, 4.8, j, meio=(512 - s * 262, 370))
        fios = ([(318, 196), (266, 280), (238, 380), (232, 470)], [(300, 290), (280, 370), (274, 440), (272, 500)], [(256, 240), (220, 320), (206, 410), (208, 480)])
        desenha(nome + "_r", [(f(faixa(p, [1, 6, 5, 1])), risco_m) for p in fios], 196, j)

    ze = 212
    modos = dict(aberto=("aberto", 0, 2), meio=("meio", 0, 4), fechado=("fechado", 0, 0), feliz=("feliz", 0, 0), cima=("aberto", 0, -10), cima_meio=("meio", 0, 0),
                 baixo=("aberto", 0, 12), baixo_meio=("meio", 0, 10), foco=("foco", 0, 10), triste=("molhado", 0, 5), espanto=("espanto", 0, 0), **{f"tonto{k}": ("tonto", k * 60, 0) for k in range(6)})
    e = olho("olho_e", -1, 512 - 122, 330, 58, 58, ze, t, iris, mancha, cabeca, modos, raio=.93)
    d = olho("olho_d", 1, 512 + 122, 330, 58, 58, ze, t, iris, mancha, cabeca, modos, raio=.93)
    b["olhos"] = {m: e[m] + d[m] for m in modos}
    sob = dict(normal=[(358, 240), (388, 226), (420, 234)], alta=[(352, 218), (386, 200), (422, 212)], triste=[(350, 248), (388, 230), (426, 208)], foco=[(358, 230), (392, 232), (432, 252)])
    for lado, f in (("sob_e", lambda p: p), ("sob_d", vira)):
        b[lado] = {n: desenha(f"{lado}_{n}", [(f(faixa(p, [3, 11, 4])), t["traco"])], ze, cabeca) for n, p in sob.items()}

    nariz = linha([(512, 378), (474, 382), (456, 402), (468, 430), (494, 446), (512, 450), (530, 446), (556, 430), (568, 402), (550, 382), (512, 378)], 60)[:-1]
    almofada("nariz", nariz, 300, 40, t["nariz"], 4.2, cabeca, meio=(512, 410))
    desenha("narina", [(oval(486, 420, 11, 9, giro=25), t["narina"]), (oval(538, 420, 11, 9, giro=-25), t["narina"]), (oval(504, 393, 26, 6), t["nariz_b"])], 346, cabeca)
    b["boca"] = bocas(t, 512, 482, 62, 300, cabeca)
    b["lagrima"] = desenha("lagrima", com_traco(linha([(344, 372), (328, 400), (336, 420), (350, 420), (358, 400), (344, 372)], 30)[:-1], t["lagrima"], t, 3), 250, cabeca)

    # A bandana: a faixa em volta do pescoço e o bico com barra amarela.
    lenco = b["coleira"] = no("coleira", 512, 620, 60, corpo)
    bico = np.r_[linha([(318, 628), (400, 660), (512, 672), (624, 660), (706, 628)], 30), linha([(700, 664), (620, 744), (512, 838)], 20), linha([(512, 838), (404, 744), (324, 664)], 20)[1:]]
    almofada("lenco", bico, 130, 44, barra, 4.6, lenco, meio=(512, 712))
    dentro = np.r_[linha([(332, 626), (404, 656), (512, 668), (620, 656), (692, 626)], 30), linha([(678, 660), (608, 728), (512, 810)], 20), linha([(512, 810), (416, 728), (346, 660)], 20)[1:]]
    almofada("lenco_p", dentro, 142, 44, pano, 0, lenco, meio=(512, 704))
    estrela = lambda x, y, r: [(x + (r if k % 2 == 0 else r * .45) * np.sin(k * np.pi / 5), y - (r if k % 2 == 0 else r * .45) * np.cos(k * np.pi / 5)) for k in range(10)]
    desenha("lenco_e", [(estrela(*q), barra) for q in ((512, 732, 19), (440, 700, 12), (584, 700, 12))], 194, lenco)
    b["pingente"] = None

    rabo = b["rabo"] = no("rabo", 720, 900, -240, corpo)
    pluma = np.r_[linha([(690, 930), (752, 884), (784, 810), (792, 730)], 24), tufos([(792, 730), (812, 672), (856, 650), (900, 680), (916, 744), (902, 816), (864, 880), (800, 930)], [(786, 668), (840, 628), (904, 638), (938, 716), (936, 796), (904, 872), (846, 934)]), [(740, 980)]]
    almofada("rabo_m", pluma, -240, 40, branco, 4.8, rabo, meio=(836, 800))
    desenha("rabo_r", [(faixa(p, [1, 5, 1]), risco_b) for p in ([(838, 720), (856, 770), (836, 830)], [(872, 730), (884, 780), (868, 830)])], -190, rabo)
    b.update(t=t, pelo=branco, palma=branco)
    return b
