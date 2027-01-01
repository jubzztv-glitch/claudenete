"""O que os bichos têm em comum: olhos, bocas, patas e os objetos de cena."""
import math

import numpy as np

from estudio import almofada, bola, chapa, material, no, tubo
from estudio2d import caminho, faixa, linha, oval


def tintas():
    """As cores que não mudam com a pelagem."""
    def m(nome, *cores, **k):
        return material(nome, *cores, **k)
    return dict(
        traco=m("tinta", (30, 16, 18), chapado=True), branco=m("branco", (255, 251, 244), chapado=True),
        olho_s=m("olho_s", (205, 196, 208), chapado=True), brilho=m("brilho", (255, 255, 255), chapado=True),
        pupila=m("pupila", (26, 12, 14), chapado=True),
        boca=m("boca", (104, 34, 42), chapado=True), lingua=m("lingua", (240, 136, 138), chapado=True), lingua_s=m("lingua_s", (200, 92, 100), chapado=True),
        nariz=m("nariz", (62, 52, 56), (34, 27, 32), corte=0.42), narina=m("narina", (12, 8, 10), chapado=True), nariz_b=m("nariz_b", (150, 138, 144), chapado=True),
        rosa=m("rosa", (238, 168, 160), (206, 128, 130)), almofadinha=m("almofadinha", (92, 70, 70), chapado=True),
        note=m("note", (62, 60, 66), (48, 46, 54)), note_b=m("note_b", (116, 116, 123), chapado=True),
        lagrima=m("lagrima", (176, 222, 244), chapado=True), batida=m("batida", (255, 214, 92), chapado=True),
        dente=m("dente", (255, 253, 244), chapado=True))


def recorta(poligono, janela):
    """A parte de um polígono que cai dentro de outro, convexo."""
    saida = [np.asarray(p, float) for p in poligono]
    j = np.asarray(janela, float)
    giro = np.sign(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(j, np.roll(j, -1, 0))))
    for a, b in zip(j, np.roll(j, -1, 0)):
        def dentro(p):
            return giro * ((b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])) >= 0
        nova = []
        for p, q in zip(saida, saida[1:] + saida[:1]):
            if dentro(p) != dentro(q):
                d, e = q - p, b - a
                t = ((a[0] - p[0]) * e[1] - (a[1] - p[1]) * e[0]) / (d[0] * e[1] - d[1] * e[0])
                if dentro(p):
                    nova += [p, p + d * t]
                else:
                    nova.append(p + d * t)
            elif dentro(p):
                nova.append(p)
        saida = nova
        if len(saida) < 3:
            return None
    # Pontos repetidos quebram a triangulação.
    limpa = [saida[0]] + [q for p, q in zip(saida, saida[1:]) if np.linalg.norm(p - q) > 0.05]
    return np.array(limpa)


