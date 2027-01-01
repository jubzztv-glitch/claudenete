"""Pinta o rosto da Claudenete como textura, vista de frente.

As medidas estão em pixels do desenho aprovado (docs/referencias/garota/4_laranja_petroleo.png).
Uso: python pintar_rosto.py saida.png [cara] [meio|fechado]
As caras estão em caras.py; sem nada, sai a neutral. meio e fechado são os dois tempos da piscada.
Com CARAS=caras_nei no ambiente, sai o rosto do Claudinei, e ao lado dele saida_pelos.png com a barba, o bigode e a sobrancelha.
"""
import importlib
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ELENCO = importlib.import_module(os.environ.get("CARAS", "caras"))
CARAS, EXTRAS, FECHADO = ELENCO.CARAS, ELENCO.EXTRAS, ELENCO.FECHADO
PELOS = getattr(ELENCO, "pelos", None)         # quem tem barba diz como ela é; o app pinta com a cor do cabelo

X0, Y0, LADO = 369, 200, 300   # pedaço do desenho que a textura cobre
FINAL, FOLGA = 8, 2            # pixels da textura por pixel do desenho; sobra para suavizar
Z = FINAL * FOLGA
MEIO = 519                     # linha do meio do rosto

PELE = (254, 238, 220)
SOMBRA = (222, 170, 164)
TRACO = (22, 12, 14)
TRACO_FINO = (110, 62, 58)
CILIO = (12, 9, 12)
BRANCO, BRANCO_SOMBRA = (247, 246, 248), (196, 196, 208)
IRIS_BORDA = (24, 28, 36)
LABIO = (224, 180, 172)
AR = (150, 170, 190)
DENTE = (252, 251, 250)
AGUA = (70, 62, 70)


def curva(pontos, passos=16):
    """Linha suave que passa por todos os pontos (Catmull-Rom)."""
    p = np.array(pontos, float)
    p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    t = np.linspace(0, 1, passos, endpoint=False)[:, None]
    s = [0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t**2 + (3 * b - a - 3 * c + d) * t**3)
         for a, b, c, d in zip(p, p[1:], p[2:], p[3:])]
    return np.vstack(s + [p[-2:-1]])


class Tela:
    def __init__(self):
        self.im = Image.new("RGB", (LADO * Z, LADO * Z), PELE)
        # Onde há pelo: vermelho barba, verde bigode, azul sobrancelha; a opacidade diz quanto ele é escuro.
        # CMYK são só quatro canais soltos: em RGBA, reduzir a imagem apagaria a cor onde a opacidade é zero.
        self.pelos = Image.new("CMYK", self.im.size, (0, 0, 0, 0)) if PELOS else None

    def px(self, pontos, lado):
        p = np.array(pontos, float)
        if lado > 0:
            p[:, 0] = 2 * MEIO - p[:, 0]
        return [((x - X0) * Z, (y - Y0) * Z) for x, y in p]

    def mascara(self):
        m = Image.new("L", self.im.size, 0)
        return m, ImageDraw.Draw(m)

    def cola(self, cor, m, forca=1.0, pelo=None):
        if forca < 1:
            m = m.point(lambda v: int(v * forca))
        caixa = m.getbbox()
        if caixa:
            if cor:
                self.im.paste(cor, caixa, m.crop(caixa))
            if self.pelos:                      # o que vem por cima tapa o pelo
                self.pelos.paste(pelo or (0, 0, 0, 0), caixa, m.crop(caixa))

    def area(self, pontos, cor, lado=-1, dentro=None, forca=1.0, borrao=0, pelo=None):
        m, d = self.mascara()
        d.polygon(self.px(pontos, lado), fill=255)
        if borrao:
            pequena = m.resize((LADO * 2, LADO * 2)).filter(ImageFilter.GaussianBlur(borrao * 2))
            m = pequena.resize(m.size, Image.BICUBIC)
        if dentro is not None:
            m = Image.fromarray(np.minimum(np.array(m), np.array(dentro)))
        self.cola(cor, m, forca, pelo)
        return m

    def risco(self, pontos, cor, largura, lado=-1, forca=1.0, pelo=None):
        """Traço de pincel: a largura pode ser um número ou uma lista ao longo da linha."""
        c = curva(pontos) if len(pontos) > 2 else np.linspace(pontos[0], pontos[1], 24)
        l = np.interp(np.linspace(0, 1, len(c)), np.linspace(0, 1, np.size(largura)), np.atleast_1d(largura)) \
            if np.size(largura) > 1 else np.full(len(c), float(largura))
        m, d = self.mascara()
        p = self.px(c, lado)
        for (a, b), (e, f), r, s in zip(p, p[1:], l, l[1:]):
            n = max(2, int(np.hypot(e - a, f - b) / 3))
            for t in np.linspace(0, 1, n):
                x, y, q = a + (e - a) * t, b + (f - b) * t, (r + (s - r) * t) * Z / 2
                d.ellipse((x - q, y - q, x + q, y + q), fill=255)
        self.cola(cor, m, forca, pelo)


