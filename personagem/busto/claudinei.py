"""Monta o busto 3D do Claudinei com as ferramentas do busto da Claudenete (montar_busto.py).

O que é dele: o rosto de mandíbula larga, o pescoço, os ombros, as roupas e os cortes. Câmera, luz, traço, mãos, celular,
notebook e caneca são os mesmos, com os mesmos nomes de peça: por isso o animar.py serve aos dois sem saber quem é quem.
Cada arquivo tem uma roupa numa pose e todos os cortes dentro; o animar.py fotografa um de cada vez.

Uso: blender -b --factory-startup -P claudinei.py -- <pasta com rosto.png, cabelo.png e a roupa.png> <roupa> [pose] [foto]
"""
import math
import os
import sys
import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cafe
import casca
import celular
import cortes_nei as cortes
import montar_busto as b
import roupas_nei as roupas
import sueter
import toctoc
from casca import suave
from montar_busto import MEIO, P

POSES = ("notebook", "celular", "cafe", "toctoc")


def corpo():
    """Troca as medidas dela pelas dele, antes de montar."""
    b.CABECA[:, 1] = [0, 38, 72, 105, 124, 131, 131, 128.5, 126, 123.5, 118.5, 114, 107, 94, 72, 52, 36, 20, 0]
    b.TRES_QUARTOS[:, 1] -= np.interp(b.TRES_QUARTOS[:, 0], [215, 350, 400, 440, 484], [2, 5, 13, 20, 16])
    b.PESCOCO[:, 1] = [76, 88, 93, 97, 106, 126, 160]
    # De frente o relevo do nariz só serviria para jogar sombra na bochecha: quem desenha o nariz é a pintura.
    b.PERFIL[:, 1] += (suave(b.CABECA[:, 0], b.CABECA[:, 2], b.PERFIL[:, 0]) - b.PERFIL[:, 1]) * 0.6
    sueter.TRONCO, sueter.MANGA = roupas.TRONCO, roupas.MANGA


def tubo_de(nome, caminho, mat, lado=1, cima=(0, -1, 0), n=70, contorno=3.4, quad=2.15):
    """Braço nu: um tubo só, de 72 colunas como as mangas, para o animar.py mexer nele igual."""
    c = b.linha(caminho, n)
    centro = np.array([P(MEIO + lado * x, p, y) for x, p, y, *_ in c])
    v, f = b.tubo(centro, c[:, 3] / 100, c[:, -1] / 100, cima, 72, quad=quad)
    return b.objeto(nome, v, f, [mat], contorno=contorno)


def faz_tronco(mat, roupa):
    ys, col = np.r_[np.linspace(roupas.TRONCO[0, 0], 620, 50), np.linspace(624, 1060, 84)], 160
    a = np.linspace(0, 2 * np.pi, col, endpoint=False) + np.pi / col
    v, xs, yy = [], [], []
    desce, some = roupas.DECOTE[roupa]
    for y in ys:
        dx, prof = sueter.tronco(y, a)
        # Na frente o decote desce; quanto mais embaixo, menos.
        cai = desce * np.clip(-np.sin(a), 0, 1) ** 1.6 * max(0, 1 - (y - ys[0]) / some) ** 1.5
        xs.append(MEIO + dx)
        yy.append(y + cai)
        v += [P(MEIO + x, p, q) for x, p, q in zip(dx, prof, yy[-1])]
    xs, yy = np.array(xs), np.array(yy)
    return b.veste("sueter_tronco", v, len(ys), col, True, lambda ls, c: sueter.tex_tronco(xs[ls, c % col], yy[ls, c % col], np.mean(np.sin(a)[c % col]) > 0), mat, 3.4)


