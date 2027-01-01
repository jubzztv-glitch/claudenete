"""O arquivo <id>.bicho, que o app baixa quando a pessoa escolhe o bicho. Quem lê é app/PacoteDeBicho.cs.

    "CLB1" | tamanho do índice comprimido e aberto (dois int32) | índice | grupos, um atrás do outro

O índice é JSON em Brotli: ficha (pelagens, sequências e cenas), grupos ([comprimido, aberto]) e quadros (nome: números dos grupos).
Cada grupo, em Brotli, é uma fila de ladrilhos de 64 x 64 pontos com a posição na frente (uint16): os que o mesmo conjunto
de imagens usa ficam juntos, então o corpo serve às nove caras de um quadro sem repetir.
"""
import json
import os
import struct
import tempfile
from collections import defaultdict
from concurrent.futures import ThreadPoolExecutor

import brotli

from blocos import LADO, Blocos, poupa

def grava(destino, ficha, imagens, juntos=12):
    """imagens: (nome, matriz de altura x largura x 4), uma por vez, para não encher a memória."""
    with tempfile.TemporaryFile(dir=destino.parent) as soltos, tempfile.TemporaryFile(dir=destino.parent) as prontos, ThreadPoolExecutor(juntos) as fila:
        blocos = Blocos(soltos)
        for nome, a in imagens:
            blocos.adicionar(nome, poupa(a).tobytes(), a.shape[1], a.shape[0], 4)
        grupos = defaultdict(list)
        for (posicao, _), (inicio, tamanho, nomes) in blocos.trechos.items():
            grupos[tuple(nomes)].append((posicao, inicio, tamanho))
        for i, nomes in enumerate(grupos):
            for nome in nomes:
                blocos.quadros[nome].append(i)

        def aberto(partes):
            saida = bytearray()
            for posicao, inicio, tamanho in partes:
                soltos.seek(inicio)
                saida += struct.pack("<H", posicao) + soltos.read(tamanho)
            return bytes(saida)
        tamanhos, partes = [], list(grupos.values())
        for i in range(0, len(partes), 96):
            crus = [aberto(p) for p in partes[i:i + 96]]
            for cru, b in zip(crus, fila.map(lambda c: brotli.compress(c, quality=11), crus)):
                tamanhos.append([len(b), len(cru)])
                prontos.write(b)
        indice = json.dumps(dict(ficha=ficha, lado=LADO, grupos=tamanhos, quadros=blocos.quadros), ensure_ascii=False, separators=(",", ":")).encode()
        curto = brotli.compress(indice, quality=11)
        meio = destino.with_suffix(".parte")
        with open(meio, "wb") as f:
            f.write(b"CLB1" + struct.pack("<ii", len(curto), len(indice)) + curto)
            prontos.seek(0)
            while trecho := prontos.read(1 << 22):
                f.write(trecho)
    os.replace(meio, destino)