def oval(cx, cy, rx, ry, n=72):
    t = np.linspace(0, 2 * np.pi, n, endpoint=False)
    return np.stack([cx + rx * np.cos(t), cy + ry * np.sin(t)], 1)


def espiral(t, lado, x, y, raio, giro):
    """Olho de tonta: branco redondo com uma espiral, que gira de uma cara para a outra."""
    t.area(oval(x, y, raio, raio * 0.94), BRANCO, lado)
    a = np.linspace(0, 2.6 * 2 * np.pi, 60)
    r = np.linspace(0.04, 0.80, 60) * raio
    b = a + np.radians(giro)
    t.risco(np.stack([x + r * np.cos(b), y + 0.94 * r * np.sin(b)], 1), IRIS_BORDA, [2.6, 3.6, 3.4, 1.2], lado)
    t.risco(np.vstack([oval(x, y, raio, raio * 0.94, 40), oval(x, y, raio, raio * 0.94, 40)[:1]]), CILIO, 2.8, lado)


def olho(t, lado, o):
    if "espiral" in o:
        espiral(t, lado, *o["espiral"])
        return
    # Sombra da pálpebra, rugas de cansaço e dobra acima do olho.
    t.area(curva(o["palpebra"]), SOMBRA, lado, forca=0.38, borrao=o.get("palpebra_macia", 1.5))
    if o["olheira"]:
        linha, larg, forca = o["olheira"]
        t.area(curva([(424, 322), (445, 326), (468, 325), (482, 319), (474, 331), (452, 334), (432, 330)]), SOMBRA, lado, forca=0.50, borrao=1.6)
        t.risco(linha, TRACO_FINO, larg, lado, forca)
    for linha, larg, forca in o["dobras"]:
        t.risco(linha, TRACO_FINO, larg, lado, forca)

    if not o["fechado"]:
        # Branco do olho, íris e a sombra que a pálpebra faz nos dois.
        branco = t.area(np.vstack([curva(o["abre_cima"]), curva(o["abre_baixo"])]), BRANCO, lado)
        x, y, rx, ry = o["iris"]
        x -= lado * o["desvio"]
        escura, clara = o["cores"]
        t.area(oval(x, y, rx, ry), IRIS_BORDA, lado, branco)
        dentro = t.area(oval(x, y, rx - 1.8, ry - 1.7), escura, lado, branco)
        t.area(oval(x, y + ry * 0.754, rx - 3.2, ry * 0.492), clara, lado, dentro)
        px, py, prx, pry = o["pupila"]
        t.area(oval(px - lado * o["desvio"], py, prx, pry), IRIS_BORDA, lado, dentro)
        t.area(curva(o["sombra_cima"]), BRANCO_SOMBRA, lado, branco, 0.55)
        # O brilho fica do mesmo lado nos dois olhos, então não é espelhado.
        meio = x if lado < 0 else 2 * MEIO - x - 1
        for dx, dy, bx, by in o["brilhos"]:
            t.area(oval(meio + dx, y + dy, bx, by), (255, 255, 255), -1, branco)
        t.risco(o["linha_baixo"][0], CILIO, o["linha_baixo"][1], lado)

    for a, b in o["cilios"]:
        t.risco([a, b], CILIO, [2.6, 0.6], lado)
    if "arco" in o:
        t.risco(o["arco"][0], CILIO, o["arco"][1], lado)
        return
    for a, b in o["cilios_cima"]:
        t.risco([a, b], CILIO, [4.4, 0.5], lado)
    if not o["fechado"]:
        t.risco(o["cantinho"], CILIO, [2.0, 0.4], lado)
    t.area(np.vstack([curva(o["faixa_cima"]), curva(o["faixa_baixo"])]), CILIO, lado)


def sobrancelha(t, lado, s):
    if s["sombra"]:
        t.area(curva(s["sombra"]), SOMBRA, lado, forca=0.75)
    forma = np.vstack([curva(s["topo"]), curva(s["base"])])
    t.area(forma, s["cor"], lado, pelo=(0, 0, 255, 150))
    t.risco(np.vstack([forma[::6], forma[:1]]), TRACO, 1.8, lado, pelo=(0, 0, 255, 255))
    for linha, larg in s["rugas"]:
        t.risco(linha, TRACO, larg, lado)


