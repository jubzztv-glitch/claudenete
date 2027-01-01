"""Ferramentas dos bichos no Blender: câmera, luz de duas cores, traço e peças simples.

Tudo é medido em pontos do desenho de 1024 x 976, com x para a direita, y para baixo e z na direção de quem olha.
Cada foto sai em duas camadas, no formato que app/Bicho.cs soma:
  fixo  o que não muda de cor: traço, olhos, nariz, coleira, objetos
  pelo  quanto entra de cada um dos quatro tons da pelagem, já com a sombra
Por isso uma foto serve para todas as cores.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Vector

from estudio2d import linha, suave

LARG, ALT = 704, 671
TRACO = (30, 16, 18)
SOMBRA = 0.74                       # quanto a cor da pelagem escurece na sombra
TINTA = (9, 2, 13)                  # e o arroxeado que a sombra ganha


def P(x, y, z=0.0):
    return ((x - 512) / 100, -z / 100, (488 - y) / 100)


def estudio(amostras=24):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    c = bpy.context.scene
    c.render.engine = "BLENDER_EEVEE"
    c.render.resolution_x, c.render.resolution_y = LARG, ALT
    c.render.film_transparent = True
    c.render.image_settings.media_type = "MULTI_LAYER_IMAGE"
    c.render.image_settings.file_format = "OPEN_EXR_MULTILAYER"
    c.render.image_settings.color_depth = "16"
    c.view_settings.view_transform = "Raw"
    c.eevee.taa_render_samples = amostras
    c.render.dither_intensity = 0
    camada = c.view_layers[0]
    a = camada.aovs.add()
    a.name, a.type = "pelo", "COLOR"
    b = camada.aovs.add()
    b.name, b.type = "quarto", "VALUE"
    c.world = bpy.data.worlds.new("mundo")
    c.world.color = (0, 0, 0)
    luz = bpy.data.lights.new("sol", "SUN")
    luz.energy, luz.angle = 3.0, 0.0
    sol = bpy.data.objects.new("sol", luz)
    sol.rotation_euler = Vector((0.34, 0.90, -0.66)).to_track_quat("-Z", "Y").to_euler()
    c.collection.objects.link(sol)
    cam = bpy.data.cameras.new("camera")
    cam.type, cam.ortho_scale, cam.clip_end = "ORTHO", 10.24, 100
    oc = bpy.data.objects.new("camera", cam)
    oc.location, oc.rotation_euler = (0, -40, 0), (math.pi / 2, 0, 0)
    c.collection.objects.link(oc)
    c.camera = oc
    material("contorno", cor=TRACO, chapado=True, avesso=True)
    return c


# ---------------------------------------------------------------- materiais
def material(nome, cor=None, sombra=None, pesos=None, mapa=None, corte=0.30, chapado=False, avesso=False):
    """cor fixa (e a da sombra), ou pesos dos quatro tons. mapa: arquivo com três tons pintados; o alfa é o traço."""
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    m.use_backface_culling = m.use_backface_culling_shadow = avesso
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()

    def no(tipo, **k):
        o = n.new("ShaderNode" + tipo)
        for c, v in k.items():
            setattr(o, c, v)
        return o

    def liga(v, entrada):
        if hasattr(v, "links"):
            l.new(v, entrada)
        else:
            entrada.default_value = v

    def mistura(f, a, b):
        x = no("Mix", data_type="RGBA")
        liga(f, x.inputs[0])
        liga(a, x.inputs[6])
        liga(b, x.inputs[7])
        return x.outputs[2]

    def rgba(c):
        return (*[v / 255 for v in c], 1.0)

    luz = 1.0
    if not chapado:
        d, s, r = no("BsdfDiffuse"), no("ShaderToRGB"), no("MapRange")
        d.inputs["Color"].default_value = (1, 1, 1, 1)
        l.new(d.outputs[0], s.inputs[0])
        r.inputs["From Min"].default_value, r.inputs["From Max"].default_value = corte, corte + 0.03
        l.new(s.outputs[0], r.inputs["Value"])
        luz = r.outputs[0]
    zero = (0, 0, 0, 1)
    quarto = 0.0
    if pesos is None and mapa is None:
        fixo = mistura(luz, rgba(sombra or cor), rgba(cor))
        pelo = zero
    else:
        fixo = mistura(luz, rgba(TINTA), zero)
        if mapa:
            t = no("TexImage")
            t.image = bpy.data.images.load(mapa)
            t.image.colorspace_settings.name = "Non-Color"
            t.image.alpha_mode = "CHANNEL_PACKED"
            t.extension = "EXTEND"
            tons = t.outputs["Color"]
        else:
            tons, quarto = (*pesos[:3], 1.0), float(pesos[3])
        escuro = no("VectorMath", operation="SCALE")
        liga(tons if hasattr(tons, "links") else tons[:3], escuro.inputs[0])
        escuro.inputs["Scale"].default_value = SOMBRA
        pelo = mistura(luz, escuro.outputs[0], tons)
        if mapa:                                   # o que falta para completar os três tons é o quarto
            fixo = mistura(t.outputs["Alpha"], fixo, rgba(TRACO))
            pelo = mistura(t.outputs["Alpha"], pelo, zero)
            soma = no("VectorMath", operation="DOT_PRODUCT")
            l.new(tons, soma.inputs[0])
            soma.inputs[1].default_value = (-1, -1, -1)
            resto, claro = no("Math", operation="ADD", use_clamp=True), no("MapRange")
            l.new(soma.outputs["Value"], resto.inputs[0])
            resto.inputs[1].default_value = 1
            claro.inputs["To Min"].default_value = SOMBRA
            liga(luz, claro.inputs["Value"])
            vezes, limpa, menos = no("Math", operation="MULTIPLY"), no("Math", operation="MULTIPLY"), no("Math", operation="SUBTRACT")
            menos.inputs[0].default_value = 1
            l.new(t.outputs["Alpha"], menos.inputs[1])
            l.new(resto.outputs[0], vezes.inputs[0])
            l.new(claro.outputs[0], vezes.inputs[1])
            l.new(vezes.outputs[0], limpa.inputs[0])
            l.new(menos.outputs[0], limpa.inputs[1])
            quarto = limpa.outputs[0]
    e = no("Emission")
    liga(fixo, e.inputs["Color"])
    l.new(e.outputs[0], no("OutputMaterial").inputs["Surface"])
    a, b = no("OutputAOV", aov_name="pelo"), no("OutputAOV", aov_name="quarto")
    liga(pelo, a.inputs["Color"])
    liga(quarto, b.inputs["Value"])
    return m


# ---------------------------------------------------------------- peças
def objeto(nome, verts, faces, mat, contorno=0.0, pai=None, uv=None, liso=True):
    """verts em pontos do desenho."""
    me = bpy.data.meshes.new(nome)
    me.from_pydata([P(*v) for v in verts], [], [tuple(map(int, f)) for f in faces])
    me.materials.append(mat)
    if liso:
        me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool))
    if uv is not None:
        camada = me.uv_layers.new(name="frente")
        cantos = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", cantos)
        camada.data.foreach_set("uv", np.asarray(uv, np.float32)[cantos].ravel())
    me.validate()
    o = bpy.data.objects.new(nome, me)
    bpy.context.collection.objects.link(o)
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
        s.material_offset, s.use_quality_normals = 1, True
    if pai:
        prende(o, pai)
    return o


def no(nome, x, y, z=0, pai=None):
    """Uma junta: o que estiver preso nela gira em volta deste ponto."""
    o = bpy.data.objects.new(nome, None)
    o.location = P(x, y, z)
    bpy.context.collection.objects.link(o)
    o.rotation_mode = "XYZ"
    bpy.context.view_layer.update()
    if pai:
        prende(o, pai)
    return o


def prende(o, pai):
    bpy.context.view_layer.update()
    o.parent = pai
    o.matrix_parent_inverse = pai.matrix_world.inverted()
    bpy.context.view_layer.update()


def grade(lin, col, tampa=True):
    f = [(i*col + j, i*col + (j+1) % col, (i+1)*col + (j+1) % col, (i+1)*col + j) for i in range(lin-1) for j in range(col)]
    return f + [tuple(range(col)), tuple(range((lin-1)*col, lin*col))] if tampa else f


def torno(nome, cortes, mat, contorno=4.0, pai=None, n=44, linhas=46, uv=None):
    """Forma empilhada em y. cortes: y, centro x, meia largura, z da frente, z de trás, quadratura (2 é elipse)."""
    c = np.array(cortes, float)
    t = (1 - np.cos(np.linspace(0, math.pi, linhas))) / 2      # mais linhas nas pontas
    y = c[0, 0] + (c[-1, 0] - c[0, 0]) * t
    cx, w, f, b, q = [suave(c[:, 0], c[:, k] ** (2 if k == 2 else 1), y) for k in range(1, 6)]
    w = np.sqrt(np.maximum(w, 0))                                # pelo quadrado, o topo sai redondo em vez de pontudo
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    s, k = np.sin(a), np.cos(a)
    verts = []
    for i in range(linhas):
        e = 2 / q[i]
        x = cx[i] + w[i] * np.sign(s) * abs(s) ** e
        z = (f[i] + b[i]) / 2 + (f[i] - b[i]) / 2 * np.sign(k) * abs(k) ** e
        verts.append(np.stack([x, np.full(n, y[i]), z], 1))
    v = np.concatenate(verts)
    if uv:
        x0, y0, larg, alt = uv
        uv = np.stack([(v[:, 0] - x0) / larg, 1 - (v[:, 1] - y0) / alt], 1)
    return objeto(nome, v, grade(linhas, n), mat, contorno, pai, uv)


def bola(nome, x, y, z, rx, ry, rz, mat, contorno=4.0, pai=None, giro=0, n=36):
    lat = np.linspace(0, math.pi, n // 2 + 1)
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    g = math.radians(giro)
    v = []
    for p in np.clip(lat, 0.03, math.pi - 0.03):
        px, py, pz = rx * math.sin(p) * np.sin(a), np.full(n, -ry * math.cos(p)), rz * math.sin(p) * np.cos(a)
        v.append(np.stack([x + px * math.cos(g) - py * math.sin(g), y + px * math.sin(g) + py * math.cos(g), z + pz], 1))
    return objeto(nome, np.concatenate(v), grade(len(lat), n), mat, contorno, pai)


def tubo(nome, pontos, larg, grosso, mat, contorno=4.0, pai=None, n=20, passos=30, achata=(0, 0, 1), redondo=False):
    """Tubo por uma curva de pontos (x, y, z). larg no plano da tela; grosso na direção de achata."""
    u = np.linspace(0, 1, passos)
    if redondo:
        u = np.r_[np.linspace(0, .95, passos), .95 + .05 * np.sin(np.linspace(0, math.pi / 2, 9)[1:])]
    fina = linha(pontos, 400)
    c = np.stack([np.interp(u, np.linspace(0, 1, 400), fina[:, k]) for k in range(3)], 1)
    t = np.gradient(c, axis=0)
    t /= np.linalg.norm(t, axis=1)[:, None]
    a = np.cross(t, np.array(achata, float))
    a /= np.maximum(np.linalg.norm(a, axis=1), 1e-6)[:, None]
    b = np.cross(a, t)
    passos = len(u)
    lw = suave(np.linspace(0, 1, len(larg)), larg, u) if np.ndim(larg) else np.full(passos, larg)
    gw = suave(np.linspace(0, 1, len(grosso)), grosso, u) if np.ndim(grosso) else np.full(passos, grosso)
    ang = np.linspace(0, 2 * math.pi, n, endpoint=False)
    if redondo:                                             # fecha a ponta em meia bola
        fim = 1 - np.clip((u - .95) / .05, 0, 1) ** 2
        lw, gw = lw * np.sqrt(np.maximum(fim, .002)), gw * np.sqrt(np.maximum(fim, .002))
    v = (c[:, None] + a[:, None] * (np.cos(ang)[None, :, None] * lw[:, None, None]) + b[:, None] * (np.sin(ang)[None, :, None] * gw[:, None, None])).reshape(-1, 3)
    return objeto(nome, v, grade(passos, n), mat, contorno, pai)


def almofada(nome, contorno2d, z, grosso, mat, contorno=4.0, pai=None, meio=None, aneis=9, curva=None):
    """Uma figura plana estofada: orelhas, língua, pingentes. curva: função (x, y) que soma ao z e dobra a peça."""
    p = np.asarray(contorno2d, float)
    c = np.array(meio, float) if meio else p.mean(0)
    lisa = p                                                     # por dentro, as mechas da beira somem
    for _ in range(60):
        lisa = (np.roll(lisa, 1, 0) + 2 * lisa + np.roll(lisa, -1, 0)) / 4
    v = []
    lados = [(s, 1) for s in np.sin(np.linspace(0.06, math.pi / 2, aneis))] + [(s, -1) for s in np.sin(np.linspace(math.pi / 2, 0.06, aneis))[1:]]
    for s, lado in lados:
        q = c + (lisa + (p - lisa) * s ** 7 - c) * s
        alto = np.full(len(p), z + lado * grosso * math.sqrt(max(0, 1 - s * s)))
        if curva:
            alto = alto + curva(q[:, 0], q[:, 1])
        v.append(np.column_stack([q, alto]))
    return objeto(nome, np.concatenate(v), grade(len(lados), len(p)), mat, contorno, pai)


def chapa(nome, contorno2d, z, mat, pai=None):
    """Uma figura plana, virada para quem olha: olhos, boca, riscos. z: número ou função de (x, y)."""
    from mathutils.geometry import tessellate_polygon
    p = np.asarray(contorno2d, float)
    zs = [z(x, y) for x, y in p] if callable(z) else [z] * len(p)
    tri = tessellate_polygon([[Vector((x, y, 0)) for x, y in p]])
    o = objeto(nome, [(x, y, k) for (x, y), k in zip(p, zs)], tri, mat, 0, pai, liso=False)
    o.visible_shadow = False                # é desenho: não faz sombra no rosto
    return o


def frente_de(o, folga=3.0):
    """Função que dá o z da superfície de uma peça em (x, y), na pose em que foi feita."""
    from mathutils.bvhtree import BVHTree
    v = [o.matrix_world @ w.co for w in o.data.vertices]
    arvore = BVHTree.FromPolygons(v, [tuple(f.vertices) for f in o.data.polygons])
    perto = [0.0]

    def z(x, y):
        toque = arvore.ray_cast(Vector(P(x, y, 3000)), Vector((0, 1, 0)))[0]
        if toque is not None:
            perto[0] = -toque[1] * 100 + folga
        return perto[0]
    return z


# ---------------------------------------------------------------- foto
def foto(pasta):
    """Devolve (fixo BGRA com alfa pré-multiplicado, pelo com os quatro pesos), em bytes."""
    import OpenImageIO as oiio
    c = bpy.context.scene
    arquivo = os.path.join(pasta, f"_foto{os.getpid()}")      # cada Blender com o seu: eles rodam ao mesmo tempo
    c.render.filepath = arquivo
    bpy.ops.render.render(write_still=True)
    real = arquivo if os.path.exists(arquivo) else arquivo + ".exr"
    e = oiio.ImageInput.open(real)
    canais = {}
    while True:
        s = e.spec()
        d = e.read_image(e.current_subimage(), 0, 0, s.nchannels, oiio.FLOAT)
        for i, nome in enumerate(s.channelnames):
            canais[nome.split(".", 1)[-1]] = d[:, :, i]
        if not e.seek_subimage(e.current_subimage() + 1, 0):
            break
    e.close()
    os.remove(real)

    def acha(passe, canal):
        return next(v for k, v in canais.items() if k.endswith(f"{passe}.{canal}"))
    alfa = np.clip(acha("Combined", "A"), 0, 1)
    fixo = np.stack([acha("Combined", "B"), acha("Combined", "G"), acha("Combined", "R"), alfa], 2)
    quarto = next(v for k, v in canais.items() if "quarto" in k)
    pelo = np.stack([acha("pelo", "R"), acha("pelo", "G"), acha("pelo", "B"), quarto], 2)
    return [np.clip(np.round(np.minimum(x, alfa[..., None]) * 255), 0, 255).astype(np.uint8) for x in (fixo, pelo)]


def pinta(fixo, pelo, tons):
    """O que o app faz: soma os tons da pelagem. Devolve RGBA sem pré-multiplicar, para conferir."""
    t = np.asarray(tons, float)[:, ::-1]                       # de RGB para BGR
    cor = np.minimum(fixo[..., :3] + np.round(pelo.astype(float) @ t / 255), fixo[..., 3:])
    a = np.maximum(fixo[..., 3:], 1)
    return np.dstack([np.clip(cor / a * 255, 0, 255)[..., ::-1], fixo[..., 3]]).astype(np.uint8)


def grava_png(arquivo, rgba):
    import OpenImageIO as oiio
    s = oiio.ImageSpec(rgba.shape[1], rgba.shape[0], 4, oiio.UINT8)
    s.attribute("oiio:UnassociatedAlpha", 1)
    o = oiio.ImageOutput.create(arquivo)
    o.open(arquivo, s)
    o.write_image(np.ascontiguousarray(rgba))
    o.close()