def olho(nome, lado, cx, cy, rx, ry, z, t, iris, pele, pai, modos, raio=0.80, fenda=None, giro=0):
    """Um olho em vários modos. Devolve {modo: peças}. lado: -1 à esquerda da tela, 1 à direita.
    modos: {nome: (tipo, olhar x, olhar y)}. iris: três materiais (contorno, cheio e claro). fenda: pupila de gato (largura)."""
    prontos = {}
    for modo, (tipo, ox, oy) in modos.items():
        pecas = []

        def poe(forma, mat, camada):
            if forma is not None:
                pecas.append(chapa(f"{nome}_{modo}_{len(pecas)}", forma, z + camada * 1.6, mat, pai))
        if tipo in ("fechado", "feliz"):
            s = -1 if tipo == "feliz" else 1
            u = np.linspace(-1, 1, 15)
            arco = np.stack([cx + rx * u, cy + .16 * ry + s * .44 * ry * (1 - np.abs(u) ** 2.1) - s * .10 * ry], 1)
            poe(faixa(arco, [5, 11, 12, 11, 5]), t["traco"], 5)
            if s > 0:
                fora = cx + lado * rx
                poe(faixa([(fora - lado * 4, cy + .12 * ry), (fora + lado * 9, cy - .02 * ry)], [7, 2], 6), t["traco"], 5)
            prontos[modo] = pecas
            continue
        bola_ = oval(cx, cy, rx, ry, 56, giro)
        poe(oval(cx, cy - ry * .045, rx + 5.5, ry * 1.045 + 5.5, 56, giro), t["traco"], 0)
        poe(bola_, t["branco"], 1)
        if tipo == "tonto":
            a = np.linspace(0, 5.2 * math.pi, 90)
            r = np.linspace(2, rx * .86, 90)
            g = math.radians(ox) * lado
            poe(faixa(np.stack([cx + r * np.cos(a * lado + g), cy + r * ry / rx * np.sin(a * lado + g)], 1), [5, 8, 9], 110), t["traco"], 3)
            prontos[modo] = pecas
            continue
        poe(recorta(oval(cx, cy - ry * .86, rx * 1.2, ry * .52), bola_), t["olho_s"], 2)
        r = raio * min(rx, ry) * (0.72 if tipo == "espanto" else 1)
        ix, iy = cx - lado * rx * .07 + ox, cy + oy
        h = r * (1.0 if fenda is None else min(1.1, ry / rx))
        poe(recorta(oval(ix, iy, r, h), bola_), iris[0], 3)
        poe(recorta(oval(ix, iy, r * .88, h * .88), bola_), iris[1], 4)
        poe(recorta(oval(ix, iy + h * .40, r * .66, h * .40), bola_), iris[2], 5)
        px, py = (r * .56, h * .58) if fenda is None else (r * (fenda if tipo != "espanto" else fenda * 1.5), h * .80)
        poe(recorta(oval(ix, iy, px, py), bola_), t["pupila"], 6)
        poe(recorta(oval(ix - r * .30, iy - h * .42, r * .29, h * .29), bola_), t["brilho"], 7)
        poe(recorta(oval(ix + r * .36, iy + h * .40, r * .14, h * .14), bola_), t["brilho"], 7)
        if tipo == "molhado":
            poe(recorta(oval(ix, iy + h * .62, r * .5, h * .16), bola_), t["brilho"], 7)
        corte = dict(meio=(.10, .10), foco=(-.42, -.30), molhado=(-.38, -.72), sono=(-.12, -.05)).get(tipo)      # altura da pálpebra por fora e por dentro
        if corte:
            fora, dentro = (cy + ry * v for v in corte)
            e, d = (fora, dentro) if lado < 0 else (dentro, fora)
            longe = 3 * rx
            inclina = (d - e) / (2 * rx)
            ye, yd = e - inclina * (longe - rx), d + inclina * (longe - rx)
            tampa = oval(cx, cy - ry * .045, rx + 2, ry * 1.045 + 2, 56, giro)
            poe(recorta([(cx - longe, cy - 3 * ry), (cx + longe, cy - 3 * ry), (cx + longe, yd), (cx - longe, ye)], tampa), pele, 8)
            dx = rx * 1.02
            poe(faixa([(cx - dx, e + ry * .07), (cx, (e + d) / 2 - ry * .05), (cx + dx, d + ry * .07)], [6, 10, 6]), t["traco"], 9)
        prontos[modo] = pecas
    return prontos


def desenha(nome, partes, z, pai):
    """Peças planas em ordem, cada uma por cima da anterior. partes: [(contorno, material)]."""
    return [chapa(f"{nome}_{i}", c, z + 1.6 * i, m, pai) for i, (c, m) in enumerate(partes)]


def com_traco(contorno, mat, t, gordo=4.5):
    """A figura e o traço em volta dela."""
    c = np.asarray(contorno, float)
    fechado = np.r_[c, c[:1]]
    borda = np.diff(fechado, axis=0)
    n = np.stack([borda[:, 1], -borda[:, 0]], 1)
    n /= np.maximum(np.linalg.norm(n, axis=1), 1e-6)[:, None]
    n = (n + np.roll(n, 1, 0)) / 2
    area = np.sum(c[:, 0] * np.roll(c[:, 1], -1) - np.roll(c[:, 0], -1) * c[:, 1])
    return [(c + n * gordo * np.sign(area), t["traco"]), (c, mat)]


