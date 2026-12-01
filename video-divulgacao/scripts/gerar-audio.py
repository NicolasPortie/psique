"""Sintetiza a trilha de fundo e os efeitos sonoros (sem arquivos de terceiros, sem licença a conferir).

Uso: python scripts/gerar-audio.py
Saída: public/audio/trilha.mp3, toque.mp3, sucesso.mp3
"""

import subprocess
import wave
from pathlib import Path

import numpy as np

RAIZ = Path(__file__).resolve().parent.parent
SAIDA = RAIZ / "public" / "audio"
SAIDA.mkdir(parents=True, exist_ok=True)
TAXA = 44100


def nota(midi: float) -> float:
    return 440.0 * 2 ** ((midi - 69) / 12)


def tom(freq: float, dur: float, ataque: float, queda: float, harmonicos=(1.0, 0.25, 0.08)) -> np.ndarray:
    t = np.arange(int(dur * TAXA)) / TAXA
    onda = sum(a * np.sin(2 * np.pi * freq * (i + 1) * t) for i, a in enumerate(harmonicos))
    env = np.minimum(1, t / ataque) * np.exp(-t / queda)
    return onda * env


def colocar(base: np.ndarray, som: np.ndarray, inicio: float, ganho: float = 1.0, pan: float = 0.0) -> None:
    i = int(inicio * TAXA)
    fim = min(len(base), i + len(som))
    if i >= len(base) or fim <= i:
        return
    trecho = som[: fim - i] * ganho
    base[i:fim, 0] += trecho * (1 - max(0, pan))
    base[i:fim, 1] += trecho * (1 + min(0, pan))


def salvar(sinal: np.ndarray, nome: str, filtro: str = "") -> None:
    pico = np.max(np.abs(sinal)) or 1
    pcm = (sinal / pico * 0.89 * 32767).astype(np.int16)
    wav = SAIDA / f"{nome}.wav"
    with wave.open(str(wav), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(TAXA)
        w.writeframes(pcm.tobytes())
    cmd = ["ffmpeg", "-y", "-loglevel", "error", "-i", str(wav)]
    if filtro:
        cmd += ["-af", filtro]
    cmd += ["-b:a", "192k", str(SAIDA / f"{nome}.mp3")]
    subprocess.run(cmd, check=True)
    wav.unlink()


# Trilha: pad quente + arpejo suave, 92 bpm, lá menor / dó maior
DURACAO = 66.0
bpm = 92
batida = 60 / bpm
compasso = 4 * batida
trilha = np.zeros((int(DURACAO * TAXA), 2))
acordes = [
    [48, 55, 59, 64, 67],  # C maj7
    [45, 52, 59, 60, 64],  # A m7
    [41, 52, 57, 60, 64],  # F maj7
    [43, 50, 59, 62, 67],  # G 6/9
]
arpejos = [[72, 76, 79, 83], [69, 72, 76, 79], [65, 69, 72, 76], [67, 71, 74, 79]]
n_compassos = int(DURACAO / compasso) + 1
for c in range(n_compassos):
    inicio = c * compasso
    for k, m in enumerate(acordes[c % 4]):
        pad = tom(nota(m), compasso * 1.25, 0.9, 2.2, (1.0, 0.3, 0.1))
        colocar(trilha, pad, inicio, 0.22, pan=(k - 2) * 0.12)
    colocar(trilha, tom(nota(acordes[c % 4][0] - 12), compasso, 0.05, 1.4, (1.0, 0.15)), inicio, 0.35)
    if c >= 1:
        for j in range(8):
            m = arpejos[c % 4][j % 4] + (12 if j % 8 == 7 else 0)
            pluck = tom(nota(m), 1.6, 0.004, 0.35, (1.0, 0.35, 0.12))
            colocar(trilha, pluck, inicio + j * batida / 2, 0.11 if j % 2 == 0 else 0.07, pan=((j % 4) - 1.5) * 0.18)

salvar(
    trilha,
    "trilha",
    "aecho=0.8:0.6:380|620:0.28|0.2,lowpass=f=6500,afade=t=in:d=2,afade=t=out:st=62:d=4,loudnorm=I=-24:TP=-3",
)

# Toque: estalo curto e macio
toque = np.zeros((int(0.35 * TAXA), 2))
colocar(toque, tom(880, 0.2, 0.002, 0.03, (1.0, 0.4)) + tom(1320, 0.2, 0.002, 0.02, (1.0,)) * 0.5, 0.0)
salvar(toque, "toque", "lowpass=f=7000")

# Sucesso: duas notas ascendentes
sucesso = np.zeros((int(1.2 * TAXA), 2))
colocar(sucesso, tom(nota(79), 1.0, 0.004, 0.22, (1.0, 0.3)), 0.0, 0.8)
colocar(sucesso, tom(nota(86), 1.0, 0.004, 0.3, (1.0, 0.25)), 0.11, 1.0)
salvar(sucesso, "sucesso", "aecho=0.8:0.5:90:0.25")
print("ok")
