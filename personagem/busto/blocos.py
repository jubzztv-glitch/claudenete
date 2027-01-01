"""Formato sem perdas para busto.zip e figurino.zip. Também converte ZIPs antigos.

python personagem/busto/blocos.py origem destino
As pastas são distintas para que o original continue disponível para comparação.
"""
import hashlib
import json
import os
import struct
import sys
import tempfile
import zipfile
from collections import defaultdict
from pathlib import Path

import numpy as np

INDICE = "blocos.json"
LADO = 64
PASSO, LISO = 8, 6


def poupa(a):
    """Arredonda de oito em oito só as beiras suavizadas, onde ninguém percebe: o arquivo cai quase pela metade."""
    v, muda = a.astype(np.int16), np.zeros(a.shape[:2], np.int16)
    for eixo in (0, 1):
        d = np.abs(np.diff(v, axis=eixo)).max(-1)
        for lado in ((0, 1), (1, 0)):
            folga = [(0, 0), (0, 0)]
            folga[eixo] = lado
            muda = np.maximum(muda, np.pad(d, folga))
    r = np.clip((v + PASSO // 2) // PASSO * PASSO, 0, 255)
    r = np.where(v >= 255 - PASSO // 2, 255, r)
    return np.where((muda > LISO)[..., None], r, v).astype(np.uint8)


class Blocos:
    """Guarda uma vez cada trecho idêntico na mesma posição, inclusive entre cortes."""
    def __init__(self, temporario):
        self.dados = temporario
        self.trechos = {}
        self.quadros = {}

    def adicionar(self, nome, dados, largura, altura, canais):
        imagem = np.frombuffer(dados, np.uint8).reshape(altura, largura, canais)
        imagem = np.pad(imagem, ((0, -altura % LADO), (0, -largura % LADO), (0, 0)))
        blocos = imagem.reshape(imagem.shape[0] // LADO, LADO, -1, LADO, canais)
        blocos = blocos.transpose(0, 2, 1, 3, 4).reshape(-1, LADO * LADO * canais)
        self.quadros[nome] = []
        for posicao in np.flatnonzero(blocos.any(axis=1)):
            trecho = blocos[posicao]
            chave = (posicao, hashlib.blake2b(trecho, digest_size=16).digest())
            if chave not in self.trechos:
                self.trechos[chave] = (self.dados.tell(), len(trecho), [])
                self.dados.write(trecho)
            self.trechos[chave][2].append(nome)

    def gravar(self, pacote):
        # Agrupar por conjunto de usuários evita abrir um fluxo ZIP para cada bloco.
        grupos = defaultdict(list)
        for (posicao, _), (inicio, tamanho, nomes) in self.trechos.items():
            grupos[tuple(nomes)].append((posicao, inicio, tamanho))
        for i, (nomes, partes) in enumerate(grupos.items()):
            for nome in nomes:
                self.quadros[nome].append(i)
            with pacote.open(f"b/{i}", "w") as saida:
                for posicao, inicio, tamanho in partes:
                    self.dados.seek(inicio)
                    saida.write(struct.pack("<H", posicao))
                    saida.write(self.dados.read(tamanho))
        pacote.writestr(INDICE, json.dumps(dict(versao=1, lado=LADO, quadros=self.quadros),
                                          separators=(",", ":")))


def dimensoes(nome, ficha):
    if "/tapado_" in nome:
        x, y, direita, base = ficha["rosto"]
        return direita - x, base - y, 4
    return ficha["largura"], ficha["altura"], 2 if nome.startswith("roupas/") else 4


def compactar(destino, entradas, fichas):
    """Aceita um iterador, sem reter todas as imagens descomprimidas na RAM."""
    meio = destino.with_suffix(".parte")
    with tempfile.TemporaryFile(dir=destino.parent) as temp, zipfile.ZipFile(
            meio, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        blocos = Blocos(temp)
        for nome, dados in entradas:
            if "/liso_" in nome or "/tapado_" in nome:
                ficha = fichas[nome.split("/")[-2]]
                blocos.adicionar(nome, dados, *dimensoes(nome, ficha))
            else:
                z.writestr(nome, dados)
        blocos.gravar(z)
    os.replace(meio, destino)


def converter(origem, destino):
    if origem.resolve() == destino.resolve():
        raise ValueError("Escolha outra pasta para a saída")
    destino.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(origem / "busto.zip") as z:
        fichas = {n.split("/")[0]: json.loads(z.read(n)) for n in z.namelist() if n.endswith("/sequencia.json")}
    for arquivo in ("busto.zip", "figurino.zip"):
        if not (origem / arquivo).exists():
            continue
        with zipfile.ZipFile(origem / arquivo) as z:
            if INDICE in z.namelist():
                raise ValueError(f"{arquivo} já usa blocos")
            compactar(destino / arquivo, ((n, z.read(n)) for n in z.namelist()), fichas)
        print(arquivo, (destino / arquivo).stat().st_size, flush=True)


if __name__ == "__main__":
    converter(Path(sys.argv[1]), Path(sys.argv[2]))