def bocas(t, cx, y, larg, z, pai, presas=False, abre=1.0):
    """Boca em W embaixo do focinho: fechada, falando, ofegando, bocejando e triste."""
    def w(l, f=1.0):
        return [(cx - l, y - 3 * f), (cx - l * .55, y + 11 * f), (cx, y - 5 * f), (cx + l * .55, y + 11 * f), (cx + l, y - 3 * f)]
    risco = [(faixa(w(larg), [3, 6, 7, 6, 3], 60), t["traco"]), (faixa([(cx, y - 24), (cx, y - 3)], [5, 5], 6), t["traco"])]

    def aberta(l, h, lingua=.6, fora=False):
        h = h * abre
        a = np.linspace(0, math.pi, 30)
        fundo = np.stack([cx + l * np.cos(a), y + 4 + h * np.sin(a) ** .8], 1)
        c = np.r_[linha(w(l), 30), fundo]
        partes = com_traco(c, t["boca"], t, 5)
        if lingua:
            convexo = np.r_[[(cx - l, y + 4)], fundo[::-1]]
            partes.append((recorta(oval(cx, y + h + 2, l * .74, h * lingua), convexo), t["lingua"]))
        if presas:
            partes += [([(cx + s * l * .62 - 6, y + 7), (cx + s * l * .62, y + 24), (cx + s * l * .62 + 6, y + 7)], t["dente"]) for s in (-1, 1)]
        if fora:
            x, b = l * .52, y + h * 1.45
            lg = np.r_[linha([(cx - x * .9, y + h * .45), (cx - x, b - x * .7), (cx - x * .5, b - x * .1), (cx, b)], 16),
                       linha([(cx, b), (cx + x * .5, b - x * .1), (cx + x, b - x * .7), (cx + x * .9, y + h * .45)], 16)[1:]]
            partes += com_traco(lg, t["lingua"], t, 4) + [(faixa([(cx, y + h * .55), (cx, b - x * .8)], [2, 5]), t["lingua_s"])]
        return partes
    L = larg
    grupos = dict(fechada=[], fala1=aberta(L * .46, 20, 0), fala2=aberta(L * .58, 36), fala3=aberta(L * .68, 54), ohh=aberta(L * .34, 40, 0),
                  aberta=aberta(L * .78, 58, .5, not presas), bocejo1=aberta(L * .76, 58), bocejo2=aberta(L * .86, 92), bocejo3=aberta(L * .90, 116))
    x, b = L * .22, y + 36
    grupos["linguinha"] = com_traco(np.r_[linha([(cx - x + 10, y + 2), (cx - x + 8, b - 8), (cx + 10, b), (cx + x + 12, b - 8), (cx + x + 10, y + 2)], 24)], t["lingua"], t, 4)
    saida = {n: desenha(f"boca_{n}", p + risco, z, pai) for n, p in grupos.items()}
    saida["triste"] = desenha("boca_triste", [(faixa([(cx - L * .8, y + 14), (cx - L * .4, y + 1), (cx, y + 5), (cx + L * .4, y + 1), (cx + L * .8, y + 14)], [3, 6, 7, 6, 3], 60), t["traco"]), risco[1]], z, pai)
    return saida


def simetrico(metade, meio=512):
    """Contorno inteiro a partir da metade esquerda, dada de cima para baixo."""
    m = [tuple(p) for p in metade]
    return np.array(m + [(2 * meio - x, y) for x, y in m[::-1] if abs(x - meio) > .5])


def tufos(raiz, pontas):
    """Contorno com mechas: cada ponta (x, y) sai entre dois vales. raiz: os vales, um a mais que as pontas."""
    saida = []
    for a, p, b in zip(raiz, pontas, raiz[1:]):
        a, p, b = (np.array(q, float) for q in (a, p, b))
        for u in np.linspace(0, 1, 6, endpoint=False):               # um lado estufado, o outro cavado: mecha penteada
            saida.append(a + (p - a) * u + (a - b) * .20 * math.sin(math.pi * u))
        for u in np.linspace(0, 1, 6, endpoint=False):
            saida.append(p + (b - p) * u + (a - b) * .07 * math.sin(math.pi * u))
    return np.array(saida + [np.array(raiz[-1], float)])


