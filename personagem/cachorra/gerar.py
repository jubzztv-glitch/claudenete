"""Gera o busto.zip da cachorra, no formato que app/Busto.cs lê. Só precisa do Chrome e do pillow.

Uso: python gerar.py saida.zip [sequências]     (dizendo quais, refaz só elas e copia o resto do saida.zip que já existe)
(CHROME aponta para o navegador, se não for o google-chrome)

O app monta cada quadro assim: tapado + (liso - tapado) x cara. Aqui o liso traz a cabeça branca e o tapado, preta;
então a cara entra com as cores dela mesma, e o que estiver na frente (patas, potinho) a cobre.
Nas sequências que trazem a própria cara (lamber, bocejar, tonta e ossinho) liso e tapado são iguais: o desenho vai inteiro.
"""
import json
import math
import os
import subprocess
import sys
import tempfile
import zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops

import desenho as d

LARG, ALT, POR_SEGUNDO, FOLGA, FATIAS = 704, 671, 12, 20, 4      # iguais em app/Busto.cs
VX, VY, VL, VA = d.VISTA
EX, EY = LARG / VL, ALT / VA                                    # pontos do app por ponto do desenho
ROSTO = (int((128 - VX) * EX), int((128 - VY) * EY), int((360 - VX) * EX), int((476 - VY) * EY))
VOLTA = 48


def liga(k, *marcos):
    """Curva suave que passa por (quadro, valor)."""
    for (a, va), (b, vb) in zip(marcos, marcos[1:]):
        if k < a:
            return va
        if k < b:
            t = (k - a) / (b - a)
            return va + (vb - va) * t * t * (3 - 2 * t)
    return marcos[-1][1]


def respira(k):
    return -3.4 * (0.5 - 0.5 * math.cos(2 * math.pi * k / VOLTA))


def mexe(k):
    """As orelhas atrasam um pouco da respiração, e a esquerda dá uma tremidinha."""
    v = 1.6 * math.sin(2 * math.pi * k / VOLTA)
    return v + {31: 5, 32: -3, 33: 5, 34: -2}.get(k % VOLTA, 0), v


def plaquinha(k):
    return 3 * math.sin(2 * math.pi * k / VOLTA)


# ------------------------------------------------------------------ caras
CARAS = dict(
    neutral=dict(olhos="aberto", sob="normal", bo="fechada"),
    curious=dict(olhos="aberto", sob="alta", bo="aberta"),
    question=dict(olhos="aberto", sob=("alta", "normal"), bo="fechada", olhar=(0, -4)),
    think=dict(olhos="foco", sob="foco", bo="fechada", olhar=(0, 9)),
    concentrada=dict(olhos="foco", sob="foco", bo="fechada", olhar=(0, 9)),
    concentrada_puxa=dict(olhos="foco", sob="foco", bo="fechada", olhar=(0, 10)),
    concentrada_torce=dict(olhos="foco", sob="foco", bo="linguinha", olhar=(0, 10)),
    happy=dict(olhos="aberto", sob="alta", bo="aberta"),
    radiante=dict(olhos="feliz", sob="alta", bo="aberta"),
    sad=dict(olhos="triste", sob="triste", bo="triste", olhar=(0, 5), lagrima=True),
    angry=dict(olhos="foco", sob="foco", bo="bravo"),
    awkward=dict(olhos="aberto", sob=("alta", "triste"), bo="triste", olhar=(8, -3)),
    surprised=dict(olhos="espanto", sob="alta", bo="ohh"),
    cochilando=dict(olhos="dorme", sob="normal", bo="fechada"),
    celular=dict(olhos="aberto", sob="normal", bo="fechada", olhar=(0, 11)),
)
OUTRAS = dict(
    cafe_feliz=dict(olhos="feliz", sob="alta", bo="fechada"), cafe_gole=dict(olhos="dorme", sob="normal", bo="fechada"),
    cafe_suspiro=dict(olhos="dorme", sob="alta", bo="ohh"), celular_riso=dict(olhos="feliz", sob="alta", bo="aberta"),
    celular_e=dict(CARAS["celular"], olhar=(-5, 11)), celular_d=dict(CARAS["celular"], olhar=(5, 11)),
    olha_cima=dict(CARAS["neutral"], olhar=(0, -9)), enche=dict(CARAS["neutral"], olhar=(0, -9)), sopra=dict(CARAS["neutral"], olhar=(0, -9)),
    bocejo_1=dict(olhos="meio", sob="alta", bo="bocejo1"), bocejo_2=dict(olhos="dorme", sob="alta", bo="bocejo2"),
    bocejo_3=dict(olhos="dorme", sob="alta", bo="bocejo3"), bocejo_fim=dict(olhos="meio", sob="normal", bo="fechada"),
    fala_0=dict(CARAS["neutral"]), fala_1=dict(CARAS["neutral"], bo="ohh"), fala_2=dict(CARAS["neutral"], bo="bocejo1"), fala_3=dict(CARAS["neutral"], bo="aberta"),
    **{f"tonta_{k}": dict(olhos="tonto", sob="triste", bo="aberta", olhar=(k * 60, 0)) for k in range(6)})