def volta(pontos):
    """Contorno suave que fecha em si mesmo."""
    p = list(pontos)
    return curva([*p[-2:], *p, *p[:3]])[32:-32]


def boca(t, b):
    if "corado" in b:
        t.area(oval(*b["corado"]), (250, 206, 192), forca=0.8, borrao=2.5)
    if "cheio" in b:
        t.area(volta(b["cheio"][0]), b["cheio"][1])
    if "sopro" in b:
        t.area(oval(*b["sopro"]), (88, 44, 52))
        t.risco(np.vstack([oval(*b["sopro"], 32), oval(*b["sopro"], 32)[:1]]), TRACO, 1.8)
    for linha in b.get("ar", []):
        t.risco(linha, AR, [0.4, 2.2, 2.2, 0.4])
    if "labio" in b:
        linha, larg, forca = b["labio"]
        t.risco(linha, LABIO, larg, forca=forca)
    for linha, larg in b.get("linhas", []):
        t.risco(linha, TRACO, larg)
    if "dentes" in b:
        d = b["dentes"]
        forma = volta(d["forma"])
        dentro = t.area(forma, DENTE)
        for canto in d["cantos"]:
            t.area(curva(canto), (120, 112, 118), -1, dentro, 0.8)
        for linha, larg in d["linhas"]:
            t.risco(linha, (96, 88, 94), [larg * 0.5, larg, larg * 0.5])
        t.risco(np.vstack([forma[::4], forma[:1]]), TRACO, d["traco"])
        for linha, larg in d.get("grosso", []):
            t.risco(linha, TRACO, larg)
    if "aberta" in b:
        a = b["aberta"]
        forma = volta(a["forma"])
        dentro = t.area(forma, (88, 44, 52))
        t.area(curva(a["lingua"]), (232, 128, 128), -1, dentro)
        t.area(volta(a["dentes"]), DENTE, -1, dentro)
        t.risco(curva(a["dentes"][4:] + a["dentes"][:1])[::4], TRACO, 1.2)
        t.risco(np.vstack([forma[::4], forma[:1]]), TRACO, 3.2)
    if "cochilo" in b:
        cima, baixo = [(500, 429.4), (506, 424.2), (513, 421.6), (519, 422.4), (526, 421.6), (532, 424.2), (537.6, 429.4)], [(537.6, 429.4), (529, 430.8), (519, 431.2), (509, 430.8), (500, 429.4)]
        t.area(oval(519, 436, 16, 7), (248, 204, 190), forca=0.8, borrao=2.5)
        t.area(np.vstack([curva([(502, 427), (507, 420), (513, 416.8), (519, 418), (526, 416.8), (531, 420), (536, 427)]), curva(cima[::-1])]), (236, 188, 178))
        dentro = t.area(np.vstack([curva(cima), curva(baixo)]), DENTE)
        t.area(curva([(500, 420), (519, 416), (538, 420), (538, 425), (519, 427), (500, 425)]), (214, 160, 160), -1, dentro)
        t.risco(cima, TRACO, [3.4, 2.2, 2.0, 2.0, 2.2, 3.4])
        t.risco(baixo, TRACO, [3.4, 2.4, 2.2, 2.4, 3.4])
    if "sombra" in b:
        t.risco(b["sombra"][0], LABIO, b["sombra"][1])


def gota(t, x, topo, fundo, raio):
    """Gota de suor, de choro ou de baba: bico em cima, redonda embaixo."""
    a = np.linspace(0, np.pi, 24)
    y = fundo - raio
    forma = np.vstack([curva([(x, topo), (x + raio * 0.45, (topo + y) / 2 + 0.5), (x + raio, y)]), np.stack([x + raio * np.cos(a), y + raio * np.sin(a)], 1),
                       curva([(x - raio, y), (x - raio * 0.45, (topo + y) / 2 + 0.5), (x, topo)])])
    t.area(forma, (250, 252, 255))
    t.risco(forma[8:-8:3], AGUA, [0.5, 1.6, 2.0, 1.6, 0.5])


