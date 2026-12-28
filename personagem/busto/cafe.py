"""Forma da caneca, da mão que a segura e da manga, na pausa para o café.

Em pixels do desenho, na hora do gole, com a caneca em pé e a borda no lábio. A mão é calculada em volta do cilindro:
cada dedo tem o ângulo de cada junta (0 é a frente da caneca, 90 é o lado da palma, à esquerda da foto).
Só usa numpy: quem monta no Blender é montar_busto.py, e quem mexe é animar.py.
"""
import numpy as np

CANECA = dict(x=519, prof=278, topo=424, alto=134, raio=57)
LABIO = np.array([519.0, 335.0, 426.0])       # a caneca vira em volta daqui: x, profundidade, y

# Ângulo, altura a partir da borda e raio de cada junta, da palma até a ponta.
DEDOS = dict(
    indicador=[(84, 50, 19), (52, 37, 13.6), (20, 31, 13), (-9, 29, 11.5)],
    medio=[(86, 71, 19), (52, 62, 13.8), (17, 56, 13), (-17, 54, 12)],
    anelar=[(86, 93, 18), (52, 87, 13.4), (18, 81.5, 12.6), (-13, 79, 11.5)],
    minimo=[(84, 113, 16), (54, 110.5, 12.2), (27, 106, 11.6), (2, 103, 10.5)],
    polegar=[(104, 58, 19), (138, 44, 14), (166, 40, 12), (190, 40, 10)])
PUNHO = (425, 296, 564, 27)                   # x, profundidade, y, raio
UNHAS = [("indicador", 9, 5.8), ("medio", 9.5, 6), ("anelar", 9, 5.8), ("minimo", 7.5, 5.2)]

# Punho canelado, do antebraço até a boca da manga: x, profundidade, y, meia largura, meia grossura.
BARRA = np.array([[330, 366, 690, 66, 54], [352, 346, 660, 69, 54], [383, 320, 618, 70, 50], [408, 300, 584, 64, 44]])


def junta(ang, alto, raio):
    a, r = np.radians(ang), CANECA["raio"] + raio * 0.94
    return (CANECA["x"] - r * np.sin(a), CANECA["prof"] - r * np.cos(a), CANECA["topo"] + alto, raio)


def dedos():
    return {n: [junta(*j) for j in js] for n, js in DEDOS.items()}


def unhas():
    """Centro, direção do dedo em graus, meio comprimento e meia largura, como em celular.UNHAS."""
    saida = []
    for nome, a, b in UNHAS:
        x, _, y, _ = junta(*DEDOS[nome][-1])
        x0, _, y0, _ = junta(*DEDOS[nome][-2])
        saida.append((x + 1.5, y - 0.5, float(np.degrees(np.arctan2(y0 - y, x - x0))), a, b))
    return saida


def perfil():
    """Meia volta da caneca, de baixo para cima e por dentro: raio e altura a partir da borda."""
    r, h = CANECA["raio"], CANECA["alto"]
    return np.array([(0.01, h), (r - 12, h), (r - 5, h - 2), (r - 1, h - 8), (r, h - 18), (r, 60), (r, 30), (r, 4), (r - 1.5, 1), (r - 4, 0), (r - 6.5, 1), (r - 8, 4), (r - 8, 22)])


ASA = [(54, 26), (76, 20), (96, 30), (101, 56), (92, 82), (72, 97), (52, 100)]      # distância do meio e altura
