# Publicação do vídeo

Arquivo final: `out/psique-divulgacao.mp4` (1080 × 1920, 30 fps, H.264 + AAC, narração em português, legendas na imagem).
Capa: `out/capa.png`.

Serve para Reels (Instagram), TikTok, YouTube Shorts e status do WhatsApp. As legendas já estão na imagem, então o vídeo funciona mesmo sem som.

## Legenda sugerida

Seu consultório inteiro na palma da mão. 📱

Agenda, pacientes, cobranças, lembretes e prontuário num só lugar: rápido de usar e com você no controle de tudo.

Conheça a Psique. O consultório em ordem. O cuidado em primeiro lugar.

## Hashtags

#psicologia #psicologo #psicologa #consultorio #gestaodeconsultorio #agendapsicologo #psicologiaclinica #saudemental #psicologosdobrasil #produtividade

## Antes de publicar

- O vídeo termina em "Conheça a Psique", sem endereço. Coloque o link na bio ou na legenda.
- As telas são recriações fiéis do app com dados fictícios (Helena, Mariana, Lucas, Juliana). Nenhum paciente real aparece.

## Refazer o vídeo

```bash
npm install
npm run dev          # abre o Remotion Studio
npm run render       # gera out/psique-divulgacao.mp4
```

Para trocar o texto da narração, edite `roteiro.json` e rode `python scripts/gerar-voz.py` (precisa do pacote `edge-tts`); a duração de cada cena acompanha a voz sozinha. `python scripts/gerar-audio.py` refaz a trilha e os efeitos (precisa de `numpy` e `ffmpeg`).