def todas_as_caras():
    saida = dict(CARAS, **OUTRAS)
    for nome, c in CARAS.items():
        if nome not in ("cochilando", "radiante"):          # já estão de olhos fechados
            saida[nome + "_meio"], saida[nome + "_fechado"] = dict(c, olhos="meio"), dict(c, olhos="dorme")
    return saida


# -------------------------------------------------------------- sequências
def encaixe(sobe, frente="", orelha=0, osso=0):
    """Os dois desenhos de um quadro que aceita qualquer cara. A cabeça só pode andar reto."""
    def um(cor):
        return d.corpo(sobe, osso) + d.cabeca(**CARAS["neutral"], orelha=orelha, desce=sobe, mascara=cor) + frente
    return um("#fff"), um("#000"), -sobe * EY


def inteiro(cara, sobe, frente="", osso=0, **jeito):
    um = d.corpo(sobe, osso) + d.cabeca(**cara, desce=sobe + jeito.pop("abaixa", 0), **jeito) + frente
    return um, um, 0.0


def toques(k, passo=6):
    """Altura das duas patas digitando; param um instante a cada volta."""
    if k % 24 >= 18:
        return 0, 0
    return tuple(9 * max(0, math.sin(2 * math.pi * (k % passo + f) / passo)) for f in (0, passo / 2))


def patas_no_note(k, passo=6):
    a, b = toques(k, passo)
    return d.pata(170, 498 - a, -6, braco=0) + d.pata(320, 498 - b, 6, braco=0)


def parada(k):
    return encaixe(respira(k), orelha=mexe(k), osso=plaquinha(k))


def digitar(k):
    return encaixe(respira(k), d.notebook() + patas_no_note(k), mexe(k), plaquinha(k))


def esforco(k):
    f = liga(k, (4, 0), (12, 1), (78, 1), (90, 0))
    return encaixe(respira(k) + 7 * f, d.notebook() + patas_no_note(k, 4 if 12 <= k < 78 else 6), tuple(v - 6 * f for v in mexe(k)), plaquinha(k))


def cafe(k):
    """Bebe água: o potinho sobe de trás da tampa, tapa a boca do 20 ao 46, descansa e desce."""
    if k < 10 or k >= 84:
        frente = d.notebook() + patas_no_note(k)
    else:
        y = liga(k, (10, 590), (19, 410), (46, 410), (54, 462), (71, 462), (82, 590)) + (2.5 * math.sin(k * math.pi / 3) if 20 <= k < 46 else 0)
        frente = d.potinho(245, y) + d.pata(180, y + 12, 10, braco=160) + d.pata(310, y + 12, -10, braco=160) + d.notebook()
    return encaixe(respira(k), frente, mexe(k), plaquinha(k))


def celular(k):
    """Rói o ossinho. Do 24 ao 71 é uma volta fechada."""
    y = liga(k, (3, 640), (14, 470), (20, 418), (73, 418), (77, 470), (87, 640), (96, 640))
    roi = 12 <= k < 77
    m = math.sin(2 * math.pi * k / 8) if 20 <= k < 73 else 0
    cara = dict(CARAS["celular"] if 5 <= k < 84 else CARAS["neutral"])
    if roi:
        cara["bo"] = "bocejo1" if m > 0 or k < 20 else "fechada"
    if k in (4, 40, 42, 84):
        cara["olhos"] = "meio"
    if k == 41:
        cara["olhos"] = "dorme"
    frente = d.ossinho(245, y + 2 * m, -6 + 4 * m) + d.pata(200, y + 20 + 2 * m, 12, braco=230) + d.pata(292, y + 12 + 2 * m, -12, braco=230) if y < 635 else ""
    e, f = mexe(k)
    return inteiro(cara, respira(k), frente, plaquinha(k), orelha=(e + 3 * m, f - 3 * m), abaixa=3 * m, inclina=2.5 * m)


