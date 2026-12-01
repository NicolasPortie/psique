// Normaliza o volume para publicação em redes sociais (-14 LUFS) e gera o arquivo final.
import { execFileSync } from "node:child_process";

execFileSync(
  "ffmpeg",
  [
    "-y", "-loglevel", "error",
    "-i", "out/bruto.mp4",
    "-c:v", "copy",
    "-af", "loudnorm=I=-14:TP=-1.5:LRA=11",
    "-c:a", "aac", "-b:a", "256k", "-ar", "48000",
    "-movflags", "+faststart",
    "out/psique-divulgacao.mp4",
  ],
  { stdio: "inherit" },
);
console.log("out/psique-divulgacao.mp4");
