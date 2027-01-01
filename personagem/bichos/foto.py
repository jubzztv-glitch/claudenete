"""Fotografa um bicho parado, em algumas caras, para conferir a aparência. Com "estrela:persa", a outra pelagem.

Uso: blender -b --factory-startup -P foto.py -- <pasta dos mapas e da saída> <bicho> [cara ...]
"""
import importlib
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import estudio
from pecas import mostra

CARAS = dict(
    neutra=dict(olhos="aberto", boca="fechada"), feliz=dict(olhos="feliz", sob="alta", boca="aberta"),
    triste=dict(olhos="triste", sob="triste", boca="triste", lagrima=True), foco=dict(olhos="foco", sob="foco", boca="fechada"),
    curiosa=dict(olhos="aberto", sob="alta", boca="fala2"), dorme=dict(olhos="fechado", boca="fechada"), meio=dict(olhos="meio", boca="fechada"), tonta=dict(olhos="tonto1", sob="triste", boca="aberta"))


def veste(b, olhos="aberto", sob="normal", boca="fechada", lagrima=False):
    """Deixa à vista só as peças desta cara."""
    for grupo, qual in ((b["olhos"], olhos), (b["boca"], boca)):
        for nome, pecas in grupo.items():
            mostra(pecas, nome == qual)
    e, d = sob if isinstance(sob, tuple) else (sob, sob)
    for lado, qual in (("sob_e", e), ("sob_d", d)):
        for nome, pecas in b.get(lado, {}).items():
            mostra(pecas, nome == qual)
    mostra(b["lagrima"], lagrima)


if __name__ == "__main__":
    pasta, nome, *caras = sys.argv[sys.argv.index("--") + 1:]
    nome, _, pelagem = nome.partition(":")
    estudio.estudio()
    m = importlib.import_module(nome)
    b = m.monta(pasta, pelagem) if pelagem else m.monta(pasta)
    cores = m.PERSA if pelagem == "persa" else m.CORES
    for cara in caras or CARAS:
        veste(b, **CARAS[cara])
        fixo, pelo = estudio.foto(pasta)
        for i, cor in enumerate(cores if cara == (caras or list(CARAS))[0] else cores[:1]):
            estudio.grava_png(os.path.join(pasta, f"{nome}{pelagem}_{cara}{'_' + cor['id'] if i else ''}.png"), estudio.pinta(fixo, pelo, cor["tons"]))