def caixa(cantos, n=10):
    """Os lados de um polígono com mais pontos, para a almofada não arredondar os cantos."""
    return [p for a, b in zip(cantos, cantos[1:] + cantos[:1]) for p in np.linspace(a, b, n, endpoint=False)]


def notebook(t, pai=None, y=806):
    """A tampa do notebook da Claudenete, mais baixa: o bicho é menor."""
    x, l1, l2, r = 512, 300, 322, 17
    junta = no("note_j", x, y, 400, pai)
    almofada("note", caixa([(x - l1 + r, y), (x + l1 - r, y), (x + l1, y + r), (x + l2, 1060), (x - l2, 1060), (x - l1, y + r)]), 460, 8, t["note"], 4.5, junta, aneis=5)
    chapa("note_b", faixa([(x - l1 + 14, y + 8), (x + l1 - 14, y + 8)], [5, 5]), 480, t["note_b"], junta)
    return junta


def tigela(t, nome, x=512, y=560):
    """O pote de água, com a patinha desenhada."""
    junta = no(nome, x, y, 520)
    azul, agua = material("pote", (92, 160, 196), (62, 120, 160)), material("agua", (200, 234, 246), chapado=True)
    corpo = np.r_[linha([(x - 128, y - 40), (x - 120, y + 30), (x - 92, y + 74), (x - 70, y + 80)], 20), linha([(x + 70, y + 80), (x + 92, y + 74), (x + 120, y + 30), (x + 128, y - 40)], 20)]
    almofada(nome + "_m", corpo, 520, 46, azul, 4.6, junta, meio=(x, y + 10))
    desenha(nome + "_a", com_traco(oval(x, y - 40, 126, 20), agua, t, 4.5), 572, junta)
    desenha(nome + "_p", [(oval(x, y + 30, 17, 14), agua)] + [(oval(x + a, y + 30 + b, 6.5, 8), agua) for a, b in ((-20, -10), (-7, -21), (7, -21), (20, -10))], 580, junta)
    return junta


def ossinho(t, nome, x=512, y=560):
    junta = no(nome, x, y, 420)
    creme, sombra = material("ossinho", (255, 246, 224), chapado=True), material("ossinho_s", (226, 204, 180), chapado=True)
    c = caminho("M-72 -13C-82 -42 -120 -26 -106 0C-120 26 -82 42 -72 13H72C82 42 120 26 106 0C120 -26 82 -42 72 -13Z")[0]       # o do Renan
    desenha(nome + "_m", com_traco(c * 1.72 + [x, y], creme, t) + [(faixa([(x - 168, y + 20), (x - 118, y + 15), (x, y + 15), (x + 118, y + 15), (x + 168, y + 20)], [2, 9, 9, 9, 2]), sombra)], 440, junta)
    return junta


def caneca(t, nome, x, y):
    """A caneca da Claudenete, que a gata vai derrubar."""
    junta = no(nome, x, y, 500)
    louca, faixa_ = material("caneca", (246, 240, 228), (202, 184, 178)), material("faixa", (226, 116, 62), (170, 78, 46))
    chapa(nome + "_asa_t", faixa([(x + 44, y - 92), (x + 84, y - 90), (x + 84, y - 38), (x + 42, y - 32)], [26, 26, 26]), 470, t["traco"], junta)
    chapa(nome + "_asa", faixa([(x + 44, y - 92), (x + 84, y - 90), (x + 84, y - 38), (x + 42, y - 32)], [16, 16, 16]), 474, louca, junta)
    almofada(nome + "_m", caixa([(x - 54, y - 118), (x + 54, y - 118), (x + 48, y), (x - 48, y)]), 500, 30, louca, 4.5, junta, meio=(x, y - 60))
    desenha(nome + "_f", [(caixa([(x - 52, y - 74), (x + 52, y - 74), (x + 50, y - 46), (x - 50, y - 46)]), faixa_)], 534, junta)
    desenha(nome + "_b", com_traco(oval(x, y - 118, 54, 10), material("cafe", (84, 48, 34), chapado=True), t, 4), 534, junta)
    junta.scale = (1.3, 1, 1.3)
    return junta


