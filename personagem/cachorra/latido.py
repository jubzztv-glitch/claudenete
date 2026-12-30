"""Monta o "au-au" da Kyra com latidos de verdade. Só usa o Python puro.

Uso: python latido.py <gravacao.wav> <pasta>     grava latido-a.wav, latido-b.wav e latido-c.wav. O escolhido, o b, é o sons/latido.wav
A gravação é "Dog barking mono", de Brandon Morris (CC0): https://opengameart.org/content/dog-barking-mono
Os latidos saem nos tempos das batidas da pata (gerar.py, toctoc) e duram o mesmo que o toc-toc.wav.
"""
import math
import struct
import sys
import wave
from pathlib import Path

R = 44100
TOCTOC = Path(__file__).resolve().parents[2] / "sons" / "toc-toc.wav"
BATIDAS = (0, 3 / 12)
CORTES = ((0, .30), (.505, .80), (1.105, 1.40), (1.665, 2.035))      # os quatro latidos da gravação, em segundos
OPCOES = dict(a=(0, 1, 1), b=(3, 1, 1), c=(0, 1, .84))               # primeiro latido, segundo, velocidade (menor é mais grosso)


def fazer(gravacao, pasta):
    with wave.open(str(gravacao)) as w:
        assert w.getparams()[:3] == (1, 2, R), "precisa ser mono, 16 bits, 44100 Hz"
        tudo = struct.unpack(f"<{w.getnframes()}h", w.readframes(w.getnframes()))
    with wave.open(str(TOCTOC)) as w:
        total = w.getnframes()
    for nome, (um, dois, vel) in OPCOES.items():
        s = [0.0] * total
        for ini, qual in zip(BATIDAS, (um, dois)):
            de, ate = (int(t * R) for t in CORTES[qual])
            cabe = total - int(ini * R) if ini else int(.27 * R)     # o primeiro some quando o segundo começa
            n = min(int((ate - de) / vel) - 2, cabe)
            for i in range(n):
                k, resto = divmod(i * vel, 1)
                v = tudo[de + int(k)] * (1 - resto) + tudo[de + int(k) + 1] * resto
                s[int(ini * R) + i] += v * min(1, i / 60, (n - i) / (R * .04))
        janela = R // 8                                        # mesmo volume percebido dos outros sons, por alto
        forte = max(math.sqrt(sum(v * v for v in s[i:i + janela]) / janela) for i in range(0, total - janela, janela // 4))
        ganho = min(.034 / forte, .249 / max(map(abs, s)))     # no volume 100 o app multiplica por 4
        with wave.open(str(pasta / f"latido-{nome}.wav"), "wb") as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(R)
            w.writeframes(struct.pack(f"<{total}h", *(int(v * ganho * 32767) for v in s)))


if __name__ == "__main__":
    fazer(Path(sys.argv[1]), Path(sys.argv[2]))
