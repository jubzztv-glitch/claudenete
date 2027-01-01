"""Gera uma sequência animada do busto, em camadas, para o app tocar.

parada      respira, com o cabelo balançando, e serve para qualquer cara;
soprar      sopra a franja, que sobe e cai; bocejar: boceja. As duas começam e terminam iguais à parada;
tonta       a cabeça roda, depois de chacoalhada;
digitar     a parada na versão com notebook, com os braços digitando;
esforco     o digitar com ela se concentrando: inclina, sobe os ombros, segura e solta. Também repete do 24 ao 71;
cafe        na versão com café: o digitar com uma pausa; a mão some atrás da tampa, volta com a caneca, ela toma um gole,
            descansa com ela no peito e guarda. Começa e termina igual ao digitar;
celular     na versão com celular: puxa o aparelho, rola a tela e guarda. Começa e termina igual à parada, e do quadro
            24 ao 71 é uma volta fechada, que pode repetir;
toctoc      na versão com o punho: ergue a mão, bate duas vezes na tela por dentro e guarda. Começa e termina igual à parada.

Cada quadro sai em duas fotos:
  liso_NN.png    ela inteira, com o rosto sem olhos nem boca;
  tapado_NN.png  só o pedaço do rosto, pintado de preto: mostra o que cobre a pele (franja, óculos, sombra).
Com as duas, o app põe qualquer cara por baixo da franja e dos óculos, sem precisar de outra sequência.

O arquivo do Claudenei (claudinei.py) traz vários cortes de cabelo: aí cada quadro sai uma vez por corte, em <saída>/<corte>.

Uso: blender -b --factory-startup <pasta>/busto.blend -P animar.py -- <pasta de saída> [parte/partes] [sequência]
As partes servem para rodar mais de um Blender ao mesmo tempo.
"""
import json
import math
import os
import sys
import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cafe
import celular
import gestos_nei as gestos
import montar_busto as busto
import toctoc

LARGURA, ALTURA = 704, 671            # a proporção do app (1024 x 976), no maior tamanho da janela
POR_SEGUNDO = 12
QUADROS = dict(parada=48, digitar=48, soprar=48, bocejar=48, tonta=24, celular=96, esforco=96, cafe=96, toctoc=48, **gestos.QUADROS)
BALANCO = 9                           # quanto a ponta do cabelo anda para cada lado, em pixels do desenho
ROSTO = (377, 218, 661, 500)          # pedaço que o rosto ocupa, em pixels do desenho, com folga para o movimento