def faz_mangas(mat, pele, curta, dobrada):
    """As mangas de cima. Curta, acaba numa barra e o braço sai de dentro. Dobrada, fecha redonda no cotovelo."""
    topo, cm = roupas.MANGA[0, 0], 97
    fim = roupas.BARRA_CURTA if curta else 1060
    ym = np.r_[topo, topo + 1, topo + 3, np.linspace(topo + 6, fim, 90)]
    gr = np.linspace(-90, 270, cm)
    s, c = [np.sign(k) * np.abs(k) ** (2 / sueter.N_MANGA) for k in (np.sin(np.radians(gr)), np.cos(np.radians(gr)))]
    partes = []
    for lado in (1, -1):
        k_ = "de"[lado < 0]

        def anel(y, menos=0.0):
            dentro, fora, f, t = sueter.manga(min(y, 850) if dobrada else y)
            dentro, fora, f, t = dentro + menos, fora - menos, f + menos, t - menos
            if dobrada and y > 850:
                k = (y - 850) / 210
                aperta, y = math.sqrt(max(0.0004, 1 - k * k)), 850 + 75 * k
                mx, mp = (dentro + fora) / 2 + 20 * k, (f + t) / 2
                dentro, fora, f, t = mx - (fora - dentro) / 2 * aperta, mx + (fora - dentro) / 2 * aperta, mp - (t - f) / 2 * aperta, mp + (t - f) / 2 * aperta
            # A barra da manga curta cai para fora, como pano pendurado no braço.
            cai = 16 * np.clip((y - 700) / (roupas.BARRA_CURTA - 700), 0, 1) ** 2 if curta and not menos else 0
            return [P(MEIO + lado * ((dentro + fora) / 2 + (fora - dentro) / 2 * p), (f + t) / 2 - (t - f) / 2 * q, y - cai * p) for p, q in zip(s, c)]
        v = [p for y in ym for p in anel(y)]
        partes.append(b.veste("sueter_manga_" + k_, v, len(ym), cm, False, lambda ls, k: sueter.tex_manga(gr[k], ym[ls]), mat, 3.4))
        if curta:
            ys = np.linspace(690, 1060, 90)
            v = [p for y in ys for p in anel(y, float(np.interp(y, [690, 800, 1060], [14, 15, 26])))]
            b.objeto("sueter_manga_braco_" + k_, v, b.grade(len(ys), cm), [pele], contorno=3.4)
    return partes


def faz_costura(apoio):
    """A costura do ombro até a axila, que o contorno não desenha."""
    for lado in (-1, 1):
        q = b.linha([(MEIO + lado * x, y) for x, y in ((246, 574), (262, 612), (270, 660), (268, 706), (276, 752))], 60)
        fundos = np.array([apoio.fundo(x, y, 1) or 560 for x, y in q])
        for _ in range(6):
            fundos[1:-1] = (fundos[:-2] + 2 * fundos[1:-1] + fundos[2:]) / 4
        r = np.interp(np.linspace(0, 1, 60), [0, 0.15, 0.7, 1], [0.004, 0.011, 0.014, 0.008])
        v, f = b.tubo([P(x, d - 3, y) for (x, y), d in zip(q, fundos)], r, r, (0, 1, 0.01), 6)
        b.objeto(f"sueter_costura_{lado}", v, f, [bpy.data.materials["tinta"]])


def faz_pomo(pescoco):
    """O pomo de adão: um traço curto com uma sombrinha."""
    apoio = b.Apoio([pescoco])
    for nome, pontos, raio in (("pomo", [(512, 520), (516, 528), (524, 530)], 0.011), ("tendao", [(470, 536), (480, 556), (492, 572)], 0.009), ("tendao2", [(568, 536), (558, 556), (546, 572)], 0.009)):
        q = b.linha(pontos, 24)
        r = raio * np.sin(np.pi * np.linspace(0.05, 0.95, 24))
        v, f = b.tubo([P(x, apoio.fundo(x, y, 1) - 1.5, y) for x, y in q], r, r, (0, 1, 0.01), 6)
        b.objeto("linha_" + nome, v, f, [bpy.data.materials["pescoco_traco"]])