def soprar(k):
    """Lambe o focinho, olhando para cima."""
    cara = dict(CARAS["neutral"])
    f = liga(k, (5, 0), (10, 1), (33, 1), (39, 0))
    cara["olhar"] = (0, round(-9 * f, 1))
    if f > 0.6:
        cara["sob"] = "alta"
    lambe = None
    for ini in (12, 20):
        if ini <= k < ini + 7:
            lambe = -1 + (k - ini) / 3
    if k in (5, 36, 38):
        cara["olhos"] = "meio"
    if k == 37:
        cara["olhos"] = "dorme"
    e, g = mexe(k)
    return inteiro(cara, respira(k), "", plaquinha(k), orelha=(e + 6 * f, g + 6 * f), lambe=lambe)


def bocejar(k):
    f = liga(k, (4, 0), (13, 1), (25, 1), (33, 0))
    nome = ("neutral" if k < 3 or k > 40 else "neutral_meio" if k < 5 or k == 40 else "bocejo_1" if k < 7 or 29 <= k < 31 else "bocejo_2" if k < 10 or 26 <= k < 29
            else "bocejo_3" if k < 26 else "neutral_fechado" if k in (38, 39) else "bocejo_fim")
    e, g = mexe(k)
    return inteiro(todas_as_caras()[nome], respira(k), "", plaquinha(k), orelha=(e - 9 * f, g - 9 * f), inclina=-5 * f, abaixa=-3 * f)


def tonta(k):
    a = 2 * math.pi * k / 24
    cara = dict(olhos="tonto", sob="triste", bo="aberta", olhar=(k * 30, 0))
    return inteiro(cara, -1.7, "", 14 * math.sin(a), orelha=(10 * math.cos(a), -10 * math.cos(a)), inclina=8 * math.sin(a), anda=7 * math.sin(a), abaixa=2 * math.cos(2 * a))


def toctoc(k):
    """Bate com a pata nos quadros 8 e 11: iguais em app/Atuacao.cs e no som."""
    sobe = liga(k, (0, 260), (6, 0), (24, 0), (34, 260))
    perto = {7: .5, 8: 1, 9: .7, 10: .3, 11: 1, 12: .7, 13: .3}.get(k, 0)
    frente = ""
    if sobe < 255:
        frente = f'<g transform="translate(84 {408 + sobe}) scale({1 + .16 * perto}) translate(-84 -408)">' + d.pata(84, 408, -20, True, 230, 44) + "</g>"
        if k in (8, 9, 11, 12, 13):
            frente = d.batida(84, 408) + frente
    f = liga(k, (0, 0), (6, 1), (28, 1), (38, 0))
    e, g = mexe(k)
    return encaixe(respira(k), frente, (e + 9 * f, g + 9 * f), plaquinha(k))


SEQUENCIAS = dict(parada=(parada, 48), notebook=(digitar, 48), soprar=(soprar, 48), bocejar=(bocejar, 48), tonta=(tonta, 24),
                  celular=(celular, 96), esforco=(esforco, 96), cafe=(cafe, 96), toctoc=(toctoc, 48))
PROPRIAS = ("soprar", "bocejar", "tonta", "celular")


