"""Gera a narração de cada cena (mp3) e o tempo de cada palavra para as legendas.

Uso: python scripts/gerar-voz.py
Saída: public/voz/<cena>.mp3 e src/voz.json
"""

import asyncio
import json
import subprocess
from pathlib import Path

import edge_tts

RAIZ = Path(__file__).resolve().parent.parent
roteiro = json.loads((RAIZ / "roteiro.json").read_text(encoding="utf-8"))
(RAIZ / "public" / "voz").mkdir(parents=True, exist_ok=True)


def duracao(arquivo: Path) -> float:
    saida = subprocess.run(
        ["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(arquivo)],
        capture_output=True,
        text=True,
        check=True,
    ).stdout
    return float(saida.strip())


async def gerar(cena: dict) -> dict:
    destino = RAIZ / "public" / "voz" / f"{cena['id']}.mp3"
    comunicar = edge_tts.Communicate(
        cena["fala"], roteiro["voz"], rate=roteiro["velocidade"], boundary="WordBoundary"
    )
    palavras = []
    with open(destino, "wb") as arquivo:
        async for trecho in comunicar.stream():
            if trecho["type"] == "audio":
                arquivo.write(trecho["data"])
            elif trecho["type"] == "WordBoundary":
                inicio = trecho["offset"] / 10_000_000
                palavras.append(
                    {
                        "texto": trecho["text"],
                        "inicio": round(inicio, 3),
                        "fim": round(inicio + trecho["duration"] / 10_000_000, 3),
                    }
                )
    return {"id": cena["id"], "duracao": round(duracao(destino), 3), "palavras": palavras}


async def principal() -> None:
    resultado = {}
    for cena in roteiro["cenas"]:
        dados = await gerar(cena)
        resultado[cena["id"]] = dados
        print(f"{cena['id']:<11} {dados['duracao']:.2f}s  {len(dados['palavras'])} palavras")
    (RAIZ / "src" / "voz.json").write_text(
        json.dumps(resultado, ensure_ascii=False, indent=2), encoding="utf-8"
    )


asyncio.run(principal())