def faz_gola_redonda(mat):
    """Ribana da camiseta: um aro achatado em volta do pescoço."""
    volta = 150
    t = np.linspace(0, 2 * np.pi, volta, endpoint=False)
    def aro(r, alto):
        frente = np.clip(np.cos(t), 0, 1)
        return np.stack([(112 + r) * np.sin(t), 536 - (98 + r * 0.8) * np.cos(t), 522 + alto + 48 * frente ** 1.6], 1)
    aneis = [aro(-10, 10), aro(-11, 1), aro(-7, -5), aro(2, -3), aro(9, 6), aro(13, 17), aro(10, 24)]
    v, f = b.tubo([P(MEIO + x, p - 2.5 * math.cos(k), y) for (x, p, y), k in zip(aneis[-1], t)], 0.011, 0.011, (0, 0, 1), 6, True)
    b.objeto("sueter_gola_risco", v, f, [bpy.data.materials["tinta"]])
    v = [P(MEIO + x, p, y) for x, p, y in np.concatenate(aneis)]
    return b.veste("sueter_gola", v, len(aneis), volta, True, lambda ls, k: sueter.tex_gola(k / volta, ls / (len(aneis) - 1)), mat, 3.2)


def chapa(nome, contorno, apoio, mat, alto=4.0, grosso=4.0, traco=3.0, n=26):
    """Pedaço de pano desenhado de frente e deitado sobre a roupa: gola, bolso. Estufa um pouco no meio."""
    p = b.linha(list(contorno) + [contorno[0]], 120)[:-1]
    meio = p.mean(0)
    def fundo(x, y):
        for k in np.linspace(1, 0.5, 8):
            d = apoio.fundo(*(meio + (np.array([x, y]) - meio) * k), 1)
            if d is not None:
                return d
        return 450.0
    v = []
    for r in np.linspace(1, 0.02, n):
        for x, y in meio + (p - meio) * r:
            v.append(P(x, fundo(x, y) - alto - grosso * (1 - r ** 4), y))
    o = b.objeto(nome, v, b.grade(n, len(p), True), [mat], contorno=traco)
    uv = o.data.uv_layers.new(name="sueter")
    for laco in o.data.loops:
        q = o.data.vertices[laco.vertex_index].co
        a, c = sueter.tex_tronco(q.x * 100 + MEIO, b.QUEIXO - q.z * 100)
        uv.data[laco.index].uv = (a / sueter.LARG, 1 - c / sueter.ALT)
    return o


def liso(n):
    """Um canto da textura sem desenho: o meio das costas."""
    x, y = sueter.tex_tronco(np.full(n, 519.0), np.full(n, 640.0), True)
    return x, y


def faz_colarinho(mat, apoio):
    """Camisa social: o pé da gola em volta do pescoço e as duas pontas, abertas no botão de cima."""
    volta, t = 120, np.linspace(0, 2 * np.pi, 120, endpoint=False)
    frente = np.clip(np.cos(t), 0, 1)
    aneis = []
    for r, alto in ((-6, 30), (-8, 4), (-3, -8), (6, -4), (14, 12), (18, 34)):
        aneis.append(np.stack([(106 + r) * np.sin(t), 536 - (90 + r * 0.6) * np.cos(t), 508 + alto + 78 * frente ** 1.5], 1))
    v = [P(MEIO + x, p, y) for x, p, y in np.concatenate(aneis)]
    partes = [b.veste("sueter_gola", v, len(aneis), volta, True, lambda ls, k: liso(len(ls)), mat, 3.2)]
    for lado in (-1, 1):
        # Da nuca até a ponta: a dobra de cima, e a beira de baixo solta.
        cima = b.linha([(112, 500, 512), (100, 455, 536), (66, 424, 568), (26, 404, 592), (7, 398, 606)], 40)
        baixo = b.linha([(150, 500, 530), (150, 440, 566), (136, 396, 610), (108, 372, 654), (88, 364, 676)], 40)
        v = []
        for i in range(40):
            for k, w in enumerate(np.linspace(0, 1, 12)):
                x, p, y = cima[i] * (1 - w) + baixo[i] * w
                v.append(P(MEIO + lado * x, p - 7 * math.sin(math.pi * w) - 5, y))
        o = b.objeto(f"sueter_gola_ponta_{lado}", v, b.grade(40, 12), [mat], contorno=3.2)
        uv, (px, py) = o.data.uv_layers.new(name="sueter"), liso(1)
        for laco in uv.data:
            laco.uv = (px[0] / sueter.LARG, 1 - py[0] / sueter.ALT)
        s = o.modifiers.new("pano", "SOLIDIFY")
        s.thickness, s.offset = 0.05, 0
        o.modifiers.move(1, 0)
        partes.append(o)
    return partes


