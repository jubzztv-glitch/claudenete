"""Variações das malhas já montadas. Executado pelo Blender antes da animação."""
import math
import bpy
import montar_busto as b


def preparar(estilo):
    bpy.context.scene.eevee.taa_render_samples = 8
    # Encurtar também os traços, reflexos e sombras presos às mechas.
    for o in bpy.data.objects:
        if o.type != "MESH" or not o.name.startswith("cabelo_"):
            continue
        for v in o.data.vertices:
            y = b.QUEIXO - 100 * v.co.z
            if y > 355:
                v.co.z += (y - 355) * (.005 if estilo == "curto" else .007)
        o.data.update()
    if estilo == "curto":
        return
    assert estilo == "coques"
    for lado in (-1, 1):
        pontos = []
        for i in range(33):
            a = math.pi * (i + .01) / 32.02
            for j in range(64):
                t = j * math.tau / 64
                r = math.sin(a) * (94 + 3 * math.cos(8*t + 4*a))
                pontos.append(b.P(b.MEIO + lado * 169 + r * math.cos(t),
                                  610 + r * math.sin(t), 130 + 92 * math.cos(a)))
        o = b.objeto(f"cabelo_coque_{lado}", pontos, b.grade(33, 64, True, True),
                     [bpy.data.materials["cabelo"]], contorno=3.5)
        b.uv_cabelo(o)