def lagrima(t, x, topo, y, raio):
    """Fio que escorre do olho e termina numa bolinha."""
    a = np.linspace(-0.1 * np.pi, 1.1 * np.pi, 24)
    bola = np.stack([x + raio * np.cos(a), y + raio * np.sin(a)], 1)
    fio, meio = raio * 0.45, topo + (y - topo) * 0.55
    forma = np.vstack([curva([(x + fio * 1.3, topo), (x + fio, meio), (x + raio * 0.72, y - raio), bola[0]]), bola,
                       curva([bola[-1], (x - raio * 0.72, y - raio), (x - fio, meio), (x - fio * 1.3, topo)])])
    t.area(forma, (250, 252, 255))
    t.risco(forma[::4], AGUA, [0.8, 1.8, 2.2, 1.8, 0.8])


def piscando(o, quanto):
    """O mesmo olho com a pálpebra descida: a faixa dos cílios vai até onde ela fica no olho fechado."""
    if quanto == "fechado":
        return dict(FECHADO, dobras=FECHADO["dobras"][1:], palpebra=o["palpebra"])
    cheia, vazia = curva(FECHADO["faixa_cima"]), curva(o["abre_cima"])

    def desce(pontos):
        p = np.array(pontos, float)
        dy = np.interp(p[:, 0], cheia[:, 0], cheia[:, 1]) - np.interp(p[:, 0], vazia[:, 0], vazia[:, 1])
        p[:, 1] += 0.55 * dy * np.clip((p[:, 0] - 402) / 16, 0, 1)       # a pontinha de fora quase não anda
        return [tuple(q) for q in p]
    return dict(o, cilios_cima=[], **{k: desce(o[k]) for k in ("abre_cima", "faixa_cima", "faixa_baixo", "sombra_cima", "cantinho")})


def pinta(saida, cara="neutral", piscada=None):
    c = {**CARAS, **EXTRAS}[cara]
    piscada = piscada or c.get("piscar")
    if piscada:
        c = dict(c, olho=piscando(c["olho"], piscada))
        if piscada == "fechado":        # a lágrima sai de baixo da pálpebra, que agora está mais embaixo
            c["lagrimas"] = [(x, 330, y, r) for x, _, y, r in c.get("lagrimas", [])]
    t = Tela()
    (blush, forca), (bochecha, forca2), (nariz, forca3) = c["blush"], c["bochecha"], c["nariz"]
    for lado in (-1, 1):
        t.area(oval(443, 346, 34, 17), blush, lado, forca=forca, borrao=8)
        t.area(oval(407, 368, 20, 13), bochecha, lado, forca=forca2, borrao=8)
        if "embaixo" in c:
            t.area(oval(424, 368, 26, 12), c["embaixo"][0], lado, forca=c["embaixo"][1], borrao=8)
    # Perto da têmpora a pele vira de lado: o blush some antes, ou vira uma faixa esticada no perfil.
    dist = np.abs((np.arange(LADO * Z) / Z + X0) - MEIO)
    some = np.repeat((np.clip((dist - 88) / 24, 0, 1) * 255).astype(np.uint8)[None], LADO * Z, 0)
    t.cola(PELE, Image.fromarray(some))
    t.area(oval(MEIO, 352, 17, 17), nariz, forca=forca3, borrao=7)
    for a, b in c["riscos"]:
        t.risco([a, b], (176, 74, 74), [0.4, 1.3, 0.4], forca=0.75)
    for linha, larg in c.get("testa", []):
        for lado in (-1, 1):
            t.risco(linha, (200, 158, 146), larg, lado)
    for lado in (-1, 1):
        olho(t, lado, c["olho"])
        sobrancelha(t, lado, c["sobrancelha"])
    if PELOS:
        ELENCO.nariz(t)
        PELOS(t)
    # Nariz: só duas narinas.
    if c["brilho_nariz"]:
        t.area(oval(518, 366.4, 4.3, 5), (255, 253, 248))
    t.risco([(506, 379.5), (510, 382), (513.6, 387)], TRACO, [1.3, 2.7, 1.3])
    t.risco([(531, 379.5), (527.5, 381.5), (525, 385.5)], TRACO, [2.8, 2.3, 1.0])
    boca(t, c["boca"])
    for g in c.get("lagrimas", []):
        lagrima(t, *g)
    for g in c["gotas"]:
        gota(t, *g)
    t.im.resize((LADO * FINAL, LADO * FINAL), Image.LANCZOS).save(saida)
    if t.pelos:
        Image.fromarray(np.asarray(t.pelos.resize((LADO * FINAL, LADO * FINAL), Image.BOX)), "RGBA").save(saida.replace(".png", "_pelos.png"))


if __name__ == "__main__":
    pinta(*sys.argv[1:])
