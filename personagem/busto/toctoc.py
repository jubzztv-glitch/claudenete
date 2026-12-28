"""Forma do punho fechado, da manga erguida e do efeito, na hora em que ela bate na tela por dentro.

Em pixels do desenho, no instante da batida: mão direita dela, à esquerda da foto, com a palma virada para a tela.
Só usa numpy: quem monta no Blender é montar_busto.py, e quem mexe é animar.py.
"""
import numpy as np

PULSO = np.array([206.0, 262.0, 562.0])       # a mão vira e cresce em volta daqui: x, profundidade, y
PUNHO = (206, 262, 556, 30)                   # x, profundidade, y, raio

# Cada dedo dobrado, da junta da mão até a ponta: x, profundidade, y, raio.
DEDOS = dict(
    indicador=[(246, 244, 470, 20), (251, 196, 440, 17), (249, 172, 474, 16), (244, 200, 506, 14)],
    medio=[(219, 242, 462, 20), (220, 192, 431, 17.5), (219, 168, 468, 16.5), (217, 198, 504, 14)],
    anelar=[(191, 242, 465, 19), (189, 194, 437, 17), (189, 171, 472, 16), (190, 200, 506, 14)],
    minimo=[(166, 246, 476, 18), (160, 200, 452, 15.5), (161, 178, 482, 14.5), (165, 204, 509, 13)],
    polegar=[(240, 246, 536, 23), (268, 206, 520, 17), (252, 166, 508, 15), (216, 156, 504, 13.5)])

# Antebraço, do cotovelo até o começo do punho canelado: distância do meio, profundidade, y, meia largura, meia grossura.
ANTEBRACO = np.array([[350, 560, 1012, 4, 4], [350, 556, 1008, 50, 50], [349, 545, 990, 82, 82], [346, 515, 945, 92, 92], [338, 455, 860, 88, 88],
                      [326, 385, 760, 80, 80], [317, 330, 680, 70, 70], [315, 318, 660, 60, 60]])
BARRA = np.array([[316, 326, 674, 56, 54], [315, 318, 660, 66, 62], [314, 294, 618, 67, 62], [313, 268, 572, 58, 54]])

BATIDAS = (8, 11)                             # quadros em que ela encosta na tela: iguais em app/Atuacao.cs e em sons/fazer.py
CENTRO = np.array([208.0, 100.0, 472.0])      # de onde saem os riscos do efeito
RISCOS = [(ang, 1.0 if k % 2 else 0.6) for k, ang in enumerate(range(-206, 27, 29))]     # ângulo em graus (-90 é para cima) e tamanho


def risco(ang, tam, borda=0.0):
    """Um risco do efeito, em volta do zero: pontudo para fora e redondo perto da mão. borda: quanto o contorno passa dele."""
    s = np.linspace(0, 1, 24)
    comprido = 62 * tam
    grosso = 5.5 * np.sqrt(np.clip(1 - (1 - np.minimum(s / 0.25, 1)) ** 2, 0, 1)) * (1 - np.clip((s - 0.25) / 0.75, 0, 1) ** 1.6)
    a, r = np.radians(ang), 112 - borda + (comprido + 3 * borda) * s
    return np.stack([r * np.cos(a), np.zeros(len(s)), r * np.sin(a)], 1), grosso * (1 + borda / 5.5) + 0.02
