"""Monta o busto 3D da Claudenete no Blender e tira as fotos.

Todas as medidas estão em pixels dos desenhos aprovados (1024 x 1024):
  x e y vêm da frente (docs/referencias/garota/4_laranja_petroleo.png);
  a profundidade vem do lado (vistas/lado.png), onde o rosto olha para a esquerda.
100 pixels = 1 unidade do Blender. O rosto olha para -Y.

Uso: blender -b --factory-startup -P montar_busto.py -- <pasta com rosto.png, cabelo.png e sueter.png> [vistas] [tamanho] [notebook, celular, cafe ou toctoc]
As fotos saem na mesma pasta.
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
import sueter
import toctoc
from casca import suave

MEIO, FUNDO0, QUEIXO = 519, 520, 493      # origem: linha do meio, eixo da cabeça, ponta do queixo
TEX_X, TEX_Y, TEX_LADO = 369, 200, 300    # igual ao pintar_rosto.py

COR = dict(pele=(254, 238, 220), pele_s=(214, 160, 155), traco=(14, 7, 9), aro=(100, 74, 69), aro_s=(70, 50, 47),
           cabelo=(214, 108, 49), cabelo_s=(150, 66, 34), cabelo_b=(250, 160, 84), cabelo_t=(74, 20, 14), cabelo_d=(128, 52, 30), sueter=(54, 86, 94), sueter_s=(39, 53, 66), sueter_t=(13, 34, 44), cafe=(80, 74, 58), brilho=(255, 255, 255),
           note=(62, 60, 66), note_b=(116, 116, 123),
           cel=(52, 59, 70), cel_b=(76, 87, 98), cel_c=(27, 33, 40), cel_l=(200, 200, 202), unha=(252, 226, 208), batida=(255, 214, 92),
           caneca=(246, 240, 228), caneca_s=(202, 184, 178), faixa=(226, 116, 62), faixa_s=(170, 78, 46), liquido=(84, 48, 34))


def P(x, prof, y):
    return ((x - MEIO) / 100, (prof - FUNDO0) / 100, (QUEIXO - y) / 100)


def linha(pontos, n):
    """n pontos numa curva suave por todos os pontos dados."""
    p = np.array(pontos, float)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
    q = np.linspace(0, s[-1], n)
    return np.stack([suave(s, p[:, k], q) for k in range(p.shape[1])], 1)


# ---------------------------------------------------------------- materiais
def lin(c):
    c = np.array(c[:3], float) / 255
    return (*np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4), 1.0)


def material(nome, monta, some_atras=False):
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    m.use_backface_culling = some_atras
    m.use_backface_culling_shadow = some_atras     # sem isto o contorno tapa a luz
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    saida = n.new("ShaderNodeOutputMaterial")
    l.new(monta(n, l), saida.inputs["Surface"])
    return m


def emite(n, l, cor):
    e = n.new("ShaderNodeEmission")
    if hasattr(cor, "links"):
        l.new(cor, e.inputs["Color"])
    else:
        e.inputs["Color"].default_value = cor
    return e.outputs[0]


def chapado(nome, cor, some_atras=False):
    return material(nome, lambda n, l: emite(n, l, lin(cor)), some_atras)


def desenho(nome, luz, sombra, corte=0.30):
    """Duas cores com corte seco: a luz da cena decide onde fica a sombra."""
    def monta(n, l):
        d, s, r = n.new("ShaderNodeBsdfDiffuse"), n.new("ShaderNodeShaderToRGB"), n.new("ShaderNodeValToRGB")
        d.inputs["Color"].default_value = (1, 1, 1, 1)
        l.new(d.outputs[0], s.inputs[0])
        l.new(s.outputs[0], r.inputs[0])
        e = r.color_ramp.elements
        e[0].position, e[0].color = corte, lin(sombra)
        e[1].position, e[1].color = corte + 0.02, lin(luz)
        return emite(n, l, r.outputs[0])
    return material(nome, monta)


def textura(nome, arquivo):
    def monta(n, l):
        t = n.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(arquivo)
        t.extension = "EXTEND"
        # O rosto não tem sombra própria; só recebe a da franja. Por isso a pele aponta sempre para a luz.
        d, s, r, m = n.new("ShaderNodeBsdfDiffuse"), n.new("ShaderNodeShaderToRGB"), n.new("ShaderNodeValToRGB"), n.new("ShaderNodeMix")
        d.inputs["Color"].default_value = (1, 1, 1, 1)
        v = n.new("ShaderNodeCombineXYZ")
        v.name = "para_a_luz"
        l.new(v.outputs[0], d.inputs["Normal"])
        l.new(d.outputs[0], s.inputs[0])
        l.new(s.outputs[0], r.inputs[0])
        e = r.color_ramp.elements
        e[0].position, e[0].color, e[1].position, e[1].color = 0.45, lin((226, 176, 172)), 0.5, (1, 1, 1, 1)
        m.data_type, m.blend_type = "RGBA", "MULTIPLY"
        m.inputs[0].default_value = 1
        l.new(t.outputs["Color"], m.inputs[6])
        l.new(r.outputs[0], m.inputs[7])
        return emite(n, l, m.outputs[2])
    return material(nome, monta)


# ---------------------------------------------------------------- malhas
def objeto(nome, verts, faces, mats, indices=None, uv=None, contorno=0.0, liso=True, fino=None):
    me = bpy.data.meshes.new(nome)
    me.from_pydata([tuple(map(float, v)) for v in verts], [], [tuple(map(int, f)) for f in faces])
    for m in mats:
        me.materials.append(m)
    if indices is not None:
        me.polygons.foreach_set("material_index", np.asarray(indices, np.int32))
    if liso:
        me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool))
    if uv is not None:
        camada = me.uv_layers.new(name="frente")
        cantos = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", cantos)
        camada.data.foreach_set("uv", np.asarray(uv)[cantos].astype(np.float32).ravel())
    me.validate()
    me.update()
    o = bpy.data.objects.new(nome, me)
    bpy.context.collection.objects.link(o)
    # As normais precisam apontar para fora, ou o contorno sai do avesso.
    import bmesh
    b = bmesh.new()
    b.from_mesh(me)
    bmesh.ops.recalc_face_normals(b, faces=b.faces)
    b.to_mesh(me)
    b.free()
    if contorno:
        me.materials.append(bpy.data.materials["contorno"])
        s = o.modifiers.new("contorno", "SOLIDIFY")
        s.thickness, s.offset, s.use_flip_normals, s.use_rim = contorno / 100, 1, True, False
        s.material_offset = len(me.materials) - 1
        s.use_quality_normals = True
        if fino is not None:                # traço mais leve onde o peso é menor que 1
            g = o.vertex_groups.new(name="traco")
            for i, p in enumerate(fino):
                g.add([i], float(p), "REPLACE")
            s.vertex_group = "traco"
    return o


def grade(lin_, col, fecha=False, tampa=False):
    """Faces de uma grade lin_ x col; fecha liga a última coluna à primeira."""
    f = [(i * col + j, i * col + (j + 1) % col, (i + 1) * col + (j + 1) % col, (i + 1) * col + j)
         for i in range(lin_ - 1) for j in range(col if fecha else col - 1)]
    if tampa:
        f += [tuple(range(col)), tuple(range((lin_ - 1) * col, lin_ * col))]
    return f


def tubo(caminho, larg, alt, cima, n=12, fechado=False, quad=2.0):
    """Tubo ao longo de um caminho em unidades do Blender. cima: direção da altura do corte."""
    c = np.array(caminho, float)
    t = np.roll(c, -1, 0) - np.roll(c, 1, 0) if fechado else np.gradient(c, axis=0)
    t /= np.linalg.norm(t, axis=1)[:, None]
    cima = np.broadcast_to(np.array(cima, float), c.shape)
    a = np.cross(t, cima)
    a /= np.linalg.norm(a, axis=1)[:, None]
    b = np.cross(a, t)
    larg, alt = np.broadcast_to(larg, len(c)), np.broadcast_to(alt, len(c))
    ang = np.linspace(0, 2 * np.pi, n, endpoint=False)
    cs, sn = np.cos(ang), np.sin(ang)
    cs, sn = np.sign(cs) * abs(cs) ** (2 / quad), np.sign(sn) * abs(sn) ** (2 / quad)
    v = (c[:, None] + a[:, None] * (cs[None, :, None] * larg[:, None, None]) + b[:, None] * (sn[None, :, None] * alt[:, None, None])).reshape(-1, 3)
    f = grade(len(c), n, True, not fechado)
    if fechado:
        k = (len(c) - 1) * n
        f += [(k + j, k + (j + 1) % n, (j + 1) % n, j) for j in range(n)]
    return v, f


# ---------------------------------------------------------------- cabeça
#   y: altura | meia largura (frente) | frente, atrás e ponto mais largo (lado) | quadratura do corte
CABECA = np.array([
    # y    larg  frente  atrás  centro  quadr
    [82,    0,    540,   540,   540,   2.0],
    [86,   36,    492,   592,   538,   2.0],
    [100,  68,    444,   632,   534,   2.0],
    [130, 101,    394,   664,   528,   2.1],
    [170, 121,    362,   684,   524,   2.2],
    [215, 130,    350,   692,   520,   2.35],
    [260, 132,    348,   692,   520,   2.7],
    [305, 131.5,  352,   688,   520,   2.45],     # olhos: recuam um pouco
    [330, 129.5,  352,   678,   518,   2.75],
    [350, 126,    352,   664,   513,   3.0],      # maçã do rosto: o ponto mais cheio de três quartos
    [385, 114,    352,   625,   500,   2.3],
    [410, 103,    352,   585,   482,   2.1],     # daqui para baixo afina até o queixo
    [430,  90,    352,   545,   465,   2.15],
    [445,  77,    352,   512,   448,   2.05],
    [462,  56,    353,   480,   428,   2.05],
    [476,  36,    357,   452,   410,   2.0],
    [486,  20,    363,   425,   396,   2.0],
    [491.5, 9,    371,   402,   386,   2.0],
    [493,   0,    382,   382,   382,   2.0]])

#   contorno do nariz, boca e queixo no desenho de lado: y, profundidade, largura do relevo
PERFIL = np.array([
    [262, 348, 12], [285, 348, 11], [302, 345.5, 10], [318, 340.5, 10.5], [330, 332, 11.5], [342, 319, 12.5], [350, 309, 13.5],
    # Em volta da boca o relevo é estreito: largo, vira focinho na vista de três quartos.
    [356, 305, 14.5], [363, 306.5, 16], [371, 312, 17], [380, 320.5, 19], [387, 327, 22], [394, 329.5, 24], [401, 328, 25], [407, 327.5, 26],
    [413, 330.5, 27], [418.5, 337.5, 27], [422, 339.5, 27], [427, 337.5, 26], [432, 338, 26], [439, 342, 27], [447, 348.5, 30],
    [462, 352.5, 30], [476, 356.5, 28], [486, 363, 20]])


#   contorno da bochecha até o queixo no desenho de três quartos (vistas/tres_quartos.png), visto a 42 graus:
#   y, distância até o eixo da cabeça. A quadratura do corte é calculada para o 3D passar por aqui.
TRES_QUARTOS = np.array([[215, -160], [262, -165], [305, -164], [330, -165], [350, -165], [365, -164], [385, -160.5], [400, -156.5],
                         [416, -151], [433, -143], [450, -134], [463, -127], [475, -119.5], [484, -112]])
QUADRATURA = None


def corte_cabeca(y):
    w, f, b, c, q = [suave(CABECA[:, 0], CABECA[:, k], y) for k in range(1, 6)]
    if QUADRATURA is not None:
        q = np.interp(y, *QUADRATURA)
    return [w, f, b, c, q]


def acerta_tres_quartos():
    global QUADRATURA
    a, ys, qs = math.radians(42), np.linspace(60, 493, 220), []
    u = np.linspace(0, 1, 400)
    for y in ys:
        w, f, b, c, q = corte_cabeca(y)
        peso = float(np.clip((y - 200) / 40, 0, 1) * np.clip((490 - y) / 8, 0, 1))
        if peso > 0:
            alvo = float(suave(TRES_QUARTOS[:, 0], TRES_QUARTOS[:, 1], np.clip(y, 215, 484)))
            r = relevo(y, w * u)
            menor, maior = 1.55, 4.0
            for _ in range(30):
                m = (menor + maior) / 2
                x = -w * u * math.cos(a) + (c - (c - f) * (1 - u ** m) ** (1 / m) + r - FUNDO0) * math.sin(a)
                menor, maior = (m, maior) if x.min() > alvo else (menor, m)
            q = q + (m - q) * peso
        qs.append(float(q))
    qs = np.array(qs)
    for _ in range(12):
        qs[1:-1] = (qs[:-2] + 2 * qs[1:-1] + qs[2:]) / 4
    QUADRATURA = (ys, qs)
    print("quadratura", [(int(y), round(q, 2)) for y, q in zip(ys, qs)][100::8])


def relevo(y, x):
    """Quanto o meio do rosto sai para a frente em relação à bochecha."""
    f = suave(CABECA[:, 0], CABECA[:, 2], y)
    p = suave(PERFIL[:, 0], PERFIL[:, 1], y)
    s = suave(PERFIL[:, 0], PERFIL[:, 2], y)
    peso = np.clip((y - 262) / 20, 0, 1) * np.clip((486 - y) / 10, 0, 1)
    return (p - f) * np.exp(-(np.abs(x) / s) ** 2) * peso


def fundo_rosto(x, y):
    """Profundidade da pele num ponto visto de frente."""
    w, f, b, c, q = corte_cabeca(y)
    u = np.clip(np.abs(x) / np.maximum(w, 1e-3), 0, 1)
    return c - (c - f) * (1 - u ** q) ** (1 / q) + relevo(y, x)


def faz_cabeca(mat_rosto, mat_pele):
    acerta_tres_quartos()
    # Linhas mais juntas nas pontas (coroa e queixo) e no nariz e na boca.
    i = np.linspace(0, len(CABECA) - 1, 200)
    ys = np.interp(i, range(len(CABECA)), CABECA[:, 0])
    # Linhas igualmente espaçadas no nariz e na boca, ou o contorno risca o rosto.
    ys = np.r_[ys[ys < 300], np.arange(300.5, 455, 1.25), ys[ys > 455.5]]
    ys[0], ys[-1] = CABECA[0, 0] + 0.05, CABECA[-1, 0] - 0.02
    nf, nb = 180, 60
    verts, uv, fino = [], [], []
    for y in ys:
        w, f, b, c, q = corte_cabeca(y)
        # Perto da coroa e do queixo a forma fecha redonda, não em bico.
        if y < 86:
            r = math.sqrt((y - 82) / 4)
            w, f, b = 36 * r, 540 - 48 * r, 540 + 52 * r
            c = 540
        if y > 491.5:
            r = math.sqrt(max(0, 1 - ((y - 491.5) / 1.5) ** 2))
            w, f, b, c = 9 * r, 382 - 11 * r, 382 + 20 * r, 383
        a = np.linspace(-1, 1, nf)
        u = 0.55 * a + 0.45 * np.sin(np.pi / 2 * a)
        x = w * u
        prof = c - (c - f) * (1 - np.abs(u) ** q) ** (1 / q) + relevo(y, x)
        ang = np.linspace(0, np.pi, nb + 2)[1:-1]
        xs = np.r_[x, w * np.cos(ang)]
        ps = np.r_[prof, c + (b - c) * np.sin(ang)]
        for a_, p_ in zip(xs, ps):
            verts.append(P(MEIO + a_, p_, y))
            nariz = math.exp(-(a_ / 34) ** 4) * (p_ < c) * np.clip((y - 280) / 20, 0, 1) * np.clip((400 - y) / 15, 0, 1)
            fino.append(1 - 0.35 * nariz)
            uv.append(((MEIO + a_ - TEX_X) / TEX_LADO, 1 - (y - TEX_Y) / TEX_LADO))
    col = nf + nb
    faces = grade(len(ys), col, True, True)
    ind = [0 if k % col < nf - 1 else 1 for k in range((len(ys) - 1) * col)] + [1, 1]
    return objeto("cabeca", verts, faces, [mat_rosto, mat_pele], ind, uv, contorno=4.2, fino=fino)


#   pescoço: y, meia largura, frente, atrás
PESCOCO = np.array([[400, 60, 470, 600], [440, 69, 452, 606], [480, 71, 450, 608], [510, 73, 458, 612], [540, 80, 466, 622], [580, 100, 470, 640], [640, 140, 470, 660]])


def faz_pescoco(mat):
    t = PESCOCO
    v, n = [], 64
    ys = np.linspace(400, 640, 40)
    for y in ys:
        w, f, b = [suave(t[:, 0], t[:, k], y) for k in (1, 2, 3)]
        for a in np.linspace(0, 2 * np.pi, n, endpoint=False):
            v.append(P(MEIO + w * np.cos(a), (f + b) / 2 + (b - f) / 2 * np.sin(a), y))
    return objeto("pescoco", v, grade(len(ys), n, True), [mat], contorno=3.4)


def faz_linha_mandibula(tinta):
    """Traço onde a mandíbula encontra o pescoço, que o contorno sozinho não desenha."""
    def meia_cabeca(d, y):
        w, f, b, c, q = corte_cabeca(y)
        return w * np.sqrt(np.clip(1 - ((d - c) / (b - c)) ** 2, 0, 1)) if d > c else w * np.clip(1 - (np.clip((c - d) / (c - f), 0, 1)) ** q, 0, 1) ** (1 / q)
    def meia_pescoco(d, y):
        w, f, b = [suave(PESCOCO[:, 0], PESCOCO[:, k], y) for k in (1, 2, 3)]
        return w * np.sqrt(np.clip(1 - ((d - (f + b) / 2) / ((b - f) / 2)) ** 2, 0, 1))
    pontos = []
    for d in np.linspace(451.5, 552, 80):
        for y in np.arange(492, 401, -0.25):
            if meia_cabeca(d, y) >= max(meia_pescoco(d, y), 1):
                pontos.append((meia_cabeca(d, y), d, y))
                break
    p = np.array(pontos)
    for _ in range(4):
        p[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
    raio = np.interp(np.linspace(0, 1, len(p)), [0, 0.5, 1], [0.019, 0.017, 0.002])
    for lado in (-1, 1):
        v, f = tubo([P(MEIO + lado * a, d, y) for a, d, y in p], raio, raio, (1, 0, 0), 8)
        objeto(f"linha_mandibula_{lado}", v, f, [tinta])


def faz_orelha(lado, mat, mat_s, tinta):
    # Contorno da orelha no desenho de lado: profundidade, y.
    borda = [(541, 306), (548, 293), (562, 285), (578, 287), (590, 299), (595, 318), (592, 340), (584, 360), (570, 380), (556, 393), (544, 395), (537, 384), (535, 360), (537, 330)]
    p = np.array(borda + borda[:1], float)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
    n = 72
    q = np.linspace(0, s[-1], n, endpoint=False)
    b = np.stack([np.interp(q, s, p[:, k]) for k in (0, 1)], 1)
    for _ in range(6):
        b = (np.roll(b, 1, 0) + 2 * b + np.roll(b, -1, 0)) / 4
    meio = np.array([560, 338.0])
    def ponto(d, y, alto):
        # A orelha abre para fora na parte de trás.
        base = suave(CABECA[:, 0], CABECA[:, 1], y) - 3 + 0.24 * (d - 541)
        return P(MEIO + lado * (base + alto), d, y)
    aneis = [(1.0, -9), (1.0, 0), (0.97, 3), (0.90, 4), (0.82, 3), (0.76, 0), (0.62, -3), (0.35, -4), (0.02, -4)]
    v = [ponto(*(meio + (c - meio) * r), a) for r, a in aneis for c in b]
    f = grade(len(aneis), n, True, True)
    # Dentro, a concha fica na cor de sombra, deixando a borda clara.
    ind = [1 if k // n >= 5 else 0 for k in range((len(aneis) - 1) * n)] + [0, 1]
    o = objeto(f"orelha_{'d' if lado < 0 else 'e'}", v, f, [mat, mat_s], ind, contorno=3.0)
    c = [ponto(*(meio + (b[int(k) % n] - meio) * 0.77), 1.0) for k in np.linspace(4, 60, 30)]
    vt, ft = tubo(c, np.interp(np.linspace(0, 1, 30), [0, .5, 1], [0.004, 0.011, 0.004]), 0.008, (1, 0, 0), 6)
    objeto(o.name + "_linha", vt, ft, [tinta])
    return o


# ---------------------------------------------------------------- óculos
LENTE_X, LENTE_Y, LENTE_RX, LENTE_RY = 69.3, 321.3, 51, 45     # meio do aro, medido na frente


def fundo_lente(x):
    """A armação curva um pouco para trás nas pontas."""
    return 336 + 44 * (np.abs(x) / 130) ** 2


def faz_oculos(mat, tinta, vidro, brilho):
    a = np.linspace(0, 2 * np.pi, 96, endpoint=False)
    for lado in (-1, 1):
        nome = "d" if lado < 0 else "e"
        # Aro quase redondo, um pouco mais largo em cima.
        cx, sy = np.cos(a), np.sin(a)
        ox = np.sign(cx) * abs(cx) ** 0.95 * LENTE_RX * (1 + 0.035 * sy)
        oy = np.sign(sy) * abs(sy) ** 0.95 * LENTE_RY
        x, y = lado * LENTE_X + ox, LENTE_Y - oy
        aro = np.array([P(MEIO + u, fundo_lente(u), w) for u, w in zip(x, y)])
        v, f = tubo(aro, 0.025, 0.032, (0, 1, 0), 12, True, 3.0)
        objeto("aro_" + nome, v, f, [mat], contorno=2.3)
        # Vidro e os dois reflexos brancos do desenho.
        v = [P(MEIO + lado * LENTE_X, fundo_lente(LENTE_X), LENTE_Y)] + [tuple(p) for p in aro]
        objeto("vidro_" + nome, v, [(0, k + 1, (k + 1) % 96 + 1) for k in range(96)], [vidro])
        r = [(408, 325), (414, 323), (420, 328), (422, 332), (416, 338), (412, 336)] if lado < 0 else [(613, 334), (617, 329), (623, 328), (626, 331), (625, 336), (612, 337)]
        objeto("reflexo_" + nome, [P(px, fundo_lente(px - MEIO) - 1.5, py) for px, py in r], [tuple(range(len(r)))], [brilho])
        # Ponta da armação e haste até a orelha.
        ponta = [P(MEIO + lado * u, d, w) for u, d, w in linha([(113, fundo_lente(113), 298), (124, 374, 297), (133, 380, 298.5), (136, 388, 300)], 14)]
        v, f = tubo(ponta, np.interp(np.linspace(0, 1, 14), [0, .5, 1], [0.05, 0.062, 0.055]), 0.03, (0, 1, 0), 12, quad=3.0)
        objeto("ponta_" + nome, v, f, [mat], contorno=1.8)
        haste = [P(MEIO + lado * u, d, w) for u, d, w in linha([(135, 382, 300), (138, 425, 298), (139, 480, 297), (136, 530, 296), (130, 552, 296), (116, 572, 297)], 50)]
        v, f = tubo(haste, np.interp(np.linspace(0, 1, 50), [0, .7, 1], [0.068, 0.05, 0.03]), 0.022, (1, 0, 0), 12, quad=3.5)
        objeto("haste_" + nome, v, f, [mat], contorno=1.8)
        pino = [P(MEIO + lado * u, fundo_lente(u) - 6.5 + 3 * abs(u - 125) / 10, 299.5) for u in np.linspace(122, 128, 6)]
        v, f = tubo(pino, 0.013, 0.01, (0, 1, 0), 8)
        objeto("pino_" + nome, v, f, [brilho])
    ponte = [P(MEIO + u, d, w) for u, d, w in linha([(-23, fundo_lente(23), 306), (-17, 337, 301.5), (-8, 334, 299), (0, 333, 298.3), (8, 334, 299), (17, 337, 301.5), (23, fundo_lente(23), 306)], 30)]
    v, f = tubo(ponte, 0.043, 0.032, (0, 1, 0), 12, quad=2.6)
    objeto("ponte", v, f, [mat], contorno=1.8)


# ---------------------------------------------------------------- suéter
def material_sueter(arquivo, nome="sueter"):
    """Tricô pintado sobre luz e sombra de corte seco. No antebraço a sombra é só embaixo, como no desenho."""
    def monta(n, l):
        d, s, r = n.new("ShaderNodeBsdfDiffuse"), n.new("ShaderNodeShaderToRGB"), n.new("ShaderNodeValToRGB")
        d.inputs["Color"].default_value = (1, 1, 1, 1)
        l.new(d.outputs[0], s.inputs[0])
        l.new(s.outputs[0], r.inputs[0])
        e = r.color_ramp.elements
        e[0].position, e[0].color, e[1].position, e[1].color = 0.16, (0, 0, 0, 1), 0.18, (1, 1, 1, 1)
        t, c = n.new("ShaderNodeTexImage"), n.new("ShaderNodeSeparateColor")
        t.image = bpy.data.images.load(arquivo)
        t.image.colorspace_settings.name = "Non-Color"
        t.extension = "REPEAT"
        l.new(t.outputs["Color"], c.inputs[0])

        def mistura(fator, a, b, forca=1.0):
            m, k = n.new("ShaderNodeMix"), n.new("ShaderNodeMath")
            m.data_type, k.operation = "RGBA", "MULTIPLY"
            k.inputs[1].default_value, k.use_clamp = forca, True
            l.new(fator, k.inputs[0])
            l.new(k.outputs[0], m.inputs[0])
            for i, v in ((6, a), (7, b)):
                if hasattr(v, "links"):
                    l.new(v, m.inputs[i])
                else:
                    m.inputs[i].default_value = v
            return m.outputs[2]
        cor = mistura(c.outputs["Green"], lin(COR["sueter"]), lin(COR["cafe"]), 0.85)
        luz = r.outputs[0]
        if nome.startswith("antebraco"):
            onde, soma, corte_ = n.new("ShaderNodeNewGeometry"), n.new("ShaderNodeVectorMath"), n.new("ShaderNodeMath")
            soma.operation, corte_.operation = "DOT_PRODUCT", "GREATER_THAN"
            x, y = (85, 903) if nome.endswith("d") else (815, 938)     # onde a sombra começa; daí ela desce para a direita
            soma.inputs[1].default_value = (0.32, 0, 1)
            corte_.inputs[1].default_value = (QUEIXO - y + 0.32 * (x - MEIO)) / 100
            l.new(onde.outputs["Position"], soma.inputs[0])
            l.new(soma.outputs["Value"], corte_.inputs[0])
            luz = corte_.outputs[0]
        cor = mistura(luz, lin(COR["sueter_s"]), cor)
        if not nome.startswith("antebraco"):
            cor = mistura(c.outputs["Blue"], cor, lin(COR["sueter_s"]))
        cor = mistura(c.outputs["Red"], cor, lin(COR["sueter_t"]), 2.1)
        g = n.new("ShaderNodeNewGeometry")
        return emite(n, l, mistura(g.outputs["Backfacing"], cor, lin(COR["sueter_s"])))
    return material(nome, monta)


def veste(nome, v, linhas_, col, fecha, tex, mat, contorno):
    """Malha em grade com a textura do suéter. tex(linha, coluna) dá o pixel da textura."""
    o = objeto(nome, v, grade(linhas_, col, fecha), [mat], contorno=contorno)
    camada = o.data.uv_layers.new(name="sueter")
    for f in o.data.polygons:
        ls, cs = np.divmod(np.array(f.vertices), col)
        if np.ptp(cs) > col / 2:
            cs = cs + (cs < col / 2) * col
        a, b = tex(ls, cs)
        for k, x, y in zip(f.loop_indices, a, b):
            camada.data[k].uv = (x / sueter.LARG, 1 - y / sueter.ALT)
    return o


#   antebraço dobrado para a frente, da ponta do cotovelo até atrás do notebook: distância do meio, profundidade, y, raio
ANTEBRACO = np.array([[350, 700, 905, 4], [352, 692, 905, 36], [354, 670, 905, 64], [356, 630, 905, 80], [356, 560, 906, 83], [340, 470, 906, 82], [290, 360, 902, 74], [215, 250, 895, 60]])
#   dobras da manga no cotovelo, em pixels do desenho: pontos e larguras
DOBRAS = [([(104, 874), (111, 858), (125, 846), (145, 836), (174, 829)], [0.6, 2.6, 3.2, 2.6, 2.0]),
          ([(105, 866), (118, 877), (138, 879), (160, 871)], [0.5, 1.5, 1.5, 0.4]), ([(92, 886), (104, 903), (122, 911), (136, 905)], [0.4, 1.5, 1.5, 0.4]),
          ([(810, 843), (834, 836), (852, 840), (870, 852), (884, 868), (890, 880)], [2.0, 2.6, 2.8, 2.6, 2.0, 0.5]),
          ([(876, 850), (893, 853), (908, 862), (921, 878)], [0.5, 2.6, 3.0, 0.6]), ([(890, 880), (902, 876), (912, 866)], [0.5, 1.6, 0.5])]
#   tampa do notebook vista de trás: y e meia largura em cima e embaixo, profundidade
TAMPA = dict(topo=703, base=1040, larg_topo=335, larg_base=306, meio=494.5, prof=200, canto=17)


def faz_antebraco(lado, mat):
    c = linha(ANTEBRACO, 70)
    volta, col = np.linspace(0, 2 * np.pi, 72, endpoint=False), 72
    centro = np.array([P(MEIO + lado * x, p, y) for x, p, y, _ in c])
    v, f = tubo(centro, c[:, 3] / 100, c[:, 3] / 100, (0, 0, 1), col, quad=2.7)
    o = veste("sueter_antebraco_" + "de"[lado < 0], v, len(c), col, True, lambda ls, k: sueter.tex_manga(k / col * 360 - 90, 860 + ls * 2.6), mat, 3.4)
    frente = Apoio([o])
    for i, (pontos, larguras) in enumerate(DOBRAS):
        if (pontos[0][0] > MEIO) != (lado > 0):
            continue
        q = linha(pontos, 40)
        fundos = [frente.fundo(x, y, 1) for x, y in q]
        q = np.array([P(x, d - 6, y) for (x, y), d in zip(q, fundos) if d is not None])
        r = np.interp(np.linspace(0, 1, len(q)), np.linspace(0, 1, len(larguras)), larguras) / 200
        v, f = tubo(q, r, r, (0, 1, 0.01), 6)
        objeto(f"sueter_dobra_{lado}_{i}", v, f, [bpy.data.materials["tinta"]])


def faz_notebook():
    t = TAMPA
    def contorno():
        r, pontos = t["canto"], []
        def x(y):
            return t["larg_topo"] + (t["larg_base"] - t["larg_topo"]) * (y - t["topo"]) / (t["base"] - t["topo"])
        topo = t["topo"]
        for a in np.linspace(0, np.pi / 2, 10):
            pontos.append((x(topo) - r + r * np.sin(a), topo + r - r * np.cos(a)))
        pontos.append((x(t["base"]), t["base"]))
        return [(t["meio"] + a, b) for a, b in pontos] + [(t["meio"] - a, b) for a, b in pontos[::-1]]
    fora = contorno()
    n = len(fora)
    v = [P(x, t["prof"], y) for x, y in fora] + [P(x, t["prof"] + 9, y) for x, y in fora]
    f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
    objeto("notebook_beira", v, f, [chapado("notebook_beira", COR["note_b"])], contorno=5.6, liso=False)
    # A face da tampa começa um pouco abaixo: em cima sobra a beira mais clara, com um traço entre as duas.
    face = [(x, y + 10.5 * max(0, 1 - (y - t["topo"]) / 60)) for x, y in fora]
    objeto("notebook_tampa", [P(x, t["prof"] - 1, y) for x, y in face], [tuple(range(n))], [chapado("notebook", COR["note"])], liso=False)
    meio = n // 2
    risco = np.array([P(x, t["prof"] - 1.6, y) for x, y in face[:meio] if y < 760][::-1] + [P(x, t["prof"] - 1.6, y) for x, y in face[meio:] if y < 760][::-1])
    v, f = tubo(risco, 0.012, 0.012, (0, 1, 0.01), 6)
    objeto("notebook_risco", v, f, [bpy.data.materials["tinta"]])


# ---------------------------------------------------------------- mãos e celular
def faz_manga_erguida(lado, mat, antebraco, barra):
    """Antebraço erguido até o punho canelado, com a boca da manga aberta. As medidas são como em celular.py."""
    col, k_ = 72, "de"[lado < 0]

    def tubo_px(t, n):
        c = linha(t, n)
        centro = np.array([P(MEIO + lado * x, p, y) for x, p, y, *_ in c])
        return c, centro, tubo(centro, np.maximum(c[:, 3], 1) / 100, np.maximum(c[:, 4], 1) / 100, (0, -1, 0), col, quad=2.3)[0]
    c, _, v = tubo_px(antebraco, 80)
    f = [veste("sueter_antebraco_" + k_, v, len(c), col, True, lambda ls, k: sueter.tex_manga(k / col * 360 - 90, 1040 - ls * 3.2), mat, 3.4)]
    f.append(faz_punho(k_, np.c_[MEIO + lado * barra[:, 0], barra[:, 1:]], mat, (0, -1, 0)))
    return f


def faz_punho(k_, barra, mat, cima, fundo=(29, 20, 10)):
    """Punho canelado com a boca da manga aberta, escura até o fundo. barra: x, profundidade, y, meia largura e meia grossura."""
    col, c = 72, linha(barra, 30)
    centro = np.array([P(x, p, y) for x, p, y, *_ in c])
    v = tubo(centro, c[:, 3] / 100, c[:, 4] / 100, cima, col, quad=2.3)[0]
    anel = v[-col:]
    dobra = [centro[-1] + (anel - centro[-1]) * r + (centro[-1] - centro[-2]) / np.linalg.norm(centro[-1] - centro[-2]) * s for r, s in ((0.985, 0.03), (0.95, 0.04), (0.92, 0.0))]
    v = np.concatenate([v, *dobra])
    o = veste("sueter_punho_" + k_, v, len(c) + 3, col, True, lambda ls, k: sueter.tex_gola(k / col * 0.26, 0.12 + ls / (len(c) + 2) * 0.55), mat, 3.4)
    # Por dentro da boca só se vê escuro.
    dentro = [centro[i] + (v[i * col:(i + 1) * col] - centro[i]) * 0.92 for i in fundo]
    objeto("sueter_avesso_" + k_, np.concatenate(dentro), grade(3, col, True) + [tuple(range(2 * col, 3 * col))], [bpy.data.materials["sueter_avesso"]])
    return o


def faz_caneca():
    """Caneca creme com uma faixa laranja, asa à direita da foto e café dentro."""
    m, col = cafe.CANECA, 64
    ang = np.linspace(0, 2 * np.pi, col, endpoint=False)

    def gira(forma):
        return [P(m["x"] + r * math.cos(a), m["prof"] + r * math.sin(a), m["topo"] + y) for r, y in forma for a in ang]
    louca, faixa = desenho("caneca", COR["caneca"], COR["caneca_s"]), desenho("caneca_faixa", COR["faixa"], COR["faixa_s"])
    c = linha([(m["x"] + r, m["prof"], m["topo"] + y) for r, y in cafe.ASA], 40)
    v, f = tubo([P(*q) for q in c], 0.075, 0.095, (0, 1, 0.01), 16)
    objeto("caneca_asa", v, f, [louca], contorno=3.2)
    forma = cafe.perfil()
    objeto("caneca_corpo", gira(forma), grade(len(forma), col, True), [louca], contorno=3.4)
    r = m["raio"]
    objeto("caneca_faixa", gira([(r - 1, 11), (r + 0.5, 11), (r + 0.5, 24), (r - 1, 24)]), grade(4, col, True), [faixa])
    for i, y in enumerate((11, 24)):
        v, f = tubo(gira([(r + 0.5, y)]), 0.006, 0.006, (0, 0, 1), 6, True)
        objeto(f"caneca_risco_{i}", v, f, [bpy.data.materials["tinta"]])
    objeto("caneca_liquido", gira([(r - 8, 9), (0.01, 9)]), grade(2, col, True), [chapado("caneca_liquido", COR["liquido"])])


def faz_mao(lado, mat, tinta, unha, campo, unhas):
    """lado "d" é a mão direita dela, à esquerda da foto. campo e unhas: como em celular.py."""
    import openvdb
    campo, canto, passo = campo
    g = openvdb.FloatGrid(9.0)
    g.copyFromArray(np.clip(campo, -9, 9).astype(np.float32))
    pontos, tris, quads = g.convertToPolygons(0.0)
    q = canto + pontos * passo
    v = np.stack([(q[:, 0] - MEIO) / 100, (q[:, 1] - FUNDO0) / 100, (QUEIXO - q[:, 2]) / 100], 1)
    o = objeto("mao_" + lado, v, [*tris.tolist(), *quads.tolist()], [mat], contorno=2.8)
    pele = Apoio([o])
    for i, (x, y, graus, a, b) in enumerate(unhas):
        cs, sn = math.cos(math.radians(graus)), math.sin(math.radians(graus))

        def em(u, w, alto):
            for perto in (1, 0.94, 0.88, 0.8, 0.7, 0.6):        # a beira que passa do dedo volta para cima dele
                px, py = x + (u * cs + w * sn) * perto, y + (w * cs - u * sn) * perto
                d = pele.fundo(px, py, 1)
                if d is not None:
                    return P(px, d - alto, py)
            raise ValueError(f"unha {lado}{i} fora do dedo")
        ang = np.linspace(0, 2 * np.pi, 48, endpoint=False)
        borda = [(a * np.sign(k) * abs(k) ** 0.8, b * np.sign(s) * abs(s) ** 0.8) for k, s in zip(np.cos(ang), np.sin(ang))]
        pts = [em(u * r, w * r, 0.5) for r in (1, 0.66, 0.33, 0.02) for u, w in borda]
        objeto(f"unha_{lado}{i}", pts, grade(4, 48, True), [unha])
        c = np.array([em(u, w, 0.7) for u, w in borda])
        tv, tf = tubo(c, 0.0075, 0.0075, (0, 1, 0.01), 6, True)
        objeto(f"unha_{lado}{i}_linha", tv, tf, [tinta])


def faz_celular(tinta):
    """O aparelho, visto de trás: beira clara, costas lisas e o módulo da câmera."""
    m = celular.APARELHO

    def placa(nome, forma, frente, tras, mat, contorno=0.0):
        n = len(forma)
        v = [P(x, celular.costas(y) - k, y) for k in (frente, tras) for x, y in forma]
        f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
        return objeto(nome, v, f, [mat], contorno=contorno, liso=False)

    def risco(nome, forma, alto, raio):
        v, f = tubo([P(x, celular.costas(y) - alto, y) for x, y in forma], raio, raio, (0, 1, 0.01), 6, True)
        objeto(nome, v, f, [tinta])

    def disco(x, y, r):
        a = np.linspace(0, 2 * np.pi, 32, endpoint=False)
        return np.stack([x + r * np.cos(a), y + r * np.sin(a)], 1)
    beira, costas, camera, luz = [chapado("celular_" + k, COR[k]) for k in ("cel_b", "cel", "cel_c", "cel_l")]
    placa("celular_beira", celular.retangulo(m), 0, -m["grosso"], beira, 3.4)
    dentro = {**m, "x0": m["x0"] + 6, "x1": m["x1"] - 6, "y0": m["y0"] + 7, "y1": m["y1"] - 6, "canto": 19}
    placa("celular_costas", celular.retangulo(dentro), 1, 0.2, costas)
    risco("celular_risco", celular.retangulo(dentro), 1, 0.006)
    placa("celular_camera", celular.retangulo(celular.CAMERA), 3, 1, costas)
    risco("celular_camera_risco", celular.retangulo(celular.CAMERA), 3, 0.010)
    for i, (x, y, r) in enumerate(celular.LENTES):
        placa(f"celular_lente_{i}", disco(x, y, r), 4, 3, camera)
        placa(f"celular_reflexo_{i}", disco(x - 3, y - 3, 2.2), 4.6, 4, beira)
    for i, (x, y, r) in enumerate(celular.LUZES):
        placa(f"celular_luz_{i}", disco(x, y, r), 4, 3, luz)


def faz_batida(tinta):
    """Os riscos em volta da mão quando ela bate na tela. Quem espalha e esconde é o animar.py."""
    cor = chapado("batida", COR["batida"])
    for i, (ang, tam) in enumerate(toctoc.RISCOS):
        for nome, mat, borda, prof in (("batida_borda", tinta, 3.4, 2), ("batida_risco", cor, 0, 0)):
            c, grosso = toctoc.risco(ang, tam, borda)
            v, f = tubo([P(*q) for q in c + toctoc.CENTRO + [0, prof, 0]], grosso / 100, 0.004, (0, 1, 0), 12)
            objeto(f"{nome}_{i}", v, f, [mat], liso=False)


def faz_sueter(mat, mat_dobrado=None, no_celular=False):
    notebook = mat_dobrado is not None
    ys, col = np.linspace(608, 1060, 90), 160
    a = np.linspace(0, 2 * np.pi, col, endpoint=False) + np.pi / col    # nenhuma coluna cai bem na lateral
    xs = []
    v = []
    for y in ys:
        dx, prof = sueter.tronco(y, a)
        # Textura: na frente e nas costas vale o x do desenho; na lateral conta a volta do corpo, para o tricô não esticar.
        ds, larg = np.hypot(np.diff(dx, append=dx[:1]), np.diff(prof, append=prof[:1])), np.abs(np.diff(dx, append=dx[:1]))
        lateral = np.clip((np.abs(dx) - 215) / 30, 0, 1)
        passo_ = larg + (ds - larg) * lateral
        q = col // 4                        # a coluna do meio das costas; 3 * q é a do meio da frente
        volta_ = np.zeros(col)
        for meio_ in (q, 3 * q):
            for s_ in (1, -1):
                k = np.arange(1, q + 1)
                ida = passo_[(meio_ + (k - 1 if s_ > 0 else -k)) % col]
                fim_ = (meio_ + s_ * k) % col
                volta_[fim_] = dx[meio_] + np.sign(dx[fim_[q // 2]]) * np.cumsum(ida)
            volta_[meio_] = dx[meio_]
        xs.append(MEIO + volta_)
        v += [P(MEIO + x, p, y) for x, p in zip(dx, prof)]
    xs = np.array(xs)

    def tex_tronco(ls, c):
        c = c % col
        return sueter.tex_tronco(xs[ls, c], ys[ls], np.mean(np.sin(a)[c]) > 0)
    tronco = veste("sueter_tronco", v, len(ys), col, True, tex_tronco, mat, 3.4)

    ym, cm = np.r_[592, 593, 595, np.linspace(598, 1060, 86)], 97
    gr = np.linspace(-90, 270, cm)
    s, c = [np.sign(k) * np.abs(k) ** (2 / sueter.N_MANGA) for k in (np.sin(np.radians(gr)), np.cos(np.radians(gr)))]
    mangas = []
    for lado in (1, -1):
        v = []
        for y in ym:
            dentro, fora, f, b = sueter.manga(min(y, 850) if notebook else y)
            if notebook and y > 850:            # fecha redonda por dentro do cotovelo
                k = (y - 850) / 210
                aperta, y = math.sqrt(max(0.0004, 1 - k * k)), 850 + 75 * k
                meio_x, meio_p = (dentro + fora) / 2 + 20 * k, (f + b) / 2
                dentro, fora = meio_x - (fora - dentro) / 2 * aperta, meio_x + (fora - dentro) / 2 * aperta
                f, b = meio_p - (b - f) / 2 * aperta, meio_p + (b - f) / 2 * aperta
            v += [P(MEIO + lado * ((dentro + fora) / 2 + (fora - dentro) / 2 * p), (f + b) / 2 - (b - f) / 2 * q, y) for p, q in zip(s, c)]
        mangas.append(veste("sueter_manga_" + "de"[lado < 0], v, len(ym), cm, False, lambda ls, k: sueter.tex_manga(gr[k], ym[ls]), mat, 3.4))

    if notebook:
        for lado in (1, -1):
            faz_antebraco(lado, mat_dobrado[lado < 0])
    if no_celular:
        chapado("sueter_avesso", COR["sueter_s"])
        for lado in (1, -1):
            faz_manga_erguida(lado, mat, celular.ANTEBRACO, celular.BARRA)
    volta, atr = 180, 44
    g = sueter.gola(volta, atr).transpose(1, 0, 2)
    v = [P(MEIO + x, p, y) for x, p, y in g.reshape(-1, 3)]
    gola = veste("sueter_gola", v, atr, volta, True, lambda ls, k: sueter.tex_gola(k / volta, ls / (atr - 1)), mat, 3.4)
    return [tronco, *mangas, gola]


class Apoio:
    """Superfície do suéter, para o cabelo pousar nela."""
    def __init__(self, partes):
        from mathutils.bvhtree import BVHTree
        v, f = [], []
        for o in partes:
            k = len(v)
            v += [tuple(p.co) for p in o.data.vertices]
            f += [tuple(k + i for i in p.vertices) for p in o.data.polygons]
        self.arvore = BVHTree.FromPolygons(v, f)

    def fundo(self, x, y, sinal):
        """Profundidade do suéter em (x, y), visto de frente (sinal 1) ou de costas (-1). Sem suéter ali: None."""
        a = P(x, 520 - sinal * 900, y)
        p = self.arvore.ray_cast(a, (0, sinal, 0))[0]
        return None if p is None else p.y * 100 + FUNDO0


# ---------------------------------------------------------------- cabelo
def material_cabelo(arquivo):
    """Luz e sombra de corte seco, mais os brilhos e riscos pintados. O avesso é escuro."""
    def monta(n, l):
        d, s, r = n.new("ShaderNodeBsdfDiffuse"), n.new("ShaderNodeShaderToRGB"), n.new("ShaderNodeValToRGB")
        d.inputs["Color"].default_value = (1, 1, 1, 1)
        l.new(d.outputs[0], s.inputs[0])
        l.new(s.outputs[0], r.inputs[0])
        e = r.color_ramp.elements
        e[0].position, e[0].color, e[1].position, e[1].color = 0.22, (0, 0, 0, 1), 0.24, (1, 1, 1, 1)
        t, c = n.new("ShaderNodeTexImage"), n.new("ShaderNodeSeparateColor")
        t.image = bpy.data.images.load(arquivo)
        t.image.colorspace_settings.name = "Non-Color"
        t.extension = "REPEAT"
        l.new(t.outputs["Color"], c.inputs[0])

        def corta(valor):
            m = n.new("ShaderNodeMapRange")
            m.inputs["From Min"].default_value, m.inputs["From Max"].default_value = 0.42, 0.58
            l.new(valor, m.inputs["Value"])
            return m.outputs[0]

        def mistura(fator, a, b):
            m = n.new("ShaderNodeMix")
            m.data_type = "RGBA"
            l.new(fator, m.inputs[0])
            for k, v in ((6, a), (7, b)):
                if hasattr(v, "links"):
                    l.new(v, m.inputs[k])
                else:
                    m.inputs[k].default_value = v
            return m.outputs[2]
        claro = mistura(corta(c.outputs["Green"]), lin(COR["cabelo"]), lin(COR["cabelo_b"]))
        cor = mistura(r.outputs[0], lin(COR["cabelo_s"]), claro)
        cor = mistura(corta(c.outputs["Blue"]), cor, lin(COR["cabelo_s"]))
        cor = mistura(corta(c.outputs["Red"]), cor, lin(COR["cabelo_t"]))
        g = n.new("ShaderNodeNewGeometry")
        cor = mistura(g.outputs["Backfacing"], cor, lin(COR["cabelo_d"]))
        # O lado da mecha virado para a cabeça também é escuro, como atrás do pescoço no desenho.
        plano, raio, ponto = n.new("ShaderNodeVectorMath"), n.new("ShaderNodeVectorMath"), n.new("ShaderNodeVectorMath")
        plano.operation, raio.operation, ponto.operation = "MULTIPLY", "NORMALIZE", "DOT_PRODUCT"
        plano.inputs[1].default_value = (1, 1, 0)
        l.new(g.outputs["Position"], plano.inputs[0])
        l.new(plano.outputs[0], raio.inputs[0])
        l.new(raio.outputs[0], ponto.inputs[0])
        l.new(g.outputs["Normal"], ponto.inputs[1])
        dentro = n.new("ShaderNodeMath")
        dentro.operation, dentro.inputs[1].default_value = "LESS_THAN", -0.45
        l.new(ponto.outputs["Value"], dentro.inputs[0])
        cor = mistura(dentro.outputs[0], cor, lin(COR["cabelo_d"]))
        return emite(n, l, cor)
    return material("cabelo", monta)


def uv_cabelo(o):
    """Volta da cabeça e altura, a partir da posição de cada ponto (igual ao pintar_cabelo.py)."""
    me = o.data
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    u = casca.angulo(co[:, 0] * 100, co[:, 1] * 100 + FUNDO0)
    v = 1 - (QUEIXO - co[:, 2] * 100 - 40) / 760
    camada = me.uv_layers.new(name="cabelo")
    for f in me.polygons:
        us = u[list(f.vertices)]
        if np.ptp(us) > 0.5:
            us = us + (us < 0.5)
        for k, vi, uu in zip(f.loop_indices, f.vertices, us):
            camada.data[k].uv = (uu, v[vi])


def para_fora(dx, prof, y, quanto):
    """Afasta um ponto da cabeça; perto da coroa, também para cima."""
    w, f, b, c = casca.corte(y)
    n = np.stack([dx / w, (prof - c) / np.where(prof < c, c - f, b - c), np.zeros_like(dx)], 1)
    n[:, 2] = np.clip((110 - y) / 45, 0, 3)
    n /= np.maximum(np.linalg.norm(n, axis=1), 1e-6)[:, None]
    return dx + n[:, 0] * quanto, prof + n[:, 1] * quanto, y - n[:, 2] * quanto


def touca(mat):
    """Cabelo de trás: segue a casca inteira e abre na frente, em volta do rosto e da orelha."""
    col, v = 140, []
    ys = np.r_[52 + 60 * np.linspace(0, 1, 26) ** 1.6, np.arange(114, 612, 4)]
    for y in ys:
        w, f, b, c = casca.corte(y)
        entra = np.clip((y - 538) / 38, 0, 1)       # embaixo, o cabelo de trás entra na gola
        entra = entra * entra * (3 - 2 * entra)
        w, b = w + (122 - w) * entra, b + (706 - b) * entra
        if y <= 128:
            abre = 0.0
        else:
            d = float(suave(casca.BORDA[:, 0], casca.BORDA[:, 1], y))
            d = min(d + (640 - d) * entra, b - 1)
            abre = math.acos(np.clip((c - d) / (c - f) if d < c else -(d - c) / (b - c), -1, 1))
            abre *= min(1, (y - 128) / 12)
        t = np.linspace(abre, 2 * math.pi - abre, col)
        s, k = np.sin(t), np.cos(t)
        e = 2 / casca.N
        dx = w * np.sign(s) * np.abs(s) ** e
        prof = np.where(k > 0, c - (c - f) * np.abs(k) ** e, c + (b - c) * np.abs(k) ** e)
        dx, prof, yy = para_fora(dx, prof, np.full(col, y), -3.0)
        v += [P(MEIO + a, p, q) for a, p, q in zip(dx, prof, yy)]
    o = objeto("cabelo_touca", v, grade(len(ys), col) + [tuple(range(col))], [mat], contorno=3.2)
    import bmesh
    m = bmesh.new()
    m.from_mesh(o.data)
    bmesh.ops.remove_doubles(m, verts=m.verts, dist=0.002)
    m.to_mesh(o.data)
    m.free()
    uv_cabelo(o)


def folha(nome, esquerda, direita, sobe, mat, n=44, m=9, projeta=casca.da_frente, enfia=0):
    """Mecha da franja: preenche o espaço entre duas beiras traçadas num desenho (o de frente, se projeta não disser outro)."""
    e, d = linha(esquerda, n), linha(direita, n)
    fino, cima, baixo = [], [], []
    for i in range(n):
        larg = np.linalg.norm(e[i] - d[i])
        t = np.linspace(0, 1, m)
        p = e[i] * (1 - t[:, None]) + d[i] * t[:, None]
        dx, prof = np.empty(m), np.empty(m)
        for k in range(m):
            dx[k], prof[k] = projeta(p[k, 0], p[k, 1])
        s = i / (n - 1)
        raiz = min(1, s / 0.12)
        fundo = sobe * raiz - enfia * max(0, 1 - s / 0.4) ** 1.5     # enfia: a raiz nasce por baixo do cabelo, sem corte
        alto = fundo + min(larg * 0.20, 9) * np.sin(np.pi * t) ** 0.7
        a = para_fora(dx, prof, p[:, 1], alto)
        b = para_fora(dx[::-1], prof[::-1], p[::-1, 1], np.full(m, fundo - 2.5 * (1 - s ** 6)))
        fino += [1 - 0.75 * max(0, (s - 0.86) / 0.14)] * (2 * m)
        cima.append(np.stack(a, 1))
        baixo.append(np.stack(b, 1))
    anel = np.concatenate([np.array(cima), np.array(baixo)], 1)
    for _ in range(14):             # tira as ondas da beira, onde a casca vira para o lado
        anel[1:-1] = (anel[:-2] + 2 * anel[1:-1] + anel[2:]) / 4
    v = [P(MEIO + x, q, y) for x, q, y in anel.reshape(-1, 3)]
    uv_cabelo(objeto("cabelo_" + nome, v, grade(n, 2 * m, True, True), [mat], contorno=2.8, fino=fino))


def mecha(nome, pontos, larguras, mat, grosso=0.5, contorno=2.8, pousa=None, enfia=16, detalhe=None, sinal=1, medida=False):
    """Mecha solta, de corte em lente. pontos: x, profundidade, y. pousa: o Apoio onde ela deita, pela frente (sinal 1) ou por trás (-1)."""
    n = 60
    c = linha(pontos, n)
    onde = np.linspace(0, 1, len(larguras))
    if medida:                      # cada largura vale no ponto de mesmo número
        onde = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.array(pontos, float), axis=0), axis=1))]
        onde /= onde[-1]
    l = suave(onde, larguras, np.linspace(0, 1, n))
    grossos = grosso * (1 - 0.45 * np.clip((c[:, 2] - 460) / 90, 0, 1)) if pousa else np.full(n, grosso)     # deitada, ela é mais fina
    if pousa:
        prof = c[:, 1] * sinal
        for i, (k, g) in enumerate(zip(l, grossos)):
            for beira in (-0.75, 0, 0.75):      # nem o meio nem as beiras podem entrar no suéter
                d = pousa.fundo(c[i, 0] + beira * k, c[i, 2], sinal)
                if d is not None:
                    prof[i] = min(prof[i], d * sinal - 5 - k * g * (0.6 if beira else 1))
        for _ in range(60):
            prof[1:-1] = np.minimum(prof[1:-1], (prof[:-2] + 2 * prof[1:-1] + prof[2:]) / 4)
        prof = prof * sinal
        c[:, 1] = prof
    # A raiz nasce fina e enfiada no cabelo de baixo, para não aparecer cortada.
    s = np.clip(1 - np.linspace(0, 1, n) / 0.22, 0, 1) ** 1.5
    l = l * (1 - 0.7 * s)
    centro = np.array([MEIO, 545.0])
    dir_ = c[:, :2] - centro
    c[:, :2] -= dir_ / np.linalg.norm(dir_, axis=1)[:, None] * (enfia * s)[:, None]
    q = np.array([P(*p) for p in c])
    fora = np.stack([c[:, 0] - MEIO, (c[:, 1] - 545) * 0.8, np.zeros(n)], 1)
    fora /= np.linalg.norm(fora, axis=1)[:, None]
    if pousa:                       # no peito a mecha deita e fica de cara para a frente
        fora[:, 1] -= sinal * 1.3 * np.clip((c[:, 2] - 415) / 110, 0, 1)
        fora /= np.linalg.norm(fora, axis=1)[:, None]
    if pousa:                       # deitada por cima da gola ela anda para a frente: a face de fora passa a ser a de cima
        anda = np.gradient(q, axis=0)
        anda /= np.linalg.norm(anda, axis=1)[:, None]
        cima = np.clip((anda * fora).sum(1) / 0.8, 0, 1)[:, None]
        fora = fora * (1 - cima) + np.array([0, 0, 1.0]) * cima
        for _ in range(4):
            fora[1:-1] = (fora[:-2] + 2 * fora[1:-1] + fora[2:]) / 4
        fora /= np.linalg.norm(fora, axis=1)[:, None]
    lar, alt = np.maximum(l, 0.15) / 100, np.maximum(l * grossos, 0.15) / 100
    v, f = tubo(q, lar, alt, fora, 18)
    fino = np.repeat(1 - 0.75 * np.clip((np.linspace(0, 1, n) - 0.88) / 0.12, 0, 1), 18)
    uv_cabelo(objeto("cabelo_" + nome, v, f, [mat], contorno=contorno, fino=fino))
    if detalhe:
        detalha(nome, q, lar, alt, fora, detalhe)


def detalha(nome, q, lar, alt, fora, detalhe):
    """Riscos, cunhas de sombra e brilho pousados na face de fora de uma mecha."""
    n = len(q)
    t = np.gradient(q, axis=0)
    t /= np.linalg.norm(t, axis=1)[:, None]
    a = np.cross(t, fora)
    a /= np.linalg.norm(a, axis=1)[:, None]
    b = np.cross(a, t)

    def em(s, u, alto=0.012):
        k = np.clip(s, 0, 1) * (n - 1)
        def pega(m):
            return np.array([np.interp(k, range(n), m[:, j]) for j in range(3)])
        return pega(q) + pega(a) * u * np.interp(k, range(n), lar) + pega(b) * (math.sqrt(1 - u * u) * np.interp(k, range(n), alt) + alto)

    tinta, sombra, brilho = [bpy.data.materials[k] for k in ("cabelo_tinta", "cabelo_sombra", "cabelo_brilho")]
    for i, (s0, s1, u0, u1, cunha) in enumerate(detalhe.get("riscos", [])):
        ss, k = np.linspace(s0, s1, 40), np.linspace(0, 1, 40)
        us = u0 + (u1 - u0) * k
        c = np.array([em(s, u) for s, u in zip(ss, us)])
        r = np.maximum(0.011 * np.sin(np.pi * np.clip(k * 0.95 + 0.03, 0, 1)), 0.0008)
        v, f = tubo(c, r, r, (0, 1, 0.01), 6)
        objeto(f"cabelo_{nome}_risco{i}", v, f, [tinta])
        if cunha:
            v = [em(s, np.clip(u + cunha * math.sin(math.pi * kk ** 1.3) * w, -.97, .97), 0.008) for s, u, kk in zip(ss, us, k) for w in np.linspace(0, 1, 5)]
            objeto(f"cabelo_{nome}_cunha{i}", v, grade(40, 5), [sombra])
    for i, (s0, s1, u0, u1) in enumerate(detalhe.get("brilhos", [])):
        cima = np.interp(np.linspace(0, 1, 25), [0, .1, .25, .42, .5, .68, .85, .95, 1], [.3, .42, .38, 0, .32, .42, .2, 0, .4])
        baixo = np.interp(np.linspace(0, 1, 25), [0, .1, .2, .35, .5, .6, .75, .92, 1], [.6, .75, 1, .66, .62, .95, .64, .6, 1])
        v = [em(s0 + (s1 - s0) * (x + (y - x) * w), u0 + (u1 - u0) * k, 0.013) for x, y, k in zip(cima, baixo, np.linspace(0, 1, 25)) for w in np.linspace(0, 1, 24)]
        objeto(f"cabelo_{nome}_brilho{i}", v, grade(25, 24), [brilho])


# Onde vão os detalhes nas mechas grandes: começo e fim ao longo dela (0 a 1), posição na largura (-1 a 1), largura da cunha.
_CORPO = {"riscos": [(0.12, 0.62, 0.35, 0.10, -0.22), (0.30, 0.92, -0.35, 0.05, 0.25), (0.45, 0.80, 0.62, 0.45, 0), (0.05, 0.40, -0.45, -0.60, 0)], "brilhos": [(0.44, 0.60, -0.62, 0.52)]}
_ROSTO = {"riscos": [(0.28, 0.72, 0.30, 0.0, 0), (0.45, 0.85, -0.35, 0.2, 0.25)], "brilhos": [(0.34, 0.46, -0.1, 0.35)]}
DETALHES = {"corpo_d": _CORPO, "corpo_e": _CORPO, "rosto_d": _ROSTO, "rosto_e": _ROSTO}


def faz_cabelo(mat, apoio):
    chapado("cabelo_tinta", COR["cabelo_t"])
    chapado("cabelo_sombra", COR["cabelo_s"])
    chapado("cabelo_brilho", COR["cabelo_b"])
    touca(mat)
    for nome, (e, d, sobe) in casca.FRANJA.items():
        folha(nome, e, d, sobe, mat)
    for nome, (frente, tras, sobe) in casca.FRANJA_LADO.items():
        folha(nome + "_d", frente, tras, sobe, mat, projeta=lambda p, y: casca.do_lado(p, y, 1), enfia=16)
        folha(nome + "_e", tras, frente, sobe, mat, projeta=lambda p, y: casca.do_lado(p, y, -1), enfia=16)
    for nome, (pontos, larguras) in casca.MECHAS.items():
        fio = nome.startswith("fio")
        mecha(nome, pontos, [k * (1 if fio else 1.28 if nome.startswith("corpo") else 1.12) for k in larguras], mat, 0.8 if fio else 0.45, 1.6 if fio else 2.8, pousa=apoio, medida=nome.startswith(("corpo", "ponta")), enfia=8 if fio else 20, detalhe=DETALHES.get(nome))
    for k, (x0, x1, x2, fim, larg) in enumerate(casca.TRAS):
        fim = 430 + (fim - 430) * 1.25          # nas costas, a ponta quase chega à barra da gola
        pontos = []
        for x, y, sobe in ((x0, 225, -4), (x0, 290, 0), ((x0 + x1) / 2, 360, 1 + 5 * (k % 2)), (x1, 430, 2 + 7 * (k % 2)), (x1 * .55 + x2 * .45 + (9 if x2 > 513 else -9), (430 + fim) / 2 + 15, 3 + 5 * (k % 2)), (x2, fim, 6)):
            dx, d = casca.de_tras(MEIO + (x - 513) / 0.88, y)
            pontos.append((MEIO + float(dx), float(d) + sobe, y))
        mecha(f"tras_{k}", pontos, [larg * .8, larg * .98, larg * 1.05, larg * .98, larg * .55, 1], mat, 0.42, pousa=apoio, enfia=26, sinal=-1)
    # Fio arrepiado no alto da cabeça.
    arco = [(521, 432, 74), (509, 440, 53), (490, 450, 45), (465, 460, 52), (437, 470, 74)]
    mecha("fio_alto", arco, [3, 5, 6, 4, 1], mat, 0.8, 1.6)


# ---------------------------------------------------------------- estúdio
def estudio(tamanho):
    c = bpy.context.scene
    c.render.engine = "BLENDER_EEVEE"
    c.render.resolution_x = c.render.resolution_y = tamanho
    c.render.film_transparent = True
    c.render.image_settings.file_format = "PNG"
    c.render.image_settings.color_mode = "RGBA"
    c.view_settings.view_transform = "Standard"
    c.view_settings.look = "None"
    c.eevee.taa_render_samples = 32
    mundo = bpy.data.worlds.new("mundo")
    c.world = mundo
    luz = bpy.data.lights.new("sol", "SUN")
    luz.energy, luz.angle = 3.0, 0.0
    o = bpy.data.objects.new("sol", luz)
    c.collection.objects.link(o)
    cam = bpy.data.cameras.new("camera")
    cam.type, cam.ortho_scale, cam.clip_end = "ORTHO", 10.24, 100
    oc = bpy.data.objects.new("camera", cam)
    c.collection.objects.link(oc)
    c.camera = oc
    return oc


def fotografa(cam, graus, arquivo, recorte=None, altura=0.0):
    """graus: 0 é de frente, 90 é o rosto olhando para a esquerda da foto."""
    a = math.radians(graus)
    # O centro da foto é o pixel 512,512 dos desenhos.
    lado = (512 - MEIO) / 100 * math.cos(a) + (512 - FUNDO0) / 100 * math.sin(a)
    r = np.array([math.cos(a), math.sin(a), 0])
    d = np.array([math.sin(a), -math.cos(a), 0])
    alto = (QUEIXO - 512) / 100
    cam.data.ortho_scale = 10.24
    if recorte:
        cx, cy, larg = recorte
        cam.data.ortho_scale = larg / 100
        lado += (cx - 512) / 100
        alto += (512 - cy) / 100
    e = math.radians(altura)            # câmera um pouco acima, como se ela baixasse a cabeça
    alvo = r * lado + np.array([0, 0, alto])
    cam.location = alvo + d * 30 * math.cos(e) + np.array([0, 0, 30 * math.sin(e)])
    cam.rotation_euler = (math.pi / 2 - e, 0, a)
    # A luz acompanha a câmera, como nos desenhos: cada vista é iluminada de cima, pela esquerda.
    from mathutils import Matrix, Vector
    dir_ = Matrix.Rotation(a, 3, "Z") @ Vector((0.34, 0.90, -0.66))
    v = bpy.data.materials["rosto"].node_tree.nodes["para_a_luz"]
    for k in range(3):
        v.inputs[k].default_value = -dir_.normalized()[k]
    bpy.data.objects["sol"].rotation_euler = dir_.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.render.filepath = arquivo
    bpy.ops.render.render(write_still=True)


def main():
    saida, *resto = sys.argv[sys.argv.index("--") + 1:]
    pose = next((r for r in resto if r in ("notebook", "celular", "cafe", "toctoc")), "")
    notebook, no_celular = pose in ("notebook", "cafe"), pose == "celular"
    resto = [r for r in resto if r != pose]
    vistas = (resto[0] if resto else "0,45,90,180").split(",")
    tamanho = int(resto[1]) if len(resto) > 1 else 1024
    bpy.ops.wm.read_factory_settings(use_empty=True)
    tinta = chapado("contorno", COR["traco"], some_atras=True)
    tinta2 = chapado("tinta", COR["traco"])
    pele = chapado("pele", COR["pele"])
    pele_luz = desenho("pele_luz", COR["pele"], COR["pele_s"])
    pele_s = chapado("pele_sombra", COR["pele_s"])
    aro = desenho("aro", COR["aro"], COR["aro_s"], 0.2)
    brilho = chapado("brilho", COR["brilho"])

    def vidro(n, l):
        t, e, m = n.new("ShaderNodeBsdfTransparent"), n.new("ShaderNodeEmission"), n.new("ShaderNodeMixShader")
        m.inputs[0].default_value = 0.002
        l.new(t.outputs[0], m.inputs[1])
        l.new(e.outputs[0], m.inputs[2])
        return m.outputs[0]
    v = material("vidro", vidro)
    v.surface_render_method = "BLENDED"

    faz_cabeca(textura("rosto", os.path.join(os.path.abspath(saida), "rosto.png")), pele)
    faz_pescoco(pele_luz)
    faz_linha_mandibula(tinta2)
    for lado in (-1, 1):
        faz_orelha(lado, pele, pele_s, tinta2)
    faz_oculos(aro, tinta2, v, brilho)
    trico = os.path.join(os.path.abspath(saida), "sueter.png")
    apoio = Apoio(faz_sueter(material_sueter(trico), [material_sueter(trico, "antebraco_" + k) for k in "ed"] if notebook else None, no_celular))
    if notebook:
        faz_notebook()
    if no_celular:
        unha = chapado("unha", COR["unha"])
        for lado in "de":
            faz_mao(lado, pele_luz, tinta2, unha, celular.mao(lado), celular.UNHAS[lado])
        faz_celular(tinta2)
    if pose == "cafe":
        faz_mao("d", pele_luz, tinta2, chapado("unha", COR["unha"]), celular.campo_da_mao(cafe.PUNHO, cafe.dedos()), cafe.unhas())
        chapado("sueter_avesso", COR["sueter_s"])
        faz_punho("e", cafe.BARRA, bpy.data.materials["sueter"], (0, 0, 1), (29, 28, 27))
        faz_caneca()
    if pose == "toctoc":
        faz_mao("d", pele_luz, tinta2, None, celular.campo_da_mao(toctoc.PUNHO, toctoc.DEDOS), [])
        chapado("sueter_avesso", COR["sueter_s"])
        faz_manga_erguida(-1, bpy.data.materials["sueter"], toctoc.ANTEBRACO, toctoc.BARRA)
        faz_batida(tinta2)
    faz_cabelo(material_cabelo(os.path.join(os.path.abspath(saida), "cabelo.png")), apoio)
    for o in bpy.data.objects:
        if o.name.startswith(("vidro", "reflexo", "aro", "ponte", "haste", "ponta", "pino", "linha", "pescoco", "notebook", "unha", "celular_", "caneca", "batida")):
            o.visible_shadow = False
    if pose == "cafe":              # a sombra dos dedos mancharia o cabelo do outro lado
        bpy.data.objects["mao_d"].visible_shadow = False
    cam = estudio(tamanho)
    os.makedirs(saida, exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.abspath(saida), f"busto{pose and '_' + pose}.blend"))
    for g in vistas:
        nu = g.startswith("n")          # n45: sem o cabelo
        perto = "z" in g                # 45z: só o rosto
        graus, _, altura = g.strip("n").replace("z", "").partition("a")   # 45a10: câmera 10 graus acima
        for o in bpy.data.objects:
            if o.name.startswith("cabelo_"):
                o.hide_render = nu
        fotografa(cam, float(graus), os.path.join(os.path.abspath(saida), f"foto_{g}{pose and '_' + pose}.png"), (512, 320, 520) if perto else None, float(altura or 0))


if __name__ == "__main__":
    main()