def faz_botoes(apoio):
    osso, tinta = b.chapado("botao", (236, 228, 212)), bpy.data.materials["tinta"]
    for i, y in enumerate(roupas.BOTOES):
        d = apoio.fundo(MEIO, y, 1)
        a = np.linspace(0, 2 * np.pi, 28, endpoint=False)
        aro = [P(MEIO + 6.5 * math.cos(k), d - 3, y + 6.5 * math.sin(k)) for k in a]
        b.objeto(f"sueter_botao_{i}", aro, [tuple(range(28))], [osso])
        v, f = b.tubo(aro, 0.012, 0.012, (0, 1, 0.01), 6, True)
        b.objeto(f"sueter_botao_{i}_linha", v, f, [tinta])
        for s in (-2, 2):
            furo = [P(MEIO + s + 1.1 * math.cos(k), d - 3.4, y + 1.1 * math.sin(k)) for k in a]
            b.objeto(f"sueter_botao_{i}_furo{s}", furo, [tuple(range(28))], [tinta])


def faz_capuz(mat, apoio):
    """Capuz arriado: um rolo grosso de pano que abraça o pescoço e cruza na frente."""
    volta, atr = 180, 44
    guarda = sueter.GOLA
    sueter.GOLA = roupas.CAPUZ
    g = sueter.gola(volta, atr).transpose(1, 0, 2)
    sueter.GOLA = guarda
    v = [P(MEIO + x, p, y) for x, p, y in g.reshape(-1, 3)]
    capuz = b.veste("sueter_gola", v, atr, volta, True, lambda ls, k: sueter.tex_gola(k / volta, ls / (atr - 1)), mat, 3.4)
    tudo = b.Apoio([capuz, *[bpy.data.objects[n] for n in ("sueter_tronco",)]])
    cru, tinta = b.chapado("cordao", (238, 224, 196)), bpy.data.materials["tinta"]
    for lado in (-1, 1):
        q = b.linha([(MEIO + lado * x, y) for x, y in ((48, 652), (52, 690), (49, 736), (53, 776 + 10 * lado))], 40)
        fundos = np.array([tudo.fundo(x, y, 1) for x, y in q])
        for _ in range(5):
            fundos[1:-1] = np.minimum(fundos[1:-1], (fundos[:-2] + 2 * fundos[1:-1] + fundos[2:]) / 4)
        c = [P(x, d - 9, y) for (x, y), d in zip(q, fundos)]
        v, f = b.tubo(c, 0.042, 0.042, (0, 1, 0.01), 12)
        b.objeto(f"sueter_cordao_{lado}", v, f, [cru], contorno=2.6)
        v, f = b.tubo(c[-7:], 0.056, 0.056, (0, 1, 0.01), 12)
        b.objeto(f"sueter_cordao_ponta_{lado}", v, f, [b.chapado("ponteira", (92, 84, 80))], contorno=2.6)
        x, y = MEIO + lado * 48, 650
        a = np.linspace(0, 2 * np.pi, 24, endpoint=False)
        v, f = b.tubo([P(x + 8 * math.cos(k), tudo.fundo(x, y, 1) - 4, y + 8 * math.sin(k)) for k in a], 0.025, 0.025, (0, 1, 0.01), 8, True)
        b.objeto(f"sueter_ilhos_{lado}", v, f, [tinta])
    return [capuz]


def nu(caminho, punho, pulso):
    """Os caminhos da manga, na grossura de um braço, até entrar no pulso da mão."""
    c = np.vstack([caminho[:-1], punho[1:]]).astype(float)
    s = np.linspace(0, 1, len(c))
    c[:, 3:] *= np.interp(s, [0, 0.5, 1], [0.78, 0.68, 0.5])[:, None]
    c[-1, 3:] = pulso
    return c