def macio(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def folego(fase):
    """0 vazio, 1 cheio. Enche mais rápido do que esvazia e descansa no fim."""
    f = np.mod(fase, 1.0)
    return np.where(f < 0.40, macio(f / 0.40), 1 - macio((f - 0.40) / 0.48))


def altura(p):
    """Altura em pixels do desenho, e quanto o ponto é da cabeça: 1 nela, 0 nos ombros."""
    y = busto.QUEIXO - p[:, 2] * 100
    return y, 1 - macio((y - 520) / 130)


def respira(p, fase, mais=0.0, forca=1.0):
    """Deslocamento de cada ponto. É um campo só para tudo, então cabelo, gola e pescoço nunca se atravessam."""
    y, cabeca = altura(p)
    ar = forca * folego(fase - 0.06 * cabeca) + mais         # a cabeça vai um pouco atrás do peito
    sobe = (7 * cabeca + 9 * (1 - cabeca)) * (1 - macio((y - 680) / 320))
    peito = macio((y - 560) / 160)
    d = np.zeros_like(p)
    d[:, 2] = ar * sobe / 100
    d[:, 0] = p[:, 0] * 0.014 * ar * peito
    d[:, 1] = -0.05 * ar * peito * (p[:, 1] < 0)
    return d


def mapa_do_sueter():
    """Profundidade do suéter visto de frente, amaciada, para o cabelo deslizar por cima dele sem entrar."""
    apoio = busto.Apoio([o for o in bpy.data.objects if o.name.startswith(("sueter_tronco", "sueter_manga", "sueter_gola"))])
    xs, ys = np.arange(150, 890, 4.0), np.arange(520, 960, 4.0)
    m = np.array([[apoio.fundo(x, y, 1) or 640 for x in xs] for y in ys])
    for eixo in (0, 1):
        m = np.min([np.roll(m, k, eixo) for k in range(-2, 3)], 0)
    for _ in range(12):
        b = np.pad(m, 1, "edge")
        m = (b[:-2, 1:-1] + b[2:, 1:-1] + b[1:-1, :-2] + b[1:-1, 2:] + 2 * m) / 6
    return xs, ys, m


def le_mapa(mapa, x, y):
    xs, ys, m = mapa
    i, j = np.clip((x - xs[0]) / 4, 0, len(xs) - 1.001), np.clip((y - ys[0]) / 4, 0, len(ys) - 1.001)
    a, b = i.astype(int), j.astype(int)
    i, j = i - a, j - b
    return (m[b, a] * (1 - i) + m[b, a + 1] * i) * (1 - j) + (m[b + 1, a] * (1 - i) + m[b + 1, a + 1] * i) * j


def balanca(p, fase, mapa, forca=1.0):
    """Deslocamento só do cabelo: uma onda que desce pelas mechas, maior nas pontas. Também é um campo só,
    então risco, brilho e sombra andam com a mecha."""
    y, x, fundo = busto.QUEIXO - p[:, 2] * 100, p[:, 0] * 100, p[:, 1] * 100 + busto.FUNDO0
    comprido = macio((y - 330) / 370)
    franja = macio((y - 190) / 90) * (1 - macio((y - 320) / 60)) * (1 - macio((fundo - 380) / 60))
    solta = macio((np.abs(x) - 175) / 50) * macio((y - 180) / 60) * (1 - comprido)       # pontas dos lados
    a = 2 * np.pi * fase - 2.4 * np.clip((y - 330) / 370, 0, 1.2) + 0.5 * np.tanh(x / 100)
    onda = (np.sin(a) + 0.28 * np.sin(2 * a + 1)) / 1.15
    d = np.zeros_like(p)
    d[:, 0] = forca * BALANCO * (comprido + 0.22 * franja + 0.35 * solta) * onda
    d[:, 2] = -0.12 * BALANCO * solta * np.cos(a)
    na_frente = macio((y - 540) / 50) * (1 - macio((fundo - 520) / 40))
    d[:, 1] = (le_mapa(mapa, busto.MEIO + x + d[:, 0], y) - le_mapa(mapa, busto.MEIO + x, y)) * na_frente
    return d / 100


def sopra(p, k):
    """A franja sobe com o sopro, treme lá em cima e cai com um pulinho."""
    y, x, fundo = busto.QUEIXO - p[:, 2] * 100, p[:, 0] * 100, p[:, 1] * 100 + busto.FUNDO0
    sobe = np.interp(k, [15, 17, 19, 27, 31, 34, 37, 41], [0, 0.75, 1, 0.92, 0.12, -0.10, 0.05, 0])
    treme = np.interp(k, [16, 19, 26, 30], [0, 1, 1, 0])
    peso = np.clip((y - 135) / 150, 0, 1.2) ** 1.6 * (1 - macio((y - 300) / 40)) * (1 - macio((np.abs(x) - 70) / 70)) * (1 - macio((fundo - 375) / 45))
    d = np.zeros_like(p)
    d[:, 2] = peso * (62 * sobe + 6 * treme * np.sin(2.6 * k + x / 18))
    d[:, 1] = -peso * 46 * sobe
    d[:, 0] = peso * (0.22 * x * sobe + 5 * treme * np.sin(2.1 * k + x / 25))
    return d / 100


def bocejando(k):
    return float(macio(np.interp(k, [3, 12, 25, 33], [0, 1, 1, 0])))


def abre_queixo(p, k):
    y, fundo = busto.QUEIXO - p[:, 2] * 100, p[:, 1] * 100 + busto.FUNDO0
    d = np.zeros_like(p)
    d[:, 2] = -0.13 * bocejando(k) * macio((y - 425) / 55) * (1 - macio((fundo - 420) / 80))
    return d


def roda(p, fase):
    """A cabeça dá uma volta e o pescoço vai junto, cada vez menos até os ombros."""
    y, cabeca = altura(p)
    d = np.zeros_like(p)
    atraso = 0.05 * macio((y - 330) / 250)                   # o cabelo comprido chega um pouco depois
    d[:, 0] = 0.13 * cabeca * np.sin(2 * np.pi * (fase - atraso))
    d[:, 2] = 0.035 * cabeca * np.cos(2 * np.pi * (fase - atraso))
    return d


# Quadros em que cada braço bate nas teclas (-1 é o direito dela). Entre o 29 e o 37 ela para e lê.
BATIDAS = {-1: (2, 7, 11, 17, 22, 40, 45), 1: (0, 4, 9, 14, 19, 38, 43)}
ENTER = 26                            # o direito sobe e bate mais forte


def digita(p, k, peca):
    """Os braços digitando atrás da tampa: a manga vai junto aos poucos, do ombro até o cotovelo."""
    y, x, n = busto.QUEIXO - p[:, 2] * 100, p[:, 0] * 100, QUADROS["digitar"]
    lado = np.sign(np.mean(x))
    peso = macio((y - 640) / 230) if peca.startswith("sueter_manga") else np.ones(len(p))

    def golpe(quando, forma):
        return forma.get((k - quando + n // 2) % n - n // 2, 0.0)
    sobe = sum(golpe(q, {-2: 2.5, -1: 6.5, 0: -5.0, 1: -2.0}) for q in BATIDAS[lado])
    if lado < 0:
        sobe += golpe(ENTER, {-3: 4.0, -2: 10.0, -1: 11.5, 0: -9.0, 1: -6.0, 2: -2.0})
    # As mãos também andam pelo teclado, e os cotovelos abrem e fecham.
    f = 2 * np.pi * k / n
    abre = 5.0 * np.sin(2 * f + (0.6 if lado > 0 else 2.4)) + 0.35 * sobe
    d = np.zeros_like(p)
    d[:, 0], d[:, 2] = lado * abre * peso, sobe * peso
    return d / 100


def tensa(p, k):
    """Ela se inclina para a tela: de frente, a cabeça desce, os ombros sobem e fecham, e o pescoço some entre eles.
    Ao soltar, os ombros caem um pouco além do lugar."""
    forca = np.interp(k, [4, 6, 9, 12, 14, 17, 78, 80, 83, 86, 89, 92, 95], [0, 0.08, 0.55, 1.0, 1.08, 1, 1, 0.92, 0.45, 0, -0.12, -0.06, 0])
    y, cabeca = altura(p)
    # Os ombros começam na altura do queixo, então o que está longe do pescoço já sobe com eles.
    cabeca = cabeca * (1 - macio((np.abs(p[:, 0]) * 100 - 150) / 100) * macio((y - 410) / 115))
    corpo = (1 - cabeca) * (1 - macio((y - 660) / 260))
    d = np.zeros_like(p)
    d[:, 2] = forca * (20 * corpo - 17 * cabeca)
    d[:, 0] = -forca * 0.035 * p[:, 0] * 100 * corpo
    return d / 100


# ---------------------------------------------------------------- celular
MEIO_DO_CELULAR = np.array([0.0, -2.7, (busto.QUEIXO - 690) / 100])      # em volta daqui o aparelho e as mãos giram
ROLADAS = (31, 47, 64)                # puxadas na tela: o aparelho dá um tranquinho
TAMBORILA = (36, 39, 42)              # o indicador direito dela bate nas costas do aparelho


def guardado(k):
    """1 com tudo embaixo da borda, 0 na pose. Passa um pouco do ponto ao subir e pega impulso antes de descer."""
    return float(np.interp(k, [4, 6, 8, 10, 12, 14, 16, 18, 20, 75, 77, 79, 81, 83, 85, 87],
                           [1, 0.85, 0.60, 0.34, 0.13, 0.01, -0.02, -0.010, 0, 0, -0.012, 0.06, 0.26, 0.56, 0.86, 1]))


def mexe_celular(p, k, peca):
    """Mãos, punhos e aparelho andam juntos; o antebraço liga o cotovelo a eles. Tudo entra e sai por baixo da foto."""
    fora, fase = guardado(k), k / 48
    rola = sum({-1: 1.5, 0: -4.5, 1: -3.0, 2: -1.2}.get(k - q, 0) for q in ROLADAS)
    gira = np.radians(1.1 * np.sin(2 * np.pi * (fase - 0.5)) * (1 - max(fora, 0)) - 0.22 * rola - 7 * fora)
    r = p - MEIO_DO_CELULAR
    d = np.zeros_like(p)
    d[:, 0] = r[:, 0] * (np.cos(gira) - 1) + r[:, 2] * np.sin(gira)
    d[:, 2] = r[:, 2] * (np.cos(gira) - 1) - r[:, 0] * np.sin(gira) + (rola - 545 * fora) / 100
    d[:, 1] = -1.0 * max(fora, 0)
    d = d + respira(MEIO_DO_CELULAR[None], fase)
    if peca.startswith("sueter_antebraco"):
        s = np.repeat(np.linspace(0, 1, len(p) // 72), 72)[:, None]
        cotovelo = respira(p, fase) + np.array([0, -0.4 * max(fora, 0), -1.35 * fora])
        d = cotovelo * (1 - s) + d * s
    if peca.startswith(("mao_d", "unha_d0")):
        def perto(dedo):
            """Distância até a pele de um dedo, e o eixo dele."""
            c = celular.curva(celular.pontos("d", dedo))
            eixo = np.stack([(c[:, 0] - busto.MEIO) / 100, (c[:, 1] - busto.FUNDO0) / 100, (busto.QUEIXO - c[:, 2]) / 100], 1)
            longe = np.linalg.norm(p[:, None] - eixo[None], axis=2) - c[:, 3] / 100
            return longe.min(1), eixo
        meu, eixo = perto("indicador")
        dedo = eixo[-1] - eixo[2]
        outros = np.min([perto(o)[0] for o in celular.DEDOS["d"] if o != "indicador"], 0)
        # Entre dois dedos a pele acompanha aos poucos, sem rasgar.
        peso = macio(((p - eixo[2]) @ dedo / (dedo @ dedo)) / 0.55) * macio((outros - meu) / 0.10)
        ergue = np.radians(9) * sum({-1: 1.0, 0: 0.0, -2: 0.6}.get(k - q, 0) for q in TAMBORILA)
        r = p - eixo[2]
        d[:, 0] += peso * (r[:, 0] * (np.cos(ergue) - 1) - r[:, 2] * np.sin(ergue))
        d[:, 2] += peso * (r[:, 2] * (np.cos(ergue) - 1) + r[:, 0] * np.sin(ergue))
    return p + d


# ---------------------------------------------------------------- café
def caneca_em(k):
    """Onde está a caneca: quanto andou desde o lábio (x, profundidade e y, em pixels) e a inclinação em graus,
    positiva virando para a boca. E quanto o braço já largou o teclado."""
    tempos = [6, 9, 12, 15, 18, 21, 23, 25, 28, 31, 36, 39, 43, 46, 49, 52, 55, 70, 73, 76, 79, 82, 85, 88]
    x = [-95, -88, -70, -45, -20, -4, 0, 0, 0, 0, 0, 0, 0, -2, -14, -24, -26, -26, -28, -40, -62, -82, -92, -95]
    prof = [40, 40, 38, 28, -4, -8, -4, 0, 6, 10, 10, 10, 8, 0, -12, -22, -24, -24, -18, 4, 34, 40, 40, 40]
    y = [380, 345, 270, 170, 78, 20, 2, 0, 0, 0, 0, 0, 0, 8, 46, 84, 92, 92, 86, 120, 210, 300, 360, 380]
    vira = [-8, -10, -14, -15, -13, -7, 0, 6, 26, 33, 31, 36, 30, 10, -6, -15, -16, -16, -15, -14, -12, -10, -8, -8]
    larga = macio(np.interp(k, [1, 8, 86, 94], [0, 1, 1, 0]))
    balanco = 2.5 * np.sin(2 * np.pi * (k - 55) / 15) * np.interp(k, [54, 58, 67, 70], [0, 1, 1, 0])
    return np.array([np.interp(k, tempos, v) for v in (x, prof, y)]) + [0, 0, balanco], np.radians(np.interp(k, tempos, vira)), float(larga)


def com_a_caneca(p, k, manga=False):
    """Caneca e mão andam juntas, virando em volta do lábio. O punho da manga segue o pulso, mas vira bem menos."""
    anda, vira, _ = caneca_em(k)

    def roda_em(q, eixo, a):
        r = q - eixo
        return np.stack([r[:, 0], r[:, 1] * np.cos(a) - r[:, 2] * np.sin(a), r[:, 2] * np.cos(a) + r[:, 1] * np.sin(a)], 1) + eixo
    q = np.stack([p[:, 0] * 100 + busto.MEIO, p[:, 1] * 100 + busto.FUNDO0, busto.QUEIXO - p[:, 2] * 100], 1)
    if manga:
        pulso = np.array([cafe.PUNHO[:3]], float)
        q = roda_em(q, pulso[0], 0.3 * vira) + roda_em(pulso, cafe.LABIO, vira) - pulso
    else:
        q = roda_em(q, cafe.LABIO, vira)
    q = q + anda
    if manga:                           # nunca passa para a frente da tampa do notebook
        q[:, 1] = np.where(q[:, 2] > busto.TAMPA["topo"] - 4, np.maximum(q[:, 1], busto.TAMPA["prof"] + 14), q[:, 1])
    return np.stack([(q[:, 0] - busto.MEIO) / 100, (q[:, 1] - busto.FUNDO0) / 100, (busto.QUEIXO - q[:, 2]) / 100], 1)


def braco_do_cafe(k):
    """O antebraço refeito do cotovelo, que não sai do lugar, até o punho da caneca."""
    fim = com_a_caneca(np.array([busto.P(*b[:3]) for b in cafe.BARRA[:2]]), k, True)
    rumo = (fim[1] - fim[0]) / np.linalg.norm(fim[1] - fim[0])
    cotovelo = np.array([busto.P(busto.MEIO - x, f, y) for x, f, y, _ in busto.ANTEBRACO[:4]])
    antes = fim[0] - rumo * 0.9
    meio = cotovelo[-1] * 0.5 + antes * 0.5 + np.array([-0.10, 0.05, -0.12])
    raio = [0.04, 0.36, 0.62, 0.80, 0.84, 0.80, 0.70, 0.62]
    pontas = [fim[0], fim[0] + rumo * 0.12]
    if bpy.context.scene.get("braco_nu"):       # sem manga, é o braço que entra no pulso da mão
        raio = [0.04, 0.32, 0.52, 0.66, 0.66, 0.56, 0.42, 0.31]
        pontas = [fim[0], com_a_caneca(np.array([busto.P(*cafe.PUNHO[:3])]), k)[0]]
    c = busto.linha(np.vstack([cotovelo, meio, antes, *pontas]), 70)
    s = np.linspace(0, 1, 70)
    raio = np.interp(s, [0, 0.02, 0.05, 0.12, 0.3, 0.6, 0.85, 1], raio)
    v = busto.tubo(c, raio, raio, (0, 0, 1), 72, quad=2.7)[0]
    embaixo = v[:, 2] < (busto.QUEIXO - busto.TAMPA["topo"] + 4) / 100
    v[embaixo, 1] = np.maximum(v[embaixo, 1], (busto.TAMPA["prof"] + 14 - busto.FUNDO0) / 100)
    return v


def toma_cafe(p, k, peca, fase):
    larga = caneca_em(k)[2]
    if peca.startswith(("caneca_", "mao_", "unha_", "sueter_punho", "sueter_avesso")):
        return com_a_caneca(p, k, peca.startswith("sueter")) + respira(np.array([[0.0, -2.0, 0.0]]), fase)
    solto = p + respira(p, fase) + digita(p, k, peca) * (1 - larga)
    if peca.startswith("sueter_antebraco"):
        novo = braco_do_cafe(k)
        return solto * (1 - larga) + (novo + respira(novo, fase)) * larga
    if peca.startswith("sueter_dobra") and larga > 0:       # as dobras do cotovelo não valem no braço erguido
        solto[:, 1] += 6
    return solto


# ---------------------------------------------------------------- toc-toc
def punho_em(k):
    """Onde está o pulso (quanto andou, em pixels: x, profundidade e y), o giro da mão em graus (positivo tomba para a
    tela) e o tamanho: a câmera não tem perspectiva, então chegar perto da tela é crescer."""
    a, b = toctoc.BATIDAS
    tempos = [0, 1, 2, 3, 4, 5, 6, a - 1, a, a + 1, b - 1, b, b + 1, b + 3, b + 5, b + 7, b + 8, b + 9, b + 10, b + 11, b + 12, b + 13]
    x = [-30, -30, -26, -18, -8, -2, 2, 3, 0, 2, 3, 0, 1, 2, 2, 0, -4, -10, -18, -26, -30, -30]
    prof = [60, 60, 60, 60, 60, 62, 66, 60, 0, 28, 48, 0, 20, 40, 44, 48, 54, 60, 60, 60, 60, 60]
    y = [640, 640, 500, 300, 120, 14, -18, -14, 10, -2, -10, 12, 2, -4, -5, -8, 10, 90, 240, 430, 590, 640]
    vira = [-10, -10, -10, -12, -16, -22, -28, -26, 12, -8, -22, 14, -4, -10, -10, -12, -14, -14, -12, -10, -10, -10]
    cresce = [0.95, 0.95, 0.95, 0.95, 0.95, 0.95, 0.94, 0.96, 1.22, 1.08, 0.98, 1.25, 1.10, 1.03, 1.02, 1.0, 0.98, 0.95, 0.95, 0.95, 0.95, 0.95]
    v = [np.interp(k, tempos, q) for q in (x, prof, y, vira, cresce)]
    return np.array(v[:3]), np.radians(v[3]), float(v[4])


def bate(p, k, peca, fase):
    """Mão e punho da manga andam com o pulso; o antebraço liga o cotovelo a eles. Tudo entra e sai por baixo da foto."""
    ar = respira(np.array([[-3.1, -2.0, 0.0]]), fase)
    q = np.stack([p[:, 0] * 100 + busto.MEIO, p[:, 1] * 100 + busto.FUNDO0, busto.QUEIXO - p[:, 2] * 100], 1)
    if peca.startswith("batida"):
        idade = min((k - b for b in toctoc.BATIDAS if k >= b), default=9)
        if idade > 2:                   # fora da foto
            return p + [0, 0, -30]
        r = q - toctoc.CENTRO
        longe = np.hypot(r[:, 0], r[:, 2]).mean()
        rumo = np.array([r[:, 0].mean(), 0, r[:, 2].mean()]) / longe
        # Os riscos nascem gordos, saem voando e afinam.
        ao_longo = (r @ rumo)[:, None] * rumo
        q = toctoc.CENTRO + ao_longo + (r - ao_longo) * [1.25, 1.0, 0.55][idade] + rumo * [4, 20, 32][idade]
    else:
        anda, vira, cresce = punho_em(k)
        manga = peca.startswith("sueter")
        if manga:                       # a manga acompanha, mas quase não vira nem cresce
            vira, cresce = 0.3 * vira, 1 + 0.45 * (cresce - 1)
        r = (q - toctoc.PULSO) * cresce
        r = np.stack([r[:, 0], r[:, 1] * np.cos(vira) + r[:, 2] * np.sin(vira), r[:, 2] * np.cos(vira) - r[:, 1] * np.sin(vira)], 1)
        novo = toctoc.PULSO + r + anda
        if peca.startswith("sueter_antebraco"):
            s = np.repeat(np.linspace(0, 1, len(p) // 72), 72)[:, None]
            novo = (q + [0, 40, max(anda[2], 0)]) * (1 - s) + novo * s
        q = novo
    return np.stack([(q[:, 0] - busto.MEIO) / 100, (q[:, 1] - busto.FUNDO0) / 100, (busto.QUEIXO - q[:, 2]) / 100], 1) + ar


def em_pixels(p):
    return np.stack([p[:, 0] * 100 + busto.MEIO, p[:, 1] * 100 + busto.FUNDO0, busto.QUEIXO - p[:, 2] * 100], 1)


def em_metros(q):
    return np.stack([(q[:, 0] - busto.MEIO) / 100, (q[:, 1] - busto.FUNDO0) / 100, (busto.QUEIXO - q[:, 2]) / 100], 1)


def gesto(nome, k, p, peca, mapa):
    """Os do Claudenei (gestos_nei.py): os braços dobram, e a cabeça inclina inteira, com o pescoço acompanhando."""
    fase = k / 48
    if peca.startswith("z_"):
        return em_metros(gestos.zes(k, em_pixels(p), int(peca[2]))) if nome == "dormindo" else p * 0 - 50
    forca = 1 + 0.5 * gestos.quanto(nome, k) * (nome in ("adormecer", "dormindo"))
    ar = respira(p, fase, forca=forca)
    lado = 1 if peca.startswith(("mao_e", "unha_e")) or peca.startswith("sueter_") and peca.endswith("_d") else -1
    if peca.startswith(("mao_", "unha_", "sueter_manga", "sueter_antebraco", "sueter_punho", "sueter_avesso")) and lado in gestos.POSES.get(nome, ()):
        ombro = np.array([[3.0 * lado, 0.6, (busto.QUEIXO - 640) / 100]])
        return em_metros(gestos.mexe_braco(nome, k, em_pixels(p), peca, lado)) + respira(ombro, fase, forca=forca)
    novo = p
    if peca.startswith("cabelo_"):
        dorme, capuz = nome in ("adormecer", "dormindo"), "capuz" in bpy.context.scene
        q = em_pixels(p)
        atras = gestos.assenta_cabelo(q, gestos.quanto(nome, k), capuz) / 100 if dorme else 0
        novo = (em_metros(gestos.aperta_cabelo(q, gestos.capuz_em(nome, k))) if dorme and capuz else p + balanca(p, fase, mapa)) + atras
    if peca.startswith("sueter_capuz"):
        g = gestos.capuz_em(nome, k)
        base = np.array([0, 0.9, (busto.QUEIXO - 640) / 100])
        novo = base + (novo - base) * [0.55 + 0.45 * g, 0.4 + 0.6 * g, 0.12 + 0.88 * g]
    elif peca.startswith("sueter_gola") and "capuz" in bpy.context.scene and nome in ("adormecer", "dormindo"):
        # Com o capuz na cabeça, sobra menos pano no ombro.
        novo = p * np.stack([1 - 0.34 * gestos.capuz_em(nome, k) * macio((np.abs(p[:, 0]) * 100 - 110) / 130), *np.ones((2, len(p)))], 1)
    _, cabeca = altura(p)
    if peca.startswith("sueter_") and not peca.startswith("sueter_capuz"):      # a roupa cede perto do pescoço; os ombros ficam
        cabeca = cabeca * (1 - macio((np.abs(p[:, 0]) * 100 - 150) / 130))
    graus, direita, baixo = gestos.gira_cabeca(nome, k)
    a, x, z = np.radians(graus) * cabeca, novo[:, 0] - (gestos.EIXO[0] - busto.MEIO) / 100, novo[:, 2] - (busto.QUEIXO - gestos.EIXO[1]) / 100
    d = np.zeros_like(p)
    d[:, 0] = x * np.cos(a) + z * np.sin(a) - x + direita / 100 * cabeca
    d[:, 2] = z * np.cos(a) - x * np.sin(a) - z - baixo / 100 * cabeca
    return novo + d + ar


def move(nome, k, p, peca, mapa):
    """Onde cada ponto de uma peça está no quadro k."""
    if nome in gestos.QUADROS:
        return gesto(nome, k, p, peca, mapa)
    if nome == "celular" and peca.startswith(("mao_", "unha_", "celular_", "sueter_punho", "sueter_avesso", "sueter_antebraco")):
        return mexe_celular(p, k, peca)
    fase, cabelo = k / (24 if nome == "tonta" else 48), peca.startswith("cabelo_")
    if nome == "cafe" and (peca.startswith(("caneca_", "mao_", "unha_", "sueter_punho", "sueter_avesso"))
                           or peca.startswith(("sueter_manga", "sueter_antebraco", "sueter_dobra")) and np.mean(p[:, 0]) < 0):
        return toma_cafe(p, k, peca, fase)
    if nome == "toctoc" and peca.startswith(("mao_", "batida_", "sueter_punho", "sueter_avesso", "sueter_antebraco")):
        return bate(p, k, peca, fase)
    if nome == "tonta":
        return p + (balanca(p, fase, mapa, 1.5) if cabelo else 0) + respira(p, fase, forca=0.4) + roda(p, fase)
    d = respira(p, fase, 1.3 * bocejando(k) if nome == "bocejar" else 0)
    if nome in ("digitar", "esforco", "cafe") and peca.startswith(("sueter_manga", "sueter_antebraco", "sueter_dobra")):
        d = d + digita(p, k, peca)
    if nome == "esforco":
        d = d + tensa(p, k)
    if cabelo:
        d = d + balanca(p, fase, mapa)
        if nome == "soprar":
            d = d + sopra(p, k)
    elif nome == "bocejar" and peca.startswith(("cabeca", "linha_")):
        d = d + abre_queixo(p, k)
    return p + d


def caras_da(nome):
    """Que cara aparece em cada quadro. Na parada, e onde está None, quem escolhe é o app: no celular, sorrir ou não."""
    def tempos(*partes):
        return [c for c, n in partes for _ in range(n)]
    return dict(
        soprar=tempos(("neutral", 5), ("neutral_meio", 1), ("olha_cima", 6), ("enche", 4), ("sopra", 11), ("olha_cima", 9), ("neutral_meio", 1), ("neutral_fechado", 1), ("neutral_meio", 1), ("neutral", 9)),
        bocejar=tempos(("neutral", 3), ("neutral_meio", 2), ("bocejo_1", 2), ("bocejo_2", 3), ("bocejo_3", 16), ("bocejo_2", 3), ("bocejo_1", 2), ("bocejo_fim", 7), ("neutral_fechado", 2), ("neutral_meio", 1), ("neutral", 7)),
        celular=tempos(("neutral", 3), ("neutral_meio", 1), ("neutral_fechado", 1), ("celular_meio", 1), ("celular", 18),
                       # daqui até o quadro 71 repete
                       ("celular_e", 5), ("celular", 4), ("celular_d", 4), ("celular", 2), ("celular_meio", 1), ("celular_fechado", 1), ("celular_meio", 1), ("celular_e", 5),
                       ("celular", 3), (None, 12), ("celular_d", 4), ("celular", 6),
                       ("celular", 8), ("celular_meio", 1), ("neutral_fechado", 1), ("neutral_meio", 1), ("neutral", 13)),
        tonta=[f"tonta_{k // 2 % 6}" for k in range(QUADROS["tonta"])]).get(nome)


def cabeca_em(nome, k):
    """Quanto a cabeça andou, para o app levar a cara junto: para a direita e para cima, em pixels do desenho.
    Onde ela também inclina, o giro vai à parte, e este é o passo do ponto em volta do qual ela gira."""
    p = np.array([[0.0, 0.0, (busto.QUEIXO - gestos.EIXO[1]) / 100 if nome in gestos.QUADROS else 2.0]])
    d = move(nome, k, p, "cabeca", None)[0] - p[0]
    return d[0] * 100, d[2] * 100


def cor_do_rosto(rgb):
    im = bpy.data.images.new("liso", 4, 4)
    im.colorspace_settings.name = "sRGB"
    im.pixels[:] = ([c / 255 for c in rgb] + [1.0]) * 16
    return im


def main():
    saida, *resto = sys.argv[sys.argv.index("--") + 1:]
    parte, partes = map(int, resto[0].split("/")) if resto else (0, 1)
    nome = resto[1] if len(resto) > 1 else "parada"
    variante = resto[2] if len(resto) > 2 else None
    if variante:
        import figurino
        figurino.preparar(variante)
    quadros = QUADROS[nome]
    os.makedirs(saida, exist_ok=True)
    c = bpy.context.scene
    r = c.render
    r.resolution_x, r.resolution_y = LARGURA, LARGURA
    r.image_settings.compression = 15
    no = next(n for n in bpy.data.materials["rosto"].node_tree.nodes if n.type == "TEX_IMAGE")
    cortes = c["cortes"].split(",") if "cortes" in c else []
    donos = [o for o in bpy.data.objects if "corte" in o]
    pele, preto = cor_do_rosto(busto.COR["pele"]), cor_do_rosto((0, 0, 0))

    malhas = []
    for o in bpy.data.objects:
        if o.type == "MESH" and not o.name.startswith("notebook"):     # a tampa não respira
            assert o.matrix_world.is_identity, o.name
            v = np.empty(len(o.data.vertices) * 3, np.float32)
            o.data.vertices.foreach_get("co", v)
            malhas.append((o.data, v.reshape(-1, 3).astype(float), o.name))
    mapa = mapa_do_sueter()

    escala = LARGURA / 1024
    rosto = gestos.ROSTO.get(nome, ROSTO)
    x0, y0, x1, y1 = (math.floor(rosto[0] * escala), math.floor(rosto[1] * escala),
                      math.ceil(rosto[2] * escala), math.ceil(rosto[3] * escala))

    def foto(arquivo, recorte):
        r.use_border = r.use_crop_to_border = True
        a = recorte or (0, 0, LARGURA, ALTURA)
        r.border_min_x, r.border_max_x = a[0] / LARGURA, a[2] / LARGURA
        r.border_min_y, r.border_max_y = 1 - a[3] / LARGURA, 1 - a[1] / LARGURA
        busto.fotografa(c.camera, 0, os.path.join(os.path.abspath(saida), arquivo))

    for k in range(parte, quadros, partes):
        for malha, v, peca in malhas:
            malha.vertices.foreach_set("co", move(nome, k, v, peca, mapa).astype(np.float32).ravel())
            malha.update()
        for corte in cortes or [""]:
            for o in donos:
                o.hide_render = o["corte"] != corte
            no.image = pele
            foto(os.path.join(corte, f"liso_{k:02}.png"), None)
            no.image = preto
            foto(os.path.join(corte, f"tapado_{k:02}.png"), (x0, y0, x1, y1))

    if parte == 0:
        anda, sobe = np.array([cabeca_em(nome, k) for k in range(quadros)]).T * escala
        caras, giro = caras_da(nome) or gestos.caras(nome), {}
        if nome in gestos.QUADROS:
            giro = dict(gira=[round(math.radians(gestos.gira_cabeca(nome, k)[0]), 5) for k in range(quadros)], eixo=[round(v * escala, 3) for v in gestos.EIXO])
        assert caras is None or len(caras) == quadros
        with open(os.path.join(saida, "sequencia.json"), "w") as f:
            json.dump(dict(largura=LARGURA, altura=ALTURA, por_segundo=POR_SEGUNDO, rosto=[x0, y0, x1, y1],
                           sobe=[round(v, 3) for v in sobe.tolist()], anda=[round(v, 3) for v in anda.tolist()], caras=caras, **giro), f)


if __name__ == "__main__":
    main()
