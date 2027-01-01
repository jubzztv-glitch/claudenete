"""Medidas do corpo e das roupas do Claudinei, em pixels do desenho, no mesmo formato do sueter.py. Só usa numpy."""
import numpy as np

import sueter

#   y | meia largura (frente) | frente e atrás (lado). Começa na gola e abre no trapézio até o ombro.
TRONCO = np.array([[522, 104, 456, 616], [530, 122, 450, 632], [540, 152, 446, 650], [552, 190, 440, 668], [566, 228, 432, 684], [582, 258, 424, 698], [602, 276, 416, 712],
                   [630, 285, 404, 726], [670, 288, 388, 740], [720, 284, 368, 752], [780, 277, 348, 760], [850, 269, 332, 766], [920, 263, 322, 770], [1000, 259, 316, 772], [1060, 257, 314, 772]])
#   y | distância do meio até a beira de dentro e de fora (frente) | frente e atrás (lado). O topo arredonda no ombro.
MANGA = np.array([[568, 226, 244, 560, 610], [573, 222, 272, 536, 634], [582, 222, 300, 516, 654], [597, 224, 326, 498, 672], [620, 228, 350, 482, 690], [655, 232, 370, 466, 706],
                  [700, 236, 385, 456, 716], [760, 242, 399, 450, 720], [850, 250, 415, 450, 720], [940, 258, 432, 452, 716], [1000, 262, 444, 452, 712], [1060, 264, 450, 452, 708]])
BARRA_CURTA = 812
DECOTE = dict(camiseta=(44, 90), social=(104, 130), moletom=(112, 130))     # quanto a frente desce no meio, e até onde isso some
BOTOES = (700, 776, 852, 928)


def _capuz():
    """A gola dobrada dela, mais larga e caída, igual dos dois lados e cruzada na frente em V."""
    g = {}
    for ang, c in sueter.GOLA.items():
        if ang <= 0 or ang == 180:
            g[ang] = c
    frente = [(0, 466, 668), (0, 446, 640), (0, 428, 622), (0, 392, 630), (0, 362, 650), (0, 344, 680), (0, 344, 706), (0, 380, 706)]
    lado30 = [(85, 490, 650), (94, 478, 606), (104, 462, 574), (134, 424, 576), (170, 398, 604), (192, 378, 648), (192, 376, 684), (168, 404, 680)]
    lado14 = [(44, 476, 660), (48, 458, 626), (54, 440, 600), (68, 406, 604), (90, 376, 626), (104, 356, 664), (108, 354, 696), (92, 388, 692)]
    lado60 = [(112, 530, 640), (124, 520, 590), (138, 510, 552), (186, 490, 545), (242, 478, 562), (282, 474, 600), (282, 482, 634), (258, 502, 630)]
    lado90 = [(112, 575, 640), (127, 572, 590), (144, 570, 546), (210, 585, 528), (278, 598, 534), (320, 606, 572), (310, 610, 604), (284, 614, 604)]
    for ang, c in ((14, lado14), (30, lado30), (60, lado60), (90, lado90)):
        g[ang], g[-ang] = c, [(-x, p, y) for x, p, y in c]
    for ang in (122, 150):
        g[ang] = [(-x, p, y) for x, p, y in sueter.GOLA[-ang]]
    g[0] = frente
    return g


CAPUZ = _capuz()
