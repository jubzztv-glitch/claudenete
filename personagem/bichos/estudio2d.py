"""Curvas e contornos dos bichos. Só numpy: serve ao Blender e ao Python comum."""
import math
import re

import numpy as np


def suave(xs, ys, x):
    """Interpolação suave que não passa do ponto (cúbica monótona)."""
    xs, ys, x = np.asarray(xs, float), np.asarray(ys, float), np.asarray(x, float)
    h, d = np.diff(xs), np.diff(ys) / np.diff(xs)
    m = np.zeros_like(ys)
    m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(xs) - 1):
        if d[i - 1] * d[i] > 0:
            a, b = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
            m[i] = (a + b) / (a / d[i - 1] + b / d[i])
    i = np.clip(np.searchsorted(xs, x) - 1, 0, len(h) - 1)
    t = np.clip((x - xs[i]) / h[i], 0, 1)
    return ((2*t**3 - 3*t**2 + 1) * ys[i] + (t**3 - 2*t**2 + t) * h[i] * m[i]
            + (-2*t**3 + 3*t**2) * ys[i+1] + (t**3 - t**2) * h[i] * m[i+1])


def linha(pontos, n=24):
    """n pontos numa curva suave por todos os pontos dados."""
    p = np.array(pontos, float)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
    q = np.linspace(0, s[-1], n)
    return np.stack([suave(s, p[:, k], q) for k in range(p.shape[1])], 1)


def caminho(d, passos=14):
    """Os contornos de um caminho de SVG (M L H V C Q Z), como listas de pontos."""
    partes = re.findall(r"[MLHVCQZ]|-?\d*\.?\d+", d)
    i, cmd, saida, atual, p = 0, None, [], [], np.zeros(2)

    def num():
        nonlocal i
        i += 1
        return float(partes[i - 1])
    while i < len(partes):
        if partes[i].isalpha():
            cmd = partes[i]
            i += 1
            if cmd == "Z":
                saida.append(np.array(atual))
                atual = []
                continue
        if cmd == "M":
            if atual:
                saida.append(np.array(atual))
            p = np.array([num(), num()])
            atual, cmd = [p], "L"
        elif cmd in "LHV":
            p = np.array([num() if cmd != "V" else p[0], num() if cmd != "H" else p[1]])
            atual.append(p)
        else:
            q = [p] + [np.array([num(), num()]) for _ in range(3 if cmd == "C" else 2)]
            for t in np.linspace(0, 1, passos + 1)[1:]:
                u = 1 - t
                atual.append(u**3*q[0] + 3*u*u*t*q[1] + 3*u*t*t*q[2] + t**3*q[3] if cmd == "C" else u*u*q[0] + 2*u*t*q[1] + t*t*q[2])
            p = q[-1]
    if atual:
        saida.append(np.array(atual))
    return saida


def oval(cx, cy, rx, ry, n=48, giro=0):
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    x, y, g = rx * np.cos(a), ry * np.sin(a), math.radians(giro)
    return np.stack([cx + x * math.cos(g) - y * math.sin(g), cy + x * math.sin(g) + y * math.cos(g)], 1)


def faixa(pontos, larguras, n=28):
    """Um risco de pincel: contorno fechado em volta da curva, com a largura variando."""
    p = linha(pontos, n)
    w = suave(np.linspace(0, 1, len(larguras)), larguras, np.linspace(0, 1, n)) / 2
    t = np.gradient(p, axis=0)
    t /= np.maximum(np.linalg.norm(t, axis=1), 1e-6)[:, None]
    lado = np.stack([-t[:, 1], t[:, 0]], 1) * w[:, None]
    return np.r_[p + lado, (p - lado)[::-1]]