def main():
    saida, roupa, *resto = sys.argv[sys.argv.index("--") + 1:]
    saida = os.path.abspath(saida)
    pose = next((r for r in resto if r in POSES), "")
    notebook = pose in ("notebook", "cafe")
    curta = roupa == "camiseta"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    b.COR.update(aro=(70, 62, 66))
    tinta0 = b.chapado("contorno", b.COR["traco"], some_atras=True)
    tinta = b.chapado("tinta", b.COR["traco"])
    pele, pele_luz, pele_s = b.chapado("pele", b.COR["pele"]), b.desenho("pele_luz", b.COR["pele"], b.COR["pele_s"]), b.chapado("pele_sombra", b.COR["pele_s"])
    corpo()
    b.faz_cabeca(b.textura("rosto", os.path.join(saida, "rosto.png")), pele)
    b.chapado("pescoco_traco", (196, 138, 130))
    faz_pomo(b.faz_pescoco(pele_luz))
    b.faz_linha_mandibula(tinta)
    for lado in (-1, 1):
        for v in b.faz_orelha(lado, pele, pele_s, tinta).data.vertices:
            v.co.x += lado * 0.06
    pano = os.path.join(saida, roupa + ".png")
    mat = b.material_sueter(pano)
    b.chapado("sueter_avesso", b.COR["sueter_s"])
    tronco = faz_tronco(mat, roupa)
    mangas = faz_mangas(mat, pele_luz, curta, notebook)
    apoio = b.Apoio([tronco, *mangas])
    faz_costura(apoio)
    if roupa == "camiseta":
        gola = [faz_gola_redonda(mat)]
    elif roupa == "social":
        gola = faz_colarinho(mat, apoio)
        faz_botoes(apoio)
    else:
        gola = faz_capuz(mat, apoio)
    apoio = b.Apoio([tronco, *mangas, *gola])

    if notebook:
        for lado in (1, -1):
            if curta:
                c = b.ANTEBRACO.astype(float)
                c[:, 3] *= 0.80
                tubo_de("sueter_antebraco_" + "de"[lado < 0], c, pele_luz, lado, (0, 0, 1), 70, quad=2.4)
            else:
                b.faz_antebraco(lado, b.material_sueter(pano, "antebraco_" + "ed"[lado < 0]))
        b.faz_notebook()
    unha = b.chapado("unha", b.COR["unha"])
    if pose == "celular":
        for lado in (1, -1):
            if curta:
                tubo_de("sueter_antebraco_" + "de"[lado < 0], nu(celular.ANTEBRACO, celular.BARRA, (34, 30)), pele_luz, lado)
            else:
                b.faz_manga_erguida(lado, mat, celular.ANTEBRACO, celular.BARRA)
        for lado in "de":
            b.faz_mao(lado, pele_luz, tinta, unha, celular.mao(lado), celular.UNHAS[lado])
        b.faz_celular(tinta)
    if pose == "cafe":
        b.faz_mao("d", pele_luz, tinta, unha, celular.campo_da_mao(cafe.PUNHO, cafe.dedos()), cafe.unhas())
        if not curta:
            b.faz_punho("e", cafe.BARRA, mat, (0, 0, 1), (29, 28, 27))
        b.faz_caneca()
    if pose == "toctoc":
        b.faz_mao("d", pele_luz, tinta, None, celular.campo_da_mao(toctoc.PUNHO, toctoc.DEDOS), [])
        if curta:
            tubo_de("sueter_antebraco_e", nu(toctoc.ANTEBRACO, toctoc.BARRA, (33, 31)), pele_luz, -1)
        else:
            b.faz_manga_erguida(-1, mat, toctoc.ANTEBRACO, toctoc.BARRA)
        b.faz_batida(tinta)
    cortes.faz(b.material_cabelo(os.path.join(saida, "cabelo.png")), apoio)
    for o in bpy.data.objects:
        if o.name.startswith(("linha", "pescoco", "notebook", "unha", "celular_", "caneca", "batida", "sueter_botao", "sueter_ilhos", "orelha")):
            o.visible_shadow = False
    if pose == "cafe":
        bpy.data.objects["mao_d"].visible_shadow = False
    cena = bpy.context.scene
    cam = b.estudio(1024)
    cena["cortes"] = ",".join(cortes.NOMES)
    cena["braco_nu"] = curta
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(saida, f"nei_{roupa}{pose and '_' + pose}.blend"))
    for corte in cortes.NOMES if "foto" in resto else ():
        cortes.mostra(corte)
        b.fotografa(cam, 0, os.path.join(saida, f"foto_{roupa}{pose and '_' + pose}_{corte}.png"))


if __name__ == "__main__":
    main()