# -------------------------------------------------------------------- fotos
def fotografa(pecas, larg, alt, vista, colunas, linhas):
    """Desenha todas as peças em folhas, várias por foto do navegador. Devolve {peça: imagem}."""
    pecas, porfolha = list(dict.fromkeys(pecas)), colunas * linhas
    folhas = [pecas[i:i + porfolha] for i in range(0, len(pecas), porfolha)]

    def uma(folha):
        with tempfile.TemporaryDirectory() as t:
            t = Path(t)
            corpo = "".join(f'<svg style="left:{(i % colunas) * larg}px;top:{(i // colunas) * alt}px" viewBox="{vista}" width="{larg}" height="{alt}" preserveAspectRatio="none">{p}</svg>'
                            for i, p in enumerate(folha))
            (t / "f.html").write_text(f'<!doctype html><meta charset="utf-8"><style>body{{margin:0}}svg{{position:absolute;overflow:hidden}}</style>'
                                      f'<svg width="0" height="0">{d.DEFS}</svg>{corpo}', encoding="utf-8")
            r = subprocess.run([os.environ.get("CHROME", "google-chrome"), "--headless=new", f"--user-data-dir={t / 'perfil'}", "--no-first-run", "--hide-scrollbars", "--force-device-scale-factor=1",
                                "--default-background-color=00000000", f"--window-size={larg * colunas},{alt * linhas}", f"--screenshot={t / 'f.png'}", (t / "f.html").as_uri()],
                               capture_output=True, text=True, timeout=300)
            if not (t / "f.png").exists():
                sys.exit(f"O navegador não tirou a foto:\n{r.stderr[-2000:]}")
            im = Image.open(t / "f.png").convert("RGBA")
            assert im.size == (larg * colunas, alt * linhas), im.size
            return [im.crop(((i % colunas) * larg, (i // colunas) * alt, (i % colunas + 1) * larg, (i // colunas + 1) * alt)) for i in range(len(folha))]
    with ThreadPoolExecutor(4) as fila:
        return {p: im for folha, ims in zip(folhas, fila.map(uma, folhas)) for p, im in zip(folha, ims)}


def quadro(im):
    """Azul, verde, vermelho e opacidade, com a cor já multiplicada por ela."""
    r, g, b, a = im.split()
    return Image.merge("RGBA", [ImageChops.multiply(c, a) for c in (b, g, r)] + [a]).tobytes()


BAIXO, ALTO = (bytes(((v * 4096 + 254) // 255 >> s) & 255 for v in range(256)) for s in (0, 8))


def cara(im):
    r, g, b, _ = im.split()
    saida = bytearray(im.width * im.height * 8)
    for k, c in enumerate((b, g, r)):
        pontos = c.tobytes()
        saida[2 * k::8], saida[2 * k + 1::8] = pontos.translate(BAIXO), pontos.translate(ALTO)
    return bytes(saida)


def main():
    destino, so = Path(sys.argv[1]).resolve(), sys.argv[2:]
    fichas, quadros = {}, {}
    for nome in so or SEQUENCIAS:
        f, n = SEQUENCIAS[nome]
        qs = [f(k) for k in range(n)]
        quadros[nome] = qs
        fichas[nome] = dict(largura=LARG, altura=ALT, por_segundo=POR_SEGUNDO, rosto=ROSTO, sobe=[round(q[2], 3) for q in qs], anda=[0.0] * n,
                            caras=["neutral"] * n if nome in PROPRIAS else None)
    fotos = fotografa([p for qs in quadros.values() for q in qs for p in q[:2]], LARG, ALT, f"{VX} {VY} {VL} {VA}", 7, 7)

    x0, y0, x1, y1 = ROSTO
    cl, ca = x1 - x0 + 2 * FOLGA, (y1 - y0 + 2 * FOLGA) * FATIAS
    vista = f"{VX + (x0 - FOLGA) / EX} {VY + (y0 - FOLGA + .375) / EY} {cl / EX} {ca / FATIAS / EY}"
    caras = {n: d.corpo() + d.cabeca(**c) for n, c in ({} if so else todas_as_caras()).items()}
    fotos_caras = fotografa(caras.values(), cl, ca, vista, 10, 2)

    meio = destino.with_suffix(".parte")
    with zipfile.ZipFile(meio, "w", zipfile.ZIP_DEFLATED, compresslevel=2) as z:
        if so:
            with zipfile.ZipFile(destino) as antes:
                for i in antes.namelist():
                    if i.split("/")[0] not in so:
                        z.writestr(i, antes.read(i))
        for nome, ficha in fichas.items():
            z.writestr(f"{nome}/sequencia.json", json.dumps(ficha))
        for nome, qs in quadros.items():
            for k, (liso, tapado, _) in enumerate(qs):
                z.writestr(f"{nome}/liso_{k:02}", quadro(fotos[liso]))
                z.writestr(f"{nome}/tapado_{k:02}", quadro(fotos[tapado].crop(ROSTO)))
        for nome, p in caras.items():
            z.writestr(f"caras/{nome}", cara(fotos_caras[p]))
    os.replace(meio, destino)
    print(f"{destino}: {destino.stat().st_size // 2**20} MB, {len(fotos)} quadros, {len(caras)} caras")


if __name__ == "__main__":
    main()