def zes(t, x, y):
    """As letras do sono, cada uma na sua junta."""
    juntas = []
    for k, g in enumerate((30, 40, 52)):
        j = no(f"z{k}", x, y, 560)
        z = [(x - g / 2, y - g / 2), (x + g / 2, y - g / 2), (x + g / 2, y - g * .24), (x - g * .12, y + g * .26), (x + g / 2, y + g * .26), (x + g / 2, y + g / 2),
             (x - g / 2, y + g / 2), (x - g / 2, y + g * .24), (x + g * .12, y - g * .26), (x - g / 2, y - g * .26)]
        desenha(f"z{k}_m", com_traco(z[::-1], t["brilho"], t, 5), 560, j)
        juntas.append(j)
    return juntas


def pata(nome, x, y, pai, mat, t, largo=62, alto=52, braco=None, palma=False, z=600, mat_braco=None, dedos=True):
    """Uma pata de frente, presa numa junta em (x, y). braco: pontos (x, y, z) até onde o braço vai."""
    junta = no(nome, x, y, z, pai)
    pecas = []
    if braco:
        pontos = [(x, y + alto * .35, z - 30)] + braco
        pecas.append(tubo(nome + "_braco", pontos, [largo * .78, largo * .74, largo * .84, largo * .98], [30, 34, 40, 44], mat_braco or mat, 4.5, junta))
    gomos = [(-.60, -.10, .44, .60), (-.21, -.42, .40, .62), (.21, -.42, .40, .62), (.60, -.10, .44, .60)]
    pecas.append(bola(nome + "_palma", x, y + alto * .14, z, largo * .98, alto * .86, 34, mat, 4.5, junta))
    for i, (a, b, l, h) in enumerate(gomos):
        pecas.append(bola(f"{nome}_dedo{i}", x + a * largo, y + b * alto, z + 6, largo * l, alto * h, 34, mat, 4.5 if palma else 4.0, junta, n=24))
    # Uma tampa sem traço apaga as divisões que sobram no meio da pata.
    pecas.append(bola(nome + "_liso", x, y + alto * .16, z + 16, largo * .84, alto * .70, 34, mat, 0, junta))
    if palma:
        pecas += desenha(nome + "_almofada", [(oval(x, y + alto * .30, largo * .42, alto * .34), t["almofadinha"])]
                         + [(oval(x + a * largo, y + (b - .16) * alto, largo * .17, alto * .22), t["almofadinha"]) for a, b in ((-.58, .02), (-.21, -.30), (.21, -.30), (.58, .02))], z + 62, junta)
    elif dedos:
        pecas += desenha(nome + "_riscos", [(faixa([(x + a * largo, y - alto * .62), (x + a * largo * 1.12, y - alto * .25), (x + a * largo * .95, y + alto * .10)], [3, 5, 2]), t["traco"]) for a in (-.37, 0.0, .37)], z + 60, junta)
    return junta, pecas


def faiscas(t, x, y, pai=None, z=640):
    """Os riscos amarelos em volta da batida."""
    return [p for k, a in enumerate(range(-120, 121, 40)) for p in desenha(f"faisca{k}", com_traco(
        [(x + math.sin(math.radians(a)) * r + math.cos(math.radians(a)) * l, y - math.cos(math.radians(a)) * r + math.sin(math.radians(a)) * l)
         for r, l in ((104, 0), (122, -8), (138, -7), (146, 0), (138, 7), (122, 8))], t["batida"], t, 3.5), z, pai)]


def mostra(pecas, sim):
    for p in pecas:
        p.hide_render = not sim
