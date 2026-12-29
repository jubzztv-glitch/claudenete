"""Transforma a gravação de testes/filmar.sh na imagem animada do README (WebP: um quarto do peso do GIF, e o GitHub toca sozinho), com legenda embaixo e um anel em cada clique.

    python testes/legendar.py <pasta dos quadros q0001.png...> <momentos.txt> <saida.webp> [largura] [quadros por segundo]
"""
import glob, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

GRAVADO, BARRA, FUNDO, LARANJA = 20, 66, (14, 34, 40), (232, 112, 58)
LEGENDAS = {"trabalhando": "Três tarefas do Claude ao mesmo tempo", "terminou": "Uma terminou, e ela avisa qual",
            "conversas": "Clique no balãozinho para ver como está cada uma", "projetos": "Abra um projeto direto por ela",
            "terminal": "Escolheu o terminal? O Claude Code já abre na pasta"}

quadros = sorted(glob.glob(os.path.join(sys.argv[1], "q*.png")))
largura, fps = int((sys.argv[4:] or [960])[0]), int((sys.argv[5:] or [20])[0])
cenas, cliques = [], []
for linha in open(sys.argv[2], encoding="utf-8"):
    tipo, quando, *resto = linha.split()
    if tipo == "cena": cenas.append((float(quando), resto[0]))
    else: cliques.append((float(quando), int(resto[0]), int(resto[1])))
fonte = ImageFont.truetype(next(f for f in ("C:/Windows/Fonts/seguisb.ttf", "/usr/share/fonts/truetype/ubuntu/Ubuntu-M.ttf") if os.path.exists(f)), 27)

prontos, anterior = [], None
for i in range(0, len(quadros), GRAVADO // fps):
    t = i / GRAVADO
    nome = [n for q, n in cenas if q <= t + 0.05][-1]
    if nome == "fim": break
    filme = np.asarray(Image.open(quadros[i]).convert("RGB")).astype(np.int16)
    if anterior is not None:  # o que quase não mudou fica igual: sem isso, o chiado da gravação pesa no arquivo
        filme = np.where((np.abs(filme - anterior).max(axis=2) <= 3)[..., None], anterior, filme)
    anterior = filme
    im = Image.new("RGB", (filme.shape[1], filme.shape[0] + BARRA), FUNDO); im.paste(Image.fromarray(filme.astype(np.uint8)))
    d = ImageDraw.Draw(im)
    for q, x, y in cliques:
        if 0 <= t - q < 0.45:
            raio = 12 + 50 * (t - q); d.ellipse((x - raio, y - raio, x + raio, y + raio), outline=LARANJA, width=4)
    d.text((im.width // 2, im.height - BARRA // 2), LEGENDAS[nome], font=fonte, fill="white", anchor="mm")
    prontos.append(im.resize((largura, round(im.height * largura / im.width)), Image.LANCZOS))

prontos[0].save(sys.argv[3], save_all=True, append_images=prontos[1:], duration=1000 // fps, loop=0, quality=70, method=4)
print(f"{len(prontos)} quadros, {prontos[0].size}, {os.path.getsize(sys.argv[3]) / 1e6:.1f} MB")
