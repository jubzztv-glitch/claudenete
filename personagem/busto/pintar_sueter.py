"""Pinta o tricô do suéter: tranças, canelados, costuras e as manchas de café.

Vermelho: linhas. Verde: manchas de café. Azul: sombras das dobras. Uso: python pintar_sueter.py saida.png
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import sueter as s
from casca import suave

sorte = np.random.default_rng(7)
# Tranças vistas de frente: centro em x e meia largura.
TRANCAS = [(350, 23), (437, 21), (522, 24), (592, 16), (671, 23), (738, 13)]
TRANCAS_MANGA = [(38, 19), (142, 19)]           # graus em volta do braço, meia largura em pixels
MANCHAS = [[(417, 786), (424, 762), (431, 764), (452, 775), (466, 784), (460, 791), (444, 800), (430, 793)],
           [(574, 794), (578, 780), (596, 768), (614, 752), (628, 744), (634, 752), (612, 772), (590, 788)]]
PASSO = 78                                      # altura de cada volta da trança


def pinta(saida):
    linhas, mancha, sombra = [Image.new("L", (s.LARG, s.ALT)) for _ in range(3)]
    dl, dm, ds = ImageDraw.Draw(linhas), ImageDraw.Draw(mancha), ImageDraw.Draw(sombra)

    def traco(px, py, grosso=1.3, forca=255, ponta=True):
        """Linha de peso variável, em pixels da textura."""
        d = np.r_[0, np.cumsum(np.hypot(np.diff(px), np.diff(py)))]
        q = np.arange(0, d[-1], 1.0)
        if len(q) < 2:
            return
        x, y = np.interp(q, d, px), np.interp(q, d, py)
        r = grosso * s.Z / 2 * (np.clip(np.sin(np.pi * np.linspace(0.02, 0.98, len(q))) * 2.2, 0.25, 1) if ponta else np.ones(len(q)))
        for a, b, k in zip(x, y, r):
            dl.ellipse((a - k, b - k, a + k, b + k), fill=int(forca))

    def curva(pontos, n=40):
        p, t = np.array(pontos, float), np.linspace(0, 1, n)
        e = np.linspace(0, 1, len(p))
        return suave(e, p[:, 0], t), suave(e, p[:, 1], t)

    def canelado(mapa, x, y0, y1, forca=200, falha=0.25):
        """Linha do canelado, levemente torta e com falhas, como no desenho."""
        y = y0
        fase = sorte.uniform(0, 6)
        while y < y1:
            fim = min(y + sorte.uniform(25, 90), y1)
            yy = np.linspace(y, fim, 12)
            traco(*mapa(x + 0.7 * np.sin(yy / 37 + fase), yy), sorte.uniform(0.8, 1.25), forca * sorte.uniform(0.75, 1), False)
            y = fim + (sorte.uniform(2, 7) if sorte.random() < falha else 0)

    def pontinhos(mapa, x0, x1, y0, y1, quantos):
        for x, y, c in zip(sorte.uniform(x0, x1, quantos), sorte.uniform(y0, y1, quantos), sorte.uniform(1, 3.4, quantos)):
            yy = np.array([y, y + c])
            a, b = mapa(np.array([x, x + sorte.uniform(-0.8, 0.8)]), yy)
            dl.line((a[0], b[0], a[1], b[1]), fill=int(sorte.uniform(90, 200)), width=2)

    def tranca(mapa, cx, hw, y0, y1, fase=0.0):
        def lado(y, sinal, pts):
            return curva([(cx + sinal * a * hw, y + sinal * b * PASSO) for a, b in pts])
        forma = [(0.05, 0.0), (0.45, 0.30), (0.88, 0.62), (1.0, 0.92), (0.93, 1.18), (0.66, 1.42)]
        y = y0 - 2 * PASSO + fase
        while y < y1 + 2 * PASSO:
            for sinal in (1, -1):
                x, yy = lado(y + (0 if sinal > 0 else 1.42 * PASSO), sinal, forma)
                v = (yy > y0) & (yy < y1)
                if v.sum() > 2:
                    traco(*mapa(x[v], yy[v]), 1.35, 245)
            for a, b, c in ((-0.45, 0.30, 0.30), (0.25, 0.62, 0.26), (-0.1, 0.52, 0.16)):     # fios dentro da trança
                x, yy = curva([(cx + a * hw, y + b * PASSO), (cx + (a + 0.22) * hw, y + (b + c * 0.5) * PASSO), (cx + (a + 0.38) * hw, y + (b + c) * PASSO)], 12)
                if yy[0] > y0 and yy[-1] < y1:
                    traco(*mapa(x, yy), 0.8, 190)
            y += PASSO
        for sinal in (-1, 1):
            canelado(mapa, cx + sinal * (hw + 6), y0, y1, 215, 0.1)
            for yy in np.arange(y0, y1, 3.4):           # pontinhos em escada, entre a trança e o canelado
                k = ((yy - y0 - fase) / PASSO + (0.42 if sinal > 0 else 0.0)) % 1
                fundo = 2.0 + 6.5 * max(0, np.sin(2 * np.pi * k)) ** 1.5
                x = cx + sinal * (hw + 5.5)
                a, b = mapa(np.array([x, x - sinal * fundo]), np.array([yy, yy + sorte.uniform(-1.8, 1.8)]))
                dl.line((a[0], b[0], a[1], b[1]), fill=int(sorte.uniform(150, 235)), width=3)

    def frente(x, y):
        return s.tex_tronco(x, y)

    def costas(x, y):
        return s.tex_tronco(x, y, True)

    for mapa in (frente, costas):
        for k, (cx, hw) in enumerate(TRANCAS):
            tranca(mapa, cx, hw, 572, 1058, (k * 31) % PASSO)
        beiras = [114] + [v for cx, hw in TRANCAS for v in (cx - hw - 6, cx + hw + 6)] + [924]
        for a, b in zip(beiras[::2], beiras[1::2]):
            q = max(1, round((b - a) / 9.5))
            for x in np.linspace(a, b, q + 1)[(0 if a == 114 else 1):(None if b == 924 else -1)]:
                canelado(mapa, x, 572, 1058, 185)
        pontinhos(mapa, 114, 924, 572, 1058, 12000)
    for m in MANCHAS:
        x, y = np.array(m, float).T
        x, y = np.append(x, x[0]), np.append(y, y[0])
        t = np.linspace(0, len(m), 160)
        x, y = np.interp(t, range(len(x)), x) + sorte.normal(0, 0.9, 160), np.interp(t, range(len(y)), y) + sorte.normal(0, 0.9, 160)
        dm.polygon(list(zip(*frente(x, y))), fill=255)

    # Mangas: canelado reto abaixo da costura; acima, linhas em V que acompanham a costura.
    def braco(g, y):
        return s.tex_manga(g, y)
    raio = 105 * np.pi / 180                    # pixels por grau, em média
    graus = np.arange(-90, 271, 1.0)
    for cx, hw in TRANCAS_MANGA:
        topo = float(max(s.costura(cx - 14), s.costura(cx + 14))) + 5
        tranca(lambda x, y, c=cx: braco(c + (x - c) / raio, y), cx, hw, topo, 1058, cx % PASSO)
    for g in np.arange(-90, 270, 10 / raio):
        if all(abs(g - cx) * raio > hw + 9 for cx, hw in TRANCAS_MANGA):
            canelado(lambda x, y: braco(x, y), g, float(s.costura(g)) + 5, 1058, 185)
    for k in range(1, 22):
        y = s.costura(graus) - k * 11.5 + 1.2 * np.sin(graus / 17 + k)
        v = y > 575
        for a in range(0, len(graus) - 30, 30):
            j = slice(a, a + 31)
            if v[j].all() and sorte.random() > 0.12:
                traco(*braco(graus[j], y[j]), sorte.uniform(0.7, 1.1), sorte.uniform(140, 200), False)
    traco(*braco(graus, s.costura(graus)), 2.6, 255, False)
    yy = np.linspace(575, float(s.costura(90)), 40)
    traco(*braco(np.full(40, 90.0), yy), 1.6, 255, False)
    pontinhos(braco, -90, 270, 575, 1058, 11000)

    # Sombras das dobras, no tronco e nas mangas.
    def mancha_sombra(mapa, pontos):
        n = len(pontos)
        p = s.curva_fechada(range(n), pontos, np.linspace(0, n, 240), n)
        ds.polygon(list(zip(*mapa(p[:, 0], p[:, 1]))), fill=255)
    for mapa in (frente, costas):
        mancha_sombra(mapa, [(262, 880), (276, 925), (296, 960), (316, 985), (332, 1022), (340, 1080), (200, 1080), (114, 1000), (180, 880)])
        mancha_sombra(mapa, [(776, 900), (764, 940), (744, 968), (730, 1000), (720, 1080), (840, 1080), (922, 1000), (860, 900)])
    mancha_sombra(braco, [(-88, 800), (-40, 860), (-30, 930), (-26, 985), (2, 1030), (20, 1085), (-88, 1085)])
    mancha_sombra(braco, [(52, 760), (57, 800), (52, 850), (46, 905), (41, 930), (40, 880), (44, 815)])
    mancha_sombra(braco, [(84, 962), (58, 984), (28, 1010), (6, 1040), (34, 1026), (66, 1004)])
    mancha_sombra(braco, [(268, 830), (226, 880), (204, 940), (168, 978), (128, 968), (104, 985), (112, 1085), (268, 1085)])
    traco(*braco(*curva([(82, 948), (54, 975), (24, 1006), (-6, 1040)])), 1.8, 255)

    # Gola: canelado atravessado, com espaço igual em volta dela.
    p = s.gola(720, 40)
    meio = p[:, 24]
    arco = np.r_[0, np.cumsum(np.linalg.norm(np.roll(meio, -1, 0) - meio, axis=1))]
    quantas = round(arco[-1] / 15)
    for k in range(quantas):
        g = np.interp((k + 0.5 + sorte.uniform(-0.12, 0.12)) / quantas * arco[-1], arco, np.linspace(0, 1, 721))
        t = np.linspace(0.05, 0.97, 60)
        ate = sorte.uniform(0.80, 0.97) if sorte.random() < 0.4 else 0.97
        v = t < ate
        traco(*s.tex_gola(g + 0.0012 * np.sin(t[v] * 5 + k), t[v]), sorte.uniform(0.9, 1.35), sorte.uniform(190, 245), False)
    for _ in range(9000):
        a, b = s.tex_gola(sorte.uniform(0, 1), sorte.uniform(0.1, 0.98))
        dl.line((a, b, a + sorte.uniform(-3, 3), b + sorte.uniform(3, 9)), fill=int(sorte.uniform(70, 160)), width=2)

    Image.merge("RGB", (linhas.filter(ImageFilter.GaussianBlur(0.8)), mancha.filter(ImageFilter.GaussianBlur(5)), sombra.filter(ImageFilter.GaussianBlur(1.5)))).save(saida)


if __name__ == "__main__":
    pinta(sys.argv[1])
