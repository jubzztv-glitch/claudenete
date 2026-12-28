"""Pinta os detalhes do cabelo desenrolado: na horizontal a volta da cabeça, na vertical a altura.

Verde: manchas de brilho. Vermelho: riscos entre os fios. Azul: cunhas de sombra ao lado dos riscos. Uso: python pintar_cabelo.py saida.png
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import casca

LARG, Y0, Y1, Z = 4096, 40, 800, 3
sorte = np.random.default_rng(4)


def pinta(saida):
    brilho, risco = Image.new("L", (LARG, (Y1 - Y0) * Z)), Image.new("L", (LARG, (Y1 - Y0) * Z))
    sombra = Image.new("L", brilho.size)
    db, dr, ds = ImageDraw.Draw(brilho), ImageDraw.Draw(risco), ImageDraw.Draw(sombra)

    def ponto(p, vista):
        x, y = p[:, 0], p[:, 1]
        if vista == "frente":
            dx, d = casca.da_frente(x, y)
        elif vista == "tras":
            dx, d = casca.de_tras(casca.MEIO + (x - 513) / 0.88, y)
        elif vista == "lado":
            dx, d = casca.do_lado(x, y, 1)
        else:
            dx, d = x - casca.MEIO, np.full(len(x), float(vista))
        return np.stack([casca.angulo(dx, d) * LARG, (y - Y0) * Z], 1)

    def mancha(x1, y1, x2, y2, vista):
        """Mancha de pincel: beiras lascadas em cima e embaixo, cintura no meio."""
        w, h = x2 - x1, y2 - y1
        if w < 14:
            f = np.array([(0.2, 0.1), (0.7, 0), (1, 0.35), (0.85, 0.8), (0.55, 1), (0.1, 0.75)])
        else:
            r = sorte.uniform(-0.07, 0.07, 14)
            f = np.array([(0, .22 + r[0]), (.10, .40), (.24, .36), (.40, .02), (.50, .34), (.66, .40 + r[1]), (.80, .28), (.93, 0), (.97, .30), (1, .98), (.84, .66),
                          (.68, .62 + r[2]), (.56, .92), (.44, .66), (.30, .64), (.16, .86 + r[3]), (.05, .74)])
        p = np.stack([x1 + f[:, 0] * w, y1 + f[:, 1] * h], 1)
        p = np.concatenate([np.linspace(a, b, 8, endpoint=False) for a, b in zip(p, np.roll(p, -1, 0))])
        q = ponto(p, vista)
        if np.ptp(q[:, 0]) > LARG / 2:          # atravessa a emenda, atrás da cabeça
            q[:, 0] += np.where(q[:, 0] < LARG / 2, LARG, 0)
        for volta in (-LARG, 0, LARG):
            db.polygon([(a + volta, b) for a, b in q], fill=255)
        if vista == "lado":                     # o outro lado da cabeça é espelhado
            db.polygon([(LARG - a, b) for a, b in q], fill=255)

    def fio(pontos, vista, grosso=2.0):
        p = np.array(pontos, float)
        t = np.linspace(0, 1, 500)
        s = np.linspace(0, 1, len(p))
        p = np.stack([casca.suave(s, p[:, 0], t), casca.suave(s, p[:, 1], t)], 1)
        q = ponto(p, vista)
        for espelho in ((False, True) if vista == "lado" else (False,)):
            for (a, b), k in zip(q, np.sin(np.pi * np.clip(t * 0.94 + 0.03, 0, 1))):
                r = grosso * k * Z / 2
                a = LARG - a if espelho else a
                esc = LARG / (2 * np.pi * 180 * Z)      # a volta tem uns 180 de raio
                dr.ellipse((a - r * esc, b - r, a + r * esc, b + r), fill=255)

    for m in casca.BRILHO_FRENTE:
        mancha(*m, "frente")
    for m in casca.BRILHO_LADO:
        mancha(*m, "lado")
    for m in casca.BRILHO_TRAS:
        mancha(*m, "tras")
    def fenda(pontos, largura, vista):
        fio(pontos, vista, 3.0)
        if not largura:
            return
        p, s, t = np.array(pontos, float), np.linspace(0, 1, len(pontos)), np.linspace(0.04, 0.97, 80)
        a = np.stack([casca.suave(s, p[:, 0], t), casca.suave(s, p[:, 1], t)], 1)
        b = a + np.stack([largura * np.sin(np.pi * t ** 1.3) ** 0.8, np.zeros(80)], 1)
        q = ponto(np.vstack([a, b[::-1]]), vista)
        if np.ptp(q[:, 0]) > LARG / 2:
            q[:, 0] += np.where(q[:, 0] < LARG / 2, LARG, 0)
        for volta in (-LARG, 0, LARG):
            ds.polygon([(x + volta, y) for x, y in q], fill=255)
        if vista == "lado":
            ds.polygon([(LARG - x, y) for x, y in q], fill=255)

    for r, larg in casca.RISCOS_TRAS:
        fenda(r, larg, "tras")
    for r, larg in casca.FENDAS_LADO:
        fenda(r, larg, "lado")
    for r in casca.RISCOS_FRENTE:
        fio(r, "frente")
    for r in casca.RISCOS_LADO:
        fio(r, "lado", 2.4)
    suaviza = ImageFilter.GaussianBlur(1.0)
    Image.merge("RGB", (risco.filter(suaviza), brilho.filter(suaviza), sombra.filter(suaviza))).save(saida)


if __name__ == "__main__":
    pinta(sys.argv[1])
